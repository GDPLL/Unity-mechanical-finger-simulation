# 帧符号定义，Unity 与单片机共用

UNITY_FRAME_START = b"<U>"
UNITY_FRAME_END = b"</U>"
MCU_FRAME_START = b"<M>"
MCU_FRAME_END = b"</M>"

# Unity 接收管线帧格式：< + 4 位长度 + 数据 + >
UNITY_UDP_FRAME_START = b"<"
UNITY_UDP_FRAME_END = b">"
UNITY_UDP_LEN_DIGITS = 4
