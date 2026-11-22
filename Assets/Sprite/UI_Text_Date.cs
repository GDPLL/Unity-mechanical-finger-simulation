using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// UI 数据层，维护 UI 数据字典并定时刷新
public class UI_Text_Date : MonoBehaviour
{
    // UI 编号，从上到下
    public const int SLOT_BUSINESS = 0;     // 业务状态行
    public const int SLOT_BLUETOOTH = 1;    // 蓝牙状态行
    public const int SLOT_MODE = 2;         // 模式
    public const int SLOT_CURRENT = 3;      // 当前角度
    public const int SLOT_TARGET = 4;       // 目标角度
    public const int SLOT_LOG = 5;          // 日志列表

    [SerializeField] Main_Date dataStore;   // 遥测数据来源
    [SerializeField] float refreshInterval = 0.05f;

    private readonly Dictionary<int, string> _uiDate = new Dictionary<int, string>();
    private Coroutine _driver;

    // 数据更新事件
    public event Action<Dictionary<int, string>> Updated;

    public IReadOnlyDictionary<int, string> UI_Date => _uiDate;

    private void OnEnable()
    {
        if (dataStore == null)
            dataStore = FindObjectOfType<Main_Date>();

        if (dataStore == null)
            Debug.LogError("UI_Text_Date|OnEnable|Main_Date 未找到");

        Refresh();
        _driver = StartCoroutine(Drive());
    }

    private void OnDisable()
    {
        if (_driver == null) return;
        StopCoroutine(_driver);
        _driver = null;
    }

    // 驱动方法，每 0.05s 刷新一次
    private IEnumerator Drive()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(refreshInterval);
        while (true)
        {
            yield return wait;
            Refresh();
        }
    }

    // 统一刷新方法
    public void Refresh()
    {
        int mode = 0;
        int current = 0;
        int target = 0;
        float rest1 = 0f;
        float rest2 = 0f;
        bool hasData = false;

        if (dataStore != null)
            dataStore.ReadData(out mode, out current, out target, out rest1, out rest2, out hasData);

        // 先硬编码，保持编号与数据一一对应
        _uiDate[SLOT_BUSINESS] = "Idle";
        _uiDate[SLOT_BLUETOOTH] = "Unknown";
        _uiDate[SLOT_MODE] = mode.ToString();
        _uiDate[SLOT_CURRENT] = current + "°";
        _uiDate[SLOT_TARGET] = target + "°";
        _uiDate[SLOT_LOG] = string.Empty;

        Updated?.Invoke(_uiDate);
    }
}
