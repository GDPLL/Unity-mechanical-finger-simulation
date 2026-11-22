using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI 表现层，把数据字典映射到文本对象
public class UI_Text_Show : MonoBehaviour
{
    [SerializeField] UI_Text_Date uiDate;      // 数据层
    [SerializeField] Transform textRoot;       // 文本父对象，子对象顺序即编号

    [HideInInspector] public TextMeshProUGUI[] TextPro;

    [Header("日志列表")]
    [SerializeField] GameObject logPrefab;
    [SerializeField] Transform logContainer;
    [SerializeField] int maxEntries = 200;
    [SerializeField] bool showTimestamp = true;

    private readonly List<GameObject> _logEntries = new List<GameObject>();
    private bool _dateSubscribed;
    private bool _logSubscribed;

    private void Awake()
    {
        if (uiDate == null)
            uiDate = FindObjectOfType<UI_Text_Date>();

        CollectTexts();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (_dateSubscribed && uiDate != null)
            uiDate.Updated -= OnUIUpdated;
        _dateSubscribed = false;

        if (_logSubscribed)
        {
            AppEvents events = AppEvents.Instance;
            if (events != null) events.LogAppended -= OnLogAppended;
        }
        _logSubscribed = false;
    }

    // 订阅数据更新与日志事件
    private void TrySubscribe()
    {
        if (!_dateSubscribed)
        {
            if (uiDate == null)
            {
                Debug.LogError("UI_Text_Show|TrySubscribe|UI_Text_Date 未找到");
            }
            else
            {
                uiDate.Updated += OnUIUpdated;
                _dateSubscribed = true;
                uiDate.Refresh();
            }
        }

        if (_logSubscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events != null)
        {
            events.LogAppended += OnLogAppended;
            _logSubscribed = true;
        }
    }

    // 按子对象顺序收集文本
    private void CollectTexts()
    {
        if (textRoot == null)
        {
            Debug.LogError("UI_Text_Show|CollectTexts|textRoot 未指定");
            TextPro = new TextMeshProUGUI[0];
            return;
        }

        TextPro = new TextMeshProUGUI[textRoot.childCount];
        for (int i = 0; i < textRoot.childCount; i++)
            TextPro[i] = textRoot.GetChild(i).GetComponent<TextMeshProUGUI>();
    }

    // 数据更新入口
    private void OnUIUpdated(Dictionary<int, string> data)
    {
        if (data == null) return;

        for (int i = 0; i < TextPro.Length; i++)
        {
            if (i == UI_Text_Date.SLOT_LOG) continue;
            if (data.TryGetValue(i, out string value))
                SetText(i, value);
        }
    }

    // 常规文本刷新方法
    private void SetText(int index, string value)
    {
        if (index < 0 || index >= TextPro.Length) return;

        TextMeshProUGUI text = TextPro[index];
        if (text == null) return;

        text.text = value;
    }

    // 日志列表生成方法
    private void OnLogAppended(LogEntry entry)
    {
        if (logPrefab == null)
        {
            Debug.LogError("UI_Text_Show|OnLogAppended|logPrefab 未指定");
            return;
        }

        Transform parent = logContainer != null ? logContainer : transform;
        GameObject go = Instantiate(logPrefab, parent);

        if (go.TryGetComponent(out TextMeshProUGUI tmp))
            tmp.text = $"<color={ColorOf(entry.Type)}>{TimePrefix(entry.Time)}{EscapeRichText(entry.Message)}</color>";

        _logEntries.Add(go);

        while (_logEntries.Count > maxEntries)
        {
            if (_logEntries[0] != null) Destroy(_logEntries[0]);
            _logEntries.RemoveAt(0);
        }

        if (parent is RectTransform rect)
            LayoutRebuilder.MarkLayoutForRebuild(rect);
    }

    // 日志时间戳
    private string TimePrefix(System.DateTime time)
    {
        return showTimestamp ? $"[{time:HH:mm:ss}] " : string.Empty;
    }

    // 日志颜色
    private static string ColorOf(LogType type)
    {
        return type switch
        {
            LogType.Error or LogType.Exception => "#fc0000",
            LogType.Warning => "#ffd900",
            LogType.Assert => "#ff8800",
            _ => "#FFFFFF",
        };
    }

    // 转义富文本字符
    private static string EscapeRichText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
