using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using UnityEngine;

// 通信管理器，拉起并管理 UDP 线程与模块
public class Communication_Manager : MonoBehaviour
{
    [Header("UDP 配置")]
    [SerializeField] int receivePort = 8888;            // 本地接收端口
    [SerializeField] int defaultSendPort = 8890;        // 默认目标端口
    [SerializeField] string targetIp = "127.0.0.1";
    [SerializeField] int defaultChunkSize = 1024;

    [Header("模块引用")]
    [SerializeField] Main_Date dataStore;

    private const string UnityFrameStart = "<U>";
    private const string UnityFrameEnd = "</U>";

    private readonly List<byte> _receiveBuffer = new List<byte>();  // 接收缓存区

    private Telemetry_Pipeline _telemetryPipeline;      // 遥测管线
    private Bluetooth_Pipeline _bluetoothPipeline;      // 蓝牙管线
    private Log_Pipeline _logPipeline;                  // 日志管线
    private Udp_Receive_Pipeline _receivePipeline;      // 接收处理管线

    private Udp_Module _receiveModule;
    private Udp_Module _sendModule;

    private Thread _receiveThread;
    private Thread _sendThread;
    private volatile bool _running;

    private void OnEnable()
    {
        if (dataStore == null)
            dataStore = FindObjectOfType<Main_Date>();

        if (dataStore == null)
            Debug.LogError("Communication_Manager|OnEnable|Main_Date 未找到");

        // 初始化各管线
        _telemetryPipeline = new Telemetry_Pipeline();
        _bluetoothPipeline = new Bluetooth_Pipeline();
        _logPipeline = new Log_Pipeline();
        _receivePipeline = new Udp_Receive_Pipeline(
            _receiveBuffer, dataStore,
            _telemetryPipeline, _bluetoothPipeline, _logPipeline);

        // 一发一收，一条链路一个模块
        _receiveModule = new Udp_Module(Udp_Direction.Receive, receivePort, targetIp);
        _sendModule = new Udp_Module(Udp_Direction.Send, 0, targetIp);
        _receiveModule.Start();
        _sendModule.Start();

        _running = true;
        _receiveThread = new Thread(ReceiveDriver) { IsBackground = true, Name = "UDP.Receive" };
        _sendThread = new Thread(_sendModule.SendLoop) { IsBackground = true, Name = "UDP.Send" };
        _receiveThread.Start();
        _sendThread.Start();
    }

    private void OnDisable()
    {
        _running = false;

        _receiveModule?.Stop();
        _sendModule?.Stop();

        _receiveThread?.Join(200);
        _sendThread?.Join(200);
    }

    // 接收线程驱动
    private void ReceiveDriver()
    {
        while (_running)
        {
            byte[] data = _receiveModule.ReceiveLoop();
            if (data == null || data.Length == 0) continue;

            _receivePipeline.Push(data);
        }
    }

    // 发送申请入口
    public void Send(byte[] data, int targetPort = -1, int chunkSize = -1)
    {
        if (data == null || data.Length == 0)
        {
            Debug.LogError("Communication_Manager|Send|数据为空");
            return;
        }

        int port = targetPort > 0 ? targetPort : defaultSendPort;
        int chunk = chunkSize > 0 ? chunkSize : defaultChunkSize;
        byte[] frame = AssembleFrame(data);

        _sendModule.Enqueue(new Udp_Send_Request(chunk, frame, port));
    }

    // 装配 Unity 帧符号
    private static byte[] AssembleFrame(byte[] payload)
    {
        byte[] head = Encoding.UTF8.GetBytes(UnityFrameStart);
        byte[] tail = Encoding.UTF8.GetBytes(UnityFrameEnd);
        byte[] frame = new byte[head.Length + payload.Length + tail.Length];

        Buffer.BlockCopy(head, 0, frame, 0, head.Length);
        Buffer.BlockCopy(payload, 0, frame, head.Length, payload.Length);
        Buffer.BlockCopy(tail, 0, frame, head.Length + payload.Length, tail.Length);

        return frame;
    }
}
