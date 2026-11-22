using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 按钮管理绑定类，按子对象顺序维护按钮并绑定逻辑
public class Button_Bind_Manage : MonoBehaviour
{
    [SerializeField] Transform buttonRoot;          // 按钮父对象
    [SerializeField] Button_Logic_Manage logic;     // 逻辑实现类

    [HideInInspector] public Button[] Buttons;      // 按顺序收集的按钮

    private void Awake()
    {
        if (logic == null)
            logic = FindObjectOfType<Button_Logic_Manage>();

        CollectButtons();
    }

    private void Start()
    {
        InitBind();
    }

    // 按子对象顺序收集按钮
    private void CollectButtons()
    {
        if (buttonRoot == null)
        {
            Debug.LogError("Button_Bind_Manage|CollectButtons|buttonRoot 未指定");
            Buttons = new Button[0];
            return;
        }

        List<Button> list = new List<Button>();

        for (int i = 0; i < buttonRoot.childCount; i++)
        {
            Button button = buttonRoot.GetChild(i).GetComponent<Button>();
            if (button != null) list.Add(button);
        }

        Buttons = list.ToArray();
    }

    // 初始化绑定，编号对应逻辑
    public void InitBind()
    {
        if (logic == null)
        {
            Debug.LogError("Button_Bind_Manage|InitBind|Button_Logic_Manage 未找到");
            return;
        }

        for (int i = 0; i < Buttons.Length; i++)
        {
            if (Buttons[i] == null) continue;

            int index = i;
            Buttons[i].onClick.AddListener(() => logic.Invoke(index));
        }
    }

    // 解除运行时绑定
    public void Unbind()
    {
        for (int i = 0; i < Buttons.Length; i++)
        {
            if (Buttons[i] != null)
                Buttons[i].onClick.RemoveAllListeners();
        }
    }
}
