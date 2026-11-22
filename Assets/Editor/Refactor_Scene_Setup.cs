using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 一键挂载新组件并清理旧组件
public static class Refactor_Scene_Setup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Refactor/挂载新组件")]
    public static void Apply()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Main main = Object.FindObjectOfType<Main>();
        Main_Date date = Object.FindObjectOfType<Main_Date>();

        if (main == null || date == null)
        {
            Debug.LogError("Refactor_Scene_Setup|Apply|Main 或 Main_Date 未找到");
            return;
        }

        GameObject host = main.gameObject;

        RemoveByName(host, "Main_UDP");
        RemoveByName(host, "UIView");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(host);

        PYProgress_Manage py = GetOrAdd<PYProgress_Manage>(host);
        Communication_Manager comm = GetOrAdd<Communication_Manager>(host);
        UI_Text_Date uiDate = GetOrAdd<UI_Text_Date>(host);
        UI_Text_Show uiShow = GetOrAdd<UI_Text_Show>(host);
        Button_Logic_Manage logic = GetOrAdd<Button_Logic_Manage>(host);
        Button_Bind_Manage bind = GetOrAdd<Button_Bind_Manage>(host);

        Transform dataRoot = FindByName("UI_TextRoot");
        if (dataRoot == null) dataRoot = FindByName("数据");

        Transform logContainer = FindByName("LogList");
        if (logContainer == null) logContainer = FindByName("日志列表");

        Transform canvas = FindByName("Canvas");

        if (dataRoot == null || logContainer == null || canvas == null)
        {
            Debug.LogError("Refactor_Scene_Setup|Apply|UI 对象未找到");
            return;
        }

        // 文本子对象顺序：业务状态 / 蓝牙状态 / 模式 / 当前角度 / 目标角度 / 日志列表
        ReorderChildren(dataRoot, new[] { "训练状态", "蓝牙状态", "状态", "角度", "角度2", "日志列表" });

        // 清空旧按钮绑定，避免与运行时绑定叠加
        ClearButtonBindings(canvas);

        // 按钮顺序：模式0 / 模式1 / 模式2 / 开始记录 / 开始训练 / 写入模型
        ReorderButtons(canvas, new[] { "Button (3)", "Button (4)", "Button (5)", "Button (2)", "Button", "Button (1)" });

        GameObject logPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/单条日志.prefab");

        SetRef(main, "pyManage", py);
        SetRef(main, "communication", comm);
        SetRef(main, "dataStore", date);

        SetRef(comm, "dataStore", date);

        SetRef(uiDate, "dataStore", date);

        SetRef(uiShow, "uiDate", uiDate);
        SetRef(uiShow, "textRoot", dataRoot);
        SetRef(uiShow, "logContainer", logContainer);
        SetRef(uiShow, "logPrefab", logPrefab);

        SetRef(bind, "buttonRoot", canvas);
        SetRef(bind, "logic", logic);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Refactor_Scene_Setup|Apply|挂载完成");
    }

    [MenuItem("Tools/Refactor/重命名 UI 对象")]
    public static void RenameUI()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Rename("数据", "UI_TextRoot");
        Rename("标题", "Txt_Title");

        Rename("训练状态", "Txt_BusinessStatus");
        Rename("蓝牙状态", "Txt_BleStatus");
        Rename("状态", "Txt_Mode");
        Rename("角度", "Txt_CurrentAngle");
        Rename("角度2", "Txt_TargetAngle");
        Rename("日志列表", "LogList");

        Rename("Button (3)", "Btn_Mode0");
        Rename("Button (4)", "Btn_Mode1");
        Rename("Button (5)", "Btn_Mode2");
        Rename("Button (2)", "Btn_RecordStart");
        Rename("Button", "Btn_TrainStart");
        Rename("Button (1)", "Btn_ModelUpload");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Refactor_Scene_Setup|RenameUI|重命名完成");
    }

    // 重命名对象
    private static void Rename(string oldName, string newName)
    {
        GameObject go = FindGameObject(oldName);

        if (go == null)
        {
            Debug.LogWarning($"Refactor_Scene_Setup|Rename|未找到 {oldName}");
            return;
        }

        go.name = newName;
    }

    // 按名称查找 GameObject
    private static GameObject FindGameObject(string name)
    {
        foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == name) return t.gameObject;

        return null;
    }

    // 取组件，不存在则添加
    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // 按类型名移除旧组件
    private static void RemoveByName(GameObject go, string typeName)
    {
        foreach (MonoBehaviour mb in go.GetComponents<MonoBehaviour>())
        {
            if (mb != null && mb.GetType().Name == typeName)
                Object.DestroyImmediate(mb);
        }
    }

    // 按名称查找对象
    private static Transform FindByName(string name)
    {
        foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == name) return t;

        return null;
    }

    // 按顺序重排子对象
    private static void ReorderChildren(Transform parent, string[] order)
    {
        for (int i = 0; i < order.Length; i++)
        {
            Transform child = parent.Find(order[i]);
            if (child == null)
            {
                Debug.LogError($"Refactor_Scene_Setup|ReorderChildren|未找到 {order[i]}");
                continue;
            }

            child.SetSiblingIndex(i);
        }
    }

    // 按钮按名称重排
    private static void ReorderButtons(Transform canvas, string[] order)
    {
        for (int i = 0; i < order.Length; i++)
        {
            Transform child = canvas.Find(order[i]);
            if (child == null)
            {
                Debug.LogError($"Refactor_Scene_Setup|ReorderButtons|未找到 {order[i]}");
                continue;
            }

            child.SetSiblingIndex(i);
        }
    }

    // 清空按钮持久绑定
    private static void ClearButtonBindings(Transform canvas)
    {
        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
        {
            int count = button.onClick.GetPersistentEventCount();

            for (int i = count - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
    }

    // 设置序列化字段
    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);

        if (prop == null)
        {
            Debug.LogError($"Refactor_Scene_Setup|SetRef|字段 {field} 未找到");
            return;
        }

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
