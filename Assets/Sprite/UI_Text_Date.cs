using System;
using System.Collections.Generic;
using UnityEngine;

// UI 数据层，订阅业务事件维护 UI 数据字典
public class UI_Text_Date : MonoBehaviour
{
    // UI 编号，从上到下
    public const int SLOT_BUSINESS = 0;     // 业务状态行
    public const int SLOT_BLUETOOTH = 1;    // 蓝牙状态行
    public const int SLOT_MODE = 2;         // 模式
    public const int SLOT_CURRENT = 3;      // 当前角度
    public const int SLOT_TARGET = 4;       // 目标角度
    public const int SLOT_LOG = 5;          // 日志列表

    private readonly Dictionary<int, string> _uiDate = new Dictionary<int, string>();
    private bool _subscribed;               // 事件订阅状态

    // 数据更新事件
    public event Action<Dictionary<int, string>> Updated;

    public IReadOnlyDictionary<int, string> UI_Date => _uiDate;

    private void OnEnable()
    {
        InitDate();
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (!_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events != null)
        {
            events.TelemetryChanged -= OnTelemetryChanged;
            events.RecordStatusChanged -= OnRecordStatusChanged;
            events.TrainingStatusChanged -= OnTrainingStatusChanged;
            events.TransferStatusChanged -= OnTransferStatusChanged;
            events.BleStatusChanged -= OnBleStatusChanged;
        }

        _subscribed = false;
    }

    // 订阅业务事件
    private void TrySubscribe()
    {
        if (_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("UI_Text_Date|TrySubscribe|AppEvents 未找到");
            return;
        }

        events.TelemetryChanged += OnTelemetryChanged;
        events.RecordStatusChanged += OnRecordStatusChanged;
        events.TrainingStatusChanged += OnTrainingStatusChanged;
        events.TransferStatusChanged += OnTransferStatusChanged;
        events.BleStatusChanged += OnBleStatusChanged;

        _subscribed = true;
        Refresh();
    }

    // 初始化字典
    private void InitDate()
    {
        _uiDate[SLOT_BUSINESS] = "Idle";
        _uiDate[SLOT_BLUETOOTH] = "Unknown";
        _uiDate[SLOT_MODE] = "0";
        _uiDate[SLOT_CURRENT] = "0°";
        _uiDate[SLOT_TARGET] = "0°";
        _uiDate[SLOT_LOG] = string.Empty;
    }

    // 遥测更新
    private void OnTelemetryChanged(TelemetryData data)
    {
        _uiDate[SLOT_MODE] = data.Mode.ToString();
        _uiDate[SLOT_CURRENT] = data.CurrentAngle + "°";
        _uiDate[SLOT_TARGET] = data.TargetAngle + "°";
        Refresh();
    }

    // 记录状态
    private void OnRecordStatusChanged(RecordStatus status)
    {
        switch (status)
        {
            case RecordStatus.Recording: _uiDate[SLOT_BUSINESS] = "Recording"; break;
            case RecordStatus.Completed: _uiDate[SLOT_BUSINESS] = "Record completed"; break;
        }

        Refresh();
    }

    // 训练状态
    private void OnTrainingStatusChanged(TrainingStatus status)
    {
        switch (status)
        {
            case TrainingStatus.Running: _uiDate[SLOT_BUSINESS] = "Training"; break;
            case TrainingStatus.Completed: _uiDate[SLOT_BUSINESS] = "Train completed"; break;
            case TrainingStatus.Failed: _uiDate[SLOT_BUSINESS] = "Train failed"; break;
        }

        Refresh();
    }

    // 传输状态
    private void OnTransferStatusChanged(TransferStatus status)
    {
        switch (status)
        {
            case TransferStatus.Running: _uiDate[SLOT_BUSINESS] = "Transferring"; break;
            case TransferStatus.Completed: _uiDate[SLOT_BUSINESS] = "Transfer completed"; break;
        }

        Refresh();
    }

    // 蓝牙状态
    private void OnBleStatusChanged(BleStatus status)
    {
        _uiDate[SLOT_BLUETOOTH] = status.ToString();
        Refresh();
    }

    // 统一刷新通知
    public void Refresh()
    {
        if (_uiDate.Count == 0) InitDate();
        Updated?.Invoke(_uiDate);
    }
}
