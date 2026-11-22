import asyncio
from bleak import BleakClient, BleakScanner

# BLE_client - BLE 启动服务项：全局唯一的 BLE 连接
#
# 只负责扫描 + 连接 + 保活，不处理任何数据
#
# 对外接口：
#   await Start_server()     启动连接（持续运行，断线重连）
#   await IS_Initserver()    连接是否就绪 -> bool
#   client                   BleakClient 实例，收发共用
#   set_notify(uuid, cb)     注册接收回调，重连后自动重挂
#   stop()                   请求停止连接

ESP32_NAME = "ESP32_Bridge"
SCAN_TIMEOUT = 5.0
POLL_INTERVAL = 0.2
RECONNECT_DELAY = 2.0


class BLE_client:
    def __init__(self):
        self.client = None                  # 全局唯一的 BleakClient
        self._ready = asyncio.Event()       # 就绪状态
        self._stop = asyncio.Event()        # 停止信号
        self._notify_uuid = None            # 接收特征
        self._notify_cb = None              # 接收回调

    # 注册接收回调，重连时重新挂载
    def set_notify(self, uuid, callback):
        self._notify_uuid = uuid
        self._notify_cb = callback

    # ===== 就绪状态方法 =====
    async def IS_Initserver(self):
        return self._ready.is_set()

    # ===== 启动服务：扫描 + 连接 + 保活 + 重连 =====
    async def Start_server(self):
        while not self._stop.is_set():
            address = await self._scan()

            if address is None:
                print(f"BLE_client|未找到 {ESP32_NAME}，{RECONNECT_DELAY}s 后重试")
                await asyncio.sleep(RECONNECT_DELAY)
                continue

            print(f"BLE_client|找到设备 {address}，连接中 ...")
            try:
                async with BleakClient(address) as client:
                    self.client = client

                    if self._notify_uuid is not None:
                        await client.start_notify(self._notify_uuid, self._notify_cb)

                    self._ready.set()               # 连接成功 -> 通知外部
                    print("BLE_client|连接成功")

                    # 连接期间保持；断开或收到停止信号就退出
                    while client.is_connected and not self._stop.is_set():
                        await asyncio.sleep(POLL_INTERVAL)

            except Exception as e:
                print(f"BLE_client|连接异常: {e}")
            finally:
                self.client = None
                self._ready.clear()                 # 检测到断开 -> clear
                print("BLE_client|连接已断开")

            if self._stop.is_set():
                break

            print(f"BLE_client|{RECONNECT_DELAY}s 后重连")
            await asyncio.sleep(RECONNECT_DELAY)

    # ===== 扫描设备 =====
    async def _scan(self):
        print(f"BLE_client|正在搜索 '{ESP32_NAME}' ...")

        try:
            devices = await BleakScanner.discover(timeout=SCAN_TIMEOUT)
        except Exception as e:
            print(f"BLE_client|扫描失败: {e}")
            return None

        for d in devices:
            if d.name == ESP32_NAME:
                return d.address

        return None

    # ===== 停止 =====
    def stop(self):
        self._stop.set()
