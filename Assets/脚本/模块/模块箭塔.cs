using UnityEngine;

/// <summary>
/// 模块_箭塔: 自动瞄准最近的敌方小怪, 按射速发射黑色线箭, 弓图转向并做后坐力.
/// 等级 1~4: 每级伤害 x2, 射速间隔 -0.2 秒.
/// </summary>
public class 模块箭塔 : 模块行为
{
    [Header("基础数值")]
    [SerializeField] private float 基础伤害 = 20f;
    [SerializeField] private float 基础间隔 = 1f;
    [SerializeField] private float 每级伤害倍率 = 2f;
    [SerializeField] private float 每级间隔减少 = 0.2f;
    [SerializeField] private float 索敌范围 = 12f;

    [Header("表现")]
    [SerializeField, Tooltip("实体/箭矢.prefab; 留空则运行时拼一个")]
    private GameObject 箭矢模板;

    [SerializeField] private float 后坐力距离 = 0.12f;
    [SerializeField] private float 后坐力恢复速度 = 2.5f;

    private int 等级 = 1;
    private SpriteRenderer 弓渲染器;
    private Transform 弓;
    private Vector3 弓初始本地位置;
    private float 冷却;
    private float 当前后坐力;
    private Vector3 瞄准方向 = Vector3.right;
    private Transform 当前目标;
    private int 模拟目标编号 = -1;
    private Vector2 模拟目标位置;
    private float 索敌计时;
    private const float 索敌间隔 = 0.25f;

    public override int 当前等级 => 等级;
    public float 当前伤害 => 基础伤害 * Mathf.Pow(每级伤害倍率, 等级 - 1);
    public float 当前间隔 => Mathf.Max(0.2f, 基础间隔 - 每级间隔减少 * (等级 - 1));

    public int 当前穿透 => 2 * 等级;

    private void Awake()
    {
        弓 = transform.Find("弓");

        if (弓 != null)
        {
            弓渲染器 = 弓.GetComponent<SpriteRenderer>();
        }
        else
        {
            GameObject 弓对象 = new GameObject("弓");
            弓对象.transform.SetParent(transform, false);
            弓对象.transform.localPosition = Vector3.zero;
            弓 = 弓对象.transform;
            弓渲染器 = null;
        }

        弓初始本地位置 = 弓.localPosition;
    }

    /// <summary>设置等级并刷新数值</summary>
    public override void 设置等级(int 新等级)
    {
        等级 = Mathf.Clamp(新等级, 1, 4);
    }

    private Transform 找最近目标()
    {
        Transform 最近 = null;
        float 最近距离 = 索敌范围 * 索敌范围;

        foreach (敌人行为 敌人 in 敌人行为.全部)
        {
            if (敌人 == null || !敌人.gameObject.activeInHierarchy || 敌人.血量 <= 0f)
            {
                continue;
            }

            float 距离 = ((Vector2)敌人.transform.position - (Vector2)transform.position).sqrMagnitude;

            if (距离 < 最近距离)
            {
                最近距离 = 距离;
                最近 = 敌人.transform;
            }
        }

        return 最近;
    }

    private void 发射(Transform 目标)
    {
        音频管理.播放音效("射击_箭", 0.45f);
        冷却 = 当前间隔;
        当前后坐力 = 后坐力距离;

        GameObject 箭对象;

        if (箭矢模板 != null)
        {
            箭对象 = Instantiate(箭矢模板, transform.position, Quaternion.identity);
            子弹 已有 = 箭对象.GetComponent<子弹>();

            if (已有 != null)
            {
                已有.初始化(瞄准方向, 18f, 2f, 当前伤害, null, true, 当前穿透);
                return;
            }
        }
        else
        {
            箭对象 = new GameObject("箭矢");
            箭对象.transform.position = transform.position;
        }

        Rigidbody2D 刚体 = 箭对象.GetComponent<Rigidbody2D>();

        if (刚体 == null)
        {
            刚体 = 箭对象.AddComponent<Rigidbody2D>();
        }

        刚体.gravityScale = 0f;
        刚体.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D 碰撞 = 箭对象.GetComponent<CircleCollider2D>();

        if (碰撞 == null)
        {
            碰撞 = 箭对象.AddComponent<CircleCollider2D>();
            碰撞.isTrigger = true;
            碰撞.radius = 0.08f;
        }

        子弹 弹 = 箭对象.GetComponent<子弹>();

        if (弹 == null)
        {
            弹 = 箭对象.AddComponent<子弹>();
        }

        弹.初始化(瞄准方向, 18f, 2f, 当前伤害, null, true, 当前穿透);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        冷却 -= Time.deltaTime;
        当前后坐力 = Mathf.MoveTowards(当前后坐力, 0f, 后坐力恢复速度 * Time.deltaTime);
        弓.localPosition = 弓初始本地位置 - 瞄准方向 * 当前后坐力;

        索敌计时 -= Time.deltaTime;

        bool 用模拟器 = 敌人模拟器.实例 != null && 敌人模拟器.实例.已启用;
        Vector3 到目标;

        if (用模拟器)
        {
            bool 目标失效 = 模拟目标编号 < 0
                || !敌人模拟器.实例.是否有效(模拟目标编号)
                || (模拟目标位置 - (Vector2)transform.position).sqrMagnitude > 索敌范围 * 索敌范围 * 2.25f;

            if (目标失效 || 索敌计时 <= 0f)
            {
                索敌计时 = 索敌间隔;

                if (!敌人模拟器.实例.查询最近(transform.position, 索敌范围, out 模拟目标编号, out 模拟目标位置))
                {
                    模拟目标编号 = -1;
                }
            }

            if (模拟目标编号 < 0)
            {
                return;
            }

            当前目标 = null;
            到目标 = (Vector3)模拟目标位置 - transform.position;
        }
        else
        {
            bool 目标失效 = 当前目标 == null
                || !当前目标.gameObject.activeInHierarchy
                || (当前目标.position - transform.position).sqrMagnitude > 索敌范围 * 索敌范围 * 2.25f;

            if (目标失效 || 索敌计时 <= 0f)
            {
                当前目标 = 找最近目标();
                索敌计时 = 索敌间隔;
            }

            if (当前目标 == null)
            {
                return;
            }

            到目标 = 当前目标.position - transform.position;
        }

        if (到目标.sqrMagnitude > 0.0001f)
        {
            瞄准方向 = 到目标.normalized;
            弓.right = 瞄准方向;
        }

        if (冷却 <= 0f)
        {
            发射(当前目标);
        }
    }
}
