using UnityEngine;

// 开始记录按钮逻辑
public class Button_Logic_Record : IButton_Logic
{
    public void OnClick()
    {
        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("Button_Logic_Record|OnClick|AppEvents 未找到");
            return;
        }

        events.OnRecordStartButton();
    }
}
