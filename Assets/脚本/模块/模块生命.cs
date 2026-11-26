using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 模块生命: 箭塔等模块的碰撞箱/血量; 附近有小怪时会被攻击, 归零后通知商店移除.
/// </summary>
public class 模块生命 : MonoBehaviour
{
    public static readonly List<模块生命> 全部 = new List<模块生命>();

    [SerializeField, Tooltip("模块最大生命; 箭塔先定为 3")]
    private int 最大生命 = 3;

    [SerializeField, Tooltip("被怪物碰到后，两次扣血之间的最短间隔")]
    private float 受伤间隔 = 0.5f;

    [SerializeField, Tooltip("每次受到的伤害")]
    private int 每次伤害 = 1;

    public 商店系统 商店;
    public 模块实例 模块;

    private int 当前生命;
    private float 受伤冷却;

    public int 当前血量 => 当前生命;
    public int 最大血量 => 最大生命;

    private void Awake()
    {
        当前生命 = 最大生命;
    }

    private void OnEnable()
    {
        if (!全部.Contains(this))
        {
            全部.Add(this);
        }
    }

    private void OnDisable()
    {
        全部.Remove(this);
    }

    public void 初始化(商店系统 新商店, 模块实例 新模块, int 生命值)
    {
        商店 = 新商店;
        模块 = 新模块;
        最大生命 = Mathf.Max(1, 生命值);
        当前生命 = 最大生命;
    }

    public void 受伤(int 伤害)
    {
        if (伤害 <= 0 || 当前生命 <= 0)
        {
            return;
        }

        当前生命 -= 伤害;

        if (当前生命 <= 0)
        {
            死亡();
        }
    }

    /// <summary>被怪物碰到时调用; 0.5 秒内最多扣一次</summary>
    public void 碰到怪物()
    {
        if (受伤冷却 > 0f || 当前生命 <= 0)
        {
            return;
        }

        受伤冷却 = 受伤间隔;
        受伤(每次伤害);
    }

    private void Update()
    {
        if (受伤冷却 > 0f)
        {
            受伤冷却 -= Time.deltaTime;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null && other.GetComponentInParent<敌人行为>() != null)
        {
            碰到怪物();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider != null && collision.collider.GetComponentInParent<敌人行为>() != null)
        {
            碰到怪物();
        }
    }

    private void 死亡()
    {
        if (商店 != null && 模块 != null)
        {
            商店.模块被摧毁(模块);
        }

        Destroy(gameObject);
    }
}
