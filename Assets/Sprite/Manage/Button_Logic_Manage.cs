using System.Collections.Generic;
using UnityEngine;

// 按钮逻辑实现类，维护编号与逻辑的字典
public class Button_Logic_Manage : MonoBehaviour
{
    // 按钮编号，从上到下
    public const int BTN_MODE_0 = 0;
    public const int BTN_MODE_1 = 1;
    public const int BTN_MODE_2 = 2;
    public const int BTN_RECORD = 3;
    public const int BTN_TRAIN = 4;
    public const int BTN_MODEL = 5;

    private readonly Dictionary<int, IButton_Logic> _logicMap = new Dictionary<int, IButton_Logic>();

    // 对外按钮功能字典
    public IReadOnlyDictionary<int, IButton_Logic> LogicMap => _logicMap;

    private void Awake()
    {
        _logicMap[BTN_MODE_0] = new Button_Logic_Mode(0);
        _logicMap[BTN_MODE_1] = new Button_Logic_Mode(1);
        _logicMap[BTN_MODE_2] = new Button_Logic_Mode(2);
        _logicMap[BTN_RECORD] = new Button_Logic_Record();
        _logicMap[BTN_TRAIN] = new Button_Logic_Train();
        _logicMap[BTN_MODEL] = new Button_Logic_Model();
    }

    // 查找按钮逻辑
    public IButton_Logic Get(int id)
    {
        if (_logicMap.TryGetValue(id, out IButton_Logic logic))
            return logic;

        Debug.LogError($"Button_Logic_Manage|Get|编号 {id} 未找到");
        return null;
    }

    // 查询并调用按钮逻辑
    public void Invoke(int id)
    {
        IButton_Logic logic = Get(id);
        if (logic == null) return;

        logic.OnClick();
    }
}
