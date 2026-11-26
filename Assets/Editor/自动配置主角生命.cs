#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性自动给场景里的「主角」挂 主角生命 组件, 并设置初始生命值.
/// </summary>
[InitializeOnLoad]
public static class 自动配置主角生命
{
    private const string 已配置键 = "MySecondGame_主角生命_已配置_v1";

    static 自动配置主角生命()
    {
        EditorApplication.delayCall += 尝试配置;
    }

    private static void 尝试配置()
    {
        if (EditorPrefs.GetBool(已配置键, false) || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        GameObject 主角对象 = GameObject.Find("主角");

        if (主角对象 == null)
        {
            return;
        }

        主角生命 生命 = 主角对象.GetComponent<主角生命>();

        if (生命 == null)
        {
            生命 = 主角对象.AddComponent<主角生命>();
        }

        SerializedObject 序列 = new SerializedObject(生命);
        序列.FindProperty("最大生命值").floatValue = 5f;
        序列.FindProperty("受伤无敌时间").floatValue = 0.8f;
        序列.FindProperty("受伤闪烁").boolValue = true;
        序列.ApplyModifiedProperties();

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("主角生命组件已自动添加到「主角」, 最大生命值 5。");
    }
}
#endif
