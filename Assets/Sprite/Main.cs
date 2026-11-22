using System;
using System.IO;
using System.Text;
using UnityEngine;

// 程序进程管理器，负责模块初始化与全局事件驱动
public class Main : MonoBehaviour
{
    private const int PyPort = 8890;        // Py 中转回传端口
    private const int PyChunk = 1024;       // Py 回传分片

    [Header("模块引用")]
    [Tooltip("Py 进程管理器")]
    [SerializeField] PYProgress_Manage pyManage;
    [Tooltip("UDP 通信管理器")]
    [SerializeField] Communication_Manager communication;
    [Tooltip("数据存储")]
    [SerializeField] Main_Date dataStore;

    private bool _subscribed;       // 事件订阅状态

    private void OnEnable()
    {
        if (pyManage == null)
        {
            UnityEngine.Debug.LogError("Main|OnEnable|pyManage 未指定");
        }
        else
        {
            pyManage.StartPy();
        }

        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();

        if (pyManage == null) return;
        pyManage.Unsubscribe();
        pyManage.StopTrain();
        pyManage.StopPy();
    }

    // 订阅全局命令事件
    private void TrySubscribe()
    {
        if (_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events == null) return;

        events.ModeRequested += OnModeRequested;
        events.TransferRequested += OnTransferRequested;
        events.RecordStartRequested += OnRecordStartRequested;
        events.RecordStopRequested += OnRecordStopRequested;

        if (pyManage != null) pyManage.Subscribe();
        _subscribed = true;
    }

    // 退订全局命令事件
    private void Unsubscribe()
    {
        if (!_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events != null)
        {
            events.ModeRequested -= OnModeRequested;
            events.TransferRequested -= OnTransferRequested;
            events.RecordStartRequested -= OnRecordStartRequested;
            events.RecordStopRequested -= OnRecordStopRequested;
        }

        _subscribed = false;
    }

    // 模式切换交给通信管理器
    private void OnModeRequested(int mode)
    {
        if (communication == null)
        {
            UnityEngine.Debug.LogError("Main|OnModeRequested|communication 未指定");
            return;
        }

        communication.Send(
            Encoding.UTF8.GetBytes($"CMD:MODE:{mode}"), PyPort, PyChunk);
    }

    // 模型回传请求
    private void OnTransferRequested()
    {
        SendModelToEsp32();
    }

    // 开始录制请求
    private void OnRecordStartRequested()
    {
        Main_Date store = GetDataStore();
        if (store == null) return;
        store.StartRecording();
    }

    // 停止录制请求
    private void OnRecordStopRequested()
    {
        Main_Date store = GetDataStore();
        if (store == null) return;
        store.StopRecording();
    }

    // 训练按钮入口
    public void TrainGestureModel()
    {
        if (pyManage == null)
        {
            UnityEngine.Debug.LogError("Main|TrainGestureModel|pyManage 未指定");
            return;
        }
        pyManage.StartTrain();
    }

    // 回传模型到 ESP32
    public void SendModelToEsp32()
    {
        string modelFile = StaticPath_Manage.GetModelPath();
        if (modelFile == null)
        {
            UnityEngine.Debug.LogError("Main|SendModelToEsp32|模型文件未找到");
            return;
        }

        if (communication == null)
        {
            UnityEngine.Debug.LogError("Main|SendModelToEsp32|communication 未指定");
            return;
        }

        byte[] body = File.ReadAllBytes(modelFile);
        byte[] head = Encoding.ASCII.GetBytes($"MODEL_START:{body.Length}");
        byte[] tail = Encoding.ASCII.GetBytes("MODEL_END");

        byte[] payload = new byte[head.Length + body.Length + tail.Length];
        Buffer.BlockCopy(head, 0, payload, 0, head.Length);
        Buffer.BlockCopy(body, 0, payload, head.Length, body.Length);
        Buffer.BlockCopy(tail, 0, payload, head.Length + body.Length, tail.Length);

        communication.Send(payload, PyPort, PyChunk);

        UnityEngine.Debug.Log($"Main|SendModelToEsp32|已交付 {body.Length} 字节");
        AppEvents.Instance?.PublishTransferStatus(TransferStatus.Running);
    }

    // 取数据存储模块
    private Main_Date GetDataStore()
    {
        if (dataStore == null)
        {
            UnityEngine.Debug.LogError("Main|GetDataStore|Main_Date 未指定");
            return null;
        }
        return dataStore;
    }
}
