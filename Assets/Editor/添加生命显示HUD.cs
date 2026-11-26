#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性给场景里的「主角」添加 主角生命显示 HUD 组件, 并保存场景.
/// </summary>
[InitializeOnLoad]
public static class 添加生命显示HUD
{
    private const string 已配置键 = "MySecondGame_生命显示HUD_已配置_v1";

    static 添加生命显示HUD()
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

        if (主角对象.GetComponent<主角生命显示>() == null)
        {
            主角对象.AddComponent<主角生命显示>();
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("主角生命显示 HUD 已添加到「主角」并保存场景。");
    }
}
#endif
