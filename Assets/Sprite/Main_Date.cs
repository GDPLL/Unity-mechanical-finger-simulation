using UnityEngine;
using UnityEngine.Events;
using System;
using System.Collections.Concurrent;

/// <summary>
/// 管理机器状态值与其历史记录，提供管理方法
/// <para>存储当前接收机器状态值</para>
/// <para>提供开始记录数据方法，存入目标路径CSV</para>
/// </summary>
public class Main_Date : MonoBehaviour
{
    // 解析后设备状态值，对外展示
    public int mode { get; private set; }
    public int currentAngle { get; private set; }
    public int targetAngle { get; private set; }
    public float rest1 { get; private set; }   // 通道A基准值（float）
    public float rest2 { get; private set; }   // 通道B基准值（float）

    [Header("数据记录")]
    [Tooltip("记录目标行数，达到后自动保存")]
    [SerializeField] int targetRows = 1000;

    [Tooltip("记录完成回调（可在 Inspector 中绑定按钮/事件）")]
    public UnityEvent onRecordingComplete;

    private Data_Record_Manage _record;   // 数据记录

    private void Awake()
    {
        _record = new Data_Record_Manage(StaticPath_Manage.RecordFolder, targetRows);
    }

    // 管线缓存区，后台线程写，主线程取
    public readonly ConcurrentQueue<Telemetry_Frame> TelemetryQueue = new ConcurrentQueue<Telemetry_Frame>();
    public readonly ConcurrentQueue<string> BluetoothQueue = new ConcurrentQueue<string>();

    // 管线本地变量
    public string bleStatusText { get; private set; }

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
        if (string.IsNullOrEmpty(text)) return;
        AppEvents.Instance?.PublishLog(text);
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
            ApplyBluetooth(ble);
    }

    // 覆写蓝牙状态
    private void ApplyBluetooth(string text)
    {
        bleStatusText = text;

        if (Enum.TryParse(text, true, out BleStatus status))
        {
            AppEvents.Instance?.PublishBleStatus(status);
            return;
        }

        Debug.LogWarning($"Main_Date|ApplyBluetooth|未识别状态: {text}");
    }

    // 覆写遥测数据
    private void ApplyTelemetry(Telemetry_Frame frame)
    {
        mode = frame.Mode;
        currentAngle = frame.Current;
        targetAngle = frame.Target;
        rest1 = frame.Rest1;
        rest2 = frame.Rest2;

        if (_record != null && _record.IsRecording)
            _record.Record(frame.Rest1, frame.Rest2);

        AppEvents.Instance?.PublishTelemetry(
            frame.Mode, frame.Current, frame.Target, frame.Rest1, frame.Rest2);
    }
}
