#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性在场景里创建「游戏流程」对象并挂 游戏流程 组件, 然后保存场景.
/// </summary>
[InitializeOnLoad]
public static class 自动配置游戏流程
{
    private const string 已配置键 = "MySecondGame_游戏流程_已配置_v1";

    static 自动配置游戏流程()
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

        if (GameObject.Find("主角") == null)
        {
            return;
        }

        GameObject 流程对象 = GameObject.Find("游戏流程");

        if (流程对象 == null)
        {
            流程对象 = new GameObject("游戏流程");
        }

        if (流程对象.GetComponent<游戏流程>() == null)
        {
            流程对象.AddComponent<游戏流程>();
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("游戏流程对象已创建 (开始界面 + 毫秒计时器), 场景已保存。");
    }
}
#endif
