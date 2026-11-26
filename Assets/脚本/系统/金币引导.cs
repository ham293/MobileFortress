using UnityEngine;

/// <summary>
/// 金币系统运行时引导: 场景里没有金币系统/金币HUD时自动创建,
/// 避免忘记挂组件. 已存在则不会重复创建.
/// </summary>
public static class 金币引导
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void 启动()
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
