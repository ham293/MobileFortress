#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性给场景里的「主角」挂 金币系统 和 金币显示, 初始金币 100, 并保存场景.
/// </summary>
[InitializeOnLoad]
public static class 自动配置金币
{
    private const string 已配置键 = "MySecondGame_金币系统_已配置_v3";

    static 自动配置金币()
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

        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        GameObject 主角对象 = GameObject.Find("主角");

        if (主角对象 == null)
        {
            return;
        }

        金币系统 金币 = 主角对象.GetComponent<金币系统>();

        if (金币 == null)
        {
            金币 = 主角对象.AddComponent<金币系统>();
        }

        SerializedObject 序列 = new SerializedObject(金币);
        序列.FindProperty("初始金币").intValue = 100;
        序列.ApplyModifiedProperties();

        金币显示 显示 = 主角对象.GetComponent<金币显示>();

        if (显示 == null)
        {
            显示 = 主角对象.AddComponent<金币显示>();
        }

        Sprite 图标 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/图片/金币.png");

        if (图标 != null)
        {
            SerializedObject 显示序列 = new SerializedObject(显示);
            显示序列.FindProperty("图标图").objectReferenceValue = 图标;
            显示序列.ApplyModifiedProperties();
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("金币系统已添加到主角 (初始100), 金币HUD已添加, 场景已保存。");
    }
}
#endif
