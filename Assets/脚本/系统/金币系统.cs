using System;
using UnityEngine;

/// <summary>
/// 金币系统: 初始金币, 击杀普通小怪加钱, 通知 UI 刷新.
/// 挂在主角或场景里任意物体上; 同场景单例.
/// </summary>
public class 金币系统 : MonoBehaviour
{
    public static 金币系统 实例 { get; private set; }

    [SerializeField, Tooltip("游戏开始时的金币数量")]
    private int 初始金币 = 100;
    private float 上次金币音效;

    /// <summary>当前金币</summary>
    public int 当前金币 { get; private set; }

    /// <summary>本局累计获得的金币 (不含初始金币)</summary>
    public int 累计获得 { get; private set; }

    /// <summary>金币变化事件 (当前金币)</summary>
    public event Action<int> 金币变化;

    private const int 默认初始金币 = 100;

    private void Awake()
    {
        实例 = this;

        if (初始金币 <= 0)
        {
            初始金币 = 默认初始金币;
        }

        当前金币 = 初始金币;
        累计获得 = 0;
    }

    private void Start()
    {
        金币变化?.Invoke(当前金币);
    }

    /// <summary>增加/减少金币 (负数为扣除)</summary>
    public void 添加(int 数量)
    {
        if (数量 == 0)
        {
            return;
        }

        当前金币 += 数量;

        if (数量 > 0)
        {
            累计获得 += 数量;

            if (Time.unscaledTime - 上次金币音效 > 0.05f)
            {
                上次金币音效 = Time.unscaledTime;
                音频管理.播放音效("金币", 0.3f);
            }
        }

        金币变化?.Invoke(当前金币);
    }

    /// <summary>设置本局初始金币并立即重置 (供游戏流程配置).</summary>
    public void 设置初始金币(int 数量)
    {
        初始金币 = Mathf.Max(1, 数量);
        重置到初始();
    }

    /// <summary>重开/重新开始后恢复到初始金币</summary>
    public void 重置到初始()
    {
        if (初始金币 <= 0)
        {
            初始金币 = 默认初始金币;
        }

        当前金币 = 初始金币;
        累计获得 = 0;
        金币变化?.Invoke(当前金币);
    }

    /// <summary>直接设置金币</summary>
    public void 设置(int 数量)
    {
        当前金币 = Mathf.Max(0, 数量);
        金币变化?.Invoke(当前金币);
    }

    private void OnDestroy()
    {
        if (实例 == this)
        {
            实例 = null;
        }
    }
}
