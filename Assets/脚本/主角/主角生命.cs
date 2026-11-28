using UnityEngine;

/// <summary>
/// 主角生命值: 被小怪撞到后扣血, 短暂无敌并闪烁; 归零后停止移动和射击.
/// 血量默认不显示, 可在 Inspector 调最大生命值.
/// </summary>
public class 主角生命 : MonoBehaviour
{
    [Header("生命值")]
    [SerializeField, Tooltip("最大生命值 (不显示)")]
    private float 最大生命值 = 5f;

    [SerializeField, Tooltip("受伤后的无敌时间 (秒)")]
    private float 受伤无敌时间 = 0.8f;

    [SerializeField, Tooltip("受伤时是否闪烁")]
    private bool 受伤闪烁 = true;

    /// <summary>当前生命值</summary>
    public float 当前生命值 { get; private set; }

    /// <summary>最大生命值</summary>
    public float 最大生命 => 最大生命值;

    /// <summary>是否已经死亡</summary>
    public bool 已死亡 => 当前生命值 <= 0f;

    /// <summary>生命值变化事件 (当前, 最大)</summary>
    public event System.Action<float, float> 生命值变化;

    /// <summary>当前是否处于无敌</summary>
    public bool 是否无敌 => 无敌剩余 > 0f;

    private float 无敌剩余;
    private SpriteRenderer[] 渲染器;
    private Color[] 原色;
    private 移动 移动脚本;
    private 发射子弹 发射脚本;

    private void Awake()
    {
        当前生命值 = 最大生命值;
        渲染器 = GetComponentsInChildren<SpriteRenderer>(true);
        原色 = new Color[渲染器.Length];

        for (int i = 0; i < 渲染器.Length; i++)
        {
            if (渲染器[i] != null)
            {
                原色[i] = 渲染器[i].color;
            }
        }

        移动脚本 = GetComponent<移动>();
        发射脚本 = GetComponent<发射子弹>();
    }

    /// <summary>设置无敌时间 (冲刺等)</summary>
    public void 设置无敌(float 时间)
    {
        if (时间 > 0f)
        {
            无敌剩余 = Mathf.Max(无敌剩余, 时间);
        }
    }

    /// <summary>受到伤害; 无敌时间内不会重复扣血</summary>
    public void 受伤(float 伤害)
    {
        音频管理.播放音效("受伤", 0.7f);
        if (伤害 <= 0f || 无敌剩余 > 0f || 已死亡)
        {
            return;
        }

        当前生命值 = Mathf.Max(0f, 当前生命值 - 伤害);
        无敌剩余 = 受伤无敌时间;
        生命值变化?.Invoke(当前生命值, 最大生命值);
        Debug.Log("主角受伤: -" + 伤害 + ", 剩余生命 " + 当前生命值, this);

        if (当前生命值 <= 0f)
        {
            死亡();
        }
    }

    private void 死亡()
    {
        Debug.Log("主角死亡", this);

        if (移动脚本 != null)
        {
            移动脚本.enabled = false;
        }

        if (发射脚本 != null)
        {
            发射脚本.enabled = false;
        }
    }

    private void Update()
    {
        if (无敌剩余 > 0f)
        {
            无敌剩余 -= Time.deltaTime;

            if (受伤闪烁)
            {
                闪烁();
            }
        }
        else
        {
            恢复颜色();
        }
    }

    private void 闪烁()
    {
        float 透明度 = Mathf.PingPong(Time.time * 12f, 1f) > 0.5f ? 1f : 0.25f;

        for (int i = 0; i < 渲染器.Length; i++)
        {
            if (渲染器[i] != null)
            {
                Color 颜色 = 原色[i];
                颜色.a = 透明度;
                渲染器[i].color = 颜色;
            }
        }
    }

    private void 恢复颜色()
    {
        for (int i = 0; i < 渲染器.Length; i++)
        {
            if (渲染器[i] != null)
            {
                渲染器[i].color = 原色[i];
            }
        }
    }

    private void OnValidate()
    {
        最大生命值 = Mathf.Max(1f, 最大生命值);
        受伤无敌时间 = Mathf.Max(0f, 受伤无敌时间);
    }
}
