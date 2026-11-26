using UnityEngine;

/// <summary>
/// 无限背景: 让 SpriteRenderer 始终覆盖相机视野.
/// 平铺模式需要: 贴图 Wrap Mode = Repeat, Sprite 的 Mesh Type = Full Rect.
/// 也可以关掉平铺, 用一张大图拉伸覆盖 (会变形, 适合纯色/渐变背景).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class 无限背景 : MonoBehaviour
{
    [Header("引用")]
    [SerializeField, Tooltip("留空自动用 Camera.main")]
    private Camera 世界相机;

    [Header("覆盖方式")]
    [SerializeField, Tooltip("勾选 = 平铺(Tiled)无限重复; 不勾 = 拉伸一张图覆盖")]
    private bool 平铺 = true;

    [SerializeField, Tooltip("在屏幕四周额外多铺出去的距离, 避免边缘露底")]
    private float 额外边距 = 2f;

    [Header("表现")]
    [SerializeField, Tooltip("背景在 Sorting Order 上的层级, 越小越靠后")]
    private int 排序层级 = -100;

    private SpriteRenderer 渲染器;

    private void Awake()
    {
        渲染器 = GetComponent<SpriteRenderer>();

        if (世界相机 == null)
        {
            世界相机 = Camera.main;
        }

        渲染器.sortingOrder = 排序层级;

        if (平铺)
        {
            渲染器.drawMode = SpriteDrawMode.Tiled;
            渲染器.tileMode = SpriteTileMode.Continuous;
        }
        else
        {
            渲染器.drawMode = SpriteDrawMode.Simple;
        }
    }

    private void LateUpdate()
    {
        if (世界相机 == null || 渲染器 == null || !世界相机.orthographic || 渲染器.sprite == null)
        {
            return;
        }

        // 背景中心跟随相机, Z 保持背景自己的
        Vector3 相机位置 = 世界相机.transform.position;
        transform.position = new Vector3(相机位置.x, 相机位置.y, transform.position.z);

        float 高度 = 世界相机.orthographicSize * 2f + 额外边距;
        float 宽度 = 高度 * 世界相机.aspect + 额外边距;

        if (平铺)
        {
            渲染器.size = new Vector2(宽度, 高度);
        }
        else
        {
            Vector2 精灵尺寸 = 渲染器.sprite.bounds.size;

            if (精灵尺寸.x > 0.0001f && 精灵尺寸.y > 0.0001f)
            {
                transform.localScale = new Vector3(宽度 / 精灵尺寸.x, 高度 / 精灵尺寸.y, 1f);
            }
        }
    }
}
