using UnityEngine;

/// <summary>
/// 相机跟随玩家：带偏移、平滑，可选按关卡边界限制镜头，避免拍到关卡外面。
/// 挂在相机上，把玩家拖到「目标」字段即可。
/// </summary>
[AddComponentMenu("自定义/相机跟随 (Camera Follow)")]
public class 相机跟随 : MonoBehaviour
{
    [Header("跟随目标")]
    [SerializeField, Tooltip("通常是主角的 Transform")]
    private Transform 目标;

    [SerializeField, Tooltip("镜头相对目标的偏移，比如 (0, 1) 让镜头稍微往上看")]
    private Vector2 偏移 = Vector2.zero;

    [SerializeField, Tooltip("勾选后只跟随水平方向（Y 保持不变）")]
    private bool 只跟随X = false;

    [Header("平滑")]
    [SerializeField, Tooltip("0 = 硬跟随（完全不延迟）；越大越平滑、跟随越慢，常用 0.05~0.2")]
    private float 平滑时间 = 0.12f;

    [Header("边界限制（可选）")]
    [SerializeField, Tooltip("勾选后镜头不会拍到边界之外")]
    private bool 限制在边界内 = false;

    [SerializeField, Tooltip("边界物体：用一个 BoxCollider2D 圈出可活动区域；留空则用下面的数字")]
    private Collider2D 边界物体;

    [SerializeField, Tooltip("没有边界物体时使用：区域左下角（世界坐标）")]
    private Vector2 最小边界 = new Vector2(-500f, -300f);

    [SerializeField, Tooltip("没有边界物体时使用：区域右上角（世界坐标）")]
    private Vector2 最大边界 = new Vector2(500f, 300f);

    private Camera cam;
    private Vector3 平滑速度;

    // =====================================================
    // 先声明被调用的方法，再声明调用它们的方法
    // =====================================================

    private void 获取相机()
    {
        cam = GetComponent<Camera>();
    }

    private bool 有目标()
    {
        return 目标 != null;
    }

    private Rect 获取边界区域()
    {
        if (边界物体 != null)
        {
            return new Rect(边界物体.bounds.min, 边界物体.bounds.size);
        }

        return new Rect(最小边界, 最大边界 - 最小边界);
    }

    private Vector3 限制位置(Vector3 位置)
    {
        if (!限制在边界内 || cam == null || !cam.orthographic)
        {
            return 位置;
        }

        Rect 区域 = 获取边界区域();
        Vector2 左下 = 区域.min;
        Vector2 右上 = 区域.max;

        float 半高 = cam.orthographicSize;
        float 半宽 = 半高 * cam.aspect;

        float 最小X = 左下.x + 半宽;
        float 最大X = 右上.x - 半宽;
        float 最小Y = 左下.y + 半高;
        float 最大Y = 右上.y - 半高;

        // 关卡比镜头还小：居中显示
        if (最小X > 最大X)
        {
            位置.x = (左下.x + 右上.x) * 0.5f;
        }
        else
        {
            位置.x = Mathf.Clamp(位置.x, 最小X, 最大X);
        }

        if (最小Y > 最大Y)
        {
            位置.y = (左下.y + 右上.y) * 0.5f;
        }
        else
        {
            位置.y = Mathf.Clamp(位置.y, 最小Y, 最大Y);
        }

        return 位置;
    }

    private Vector3 计算期望位置()
    {
        Vector3 目标位置 = 目标.position + (Vector3)偏移;

        // 保持相机原来的 Z
        目标位置.z = transform.position.z;

        if (只跟随X)
        {
            目标位置.y = transform.position.y;
        }

        return 限制位置(目标位置);
    }

    private Vector3 平滑到(Vector3 目标位置)
    {
        if (平滑时间 <= 0f)
        {
            return 目标位置;
        }

        return Vector3.SmoothDamp(transform.position, 目标位置, ref 平滑速度, 平滑时间, Mathf.Infinity, Time.deltaTime);
    }

    private void 跟随目标()
    {
        if (!有目标())
        {
            return;
        }

        Vector3 目标位置 = 计算期望位置();
        Vector3 新位置 = 平滑到(目标位置);

        // 平滑之后再夹一次，避免边缘抖动
        transform.position = 限制位置(新位置);
    }

    // ---------- Unity 回调 ----------

    private void Awake()
    {
        获取相机();

        if (!有目标())
        {
            Debug.LogWarning("相机跟随：还没有设置「目标」，请在 Inspector 里把主角拖进来。", this);
        }
    }

    private void LateUpdate()
    {
        跟随目标();
    }

    private void OnDrawGizmosSelected()
    {
        if (!限制在边界内)
        {
            return;
        }

        Rect 区域 = 获取边界区域();

        Gizmos.color = Color.cyan;

        Vector3 左下 = new Vector3(区域.xMin, 区域.yMin, 0f);
        Vector3 左上 = new Vector3(区域.xMin, 区域.yMax, 0f);
        Vector3 右上 = new Vector3(区域.xMax, 区域.yMax, 0f);
        Vector3 右下 = new Vector3(区域.xMax, 区域.yMin, 0f);

        Gizmos.DrawLine(左下, 左上);
        Gizmos.DrawLine(左上, 右上);
        Gizmos.DrawLine(右上, 右下);
        Gizmos.DrawLine(右下, 左下);
    }

    private void OnValidate()
    {
        平滑时间 = Mathf.Max(0f, 平滑时间);
    }
}
