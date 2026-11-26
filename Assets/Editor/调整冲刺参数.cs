#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性把主角冲刺参数调到可用的持续时间 (距离4 / 速度20 = 0.2秒),
/// 否则距离1/速度40只有0.025秒, 无敌和穿怪几乎看不出来.
/// </summary>
[InitializeOnLoad]
public static class 调整冲刺参数
{
    private const string 已配置键 = "MySecondGame_冲刺参数_已配置_v1";

    static 调整冲刺参数()
    {
        EditorApplication.update += 轮询;
    }

    private static void 轮询()
    {
        if (EditorPrefs.GetBool(已配置键, false))
        {
            EditorApplication.update -= 轮询;
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        GameObject 主角对象 = GameObject.Find("主角");

        if (主角对象 == null)
        {
            return;
        }

        冲刺 冲刺组件 = 主角对象.GetComponent<冲刺>();

        if (冲刺组件 == null)
        {
            return;
        }

        SerializedObject 序列 = new SerializedObject(冲刺组件);
        序列.FindProperty("冲刺距离").floatValue = 4f;
        序列.FindProperty("冲刺速度").floatValue = 20f;
        序列.ApplyModifiedProperties();

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("冲刺参数已调整为 距离4 / 速度20 (持续0.2秒), 场景已保存。");
    }
}
#endif
