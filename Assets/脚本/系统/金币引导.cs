using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 金币系统运行时引导: 每次场景加载后检查金币系统和金币 HUD,
/// 避免重新开始后旧对象被销毁而新场景没有金币系统。
/// </summary>
public static class 金币引导
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void 注册()
    {
        SceneManager.sceneLoaded -= 场景加载;
        SceneManager.sceneLoaded += 场景加载;
    }

    private static void 场景加载(Scene 场景, LoadSceneMode 模式)
    {
        if (Object.FindObjectOfType<金币系统>() == null)
        {
            new GameObject("金币系统").AddComponent<金币系统>();
        }

        if (Object.FindObjectOfType<金币显示>() == null)
        {
            new GameObject("金币HUD").AddComponent<金币显示>();
        }
    }
}
