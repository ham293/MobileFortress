using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 子弹：沿指定方向匀速飞行，存活时间到自动销毁。
/// 挂在子弹预制体上；由「发射子弹」脚本在生成时调用 初始化()。
/// </summary>
public class 子弹 : MonoBehaviour
{
    [Header("默认参数（没被初始化时使用）")]
    [SerializeField, Tooltip("飞行速度（单位/秒）")]
    private float 默认速度 = 15f;

    [SerializeField, Tooltip("存活时间（秒），到时间自动销毁")]
    private float 默认存活时间 = 3f;

    [SerializeField, Tooltip("默认攻击力，命中敌人时扣除的血量")]
    private float 默认攻击力 = 10f;

    [Header("表现")]
    [SerializeField, Tooltip("是否让子弹朝向飞行方向（Sprite 默认朝右时勾选）")]
    private bool 朝向飞行方向 = true;

    [SerializeField, Tooltip("碰撞到带 Collider2D 的物体时是否销毁（需要 Collider2D 勾 Is Trigger）")]
    private bool 碰撞后销毁 = false;

    [Header("箭矢/拖尾（可选）")]
    [SerializeField, Tooltip("绘制黑色 LineRenderer 拖尾")]
    private bool 绘制黑色拖尾 = false;

    [SerializeField, Tooltip("拖尾保留的世界距离")]
    private float 拖尾长度 = 0.8f;

    [SerializeField, Tooltip("拖尾线宽")]
    private float 拖尾线宽 = 0.16f;

    private Vector2 方向 = Vector2.right;
    private float 速度;
    private float 剩余时间;
    private float 攻击力;
    private Rigidbody2D rb;
    private Transform 追踪目标;
    private int 剩余穿透;
    private readonly HashSet<敌人行为> 已命中 = new HashSet<敌人行为>();
    private readonly HashSet<int> 模拟已命中 = new HashSet<int>();
    private readonly List<int> 模拟附近 = new List<int>(16);
    private Vector2 上一帧位置;
    private LineRenderer 拖尾线;
    private readonly List<Vector3> 拖尾轨迹 = new List<Vector3>();

    // =====================================================
    // 先声明被调用的方法，再声明调用它们的方法
    // =====================================================

    private void 获取刚体()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            // 子弹不需要重力，用运动学刚体保证能触发 Collider 事件
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private void 初始化默认参数()
    {
        速度 = 默认速度;
        剩余时间 = 默认存活时间;
        攻击力 = 默认攻击力;
    }

    private bool 更新存活时间()
    {
        剩余时间 -= Time.deltaTime;

        if (剩余时间 <= 0f)
        {
            Destroy(gameObject);
            return false;
        }

        return true;
    }

    private void 移动()
    {
        if (rb == null)
        {
            // 没有刚体时直接移动 Transform
            transform.position += (Vector3)(方向 * 速度 * Time.deltaTime);
        }
    }

    private void 应用刚体速度()
    {
        if (rb != null)
        {
            rb.velocity = 方向 * 速度;
        }
    }

    private void 处理碰撞(Collider2D other)
    {
        if (!碰撞后销毁 || other == null)
        {
            return;
        }

        // 不要被发射者自己触发（发射者通常在同一位置）
        if (other.attachedRigidbody != null && other.attachedRigidbody == rb)
        {
            return;
        }

        Destroy(gameObject);
    }

    // ---------- 对外接口 ----------

    /// <summary>由发射脚本调用：设置方向、速度、存活时间 (攻击力用默认值)</summary>
    public void 初始化(Vector2 飞行方向, float 飞行速度, float 存活时间)
    {
        初始化(飞行方向, 飞行速度, 存活时间, 默认攻击力);
    }

    /// <summary>由发射脚本调用：设置方向、速度、存活时间、攻击力</summary>
    public void 初始化(Vector2 飞行方向, float 飞行速度, float 存活时间, float 伤害)
    {
        初始化(飞行方向, 飞行速度, 存活时间, 伤害, null, false, 0);
    }

    /// <summary>初始化，可选追踪目标/黑色拖尾/穿透过敌人数量（箭塔使用）</summary>
    public void 初始化(Vector2 飞行方向, float 飞行速度, float 存活时间, float 伤害,
        Transform 目标, bool 启用拖尾, int 穿透数量 = 0)
    {
        if (飞行方向.sqrMagnitude > 0.0001f)
        {
            方向 = 飞行方向.normalized;
        }

        速度 = 飞行速度 > 0f ? 飞行速度 : 默认速度;
        剩余时间 = 存活时间 > 0f ? 存活时间 : 默认存活时间;
        攻击力 = 伤害 > 0f ? 伤害 : 默认攻击力;
        追踪目标 = 目标;
        剩余穿透 = Mathf.Max(0, 穿透数量);
        已命中.Clear();
        模拟已命中.Clear();
        上一帧位置 = transform.position;

        if (朝向飞行方向)
        {
            transform.right = 方向;
        }

        if (启用拖尾)
        {
            启用黑色拖尾();
        }
    }

    /// <summary>开启 LineRenderer 黑色拖尾</summary>
    public void 启用黑色拖尾()
    {
        绘制黑色拖尾 = true;

        if (拖尾线 != null)
        {
            return;
        }

        拖尾线 = gameObject.AddComponent<LineRenderer>();
        拖尾线.positionCount = 0;
        拖尾线.useWorldSpace = true;
        拖尾线.startWidth = 拖尾线宽;
        拖尾线.endWidth = 拖尾线宽 * 0.35f;
        拖尾线.numCapVertices = 2;
        拖尾线.material = new Material(Shader.Find("Sprites/Default"));
        拖尾线.startColor = Color.black;
        拖尾线.endColor = new Color(0f, 0f, 0f, 0.1f);
        拖尾线.sortingOrder = 30;
        拖尾线.alignment = LineAlignment.View;
        拖尾线.textureMode = LineTextureMode.Stretch;

        创建箭头();
    }

    private void 创建箭头()
    {
        GameObject 箭头对象 = new GameObject("箭头");
        箭头对象.transform.SetParent(transform, false);
        箭头对象.transform.localPosition = Vector3.zero;

        Texture2D 纹理 = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        纹理.filterMode = FilterMode.Point;

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                纹理.SetPixel(x, y, Color.black);
            }
        }

        纹理.Apply();
        Sprite 箭头图 = Sprite.Create(纹理, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);

        SpriteRenderer 渲染 = 箭头对象.AddComponent<SpriteRenderer>();
        渲染.sprite = 箭头图;
        渲染.color = Color.black;
        渲染.sortingOrder = 31;
        箭头对象.transform.localScale = Vector3.one * 0.15f;
    }

    // ---------- Unity 回调 ----------

    private void Awake()
    {
        获取刚体();
        初始化默认参数();
    }

    private void Update()
    {
        if (!更新存活时间())
        {
            return;
        }

        if (追踪目标 != null)
        {
            Vector3 到目标 = 追踪目标.position - transform.position;

            if (到目标.sqrMagnitude > 0.0001f)
            {
                方向 = 到目标.normalized;

                if (朝向飞行方向)
                {
                    transform.right = 方向;
                }
            }
        }

        检查模拟接触();
        移动();
        更新拖尾();
    }

    private void 更新拖尾()
    {
        if (!绘制黑色拖尾 || 拖尾线 == null)
        {
            return;
        }

        拖尾轨迹.Add(transform.position);

        while (拖尾轨迹.Count > 2 && Vector3.Distance(拖尾轨迹[0], 拖尾轨迹[拖尾轨迹.Count - 1]) > 拖尾长度)
        {
            拖尾轨迹.RemoveAt(0);
        }

        if (拖尾轨迹.Count > 24)
        {
            拖尾轨迹.RemoveAt(0);
        }

        拖尾线.positionCount = 拖尾轨迹.Count;

        for (int i = 0; i < 拖尾轨迹.Count; i++)
        {
            拖尾线.SetPosition(i, 拖尾轨迹[i]);
        }
    }

    private void 检查模拟接触()
    {
        if (敌人模拟器.实例 == null || !敌人模拟器.实例.已启用)
        {
            return;
        }

        敌人模拟器.实例.查询范围(transform.position, 0.55f, 模拟附近);

        for (int i = 0; i < 模拟附近.Count; i++)
        {
            int 编号 = 模拟附近[i];

            if (!模拟已命中.Add(编号))
            {
                continue;
            }

            敌人模拟器.实例.受击(编号, 攻击力, 方向);
            剩余穿透--;

            if (剩余穿透 <= 0)
            {
                Destroy(gameObject);
                return;
            }
        }
    }

    private void FixedUpdate()
    {
        if (敌人模拟器.实例 != null && 敌人模拟器.实例.已启用)
        {
            Vector2 当前位置 = transform.position;

            for (int i = 0; i < 32; i++)
            {
                int 编号 = 敌人模拟器.实例.查询线段命中(
                    上一帧位置, 当前位置, 0.55f, 模拟已命中, out Vector2 命中位置);

                if (编号 < 0)
                {
                    break;
                }

                模拟已命中.Add(编号);
                敌人模拟器.实例.受击(编号, 攻击力, 方向);
                剩余穿透--;

                if (剩余穿透 <= 0)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            上一帧位置 = 当前位置;
        }

        应用刚体速度();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        敌人行为 敌人 = other.GetComponentInParent<敌人行为>();

        if (敌人 != null)
        {
            if (已命中.Contains(敌人))
            {
                return;
            }

            已命中.Add(敌人);
            敌人.受击(攻击力, 方向);
            音频管理.播放音效("命中", 0.35f);
            剩余穿透--;

            if (剩余穿透 <= 0)
            {
                Destroy(gameObject);
            }

            return;
        }

        处理碰撞(other);
    }
}
