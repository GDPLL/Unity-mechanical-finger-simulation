import asyncio

from protocol import UNITY_FRAME_START, UNITY_FRAME_END, MCU_FRAME_START, MCU_FRAME_END

# BLE_mode - BLE 数据适配层：帧检测 / 帧转换 / 收发渠道
#
# 连接由全局唯一的 BLE_client 提供，本类只使用它，不自己连：
#   ble = BLE_mode(ble_client)
#
# 对外接口（供 relay 使用）：
#   await Start_server_Receive()  接收启动：注册接收回调（重连自动重挂）
#   await Start_server_Send()     发送启动：等待共享 client 就绪
#   await IS_Initserver()         就绪状态 -> bool（跟随 BLE_client）
#   await recv_channel()          取出本地 Buf 并返回 bytes
#   await is_frame_end(buf)       帧检测：-1 错位 / 0 等待 / >0 到结束符号的字节数
#   await send_judge(buf)         处理办法：Unity 帧符号 -> 单片机帧符号
#   await send_channel(buf)       发送渠道：write_gatt_char 分包发送
#   stop()                        请求停止连接

CHARACTERISTIC_UUID = "6E400003-B5A3-F393-E0A9-E50E24DCCA9E"
POLL_INTERVAL = 0.2

# ===== 发送参数 =====
WRITE_CHARACTERISTIC_UUID = "6E400002-B5A3-F393-E0A9-E50E24DCCA9E"
SEND_CHUNK_SIZE = 20
SEND_DELAY = 0.02


class BLE_mode:
    def __init__(self, ble_client):
        self.ble = ble_client               # 共享的 BLE 启动服务项
        self.buf = bytearray()              # 本地接收 Buf
        self._new_data = asyncio.Event()    # 有新数据

    # ===== 就绪状态方法 =====
    async def IS_Initserver(self):
        return await self.ble.IS_Initserver()

    # ===== 接收渠道：读出本地 Buf =====
    async def recv_channel(self):
        while not self.buf:
            if not await self.ble.IS_Initserver():  # 已断开：返回让 relay 重新判断
                return None
            try:
                await asyncio.wait_for(self._new_data.wait(), timeout=POLL_INTERVAL)
            except asyncio.TimeoutError:
                pass                            # 超时后回到循环，重新检查就绪状态
        self._new_data.clear()
        data = bytes(self.buf)
        self.buf.clear()
        return data

    # ===== 接收转发方法：BLE 回调 -> 本地 Buf =====
    def _on_notify(self, sender, data):
        self.buf += data
        self._new_data.set()

    # ===== 接收启动方法：注册接收回调，由 BLE_client 在重连时重挂 =====
    async def Start_server_Receive(self):
        self.ble.set_notify(CHARACTERISTIC_UUID, self._on_notify)

        while not await self.ble.IS_Initserver():       # 等 BLE_client 连上
            await asyncio.sleep(POLL_INTERVAL)

        print("BLE_mode|接收已挂载")

    # ===== 发送启动方法：共用同一个 client，只需等它就绪 =====
    async def Start_server_Send(self):
        while not await self.ble.IS_Initserver():
            await asyncio.sleep(POLL_INTERVAL)
        print("BLE_mode|发送已就绪")

    # ===== 发送帧检测：-1 错位 / 0 等待 / >0 到结束符号的字节数 =====
    async def is_frame_end(self, buf):
        if not buf.startswith(UNITY_FRAME_START):
            return -1                                   # 开头没有专用符号 -> 错位
        end = buf.find(UNITY_FRAME_END, len(UNITY_FRAME_START))
        if end == -1:
            return 0                                    # 有开头没结尾 -> 继续等
        return end + len(UNITY_FRAME_END)               # 到结束符号的字节数

    # ===== 发送处理办法：删掉 Unity 端符号，换成单片机端符号 =====
    async def send_judge(self, buf):
        n = await self.is_frame_end(buf)
        if n <= 0:
            return False
        body = bytes(buf[len(UNITY_FRAME_START):n - len(UNITY_FRAME_END)])
        buf.clear()
        buf += MCU_FRAME_START + body + MCU_FRAME_END
        return True

    # ===== 发送渠道：write_gatt_char 按最大字节数分包 =====
    async def send_channel(self, buf):
        client = self.ble.client
        if client is None or not client.is_connected:
            print("BLE_mode|发送失败：BLE 未连接")
            return False

        data = bytes(buf)
        try:
            for i in range(0, len(data), SEND_CHUNK_SIZE):
                chunk = data[i:i + SEND_CHUNK_SIZE]
                try:
                    await client.write_gatt_char(WRITE_CHARACTERISTIC_UUID, chunk, response=True)
                except Exception:
                    await client.write_gatt_char(WRITE_CHARACTERISTIC_UUID, chunk, response=False)
                await asyncio.sleep(SEND_DELAY)
        except Exception as e:
            print(f"BLE_mode|发送失败: {e}")
            return False

        buf.clear()
        return True

    # ===== 清空源缓存 =====
    def clear(self):
        self.buf.clear()
        self._new_data.clear()

    # ===== 停止 =====
    def stop(self):
        self.ble.stop()
