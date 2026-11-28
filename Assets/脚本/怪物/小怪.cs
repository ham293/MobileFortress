using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小怪: 朝主角移动; 贴近后不再冲刺, 接触核心造成伤害 (每 2 秒最多一次);
/// 血量归零时播放粒子爆发并消失.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class 小怪 : 敌人行为
{
    private enum 状态
    {
        追击,
        蓄力,
        冲撞,
        回弹,
        冷却
    }

    [Header("属性")]
    [SerializeField, Tooltip("最大血量 (不显示)")]
    private float 最大血量 = 30f;

    [SerializeField, Tooltip("朝主角移动的速度 (单位/秒)")]
    private float 移动速度 = 2f;

    [SerializeField, Tooltip("与其他小怪保持的距离, 防止叠在一起")]
    private float 分离半径 = 0.75f;

    [SerializeField, Tooltip("分离力度")]
    private float 分离力度 = 1.5f;

    [SerializeField, Tooltip("勾选 = 整个身体旋转朝向主角; 不勾 = 只按左右翻转贴图")]
    private bool 朝向主角 = true;

    [SerializeField, Tooltip("击杀后获得的金币")]
    private int 金币奖励 = 1;

    [Header("冲撞攻击")]
    [SerializeField, Tooltip("进入这个距离后开始蓄力")]
    private float 攻击距离 = 3f;

    [SerializeField, Tooltip("蓄力时间 (秒)")]
    private float 蓄力时间 = 0.6f;

    [SerializeField, Tooltip("冲撞速度 (单位/秒)")]
    private float 冲撞速度 = 8f;

    [SerializeField, Tooltip("冲撞持续时间 (秒)")]
    private float 冲撞时间 = 0.2f;

    [SerializeField, Tooltip("撞到玩家后的回弹速度")]
    private float 回弹速度 = 4f;

    [SerializeField, Tooltip("回弹持续时间 (秒)")]
    private float 回弹时间 = 0.2f;

    [SerializeField, Tooltip("一次攻击结束后的冷却时间 (秒)")]
    private float 冷却时间 = 1f;

    [SerializeField, Tooltip("撞到玩家造成的伤害")]
    private float 接触伤害 = 1f;

    [SerializeField, Tooltip("贴到核心多近就造成接触伤害")]
    private float 接触距离 = 0.6f;

    [SerializeField, Tooltip("两次接触伤害之间的最短间隔")]
    private float 接触伤害间隔 = 2f;

    [SerializeField, Tooltip("靠近模块多近会被模块挡住并攻击模块")]
    private float 模块阻挡距离 = 1.25f;

    [Header("接触回弹")]
    [SerializeField, Tooltip("撞到模块/核心后的回弹速度")]
    private float 接触回弹速度 = 5f;

    [SerializeField, Tooltip("撞到模块/核心后的回弹持续时间")]
    private float 接触回弹时间 = 0.2f;

    [Header("受击反馈")]
    [SerializeField, Tooltip("被子弹打中后的速度比例, 0.35 = 降到 35% 速度")]
    private float 受击减速比例 = 0.35f;

    [SerializeField, Tooltip("减速持续时间 (秒)")]
    private float 减速时间 = 0.2f;

    [SerializeField, Tooltip("击退速度 (单位/秒)")]
    private float 击退速度 = 4f;

    [SerializeField, Tooltip("击退持续时间 (秒)")]
    private float 击退时间 = 0.1f;

    [SerializeField, Tooltip("受击粒子颜色")]
    private Color 受击粒子颜色 = new Color(1f, 0.9f, 0.4f, 1f);

    [SerializeField, Tooltip("受击粒子数量")]
    private int 受击粒子数量 = 6;

    [Header("死亡效果")]
    [SerializeField, Tooltip("死亡时爆发的粒子数量")]
    private int 死亡粒子数量 = 16;

    [SerializeField, Tooltip("死亡粒子颜色")]
    private Color 死亡粒子颜色 = new Color(1f, 0.25f, 0.2f, 1f);

    [SerializeField, Tooltip("死亡粒子扩散速度")]
    private float 死亡粒子速度 = 3.5f;

    [SerializeField, Tooltip("死亡粒子大小")]
    private float 死亡粒子大小 = 0.16f;

    private Rigidbody2D rb;
    private readonly List<敌人行为> 附近敌人 = new List<敌人行为>(16);
    private GameObject 池模板;
    private SpriteRenderer spriteRenderer;
    private Transform 目标;
    private float 当前血量;
    private float 减速剩余;
    private float 击退剩余;
    private Vector2 击退方向 = Vector2.right;
    private 状态 当前状态 = 状态.追击;
    private float 状态计时;
    private Vector2 冲撞方向 = Vector2.right;
    private bool 本次冲撞命中;
    private float 接触冷却;
    private float 模块回弹冷却;
    private float 核心回弹冷却;
    private float 接触回弹剩余;
    private Vector2 接触回弹方向 = Vector2.right;

    /// <summary>当前血量, 给外部读取 (不显示)</summary>
    public override float 血量 => 当前血量;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        当前血量 = 最大血量;

        rb.gravityScale = 0f;
        rb.freezeRotation = !朝向主角;
        模块阻挡距离 = Mathf.Max(1.2f, 模块阻挡距离);
        接触距离 = Mathf.Max(0.5f, 接触距离);
        接触伤害间隔 = Mathf.Max(1f, 接触伤害间隔);
        接触回弹速度 = Mathf.Max(4f, 接触回弹速度);
        接触回弹时间 = Mathf.Max(0.15f, 接触回弹时间);
    }

    public override GameObject 获取池模板()
    {
        return 池模板;
    }

    public override void 设置池模板(GameObject 模板)
    {
        池模板 = 模板;
    }

    /// <summary>用怪物定义覆盖预制体上的默认数值</summary>
    public override void 应用定义(怪物定义 定义)
    {
        if (定义 == null)
        {
            return;
        }

        if (定义.最大血量 > 0f)
        {
            最大血量 = 定义.最大血量;
        }

        if (定义.移动速度 > 0f)
        {
            移动速度 = 定义.移动速度;
        }

        if (定义.攻击距离 > 0f)
        {
            攻击距离 = 定义.攻击距离;
        }

        if (定义.冲撞速度 > 0f)
        {
            冲撞速度 = 定义.冲撞速度;
        }

        if (定义.金币奖励 >= 0)
        {
            金币奖励 = 定义.金币奖励;
        }

        当前血量 = 最大血量;
    }

    /// <summary>对象池复用时重置状态</summary>
    public override void 设置血量倍率(float 倍率)
    {
        最大血量 = Mathf.Max(1f, 最大血量 * Mathf.Max(0.1f, 倍率));
    }

    public override void 重置(Vector3 位置, Transform 新目标)
    {
        transform.position = 位置;
        transform.rotation = Quaternion.identity;
        目标 = 新目标;
        当前血量 = 最大血量;
        当前状态 = 状态.追击;
        状态计时 = 0f;
        减速剩余 = 0f;
        击退剩余 = 0f;
        本次冲撞命中 = false;
        接触冷却 = 0f;
        模块回弹冷却 = 0f;
        核心回弹冷却 = 0f;
        接触回弹剩余 = 0f;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }
    }

    /// <summary>由刷怪器调用, 设置追击目标</summary>
    public void 设置目标(Transform 新目标)
    {
        目标 = 新目标;
    }

    /// <summary>受到伤害; 血量归零时死亡</summary>
    public void 受伤(float 伤害)
    {
        if (伤害 <= 0f || 当前血量 <= 0f)
        {
            return;
        }

        当前血量 -= 伤害;

        if (当前血量 <= 0f)
        {
            死亡();
        }
    }

    /// <summary>被子弹命中: 扣血 + 短暂减速 + 小幅度击退 + 受击粒子</summary>
    public override void 受击(float 伤害, Vector2 来源方向)
    {
        受伤(伤害);

        if (当前血量 <= 0f)
        {
            return;
        }

        击退方向 = 来源方向.sqrMagnitude > 0.0001f ? 来源方向.normalized : Vector2.right;
        击退剩余 = 击退时间;
        减速剩余 = 减速时间;
        rb.velocity = 击退方向 * 击退速度;

        当前状态 = 状态.追击;
        状态计时 = 0f;

        特效工具.播放爆发(
            transform.position,
            受击粒子颜色,
            受击粒子数量,
            2.5f,
            0.15f,
            0.1f,
            6);
    }

    private void 固定更新()
    {
        状态计时 += Time.fixedDeltaTime;

        if (接触冷却 > 0f)
        {
            接触冷却 -= Time.fixedDeltaTime;
        }

        if (模块回弹冷却 > 0f)
        {
            模块回弹冷却 -= Time.fixedDeltaTime;
        }

        if (核心回弹冷却 > 0f)
        {
            核心回弹冷却 -= Time.fixedDeltaTime;
        }

        if (接触回弹剩余 > 0f)
        {
            接触回弹剩余 -= Time.fixedDeltaTime;
            rb.velocity = 接触回弹方向 * 接触回弹速度;
            return;
        }

        if (击退剩余 > 0f)
        {
            击退剩余 -= Time.fixedDeltaTime;
            rb.velocity = 击退方向 * 击退速度;
            return;
        }

        if (减速剩余 > 0f)
        {
            减速剩余 -= Time.fixedDeltaTime;
        }

        switch (当前状态)
        {
            case 状态.追击:
                更新追击();
                break;
            case 状态.蓄力:
                更新蓄力();
                break;
            case 状态.冲撞:
                更新冲撞();
                break;
            case 状态.回弹:
                更新回弹();
                break;
            case 状态.冷却:
                更新冷却();
                break;
        }
    }

    private void 更新追击()
    {
        if (目标 == null)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        模块生命 附近模块 = 找附近模块();

        if (附近模块 != null)
        {
            Vector2 到模块 = (Vector2)附近模块.transform.position - (Vector2)transform.position;
            朝向(到模块);
            rb.velocity = Vector2.zero;
            附近模块.碰到怪物();

            if (模块回弹冷却 <= 0f)
            {
                模块回弹冷却 = 0.45f;
                触发回弹(附近模块.transform.position);
            }

            return;
        }

        Vector2 到目标 = (Vector2)目标.position - (Vector2)transform.position;

        if (到目标.sqrMagnitude <= 接触距离 * 接触距离)
        {
            朝向(到目标);
            rb.velocity = Vector2.zero;

            if (核心回弹冷却 <= 0f)
            {
                核心回弹冷却 = 0.35f;
                触发回弹(目标.position);
            }

            尝试接触目标();
            return;
        }

        朝目标移动(到目标, 减速剩余 > 0f ? 受击减速比例 : 1f);
    }

    private void 更新蓄力()
    {
        rb.velocity = Vector2.zero;

        if (目标 == null)
        {
            进入状态(状态.追击);
            return;
        }

        if (状态计时 < 蓄力时间)
        {
            return;
        }

        冲撞方向 = ((Vector2)目标.position - (Vector2)transform.position).normalized;

        if (冲撞方向.sqrMagnitude < 0.0001f)
        {
            冲撞方向 = Vector2.right;
        }

        本次冲撞命中 = false;
        进入状态(状态.冲撞);
        rb.velocity = 冲撞方向 * 冲撞速度;
    }

    private void 更新冲撞()
    {
        rb.velocity = 冲撞方向 * 冲撞速度;

        if (状态计时 < 冲撞时间)
        {
            return;
        }

        进入状态(状态.冷却);
        rb.velocity = Vector2.zero;
    }

    private void 更新回弹()
    {
        rb.velocity = -冲撞方向 * 回弹速度;

        if (状态计时 < 回弹时间)
        {
            return;
        }

        进入状态(状态.冷却);
        rb.velocity = Vector2.zero;
    }

    private void 更新冷却()
    {
        rb.velocity = Vector2.zero;

        if (状态计时 >= 冷却时间)
        {
            进入状态(状态.追击);
        }
    }

    private void 进入状态(状态 新状态)
    {
        当前状态 = 新状态;
        状态计时 = 0f;
    }

    private void 朝目标移动(Vector2 到目标, float 速度倍率)
    {
        if (到目标.sqrMagnitude < 0.0001f)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 方向 = 到目标.normalized;
        Vector2 分离 = 计算分离();

        if (分离.sqrMagnitude > 0.0001f)
        {
            Vector2 合力 = 方向 + 分离 * 分离力度;

            if (合力.sqrMagnitude > 0.0001f)
            {
                方向 = 合力.normalized;
            }
        }

        rb.velocity = 方向 * (移动速度 * 速度倍率);
        朝向(方向);
    }

    private Vector2 计算分离()
    {
        if (!敌人空间网格.已就绪 || 分离半径 <= 0f)
        {
            return Vector2.zero;
        }

        敌人空间网格.收集附近(transform.position, 附近敌人);
        Vector2 推 = Vector2.zero;

        for (int i = 0; i < 附近敌人.Count; i++)
        {
            敌人行为 其他 = 附近敌人[i];

            if (其他 == null || 其他 == this || !其他.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector2 差 = (Vector2)transform.position - (Vector2)其他.transform.position;
            float 距离 = 差.magnitude;

            if (距离 < 0.0001f)
            {
                推 += Random.insideUnitCircle.normalized * 0.5f;
                continue;
            }

            if (距离 < 分离半径)
            {
                推 += 差 / 距离 * (1f - 距离 / 分离半径);
            }
        }

        return Vector2.ClampMagnitude(推, 1f);
    }

    private void 朝向(Vector3 方向)
    {
        if (!朝向主角)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = 方向.x < 0f;
            }

            return;
        }

        if (方向.sqrMagnitude > 0.0001f)
        {
            transform.right = 方向;
        }
    }

    private 模块生命 找附近模块()
    {
        if (模块阻挡距离 <= 0f || 模块生命.全部.Count == 0)
        {
            return null;
        }

        模块生命 最近 = null;
        float 最近距离 = 模块阻挡距离 * 模块阻挡距离;

        for (int i = 0; i < 模块生命.全部.Count; i++)
        {
            模块生命 模块 = 模块生命.全部[i];

            if (模块 == null || !模块.isActiveAndEnabled)
            {
                continue;
            }

            float 距离 = ((Vector2)模块.transform.position - (Vector2)transform.position).sqrMagnitude;

            if (距离 < 最近距离)
            {
                最近距离 = 距离;
                最近 = 模块;
            }
        }

        return 最近;
    }

    private void 尝试接触目标()
    {
        if (接触冷却 > 0f || 目标 == null)
        {
            return;
        }

        主角生命 生命 = 目标.GetComponentInParent<主角生命>();

        if (生命 == null || 生命.是否无敌)
        {
            return;
        }

        接触冷却 = 接触伤害间隔;
        生命.受伤(接触伤害);
    }

    private void 触发回弹(Vector3 来源位置)
    {
        Vector2 方向 = (Vector2)transform.position - (Vector2)来源位置;

        if (方向.sqrMagnitude < 0.0001f)
        {
            方向 = Random.insideUnitCircle.normalized;
        }

        if (方向.sqrMagnitude < 0.0001f)
        {
            方向 = Vector2.right;
        }

        接触回弹方向 = 方向.normalized;
        接触回弹剩余 = 接触回弹时间;
        transform.position += (Vector3)(接触回弹方向 * 0.12f);
        rb.velocity = 接触回弹方向 * 接触回弹速度;
    }

    private void 尝试攻击玩家(Collider2D other)
    {
        if (接触冷却 > 0f || other == null)
        {
            return;
        }

        主角生命 生命 = other.GetComponentInParent<主角生命>();

        if (生命 == null || 生命.是否无敌)
        {
            return;
        }

        接触冷却 = 接触伤害间隔;
        生命.受伤(接触伤害);

        if (核心回弹冷却 <= 0f)
        {
            核心回弹冷却 = 0.35f;
            触发回弹(other.transform.position);
        }
    }

    private void 死亡()
    {
        音频管理.播放音效("死亡", 0.55f);
        敌人行为.记录击杀();

        if (金币系统.实例 != null)
        {
            金币系统.实例.添加(金币奖励);
        }

        特效工具.播放爆发(
            transform.position,
            死亡粒子颜色,
            死亡粒子数量,
            死亡粒子速度,
            0.35f,
            死亡粒子大小,
            6);

        if (刷怪器.实例 != null)
        {
            刷怪器.回收敌人(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void FixedUpdate()
    {
        固定更新();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        尝试攻击玩家(collision.collider);
        尝试碰模块(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        尝试攻击玩家(other);
        尝试碰模块(other);
    }

    private void 尝试碰模块(Collider2D other)
    {
        if (other == null)
        {
            return;
        }

        模块生命 模块 = other.GetComponentInParent<模块生命>();

        if (模块 != null)
        {
            模块.碰到怪物();
        }
    }

    private void OnValidate()
    {
        最大血量 = Mathf.Max(1f, 最大血量);
        移动速度 = Mathf.Max(0f, 移动速度);
        金币奖励 = Mathf.Max(0, 金币奖励);
        分离半径 = Mathf.Max(0f, 分离半径);
        分离力度 = Mathf.Max(0f, 分离力度);
        攻击距离 = Mathf.Max(0.1f, 攻击距离);
        接触距离 = Mathf.Max(0.1f, 接触距离);
        接触伤害间隔 = Mathf.Max(0.1f, 接触伤害间隔);
        模块阻挡距离 = Mathf.Max(1.2f, 模块阻挡距离);
        蓄力时间 = Mathf.Max(0f, 蓄力时间);
        冲撞速度 = Mathf.Max(0f, 冲撞速度);
        冲撞时间 = Mathf.Max(0.01f, 冲撞时间);
        回弹速度 = Mathf.Max(0f, 回弹速度);
        回弹时间 = Mathf.Max(0f, 回弹时间);
        冷却时间 = Mathf.Max(0f, 冷却时间);
        接触伤害 = Mathf.Max(0f, 接触伤害);
        受击减速比例 = Mathf.Clamp01(受击减速比例);
        减速时间 = Mathf.Max(0f, 减速时间);
        击退速度 = Mathf.Max(0f, 击退速度);
        击退时间 = Mathf.Max(0f, 击退时间);
        受击粒子数量 = Mathf.Max(0, 受击粒子数量);
        死亡粒子数量 = Mathf.Max(1, 死亡粒子数量);
        死亡粒子速度 = Mathf.Max(0f, 死亡粒子速度);
        死亡粒子大小 = Mathf.Max(0.01f, 死亡粒子大小);
    }
}
