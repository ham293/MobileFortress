using UnityEngine;

/// <summary>全局游戏倍速: 1x~5x; 商店/开始界面暂停时只记录, 恢复后应用.</summary>
public static class 游戏速度
{
    public const float 最小倍速 = 1f;
    public const float 最大倍速 = 5f;

    public static float 当前倍速 { get; private set; } = 1f;

    public static void 设置(float 倍速)
    {
        当前倍速 = Mathf.Clamp(倍速, 最小倍速, 最大倍速);

        if (Time.timeScale > 0f)
        {
            Time.timeScale = 当前倍速;
        }
    }

    public static void 应用到运行中()
    {
        if (Time.timeScale > 0f)
        {
            Time.timeScale = 当前倍速;
        }
    }
}
