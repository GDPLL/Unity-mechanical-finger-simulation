import asyncio

# 单链路中转模块 —— 只负责一条链路（Start_Mode -> End_Mode）的数据搬运
#
# 两个组件类需要提供以下接口：
#   await Start_Mode.Start_server_Receive()  启动接收服务
#   await End_Mode.Start_server_Send()       启动发送服务
#   await Start_Mode.IS_Initserver()         是否就绪
#   await Start_Mode.recv_channel()          接收渠道
#   await End_Mode.IS_Initserver()       是否就绪 -> bool
#   await End_Mode.is_frame_end(buf)     帧检测：-1 错位 / 0 等待 / >0 帧长度
#   await End_Mode.send_judge(buf)       发送处理判断 -> bool（还有没有要发的）
#   await End_Mode.send_channel(buf)     发送渠道（内部消费 buf）
#   End_Mode.clear()                     清空目标缓存


class SingleLinkRelay:
    def __init__(self, src, dst):
        self.Start_Mode = src              # 链路起点
        self.End_Mode = dst              # 链路终点
        self.buf = bytearray()      # 中转缓存
        self._tasks = []

    # 启动协程入口：分别拉起接收端与发送端的启动方法
    async def Start_server(self):
        self._tasks = [
            asyncio.create_task(self.Start_Mode.Start_server_Receive()),
            asyncio.create_task(self.End_Mode.Start_server_Send()),
        ]
        await self.Loop()

    # 循环协程
    async def Loop(self):
        buf = self.buf
        buf.clear()                 # 开始时清一次，在 while 外，保证只执行一次

        while True:
            # 两个组件都就绪才继续；断线时清掉半帧
            if not (await self.Start_Mode.IS_Initserver() and await self.End_Mode.IS_Initserver()):
                buf.clear()
                self.Start_Mode.clear()
                await asyncio.sleep(0.01)
                continue

            # 接收渠道 -> 追加到缓存
            data = await self.Start_Mode.recv_channel()
            if data:
                if isinstance(data, str):
                    data = data.encode("utf-8")
                buf += data

            # 帧判断：-1 错位 -> 逐字节丢弃直到对齐；0 未收全 -> 继续收
            n = await self.End_Mode.is_frame_end(buf)
            while n == -1:
                if not buf:
                    n = 0
                    break
                del buf[0]
                n = await self.End_Mode.is_frame_end(buf)

            if n == 0:
                continue

            # 提取本帧 n 位，剩余数据留在 buf
            frame = buf[:n]
            del buf[:n]

            # 发送处理 -> 发送渠道：阻塞循环，直到本帧发完
            while len(frame) > 0:
                if not await self.End_Mode.send_judge(frame):
                    break
                await self.End_Mode.send_channel(frame)

            # 目标缓存清空
            self.End_Mode.clear()

    # 统一关闭
    async def Stop_server(self):
        for t in self._tasks:
            t.cancel()
        for t in self._tasks:
            try:
                await t
            except asyncio.CancelledError:
                pass
        self._tasks.clear()
