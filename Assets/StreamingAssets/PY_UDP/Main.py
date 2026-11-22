import asyncio

from BLE_client import BLE_client
from BLE_mode import BLE_mode
from UDP_mode import UDP_mode
from relay import SingleLinkRelay

# ============================================================
# Main - 进程管理 + 模块编排
#   1) 最先启动全局唯一的 BLE_client
#   2) 启动四个独立模块（BLE 收发共用同一个 BLE_client）
#   3) 在一个协程里并行驱动两个中转端
#   4) 统一关闭
# ============================================================


async def main():
    # ===== BLE 启动服务项：全局唯一连接 =====
    ble_client = BLE_client()

    # ===== 四个独立模块 =====
    ble_rx = BLE_mode(ble_client)       # BLE 接收
    ble_tx = BLE_mode(ble_client)       # BLE 发送
    udp_rx = UDP_mode()                 # UDP 接收
    udp_tx = UDP_mode()                 # UDP 发送

    # ===== Main 统一启动，BLE client 最先 =====
    modules = [
        asyncio.create_task(ble_client.Start_server(), name="BLE.Client"),
        asyncio.create_task(ble_rx.Start_server_Receive(), name="BLE.Receive"),
        asyncio.create_task(ble_tx.Start_server_Send(), name="BLE.Send"),
        asyncio.create_task(udp_rx.Start_server_Receive(), name="UDP.Receive"),
        asyncio.create_task(udp_tx.Start_server_Send(), name="UDP.Send"),
    ]

    # ===== 两个中转端，同一事件循环内并行 =====
    relays = [
        asyncio.create_task(SingleLinkRelay(ble_rx, udp_tx).Loop(), name="Relay.BLE->UDP"),
        asyncio.create_task(SingleLinkRelay(udp_rx, ble_tx).Loop(), name="Relay.UDP->BLE"),
    ]

    try:
        await asyncio.gather(*modules, *relays)
    finally:
        # ===== 统一关闭 =====
        for t in modules + relays:
            t.cancel()

        ble_client.stop()
        udp_rx.stop()
        udp_tx.stop()

        await asyncio.gather(*modules, *relays, return_exceptions=True)
        print("Main|所有模块已停止")


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        print("\n程序已停止")
    