using UnityEngine;

/// <summary>
/// 动态视野: 核心/模块复合体变大时, 自动拉远正交相机, 保证整组都在画面内.
/// </summary>
[RequireComponent(typeof(Camera))]
public class 动态视野 : MonoBehaviour
{
    [SerializeField, Tooltip("基础视野 (没有模块时)")]
    private float 基础大小 = 5f;

    [SerializeField, Tooltip("复合体边缘外额外留白")]
    private float 边距 = 0.8f;

    [SerializeField, Tooltip("每多一个模块, 额外增加的视野")]
    private float 每模块增加视野 = 0.25f;

    [SerializeField, Tooltip("最大正交尺寸, 防止无限拉远")]
    private float 最大大小 = 24f;

    [SerializeField, Tooltip("拉远/拉近的平滑速度")]
    private float 平滑速度 = 4f;

    private Camera cam;
    private float 上次刷新时间;
    private float 目标缓存;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        基础大小 = cam.orthographicSize;
        目标缓存 = 基础大小;
    }

    private void LateUpdate()
    {
        if (cam == null || !cam.orthographic)
        {
            return;
        }

        if (Time.unscaledTime - 上次刷新时间 < 0.25f)
        {
            平滑到(目标缓存);
            return;
        }

        上次刷新时间 = Time.unscaledTime;

        GameObject 核心对象 = GameObject.Find("核心");

        if (核心对象 == null)
        {
            核心对象 = GameObject.Find("主角");
        }

        if (核心对象 == null)
        {
            return;
        }

        Transform 核心 = 核心对象.transform;

        if (核心 == null)
        {
            return;
        }

        SpriteRenderer[] 渲染器 = 核心.GetComponentsInChildren<SpriteRenderer>(true);

        if (渲染器.Length == 0)
        {
            return;
        }

        Bounds 范围 = 渲染器[0].bounds;

        for (int i = 1; i < 渲染器.Length; i++)
        {
            if (渲染器[i] != null)
            {
                范围.Encapsulate(渲染器[i].bounds);
            }
        }

        float 需要高度 = 范围.extents.y;
        float 需要宽度 = 范围.extents.x / Mathf.Max(0.01f, cam.aspect);

        int 模块数量 = 核心.GetComponentsInChildren<模块生命>(true).Length;
        float 数量视野 = 基础大小 + 模块数量 * 每模块增加视野;

        float 目标大小 = Mathf.Max(基础大小,
            Mathf.Max(需要高度, 需要宽度) + 边距,
            数量视野);
        目标大小 = Mathf.Min(目标大小, 最大大小);
        目标缓存 = 目标大小;
        平滑到(目标大小);
    }

    private void 平滑到(float 目标大小)
    {
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, 目标大小,
            1f - Mathf.Exp(-平滑速度 * Time.unscaledDeltaTime));
    }
}
