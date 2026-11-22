using UnityEngine;

// 模式切换按钮逻辑
public class Button_Logic_Mode : IButton_Logic
{
    private readonly int _mode;     // 模式编号

    public Button_Logic_Mode(int mode)
    {
        _mode = mode;
    }

    // 对外读取模式编号
    public int Mode => _mode;

    public void OnClick()
    {
        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("Button_Logic_Mode|OnClick|AppEvents 未找到");
            return;
        }

        events.OnModeButton(_mode);
    }
}
