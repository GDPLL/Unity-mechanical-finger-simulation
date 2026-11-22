# Unity-mechanical-finger-simulation

基于 Unity 的机械手指仿真程序。通过肌电数据驱动机械手运动，在 Unity 前端完成数据采集、模型训练与模型回传，并支持鼠标旋转/缩放观察。

配套仓库的微型手指控制器使用：

```text
ESP32（BLE） → Python 中转（UDP） → Unity
ESP32（BLE） ← Python 中转（UDP） ← Unity
```

## 系统架构

```mermaid
flowchart LR
    ESP32["ESP32 单片机<br/>BLE 桥接"] -->|"BLE notify<br/>&lt;M&gt;TEL...&lt;/M&gt;"| PY["Python 中转<br/>BLE_client + 4 模块 + 2 relay"]
    PY -->|"UDP 8888<br/>&lt;LLLL...&gt;"| UDPRX["Communication_Manager<br/>接收管线"]
    UDPRX --> DATE["Main_Date<br/>遥测 / 蓝牙 / 日志队列"]
    DATE --> UI["UI_Text_Show"]
    BTN["Button_Bind_Manage"] --> LOGIC["Button_Logic_Manage"]
    LOGIC --> EV["AppEvents"]
    EV --> MAIN["Main"]
    MAIN -->|"UDP 8890<br/>&lt;U&gt;...&lt;/U&gt;"| PY
    PY -->|"BLE write<br/>&lt;M&gt;CMD/MODEL&lt;/M&gt;"| ESP32
```

## 目录结构

### Unity

| 路径 | 职责 |
|---|---|
| `Assets/Sprite/Main.cs` | 模块初始化与全局事件驱动 |
| `Assets/Sprite/Manage/StaticPath_Manage.cs` | Py 解释器、脚本、目录定义与查找 |
| `Assets/Sprite/Manage/PYProgress_Manage.cs` | Py 中转进程与训练进程管理 |
| `Assets/Sprite/Communication_Manager.cs` | UDP 线程、收发模块、接收管线 |
| `Assets/Sprite/Udp_Module.cs` | UDP 收发与发送队列 |
| `Assets/Sprite/Udp_Receive_Pipeline.cs` | 拆帧与标签分类 |
| `Assets/Sprite/Telemetry_Pipeline.cs` | 遥测解析 |
| `Assets/Sprite/Bluetooth_Pipeline.cs` | 蓝牙状态解析 |
| `Assets/Sprite/Log_Pipeline.cs` | 日志解析 |
| `Assets/Sprite/Main_Date.cs` | 状态数据、管线队列 |
| `Assets/Sprite/Data_Record_Manage.cs` | 双通道 CSV 录制 |
| `Assets/Sprite/AppEvents.cs` | 全局事件中枢 |
| `Assets/Sprite/UI_Text_Date.cs` | UI 数据层 |
| `Assets/Sprite/UI_Text_Show.cs` | UI 表现层 |
| `Assets/Sprite/Manage/Button_Bind_Manage.cs` | 按钮按子对象顺序绑定 |
| `Assets/Sprite/Manage/Button_Logic_Manage.cs` | 按钮编号 → 逻辑字典 |
| `Assets/Sprite/UI_Button/` | 各按钮逻辑实现 |
| `Assets/Sprite/Camera_ctrl.cs` | 轨道相机 |
| `Assets/Sprite/Joint_Control.cs` | 关节角度驱动 |

### Python

位于 `Assets/StreamingAssets/PY_UDP/`：

| 文件 | 职责 |
|---|---|
| `Main.py` | 启动 1 个 BLE 连接服务 + 4 个模块 + 2 条中转链路 |
| `BLE_client.py` | BLE 扫描、连接、保活、断线重连 |
| `BLE_mode.py` | BLE 帧检测、标签转换、notify 注册、分包写入 |
| `UDP_mode.py` | UDP 收发、单片机帧转 Unity 长度帧 |
| `relay.py` | 单链路中转循环 |
| `protocol.py` | 帧符号定义 |
| `单片机数据规范.md` | 单片机端数据搭建规范 |
| `Py中转协议与规范.md` | 中转模块设计说明 |

## 数据协议

### ESP32 → Unity

```text
<M>TELM0C123T90A1.23B-0.45</M>   遥测
<M>BLEconnected</M>              蓝牙状态
<M>LOGboot done</M>              日志
```

Python 去掉 `<M>` / `</M>` 后，按 Unity 接收格式重新装配：

```text
< + 4 位十进制长度 + 数据 + >
```

### Unity → ESP32

```text
<U>CMD:MODE:1</U>
<U>MODEL_START:<len> ... MODEL_END</U>
```

Python 去掉 `<U>` / `</U>` 后，包成 `<M>...</M>` 写入 BLE。

### 端口

| 方向 | 地址 |
|---|---|
| Python → Unity | `127.0.0.1:8888` |
| Unity → Python | `127.0.0.1:8890` |

## 运行环境

- Unity `2022.3.62f3c1`
- Python `3.11+`
- Python 依赖：
  - `bleak`
  - 训练依赖见 `Assets/ninapro_DB2/requirements.txt`

## 快速开始

1. 安装 Python 依赖：

   ```powershell
   pip install bleak
   pip install -r Assets/ninapro_DB2/requirements.txt
   ```

2. 确认 `StaticPath_Manage.PythonExePath` 指向可用解释器，留空会自动从 PATH 查找。

   > Python 脚本实际位于 `Assets/StreamingAssets/PY_UDP/`，路径解析会先找项目根目录，再回退到 StreamingAssets。

3. 打开 `Assets/Scenes/SampleScene.unity`，运行 Unity。
4. `Main` 会自动启动 Python 中转进程，Console 出现：

   ```text
   PYProgress_Manage|StartPy|已启动 PID: ...
   BLE_client|连接成功
   BLE_mode|接收已挂载
   UDP_mode|接收已启动
   ```

5. ESP32 开始发送 `<M>...</M>` 后，UI 的模式与角度数值开始更新。

## 功能

| 功能 | 入口 |
|---|---|
| 模式切换 0/1/2 | 三个模式按钮 |
| 开始记录 | 开始记录按钮 |
| 开始训练 | 开始训练按钮 |
| 模型回传 | 写入模型按钮 |
| CSV 录制 | `Main_Date` → `Data_Record_Manage` |
| 训练管线 | `Assets/ninapro_DB2/run_pipeline.py` |

训练产物输出到 `Assets/ninapro_DB2/ModelExport/`，回传文件为 `lda_model.bin`。

## 已知限制

- UI 业务状态行与蓝牙状态行暂为占位值
- 没有停止记录按钮
- 录制完成不会自动开始训练
- 训练完成不会自动回传模型
- BLE 重连间隔固定 2 秒

## 相关文档

- `Assets/StreamingAssets/PY_UDP/单片机数据规范.md`
- `Assets/StreamingAssets/PY_UDP/Py中转协议与规范.md`
- `Assets/AI生成规范.md`

