using UnityEngine;

// 开始训练按钮逻辑
public class Button_Logic_Train : IButton_Logic
{
    public void OnClick()
    {
        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("Button_Logic_Train|OnClick|AppEvents 未找到");
            return;
        }

        events.OnTrainButton();
    }
}
