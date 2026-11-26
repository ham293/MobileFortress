using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class 生成项
{
    public 怪物定义 定义;
    public float 权重 = 1f;
    public float 解锁时间 = 0f;
}

/// <summary>
/// 刷怪器: 按随时间增长的生成速度, 在相机外生成小怪; 支持多怪物类型和独立对象池.
/// </summary>
public class 刷怪器 : MonoBehaviour
{
    public static 刷怪器 实例 { get; private set; }

    [Header("引用")]
    [SerializeField, Tooltip("小怪模板; 怪物表为空时使用")]
    private GameObject 怪物模板;

    [SerializeField, Tooltip("多怪物刷怪表; 为空时只用 怪物模板")]
    private 生成项[] 怪物表;

    [SerializeField, Tooltip("开启后走中央敌人模拟器, 支持几千同屏; 关闭仍走旧小怪")]
    private bool 使用中央模拟;

    [SerializeField, Tooltip("主角; 留空自动找 核心/主角/移动")]
    private Transform 主角;

    [SerializeField, Tooltip("生成时使用的相机; 留空自动 Camera.main")]
    private Camera 世界相机;

    [Header("难度曲线")]
    [SerializeField, Tooltip("横轴=游戏时间(秒), 纵轴=每秒生成数量; 可在 工具/刷怪难度曲线 里拖动点位")]
    private AnimationCurve 难度曲线 = 创建默认曲线();

    [SerializeField, Tooltip("曲线最大时间(秒), 也是调节窗口的横轴范围")]
    private float 曲线最大时间 = 1200f;

    [SerializeField, Tooltip("每秒生成数量上限; 1000 = 0.1 秒 100 只")]
    private float 最大每秒 = 1000f;

    [SerializeField, Tooltip("单帧最多生成多少只, 防止一帧卡死")]
    private int 单帧最多生成 = 50;

    [SerializeField, Tooltip("场上小怪数量上限")]
    private int 数量上限 = 600;

    [Header("怪物血量成长")]
    [SerializeField, Tooltip("横轴=游戏时间(秒), 纵轴=血量倍率; 可在 工具/怪物血量曲线 里拖动点位")]
    private AnimationCurve 血量倍率曲线 = 创建默认血量曲线();

    [SerializeField, Tooltip("关闭后所有怪物使用定义原始血量")]
    private bool 启用血量成长 = true;

    [Header("生成位置")]
    [SerializeField, Tooltip("生成点离相机边缘的距离")]
    private float 离屏边距 = 1.5f;

    [Header("离相机过远重置")]
    [SerializeField, Tooltip("小怪离相机中心超过这个距离时, 重新放到相机外")]
    private float 离相机最大距离 = 80f;

    [SerializeField, Tooltip("检查小怪距离的间隔(秒)")]
    private float 距离检查间隔 = 0.5f;

    [SerializeField, Tooltip("重建敌人空间网格的间隔(秒), 用于小怪之间软分离")]
    private float 空间网格间隔 = 0.15f;

    private float 运行时间;
    private float 距离检查计时;
    private float 空间网格计时;
    private float 生成累计;
    private Camera cam;
    private readonly Dictionary<GameObject, Stack<GameObject>> 多类型池 = new Dictionary<GameObject, Stack<GameObject>>();
    private 敌人模拟器 模拟器;

    private void Awake()
    {
        实例 = this;

        if (难度曲线 == null || 难度曲线.length < 2)
        {
            难度曲线 = 创建默认曲线();
        }

        if (血量倍率曲线 == null || 血量倍率曲线.length < 2)
        {
            血量倍率曲线 = 创建默认血量曲线();
        }

        cam = 世界相机 != null ? 世界相机 : Camera.main;

        if (使用中央模拟)
        {
            模拟器 = GetComponent<敌人模拟器>();

            if (模拟器 == null)
            {
                模拟器 = gameObject.AddComponent<敌人模拟器>();
            }

            模拟器.设置启用(true);

            if (怪物模板 != null)
            {
                SpriteRenderer 渲染 = 怪物模板.GetComponentInChildren<SpriteRenderer>(true);

                if (渲染 != null)
                {
                    模拟器.设置回退外观(渲染.sprite, 渲染.color, 怪物模板.transform.localScale);
                }
            }
        }

        if (主角 == null)
        {
            移动 玩家 = FindObjectOfType<移动>();

            if (玩家 != null)
            {
                主角 = 玩家.transform;
            }
        }
    }

    private void OnDestroy()
    {
        if (实例 == this)
        {
            实例 = null;
        }
    }

    private void Update()
    {
        bool 有模板 = 怪物模板 != null || (怪物表 != null && 怪物表.Length > 0);

        if (!有模板 || cam == null)
        {
            return;
        }

        运行时间 += Time.deltaTime;

        float 每秒 = 计算每秒生成();
        生成累计 += 每秒 * Time.deltaTime;

        int 本帧生成 = 0;

        while (生成累计 >= 1f && 本帧生成 < 单帧最多生成)
        {
            if (敌人行为.全部.Count >= 数量上限)
            {
                生成累计 = 0f;
                break;
            }

            生成累计 -= 1f;
            生成一只();
            本帧生成++;
        }

        if (生成累计 > 单帧最多生成 * 2)
        {
            生成累计 = 单帧最多生成 * 2;
        }

        空间网格计时 += Time.deltaTime;

        if (空间网格计时 >= 空间网格间隔)
        {
            空间网格计时 = 0f;
            敌人空间网格.重建(敌人行为.全部);
        }

        距离检查计时 += Time.deltaTime;

        if (距离检查计时 >= 距离检查间隔)
        {
            距离检查计时 = 0f;
            重置过远敌人();
        }
    }

    private void 重置过远敌人()
    {
        if (cam == null)
        {
            return;
        }

        float 视野半径 = cam.orthographicSize * Mathf.Max(1f, cam.aspect);
        float 阈值 = Mathf.Max(离相机最大距离, 视野半径 * 2.5f);
        Vector2 相机中心 = cam.transform.position;

        for (int i = 敌人行为.全部.Count - 1; i >= 0; i--)
        {
            敌人行为 敌人 = 敌人行为.全部[i];

            if (敌人 == null || !敌人.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector2 位置 = 敌人.transform.position;

            if ((位置 - 相机中心).sqrMagnitude > 阈值 * 阈值)
            {
                敌人.重置(随机相机外位置(), 主角);
            }
        }
    }

    private static AnimationCurve 创建默认曲线()
    {
        AnimationCurve 曲线 = new AnimationCurve(
            new Keyframe(0f, 2f),
            new Keyframe(60f, 3f),
            new Keyframe(300f, 27f),
            new Keyframe(600f, 102f),
            new Keyframe(601f, 306f),
            new Keyframe(1200f, 1000f));
        曲线.preWrapMode = WrapMode.Clamp;
        曲线.postWrapMode = WrapMode.Clamp;
        return 曲线;
    }

    /// <summary>默认血量成长: 0~20分钟, 每5分钟翻倍.</summary>
    public static AnimationCurve 创建默认血量曲线()
    {
        return new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(300f, 2f),
            new Keyframe(600f, 4f),
            new Keyframe(900f, 8f),
            new Keyframe(1200f, 16f));
    }

    /// <summary>当前时间点的怪物血量倍率.</summary>
    public float 获取血量倍率()
    {
        if (!启用血量成长 || 血量倍率曲线 == null || 血量倍率曲线.length == 0)
        {
            return 1f;
        }

        return Mathf.Max(0.1f, 血量倍率曲线.Evaluate(运行时间));
    }

    /// <summary>按给定时间预览每秒生成数量 (供编辑器曲线图使用)</summary>
    public float 预览每秒(float 时间)
    {
        if (难度曲线 == null || 难度曲线.length == 0)
        {
            return 0f;
        }

        float 限时 = Mathf.Max(1f, 曲线最大时间);
        float t = Mathf.Clamp(时间, 0f, 限时);
        return Mathf.Min(最大每秒, Mathf.Max(0f, 难度曲线.Evaluate(t)));
    }

    private float 计算每秒生成()
    {
        return 预览每秒(运行时间);
    }

    private GameObject 选择模板(out 怪物定义 定义)
    {
        定义 = null;

        if (怪物表 == null || 怪物表.Length == 0)
        {
            return 怪物模板;
        }

        float 总权重 = 0f;

        foreach (生成项 项 in 怪物表)
        {
            if (项 == null || 项.定义 == null || 项.定义.预制体 == null || 项.权重 <= 0f)
            {
                continue;
            }

            if (运行时间 < 项.解锁时间)
            {
                continue;
            }

            总权重 += 项.权重;
        }

        if (总权重 <= 0f)
        {
            return 怪物模板;
        }

        float 随机 = Random.value * 总权重;

        foreach (生成项 项 in 怪物表)
        {
            if (项 == null || 项.定义 == null || 项.定义.预制体 == null || 项.权重 <= 0f)
            {
                continue;
            }

            if (运行时间 < 项.解锁时间)
            {
                continue;
            }

            随机 -= 项.权重;

            if (随机 <= 0f)
            {
                定义 = 项.定义;
                return 项.定义.预制体;
            }
        }

        return 怪物模板;
    }

    private Stack<GameObject> 获取池(GameObject 模板)
    {
        if (!多类型池.TryGetValue(模板, out Stack<GameObject> 池))
        {
            池 = new Stack<GameObject>();
            多类型池[模板] = 池;
        }

        return 池;
    }

    private void 生成一只()
    {
        GameObject 模板 = 选择模板(out 怪物定义 定义);

        if (模板 == null)
        {
            return;
        }

        if (模拟器 != null && 模拟器.已启用)
        {
            模拟器.生成(随机相机外位置(), 定义, 获取血量倍率());
            return;
        }

        Vector2 位置 = 随机相机外位置();
        Stack<GameObject> 池 = 获取池(模板);
        GameObject 实例 = null;

        while (池.Count > 0)
        {
            实例 = 池.Pop();

            if (实例 != null)
            {
                break;
            }
        }

        if (实例 == null)
        {
            实例 = Instantiate(模板, 位置, Quaternion.identity);
        }
        else
        {
            实例.transform.position = 位置;
            实例.SetActive(true);
        }

        敌人行为 敌人 = 实例.GetComponent<敌人行为>();

        if (敌人 != null)
        {
            敌人.设置池模板(模板);
            敌人.应用定义(定义);
            敌人.设置血量倍率(获取血量倍率());
            敌人.重置(位置, 主角);
        }
    }

    /// <summary>小怪死亡时回收到池, 不再 Instantiate/Destroy</summary>
    public static void 回收敌人(GameObject 实例)
    {
        if (实例 == null)
        {
            return;
        }

        敌人行为 敌人 = 实例.GetComponent<敌人行为>();

        if (敌人 == null)
        {
            Object.Destroy(实例);
            return;
        }

        GameObject 模板 = 敌人.获取池模板();

        if (模板 == null && 刷怪器.实例 != null)
        {
            模板 = 刷怪器.实例.怪物模板;
        }

        实例.SetActive(false);
        实例.transform.SetParent(null);

        if (刷怪器.实例 != null && 模板 != null)
        {
            Stack<GameObject> 池 = 刷怪器.实例.获取池(模板);

            if (池.Count < 刷怪器.实例.数量上限)
            {
                池.Push(实例);
                return;
            }
        }

        Object.Destroy(实例);
    }

    private Vector2 随机相机外位置()
    {
        float 半高 = cam.orthographicSize;
        float 半宽 = 半高 * cam.aspect;
        Vector2 相机中心 = cam.transform.position;
        float 边距 = 离屏边距;

        int 边 = Random.Range(0, 4);

        switch (边)
        {
            case 0:
                return new Vector2(
                    相机中心.x - 半宽 - 边距,
                    相机中心.y + Random.Range(-半高, 半高));
            case 1:
                return new Vector2(
                    相机中心.x + 半宽 + 边距,
                    相机中心.y + Random.Range(-半高, 半高));
            case 2:
                return new Vector2(
                    相机中心.x + Random.Range(-半宽, 半宽),
                    相机中心.y - 半高 - 边距);
            default:
                return new Vector2(
                    相机中心.x + Random.Range(-半宽, 半宽),
                    相机中心.y + 半高 + 边距);
        }
    }

    private void OnValidate()
    {
        曲线最大时间 = Mathf.Max(60f, 曲线最大时间);
        最大每秒 = Mathf.Max(1f, 最大每秒);
        单帧最多生成 = Mathf.Clamp(单帧最多生成, 1, 100);
        数量上限 = Mathf.Max(1, 数量上限);
        离屏边距 = Mathf.Max(0f, 离屏边距);
        离相机最大距离 = Mathf.Max(10f, 离相机最大距离);
        距离检查间隔 = Mathf.Max(0.1f, 距离检查间隔);
        空间网格间隔 = Mathf.Max(0.05f, 空间网格间隔);
    }
}
