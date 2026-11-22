import asyncio
import socket

from protocol import (MCU_FRAME_START, MCU_FRAME_END,
                      UNITY_UDP_FRAME_START, UNITY_UDP_FRAME_END, UNITY_UDP_LEN_DIGITS)

# UDP_mode - 只负责 UDP 适配与接收/发送
#
# 对外接口（供 relay 使用）：
#   await Start_server_Receive()  接收启动：绑定端口 + 更新 Event（不启动接收循环）
#   await recv_channel()          接收渠道：由 relay 驱动，收一包返回一包
#   await Start_server_Send()     发送启动：创建发送 socket + 更新 Event
#   await IS_Initserver()         就绪状态 -> bool
#   await is_frame_end(buf)       帧判断：检测 <M>...</M> -> -1 / 0 / 帧长度
#   await send_judge(buf)         发送处理办法：单片机符号换成 Unity 长度帧
#   await send_channel(buf)       发送渠道：直接 sendto
#   clear()                       清空目标缓存
#   stop()                        停止接收

TARGET_IP = "127.0.0.1"
TARGET_PORT = 8888              # Unity 数据端口
LISTEN_IP = "127.0.0.1"
LISTEN_PORT = 8890              # Unity 回传端口
MAX_DATAGRAM = 65536            # 单次 recvfrom 缓冲
MAX_TRANSFER_SIZE = 65536       # 本地设置的最大传输数
POLL_INTERVAL = 0.2


class UDP_mode:
    def __init__(self, max_transfer_size=MAX_TRANSFER_SIZE):
        self.buf = bytearray()              # 本地接收 Buf
        self.max_transfer_size = max_transfer_size
        self._ready = asyncio.Event()       # 就绪状态
        self._new_data = asyncio.Event()    # 有新数据
        self._sock = None
        self._loop = None
        self._running = False

    # ===== 就绪状态方法 =====
    async def IS_Initserver(self):
        return self._ready.is_set()

    # ===== 接收渠道：由 relay 驱动，收一包返回一包，不处理 =====
    async def recv_channel(self):
        while self._running:
            try:
                data, addr = await self._loop.sock_recvfrom(self._sock, MAX_DATAGRAM)
            except asyncio.CancelledError:
                raise
            except OSError as e:
                print(f"UDP_mode|接收循环退出: {e}")
                self._ready.clear()
                return None

            if data:
                return data                 # 有就直接返回给 relay

        return None

    # ===== 接收启动方法：只建 socket + 置就绪，不启动接收循环 =====
    async def Start_server_Receive(self):
        self._loop = asyncio.get_running_loop()
        self._sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self._sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        self._sock.bind((LISTEN_IP, LISTEN_PORT))
        self._sock.setblocking(False)

        self._running = True
        self._ready.set()                   # 更新 Event -> 通知外部通过
        print(f"UDP_mode|接收已启动 {LISTEN_IP}:{LISTEN_PORT}")

    # ===== 发送启动方法 =====
    async def Start_server_Send(self):
        if self._sock is None:              # 接收侧已建好就直接复用
            self._sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            self._sock.setblocking(False)

        self._ready.set()                   # 更新 Event -> 通知外部通过
        print("UDP_mode|发送已启动")

    # ===== 每帧判断：检测单片机帧符号 =====
    async def is_frame_end(self, buf):
        if not buf.startswith(MCU_FRAME_START):
            return -1                                   # 开头没有专用符号 -> 错位

        end = buf.find(MCU_FRAME_END, len(MCU_FRAME_START))
        if end == -1:
            return 0                                    # 有开头没结尾 -> 继续等

        return end + len(MCU_FRAME_END)                 # 到结束符号的字节数

    # ===== 发送处理办法：单片机符号换成 Unity 长度帧 =====
    async def send_judge(self, buf):
        n = await self.is_frame_end(buf)
        if n <= 0:
            return False

        data = bytes(buf[:n])

        if not data.startswith(MCU_FRAME_START) or not data.endswith(MCU_FRAME_END):
            print("UDP_mode|发送处理|帧符号不匹配")
            return False

        body = data[len(MCU_FRAME_START):n - len(MCU_FRAME_END)]

        if len(body) > 10 ** UNITY_UDP_LEN_DIGITS - 1:
            print("UDP_mode|发送处理|数据超过长度上限")
            return False

        length = str(len(body)).zfill(UNITY_UDP_LEN_DIGITS).encode("ascii")

        buf.clear()
        buf += UNITY_UDP_FRAME_START + length + body + UNITY_UDP_FRAME_END
        return True

    # ===== 发送渠道：直接发送 =====
    async def send_channel(self, buf):
        if self._sock is None:
            return False
        try:
            self._sock.sendto(bytes(buf), (TARGET_IP, TARGET_PORT))
            buf.clear()                     # 整包已发完，清空以退出 relay 的发送循环
            return True
        except OSError as e:
            print(f"UDP_mode|发送失败: {e}")
            return False

    # ===== 清空目标缓存 =====
    def clear(self):
        pass                                # UDP 无发送缓存，不处理

    # ===== 停止 =====
    def stop(self):
        self._running = False
        if self._sock is not None:
            self._sock.close()
