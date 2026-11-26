#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性在场景里创建「商店系统」对象并挂 商店系统 组件, 保存场景.
/// </summary>
[InitializeOnLoad]
public static class 自动配置商店
{
    private const string 已配置键 = "MySecondGame_商店系统_已配置_v1";

    static 自动配置商店()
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

        if (GameObject.Find("主角") == null)
        {
            return;
        }

        GameObject 对象 = GameObject.Find("商店系统");

        if (对象 == null)
        {
            对象 = new GameObject("商店系统");
        }

        if (对象.GetComponent<商店系统>() == null)
        {
            对象.AddComponent<商店系统>();
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("商店系统已创建并保存场景。");
    }
}
#endif
