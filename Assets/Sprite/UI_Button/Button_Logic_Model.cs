using UnityEngine;

// 写入模型按钮逻辑
public class Button_Logic_Model : IButton_Logic
{
    public void OnClick()
    {
        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("Button_Logic_Model|OnClick|AppEvents 未找到");
            return;
        }

        events.OnTransferButton();
    }
}
