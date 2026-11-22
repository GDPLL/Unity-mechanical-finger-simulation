using UnityEngine;
using UnityEngine.Events;
using System.Threading;
using System.Collections.Generic;
using System.Collections.Concurrent;

/// <summary>
/// 管理机器状态值与其历史记录，提供管理方法
/// <para>存储当前接收机器状态值，提供写入数据方法</para>
/// <para>提供开始记录数据方法，存入目标路径CSV</para>
/// <para>提供读取数据方法</para>
/// </summary>
public class Main_Date : MonoBehaviour
{
    // 解析后设备状态值，对外展示
    public int mode { get; private set; }
    public int currentAngle { get; private set; }
    public int targetAngle { get; private set; }
    public float rest1 { get; private set; }   // 通道A基准值（float）
    public float rest2 { get; private set; }   // 通道B基准值（float）
    public bool hasData { get; private set; }

    // Py进程日志存储（跨线程：UDP日志线程写、主线程读，必须加锁）
    private readonly Queue<string> _logQueue = new Queue<string>();
    private readonly object _logLock = new object();
    private const int MAX_COUNT = 100;

    // 允许同时读，锁定写入独占
    public readonly ReaderWriterLockSlim rwLock = new ReaderWriterLockSlim();

    [Header("数据记录")]
    [Tooltip("记录目标行数，达到后自动保存")]
    [SerializeField] int targetRows = 1000;

    [Tooltip("记录完成回调（可在 Inspector 中绑定按钮/事件）")]
    public UnityEvent onRecordingComplete;

    private Data_Record_Manage _record;   // 数据记录

    public bool isRecording => _record != null && _record.IsRecording;

    private void Awake()
    {
        _record = new Data_Record_Manage(StaticPath_Manage.RecordFolder, targetRows);
    }

    // 管线缓存区，后台线程写，主线程取
    public readonly ConcurrentQueue<Telemetry_Frame> TelemetryQueue = new ConcurrentQueue<Telemetry_Frame>();
    public readonly ConcurrentQueue<string> BluetoothQueue = new ConcurrentQueue<string>();
    public readonly ConcurrentQueue<string> LogQueue = new ConcurrentQueue<string>();

    // 管线本地变量
    public string bleStatusText { get; private set; }
    public string lastLog { get; private set; }

    // 遥测管线写入
    public void PushTelemetry(Telemetry_Frame frame)
    {
        TelemetryQueue.Enqueue(frame);
    }

    // 蓝牙管线写入
    public void PushBluetooth(string text)
    {
        BluetoothQueue.Enqueue(text);
    }

    // 日志管线写入
    public void PushLog(string text)
    {
        LogQueue.Enqueue(text);
    }

    /// <summary>由UDP线程调用：写入数据</summary>
    public void WriteData(int mode, int currentAngle, int targetAngle, float rest1, float rest2)
    {
        rwLock.EnterWriteLock();
        try
        {
            this.mode = mode;
            this.currentAngle = currentAngle;
            this.targetAngle = targetAngle;
            this.rest1 = rest1;
            this.rest2 = rest2;
            this.hasData = true;
        }
        finally { rwLock.ExitWriteLock(); }

        // UI 事件：本方法由 UDP 线程调用，AppEvents 内部做主线程安全派发
        AppEvents.Instance?.PublishTelemetry(mode, currentAngle, targetAngle, rest1, rest2);
    }

    /// <summary>
    /// 由UDP线程调用：保证 MAX_COUNT = 100 的日志写入方法
    /// </summary>
    /// <param name="str">日志</param>
    public void WritLog(string str)
    {
        if (string.IsNullOrEmpty(str)) return;

        lock (_logLock)
        {
            if (_logQueue.Count >= MAX_COUNT)
            {
                _logQueue.Dequeue();   // 满了，丢掉最旧的一条
            }
            _logQueue.Enqueue(str);
        }
        AppEvents.Instance?.PublishLog(str);
    }

    /// <summary>
    /// 读取最新日志
    /// </summary>
    /// <returns></returns>
    public string ReadLog()
    {
        lock (_logLock)
        {
            if (_logQueue.Count == 0)
                return null;
            return _logQueue.Dequeue();
        }
    }

    /// <summary>由主线程调用：读取数据</summary>
    public void ReadData(out int mode, out int currentAngle, out int targetAngle,
                         out float rest1, out float rest2, out bool hasData)
    {
        rwLock.EnterReadLock();
        try
        {
            mode = this.mode;
            currentAngle = this.currentAngle;
            targetAngle = this.targetAngle;
            rest1 = this.rest1;
            rest2 = this.rest2;
            hasData = this.hasData;
        }
        finally { rwLock.ExitReadLock(); }
    }


    // 开始记录
    public void StartRecording()
    {
        if (_record == null)
        {
            Debug.LogError("Main_Date|StartRecording|Data_Record_Manage 未初始化");
            return;
        }

        _record.Start();
        AppEvents.Instance?.PublishRecordStatus(RecordStatus.Recording);
    }

    // 停止记录
    public void StopRecording()
    {
        if (_record == null)
        {
            Debug.LogError("Main_Date|StopRecording|Data_Record_Manage 未初始化");
            return;
        }

        _record.Stop();
    }


    private void Update()
    {
        DrainPipeline();

        if (_record == null || !_record.ConsumeCompleted()) return;

        Debug.Log("Main_Date|Update|记录完成");
        onRecordingComplete?.Invoke();
        AppEvents.Instance?.PublishRecordStatus(RecordStatus.Completed);
    }

    // 取出管线缓存并覆写本地变量
    private void DrainPipeline()
    {
        while (TelemetryQueue.TryDequeue(out Telemetry_Frame frame))
            ApplyTelemetry(frame);

        while (BluetoothQueue.TryDequeue(out string ble))
            bleStatusText = ble;

        while (LogQueue.TryDequeue(out string log))
            lastLog = log;
    }

    // 覆写遥测数据
    private void ApplyTelemetry(Telemetry_Frame frame)
    {
        rwLock.EnterWriteLock();
        try
        {
            mode = frame.Mode;
            currentAngle = frame.Current;
            targetAngle = frame.Target;
            rest1 = frame.Rest1;
            rest2 = frame.Rest2;
            hasData = true;
        }
        finally { rwLock.ExitWriteLock(); }

        if (_record != null && _record.IsRecording)
            _record.Record(frame.Rest1, frame.Rest2);

        AppEvents.Instance?.PublishTelemetry(
            frame.Mode, frame.Current, frame.Target, frame.Rest1, frame.Rest2);
    }

    private void OnDestroy()
    {
        rwLock?.Dispose();
    }
}
