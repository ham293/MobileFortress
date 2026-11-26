using UnityEngine;

/// <summary>
/// 俯视角（Top-Down）移动控制器。
/// 用 Rigidbody2D.velocity 驱动，带加速 / 减速，手感全部可以在 Inspector 里调。
/// 物体上需要 Rigidbody2D + Collider2D。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[AddComponentMenu("自定义/移动 (Top-Down Movement)")]
public class 移动 : MonoBehaviour
{
    [Header("速度")]
    [SerializeField, Tooltip("最大移动速度（Unity 单位/秒）")]
    private float 速度 = 7f;

    /// <summary>当前普通移动速度, 给冲刺减速用</summary>
    public float 移动速度 => 速度;

    [Header("手感（数值越大越跟手）")]
    [SerializeField, Tooltip("加速度：从静止到满速的快慢；0 = 瞬间到满速（最干脆）")]
    private float 加速度 = 60f;

    [SerializeField, Tooltip("减速度：松开方向键后停下的快慢；0 = 瞬间停住")]
    private float 减速度 = 80f;

    [Header("方向")]
    [SerializeField, Tooltip("勾选后只能走上下左右四方向（像素风常用），不勾可以斜向走")]
    private bool 只走四方向 = false;

    [Header("输入")]
    [SerializeField, Tooltip("默认 Horizontal 轴已绑定 WASD 和方向键")]
    private string 水平轴 = "Horizontal";

    [SerializeField, Tooltip("默认 Vertical 轴已绑定 WASD 和方向键")]
    private string 垂直轴 = "Vertical";

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 input;

    // =====================================================
    // 先声明被调用的方法，再声明调用它们的方法
    // =====================================================

    private void 读取输入()
    {
        input = new Vector2(
            Input.GetAxisRaw(水平轴),
            Input.GetAxisRaw(垂直轴));
    }

    private void 限制为四方向()
    {
        if (!只走四方向 || input == Vector2.zero)
        {
            return;
        }

        if (Mathf.Abs(input.x) >= Mathf.Abs(input.y))
        {
            input = new Vector2(Mathf.Sign(input.x), 0f);
        }
        else
        {
            input = new Vector2(0f, Mathf.Sign(input.y));
        }
    }

    private void 标准化输入()
    {
        // 斜向标准化，避免斜着走比直着快
        if (input.sqrMagnitude > 1f)
        {
            input.Normalize();
        }
    }

    private void 更新朝向()
    {
        // 左右移动时翻转贴图（没有 SpriteRenderer 会自动跳过）
        if (spriteRenderer != null && input.x != 0f)
        {
            spriteRenderer.flipX = input.x < 0f;
        }
    }

    private Vector2 计算目标速度()
    {
        return input * 速度;
    }

    private void 应用速度()
    {
        Vector2 目标速度 = 计算目标速度();
        float 速率 = input.sqrMagnitude > 0.0001f ? 加速度 : 减速度;

        rb.velocity = 速率 <= 0f
            ? 目标速度
            : Vector2.MoveTowards(rb.velocity, 目标速度, 速率 * Time.fixedDeltaTime);
    }

    // ---------- Unity 回调 ----------

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // 俯视角固定关闭重力；并禁止刚体休眠，避免静止后脚本写 velocity 不生效
        rb.gravityScale = 0f;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
    }

    private void Update()
    {
        读取输入();
        限制为四方向();
        标准化输入();
        更新朝向();
    }

    private void FixedUpdate()
    {
        应用速度();
    }

    private void OnValidate()
    {
        速度 = Mathf.Max(0f, 速度);
        加速度 = Mathf.Max(0f, 加速度);
        减速度 = Mathf.Max(0f, 减速度);
    }
}
