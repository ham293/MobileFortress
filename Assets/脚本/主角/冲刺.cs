using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 独立的冲刺模块：方向冲刺 + 冷却 + 体力，附带可调的体力条。
/// 挂到玩家物体上，把同一物体上的移动脚本（移动 / 横板跑酷）拖到「移动组件」，
/// 冲刺期间会临时禁用移动脚本，冲刺结束后自动恢复。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[AddComponentMenu("自定义/冲刺 (Dash)")]
public class 冲刺 : MonoBehaviour
{
    public enum 冲刺方向模式
    {
        输入方向,
        鼠标光标
    }

    public enum 冲刺触发方式
    {
        键盘按键,
        鼠标左键,
        鼠标右键
    }

    [Header("引用")]
    [SerializeField, Tooltip("冲刺时临时禁用的移动脚本（移动 / 横板跑酷）；不填会和移动脚本抢速度")]
    private MonoBehaviour 移动组件;

    [Header("输入")]
    [SerializeField, Tooltip("冲刺触发方式：键盘按键 / 鼠标左键 / 鼠标右键")]
    private 冲刺触发方式 触发方式 = 冲刺触发方式.键盘按键;

    [SerializeField, Tooltip("触发方式选「键盘按键」时使用的键")]
    private KeyCode 冲刺键 = KeyCode.LeftShift;

    [SerializeField, Tooltip("水平轴名称（默认 Horizontal）")]
    private string 水平轴 = "Horizontal";

    [SerializeField, Tooltip("垂直轴名称（默认 Vertical；只水平冲刺时用不到）")]
    private string 垂直轴 = "Vertical";

    [SerializeField, Tooltip("只水平冲刺：横版平台游戏勾上，保留竖直速度（重力/下落）")]
    private bool 只水平冲刺 = false;

    [SerializeField, Tooltip("冲刺方向：输入方向（最后朝向）或朝鼠标光标")]
    private 冲刺方向模式 方向来源 = 冲刺方向模式.输入方向;

    [SerializeField, Tooltip("朝鼠标冲刺时用于屏幕转世界的相机；留空自动用 Camera.main")]
    private Camera 世界相机;

    [Header("冲刺无敌")]
    [SerializeField, Tooltip("冲刺期间是否无敌 (不会受到小怪伤害)")]
    private bool 冲刺无敌 = true;

    [SerializeField, Tooltip("冲刺期间是否穿过小怪 (忽略和小怪的碰撞)")]
    private bool 穿过敌人 = true;

    [Header("冲刺")]
    [SerializeField, Tooltip("冲刺速度（单位/秒）")]
    private float 冲刺速度 = 24f;

    [SerializeField, Tooltip("冲刺距离（世界单位），持续时间 = 距离 ÷ 速度")]
    private float 冲刺距离 = 5f;

    [SerializeField, Tooltip("冲刺结束后从冲刺速度降到普通移动速度的时间 (秒)")]
    private float 减速时间 = 0.15f;

    [SerializeField, Tooltip("两次冲刺之间的冷却时间（秒）")]
    private float 冲刺冷却 = 0.6f;

    [Header("体力")]
    [SerializeField, Tooltip("体力上限")]
    private float 最大体力 = 100f;

    [SerializeField, Tooltip("每次冲刺消耗的体力；体力不足时无法冲刺；设为 0 则无体力限制")]
    private float 冲刺消耗 = 30f;

    [SerializeField, Tooltip("体力每秒恢复量")]
    private float 体力恢复速度 = 20f;

    [SerializeField, Tooltip("冲刺结束后，延迟多久才开始恢复体力（秒）")]
    private float 恢复延迟 = 0.6f;

    [Header("体力条（屏幕左上角，可调）")]
    [SerializeField, Tooltip("是否显示体力条")]
    private bool 显示体力条 = true;

    [SerializeField, Tooltip("体力条位置（屏幕像素，左上角为原点）")]
    private Vector2 体力条位置 = new Vector2(20f, 20f);

    [SerializeField, Tooltip("体力条尺寸（像素）")]
    private Vector2 体力条尺寸 = new Vector2(200f, 18f);

    [SerializeField, Tooltip("体力条填充颜色")]
    private Color 体力条颜色 = new Color(0.25f, 0.85f, 0.35f);

    [SerializeField, Tooltip("体力条背景颜色")]
    private Color 体力条背景颜色 = new Color(0f, 0f, 0f, 0.55f);

    private Rigidbody2D rb;
    private 移动 移动脚本;
    private Vector2 input;
    private Vector2 最后朝向 = Vector2.right;
    private Vector2 冲刺方向;

    private float 体力;
    private float 冲刺剩余时间;
    private float 冲刺冷却剩余;
    private float 恢复计时;
    private bool 冲刺中;
    private readonly List<Collider2D> 玩家碰撞体列表 = new List<Collider2D>();
    private readonly List<Collider2D> 已忽略的敌人碰撞体 = new List<Collider2D>();
    private float 碰撞恢复剩余;
    private bool 减速中;
    private float 减速剩余;
    private float 减速当前速度;
    private Vector2 减速方向;

    /// <summary>当前体力（给别的 UI/逻辑读取用）</summary>
    public float 体力值 => 体力;

    /// <summary>是否正在冲刺或减速</summary>
    public bool 正在冲刺 => 冲刺中 || 减速中;

    // =====================================================
    // 先声明被调用的方法，再声明调用它们的方法
    // =====================================================

    private void 更新体力与冷却()
    {
        float 帧时间 = Time.deltaTime;

        if (冲刺冷却剩余 > 0f)
        {
            冲刺冷却剩余 = Mathf.Max(0f, 冲刺冷却剩余 - 帧时间);
        }

        if (!冲刺中)
        {
            恢复计时 += 帧时间;

            if (恢复计时 >= 恢复延迟 && 体力恢复速度 > 0f)
            {
                体力 = Mathf.Min(最大体力, 体力 + 体力恢复速度 * 帧时间);
            }
        }
    }

    private bool 冲刺键按下()
    {
        switch (触发方式)
        {
            case 冲刺触发方式.鼠标左键:
                return Input.GetMouseButtonDown(0);

            case 冲刺触发方式.鼠标右键:
                return Input.GetMouseButtonDown(1);

            default:
                return Input.GetKeyDown(冲刺键);
        }
    }

    private Vector2 获取冲刺方向()
    {
        if (方向来源 == 冲刺方向模式.鼠标光标)
        {
            Camera cam = 世界相机 != null ? 世界相机 : Camera.main;

            if (cam != null)
            {
                Vector3 鼠标世界 = cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 方向 = (Vector2)鼠标世界 - (Vector2)transform.position;

                if (方向.sqrMagnitude > 0.0001f)
                {
                    return 方向.normalized;
                }
            }
        }

        return input.sqrMagnitude > 0.0001f ? input.normalized : 最后朝向;
    }

    private void 应用冲刺速度()
    {
        if (只水平冲刺)
        {
            // 保留当前竖直速度，避免冲刺时把重力/下落速度清零
            rb.velocity = new Vector2(冲刺方向.x * 冲刺速度, rb.velocity.y);
        }
        else
        {
            rb.velocity = 冲刺方向 * 冲刺速度;
        }
    }

    private void 开始冲刺()
    {
        Vector2 方向 = 获取冲刺方向();

        if (只水平冲刺)
        {
            float 横向 = Mathf.Abs(方向.x) > 0.01f ? Mathf.Sign(方向.x) : Mathf.Sign(最后朝向.x);
            方向 = new Vector2(横向, 0f);
        }

        冲刺方向 = 方向;
        减速方向 = 方向;
        减速当前速度 = 冲刺速度;
        减速中 = false;
        冲刺中 = true;
        冲刺剩余时间 = 冲刺速度 > 0.01f ? 冲刺距离 / 冲刺速度 : 0f;

        体力 -= 冲刺消耗;
        恢复计时 = 0f;

        if (移动组件 != null)
        {
            移动组件.enabled = false;
        }

        if (冲刺无敌 || 穿过敌人)
        {
            玩家碰撞体列表.Clear();
            玩家碰撞体列表.AddRange(GetComponentsInChildren<Collider2D>());
        }

        if (冲刺无敌)
        {
            主角生命 生命 = GetComponent<主角生命>();

            if (生命 != null)
            {
                生命.设置无敌(冲刺剩余时间 + 减速时间 + 0.05f);
            }
        }

        if (穿过敌人)
        {
            忽略敌人碰撞();
        }
    }

    private void 结束冲刺()
    {
        冲刺中 = false;

        if (减速时间 > 0f)
        {
            减速中 = true;
            减速剩余 = 减速时间;
            减速当前速度 = 冲刺速度;
            return;
        }

        结束减速();
    }

    private void 更新减速()
    {
        float 目标速度 = 移动脚本 != null ? 移动脚本.移动速度 : 0f;
        float 速率 = 减速时间 > 0.01f ? Mathf.Max(0.01f, (冲刺速度 - 目标速度) / 减速时间) : 9999f;

        减速当前速度 = Mathf.MoveTowards(减速当前速度, 目标速度, 速率 * Time.fixedDeltaTime);
        减速剩余 -= Time.fixedDeltaTime;

        if (只水平冲刺)
        {
            rb.velocity = new Vector2(减速方向.x * 减速当前速度, rb.velocity.y);
        }
        else
        {
            rb.velocity = 减速方向 * 减速当前速度;
        }

        if (减速当前速度 <= 目标速度 + 0.01f || 减速剩余 <= 0f)
        {
            结束减速();
        }
    }

    private void 结束减速()
    {
        减速中 = false;
        冲刺冷却剩余 = 冲刺冷却;
        // 减速结束时可能还和敌人重叠, 延迟一点再恢复碰撞
        碰撞恢复剩余 = 0.08f;

        if (移动组件 != null)
        {
            移动组件.enabled = true;
        }
    }

    private void 忽略新出现的敌人碰撞()
    {
        foreach (敌人行为 敌人 in FindObjectsOfType<敌人行为>())
        {
            foreach (Collider2D 敌人碰撞 in 敌人.GetComponentsInChildren<Collider2D>())
            {
                if (敌人碰撞 == null || 已忽略的敌人碰撞体.Contains(敌人碰撞))
                {
                    continue;
                }

                已忽略的敌人碰撞体.Add(敌人碰撞);

                foreach (Collider2D 玩家碰撞 in 玩家碰撞体列表)
                {
                    if (玩家碰撞 != null)
                    {
                        Physics2D.IgnoreCollision(玩家碰撞, 敌人碰撞, true);
                    }
                }
            }
        }
    }

    private void 忽略敌人碰撞()
    {
        foreach (敌人行为 敌人 in FindObjectsOfType<敌人行为>())
        {
            foreach (Collider2D 敌人碰撞 in 敌人.GetComponentsInChildren<Collider2D>())
            {
                if (敌人碰撞 == null)
                {
                    continue;
                }

                已忽略的敌人碰撞体.Add(敌人碰撞);

                foreach (Collider2D 玩家碰撞 in 玩家碰撞体列表)
                {
                    if (玩家碰撞 != null)
                    {
                        Physics2D.IgnoreCollision(玩家碰撞, 敌人碰撞, true);
                    }
                }
            }
        }
    }

    private void 恢复敌人碰撞()
    {
        foreach (Collider2D 敌人碰撞 in 已忽略的敌人碰撞体)
        {
            if (敌人碰撞 == null)
            {
                continue;
            }

            foreach (Collider2D 玩家碰撞 in 玩家碰撞体列表)
            {
                if (玩家碰撞 != null)
                {
                    Physics2D.IgnoreCollision(玩家碰撞, 敌人碰撞, false);
                }
            }
        }

        已忽略的敌人碰撞体.Clear();
        玩家碰撞体列表.Clear();
    }

    private void 执行冲刺()
    {
        应用冲刺速度();

        冲刺剩余时间 -= Time.fixedDeltaTime;

        if (冲刺剩余时间 <= 0f)
        {
            结束冲刺();
        }
    }

    private void 读取输入()
    {
        input = new Vector2(
            Input.GetAxisRaw(水平轴),
            Input.GetAxisRaw(垂直轴));

        if (input.sqrMagnitude > 1f)
        {
            input.Normalize();
        }
    }

    private void 记录最后朝向()
    {
        if (input.sqrMagnitude > 0.0001f)
        {
            最后朝向 = input.normalized;
        }
    }

    private void 尝试冲刺()
    {
        if (冲刺键按下() && !冲刺中 && 冲刺冷却剩余 <= 0f && 体力 >= 冲刺消耗)
        {
            开始冲刺();
        }
    }

    // ---------- Unity 回调 ----------

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        移动脚本 = GetComponent<移动>();
        体力 = 最大体力;

        if (移动组件 == null)
        {
            Debug.LogWarning("冲刺：没有指定「移动组件」，冲刺期间移动脚本不会被禁用，可能和冲刺抢速度。", this);
        }
    }

    private void Update()
    {
        if (碰撞恢复剩余 > 0f)
        {
            碰撞恢复剩余 -= Time.deltaTime;

            if (碰撞恢复剩余 <= 0f)
            {
                恢复敌人碰撞();
            }
        }

        读取输入();
        记录最后朝向();
        更新体力与冷却();
        尝试冲刺();
    }

    private void FixedUpdate()
    {
        if (冲刺中)
        {
            忽略新出现的敌人碰撞();
            执行冲刺();
            return;
        }

        if (减速中)
        {
            忽略新出现的敌人碰撞();
            更新减速();
        }
    }

    private void OnGUI()
    {
        if (!显示体力条 || 体力条尺寸.x <= 0f || 体力条尺寸.y <= 0f)
        {
            return;
        }

        Color 旧颜色 = GUI.color;

        Rect 背景 = new Rect(体力条位置.x, 体力条位置.y, 体力条尺寸.x, 体力条尺寸.y);
        GUI.color = 体力条背景颜色;
        GUI.DrawTexture(背景, Texture2D.whiteTexture);

        float 比例 = 最大体力 > 0f ? Mathf.Clamp01(体力 / 最大体力) : 0f;
        Rect 填充 = new Rect(背景.x, 背景.y, 背景.width * 比例, 背景.height);
        GUI.color = 体力条颜色;
        GUI.DrawTexture(填充, Texture2D.whiteTexture);

        GUI.color = 旧颜色;
    }

    private void OnDisable()
    {
        // 避免冲刺途中组件被禁用/物体销毁时，移动脚本一直停在禁用状态
        if (冲刺中 || 减速中)
        {
            冲刺中 = false;
            减速中 = false;
            恢复敌人碰撞();

            if (移动组件 != null)
            {
                移动组件.enabled = true;
            }
        }
    }

    private void OnValidate()
    {
        冲刺速度 = Mathf.Max(0f, 冲刺速度);
        冲刺距离 = Mathf.Max(0f, 冲刺距离);
        冲刺冷却 = Mathf.Max(0f, 冲刺冷却);
        最大体力 = Mathf.Max(1f, 最大体力);
        冲刺消耗 = Mathf.Clamp(冲刺消耗, 0f, 最大体力);
        体力恢复速度 = Mathf.Max(0f, 体力恢复速度);
        恢复延迟 = Mathf.Max(0f, 恢复延迟);
        体力条尺寸.x = Mathf.Max(0f, 体力条尺寸.x);
        体力条尺寸.y = Mathf.Max(0f, 体力条尺寸.y);
    }
}
