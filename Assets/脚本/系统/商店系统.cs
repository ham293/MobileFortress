using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>仓库/装配区里的一个模块实例</summary>
public class 模块实例
{
    public 模块定义 定义;
    public 模块行为 行为;
    public int 等级 = 1;
    public Vector2Int 格子;
    public 模块生命 模块生命;
    public GameObject 世界对象;
    public int 已投入金币 = 100;
}

/// <summary>
/// 商店系统: B 打开/关闭, 暂停游戏.
/// 左=购买, 中=装配区(格子, 滚轮改大小), 右=仓库(拖到装配区).
/// 装配区右键模块升级, 等级底色 灰/黄/蓝/紫, 升级费用 100/200/800.
/// </summary>
public class 商店系统 : MonoBehaviour
{
    public static 商店系统 实例 { get; private set; }

    [Header("数值")]

    [SerializeField, Tooltip("可购买的模块定义; 每个定义对应一张购买卡")]
    private 模块定义[] 可购买模块;
    [SerializeField] private float 每格世界距离 = 0.9f;
    [SerializeField] private int 初始网格半径 = 2;
    [SerializeField] private int 最大网格半径 = 20;

    private readonly List<模块实例> 仓库 = new List<模块实例>();
    private readonly Dictionary<Vector2Int, 模块实例> 装配 = new Dictionary<Vector2Int, 模块实例>();

    private int 网格半径;
    private bool 已打开;
    private GameObject 界面;
    private Canvas 画布;
    private RectTransform 网格根;
    private RectTransform 仓库根;
    private Text 金币文字;
    private Font 字体;

    private 金币系统 金币;
    private 主角生命 生命;
    private Transform 玩家;
    private Transform 模块容器;
    private GameObject 拖拽幽灵;
    private GameObject 模块菜单;
    private GameObject 菜单遮罩;

    private 移动[] 移动组件;
    private 冲刺[] 冲刺组件;
    private 发射子弹[] 发射组件;

    private void Awake()
    {
        实例 = this;
        网格半径 = Mathf.Max(2, 初始网格半径);
        字体 = 获取字体();
    }

    private void Start()
    {
        金币 = FindObjectOfType<金币系统>();
        生命 = FindObjectOfType<主角生命>();
        玩家 = 获取玩家对象();

        移动组件 = FindObjectsOfType<移动>();
        冲刺组件 = FindObjectsOfType<冲刺>();
        发射组件 = FindObjectsOfType<发射子弹>();

        if (Camera.main != null && Camera.main.GetComponent<动态视野>() == null)
        {
            Camera.main.gameObject.AddComponent<动态视野>();
        }

        创建商店按钮();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            if (已打开)
            {
                关闭商店();
            }
            else if (Time.timeScale > 0f)
            {
                打开商店();
            }
        }

        if (已打开 && Input.GetKeyDown(KeyCode.Escape))
        {
            关闭商店();
        }
    }

    private void OnDestroy()
    {
        if (实例 == this)
        {
            实例 = null;
        }

        Time.timeScale = 1f;
    }

    private void 创建商店按钮()
    {
        if (GameObject.Find("商店按钮UI") != null)
        {
            return;
        }

        GameObject 画布对象 = new GameObject("商店按钮UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas 画布 = 画布对象.GetComponent<Canvas>();
        画布.renderMode = RenderMode.ScreenSpaceOverlay;
        画布.sortingOrder = 90;

        CanvasScaler 缩放 = 画布对象.GetComponent<CanvasScaler>();
        缩放.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        缩放.referenceResolution = new Vector2(1920f, 1080f);
        缩放.matchWidthOrHeight = 0.5f;

        GameObject 按钮对象 = new GameObject("商店按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(画布对象.transform, false);

        RectTransform 矩形 = 按钮对象.GetComponent<RectTransform>();
        矩形.anchorMin = new Vector2(1f, 0.5f);
        矩形.anchorMax = new Vector2(1f, 0.5f);
        矩形.pivot = new Vector2(1f, 0.5f);
        矩形.anchoredPosition = new Vector2(-30f, 0f);
        矩形.sizeDelta = new Vector2(100f, 100f);

        Image 图片 = 按钮对象.GetComponent<Image>();
        图片.sprite = Resources.Load<Sprite>("商店图标");
        图片.preserveAspect = true;
        图片.color = Color.white;

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 图片;
        按钮.onClick.AddListener(打开商店);

        if (图片.sprite == null)
        {
            Text 文字 = 创建文字(按钮对象.transform, "商店", 28,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f), TextAnchor.MiddleCenter);
            文字.color = Color.white;
        }
    }

    public void 打开商店()
    {
        if (已打开)
        {
            return;
        }

        已打开 = true;
        Time.timeScale = 0f;
        禁用玩家操作();

        if (界面 == null)
        {
            创建界面();
        }

        界面.SetActive(true);
        刷新();
        音频管理.播放音乐("BGM_商店", 0.28f);
        音频管理.播放音效("点击", 0.5f);
    }

    public void 关闭商店()
    {
        if (!已打开)
        {
            return;
        }

        已打开 = false;

        if (界面 != null)
        {
            界面.SetActive(false);
        }

        if (生命 == null || !生命.已死亡)
        {
            Time.timeScale = 1f;
        }

        启用玩家操作();
        音频管理.播放音乐("BGM_战斗", 0.32f);
        音频管理.播放音效("点击", 0.5f);
    }

    private void 禁用玩家操作()
    {
        foreach (移动 组件 in 移动组件) if (组件 != null) 组件.enabled = false;
        foreach (冲刺 组件 in 冲刺组件) if (组件 != null) 组件.enabled = false;
        foreach (发射子弹 组件 in 发射组件) if (组件 != null) 组件.enabled = false;
    }

    private void 启用玩家操作()
    {
        foreach (移动 组件 in 移动组件) if (组件 != null) 组件.enabled = true;
        foreach (冲刺 组件 in 冲刺组件) if (组件 != null) 组件.enabled = true;
        foreach (发射子弹 组件 in 发射组件) if (组件 != null) 组件.enabled = true;
    }

    // ---------------- 数据操作 ----------------

    public void 购买模块(模块定义 定义)
    {
        if (定义 == null)
        {
            return;
        }

        if (金币 == null)
        {
            金币 = FindObjectOfType<金币系统>();
        }

        if (金币 == null || 金币.当前金币 < 定义.价格)
        {
            return;
        }

        金币.添加(-定义.价格);
        音频管理.播放音效("购买", 0.75f);
        模块实例 新模块 = new 模块实例();
        新模块.定义 = 定义;
        新模块.已投入金币 = 定义.价格;
        仓库.Add(新模块);
        刷新();
    }

    public void 尝试放置(模块实例 模块, Vector2Int 坐标)
    {
        if (模块 == null || !仓库.Contains(模块) || !可放置(坐标))
        {
            return;
        }

        仓库.Remove(模块);
        模块.格子 = 坐标;
        装配[坐标] = 模块;
        模块.行为 = 创建世界模块(模块, 坐标);
        刷新();
    }

    /// <summary>通关结算用: 统计已装配和仓库里的模块</summary>
    public void 获取模块统计(out int 总数, out int 仓库数, out int 最高等级, out int 类型数)
    {
        总数 = 装配.Count;
        仓库数 = 仓库.Count;
        最高等级 = 0;
        类型数 = 0;

        foreach (模块实例 模块 in 装配.Values)
        {
            if (模块 != null)
            {
                最高等级 = Mathf.Max(最高等级, 模块.等级);
            }
        }

        foreach (模块实例 模块 in 仓库)
        {
            if (模块 != null)
            {
                最高等级 = Mathf.Max(最高等级, 模块.等级);
            }
        }

        类型数 = 获取购买定义().Length;
    }

    public string 获取模块统计文本()
    {
        Dictionary<string, int> 数量 = new Dictionary<string, int>();
        List<string> 顺序 = new List<string>();

        foreach (模块实例 模块 in 装配.Values)
        {
            if (模块 == null)
            {
                continue;
            }

            string 名称 = 获取模块显示名称(模块);

            if (!数量.ContainsKey(名称))
            {
                数量[名称] = 0;
                顺序.Add(名称);
            }

            数量[名称]++;
        }

        int 仓库数量 = 仓库.Count;
        StringBuilder 文本 = new StringBuilder();

        foreach (string 名称 in 顺序)
        {
            if (文本.Length > 0)
            {
                文本.Append(" / ");
            }

            文本.Append(名称).Append(" ").Append(数量[名称]);
        }

        if (仓库数量 > 0)
        {
            if (文本.Length > 0)
            {
                文本.Append(" / ");
            }

            文本.Append("仓库 ").Append(仓库数量);
        }

        return 文本.Length > 0 ? 文本.ToString() : "无";
    }

    private 模块定义[] 获取购买定义()
    {
        if (可购买模块 != null && 可购买模块.Length > 0)
        {
            return 可购买模块;
        }

        return Resources.LoadAll<模块定义>("模块");
    }

    private Sprite 获取模块图标(模块实例 模块)
    {
        return 模块 != null && 模块.定义 != null ? 模块.定义.图标 : null;
    }

    private string 获取模块显示名称(模块实例 模块)
    {
        if (模块 != null && 模块.定义 != null && !string.IsNullOrEmpty(模块.定义.显示名称))
        {
            return 模块.定义.显示名称;
        }

        return "模块";
    }

    public void 尝试升级(模块实例 模块)
    {
        int 最大等级 = 模块 != null && 模块.定义 != null ? 模块.定义.最大等级 : 4;

        if (模块 == null || 模块.等级 >= 最大等级)
        {
            return;
        }

        int 费用 = 模块.定义 != null
            ? 模块.定义.获取升级费用(模块.等级)
            : (模块.等级 == 1 ? 100 : (模块.等级 == 2 ? 200 : 800));

        if (金币 == null || 金币.当前金币 < 费用)
        {
            return;
        }

        金币.添加(-费用);
        模块.已投入金币 += 费用;
        模块.等级++;
        音频管理.播放音效("升级", 0.8f);

        if (模块.行为 != null)
        {
            模块.行为.设置等级(模块.等级);
        }

        刷新();
    }

    public void 调整网格(int 方向)
    {
        int 新半径 = Mathf.Clamp(网格半径 + 方向, 2, 最大网格半径);

        foreach (Vector2Int 坐标 in 装配.Keys)
        {
            新半径 = Mathf.Max(新半径, Mathf.Max(Mathf.Abs(坐标.x), Mathf.Abs(坐标.y)) + 1);
        }

        if (新半径 != 网格半径)
        {
            网格半径 = 新半径;
            重建网格();
        }
    }

    private bool 可放置(Vector2Int 坐标)
    {
        if (坐标 == Vector2Int.zero || 装配.ContainsKey(坐标))
        {
            return false;
        }

        if (Mathf.Abs(坐标.x) > 网格半径 || Mathf.Abs(坐标.y) > 网格半径)
        {
            return false;
        }

        Vector2Int[] 邻居 =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1)
        };

        foreach (Vector2Int 方向 in 邻居)
        {
            Vector2Int 周围 = 坐标 + 方向;

            if (周围 == Vector2Int.zero || 装配.ContainsKey(周围))
            {
                return true;
            }
        }

        return false;
    }

    private 模块行为 创建世界模块(模块实例 模块, Vector2Int 坐标)
    {
        玩家 = 获取玩家对象();
        return 模块工厂.创建(模块 != null ? 模块.定义 : null, this, 模块, 玩家, 坐标, 获取玩家视觉宽度());
    }

    public void 模块被摧毁(模块实例 模块)
    {
        if (模块 == null)
        {
            return;
        }

        if (装配.ContainsKey(模块.格子))
        {
            装配.Remove(模块.格子);
        }

        模块.世界对象 = null;
        模块.行为 = null;
        模块.模块生命 = null;
        刷新();
    }

    public void 移回仓库(模块实例 模块)
    {
        if (模块 == null)
        {
            return;
        }

        if (装配.ContainsKey(模块.格子))
        {
            装配.Remove(模块.格子);
        }

        if (模块.世界对象 != null)
        {
            Destroy(模块.世界对象);
        }

        模块.世界对象 = null;
        模块.行为 = null;
        模块.模块生命 = null;
        模块.格子 = Vector2Int.zero;
        仓库.Add(模块);
        刷新();
    }

    public void 卖出(模块实例 模块)
    {
        if (模块 == null)
        {
            return;
        }

        int 返还 = Mathf.FloorToInt(模块.已投入金币 * 0.5f);

        if (金币 != null)
        {
            金币.添加(返还);
        }

        if (装配.ContainsKey(模块.格子))
        {
            装配.Remove(模块.格子);
        }

        if (模块.世界对象 != null)
        {
            Destroy(模块.世界对象);
        }

        模块.世界对象 = null;
        模块.行为 = null;
        模块.模块生命 = null;
        模块.格子 = Vector2Int.zero;
        刷新();
    }

    public void 打开模块菜单(模块实例 模块, Vector2 屏幕位置)
    {
        if (模块 == null)
        {
            return;
        }

        关闭模块菜单();

        菜单遮罩 = new GameObject("菜单遮罩", typeof(RectTransform), typeof(Image), typeof(Button));
        菜单遮罩.transform.SetParent(画布.transform, false);
        RectTransform 遮罩矩形 = 菜单遮罩.GetComponent<RectTransform>();
        遮罩矩形.anchorMin = Vector2.zero;
        遮罩矩形.anchorMax = Vector2.one;
        遮罩矩形.offsetMin = Vector2.zero;
        遮罩矩形.offsetMax = Vector2.zero;

        Image 遮罩图 = 菜单遮罩.GetComponent<Image>();
        遮罩图.color = new Color(0f, 0f, 0f, 0.01f);
        遮罩图.raycastTarget = true;

        Button 遮罩按钮 = 菜单遮罩.GetComponent<Button>();
        遮罩按钮.transition = Selectable.Transition.None;
        遮罩按钮.onClick.AddListener(关闭模块菜单);

        模块菜单 = new GameObject("模块菜单", typeof(RectTransform), typeof(Image));
        模块菜单.transform.SetParent(画布.transform, false);

        RectTransform 矩形 = 模块菜单.GetComponent<RectTransform>();
        矩形.anchorMin = Vector2.zero;
        矩形.anchorMax = Vector2.zero;
        矩形.pivot = Vector2.zero;
        矩形.sizeDelta = new Vector2(240f, 210f);
        矩形.position = 屏幕位置;

        模块菜单.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.98f);

        创建文字(模块菜单.transform, 获取模块显示名称(模块) + " 等级" + 模块.等级, 20,
            new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(220f, 30f), TextAnchor.MiddleCenter);

        int 最大等级 = 模块.定义 != null && 模块.定义.最大等级 > 0 ? 模块.定义.最大等级 : 1;
        int 升级费用 = 模块.定义 != null ? 模块.定义.获取升级费用(模块.等级) : 0;
        string 升级文字 = 模块.等级 >= 最大等级 ? "已满级" : ("升级 " + 升级费用);

        Button 升级 = 创建按钮(模块菜单.transform, 升级文字, new Vector2(0f, 140f), new Vector2(210f, 40f));
        升级.onClick.AddListener(() =>
        {
            尝试升级(模块);
            关闭模块菜单();
        });

        Button 移回 = 创建按钮(模块菜单.transform, "放回仓库", new Vector2(0f, 90f), new Vector2(210f, 40f));
        移回.onClick.AddListener(() =>
        {
            移回仓库(模块);
            关闭模块菜单();
        });

        Button 卖出按钮 = 创建按钮(模块菜单.transform, "卖出 +" + Mathf.FloorToInt(模块.已投入金币 * 0.5f),
            new Vector2(0f, 40f), new Vector2(210f, 40f));
        卖出按钮.onClick.AddListener(() =>
        {
            卖出(模块);
            关闭模块菜单();
        });
    }

    public void 关闭模块菜单()
    {
        if (模块菜单 != null)
        {
            Destroy(模块菜单);
            模块菜单 = null;
        }

        if (菜单遮罩 != null)
        {
            Destroy(菜单遮罩);
            菜单遮罩 = null;
        }
    }

    public void 尝试移动(模块实例 模块, Vector2Int 新坐标)
    {
        if (模块 == null || !装配.TryGetValue(模块.格子, out 模块实例 当前) || 当前 != 模块)
        {
            return;
        }

        if (新坐标 == 模块.格子 || !可放置移动(新坐标, 模块.格子))
        {
            return;
        }

        Vector2Int 旧坐标 = 模块.格子;
        装配.Remove(旧坐标);
        装配[新坐标] = 模块;
        模块.格子 = 新坐标;

        if (模块.世界对象 != null)
        {
            float 玩家宽度 = 获取玩家视觉宽度();
            float 玩家缩放 = 玩家 != null ? Mathf.Abs(玩家.lossyScale.x) : 1f;

            if (玩家缩放 < 0.0001f)
            {
                玩家缩放 = 1f;
            }

            float 间距 = 玩家宽度 > 0.0001f ? 玩家宽度 / 玩家缩放 : 1f;
            模块.世界对象.transform.localPosition = new Vector3(新坐标.x * 间距, 新坐标.y * 间距, 0f);
        }

        刷新();
    }

    private bool 可放置移动(Vector2Int 坐标, Vector2Int 忽略坐标)
    {
        if (坐标 == Vector2Int.zero || 装配.ContainsKey(坐标))
        {
            return false;
        }

        if (Mathf.Abs(坐标.x) > 网格半径 || Mathf.Abs(坐标.y) > 网格半径)
        {
            return false;
        }

        Vector2Int[] 邻居 =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1)
        };

        foreach (Vector2Int 方向 in 邻居)
        {
            Vector2Int 周围 = 坐标 + 方向;

            if (周围 == 忽略坐标)
            {
                continue;
            }

            if (周围 == Vector2Int.zero || 装配.ContainsKey(周围))
            {
                return true;
            }
        }

        return false;
    }

    private Transform 获取玩家对象()
    {
        if (玩家 != null)
        {
            return 玩家;
        }

        string[] 名字 = { "主角", "核心" };

        foreach (string 名称 in 名字)
        {
            GameObject 对象 = GameObject.Find(名称);

            if (对象 != null)
            {
                玩家 = 对象.transform;
                return 玩家;
            }
        }

        移动 移动脚本 = FindObjectOfType<移动>();

        if (移动脚本 != null)
        {
            玩家 = 移动脚本.transform;
            return 玩家;
        }

        主角生命 生命脚本 = FindObjectOfType<主角生命>();

        if (生命脚本 != null)
        {
            玩家 = 生命脚本.transform;
        }

        return 玩家;
    }

    private float 获取玩家视觉宽度()
    {
        if (玩家 == null)
        {
            return 0f;
        }

        float 宽度 = 0f;

        foreach (SpriteRenderer 渲染 in 玩家.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (渲染 == null || (模块容器 != null && 渲染.transform.IsChildOf(模块容器)))
            {
                continue;
            }

            if (渲染.GetComponentInParent<模块行为>() != null)
            {
                continue;
            }

            宽度 = Mathf.Max(宽度, 渲染.bounds.size.x);
        }

        return 宽度;
    }

    private Transform 获取模块容器()
    {
        if (玩家 == null)
        {
            return null;
        }

        if (模块容器 == null)
        {
            GameObject 容器对象 = new GameObject("模块模块容器");
            容器对象.transform.position = 玩家.position;
            容器对象.transform.localScale = Vector3.one;

            跟随玩家 跟随 = 容器对象.AddComponent<跟随玩家>();
            跟随.目标 = 玩家;
            跟随.偏移 = Vector3.zero;

            模块容器 = 容器对象.transform;
        }

        return 模块容器;
    }

    // ---------------- 界面 ----------------

    private void 创建界面()
    {
        创建事件系统();

        界面 = new GameObject("商店界面", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        画布 = 界面.GetComponent<Canvas>();
        画布.renderMode = RenderMode.ScreenSpaceOverlay;
        画布.sortingOrder = 300;

        CanvasScaler 缩放 = 界面.GetComponent<CanvasScaler>();
        缩放.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        缩放.referenceResolution = new Vector2(1920f, 1080f);
        缩放.matchWidthOrHeight = 0.5f;

        RectTransform 根 = 界面.GetComponent<RectTransform>();
        根.anchorMin = Vector2.zero;
        根.anchorMax = Vector2.one;
        根.offsetMin = Vector2.zero;
        根.offsetMax = Vector2.zero;

        Image 背景 = 界面.AddComponent<Image>();
        背景.color = new Color(0.04f, 0.05f, 0.08f, 0.94f);

        创建文字(界面.transform, "商店", 48, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 60f), TextAnchor.MiddleCenter);
        创建文字(界面.transform, "[B] 关闭", 20, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(300f, 30f), TextAnchor.MiddleCenter);

        金币文字 = 创建文字(界面.transform, "", 28, new Vector2(0f, 1f), new Vector2(170f, -40f), new Vector2(300f, 40f), TextAnchor.MiddleLeft);

        创建左面板();
        创建中面板();
        创建右面板();
        创建退出按钮();

        if (金币文字 != null)
        {
            金币文字.transform.SetAsLastSibling();
        }
    }

    private void 创建退出按钮()
    {
        GameObject 按钮对象 = new GameObject("退出商店", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(界面.transform, false);

        RectTransform 矩形 = 按钮对象.GetComponent<RectTransform>();
        矩形.anchorMin = new Vector2(1f, 1f);
        矩形.anchorMax = new Vector2(1f, 1f);
        矩形.pivot = new Vector2(1f, 1f);
        矩形.anchoredPosition = new Vector2(-30f, -30f);
        矩形.sizeDelta = new Vector2(120f, 50f);

        Image 背景 = 按钮对象.GetComponent<Image>();
        背景.color = new Color(0.7f, 0.2f, 0.2f, 1f);

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 背景;
        按钮.onClick.AddListener(关闭商店);

        Text 文字 = 创建文字(按钮对象.transform, "退出", 24,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 50f), TextAnchor.MiddleCenter);
        文字.color = Color.white;

        按钮对象.transform.SetAsLastSibling();
    }

    private void 创建左面板()
    {
        RectTransform 面板 = 创建面板("购买", 界面.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(20f, 20f), new Vector2(340f, -20f), new Color(0.09f, 0.11f, 0.16f, 0.95f));

        创建文字(面板, "购买", 30, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(280f, 40f), TextAnchor.MiddleCenter);

        模块定义[] 购买定义 = 获取购买定义();

        if (购买定义.Length == 0)
        {
            创建文字(面板, "暂无模块定义", 20, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 40f), TextAnchor.MiddleCenter);
            return;
        }

        创建购买列表(面板);
    }

    private void 创建购买列表(Transform 面板)
    {
        GameObject 滚动对象 = new GameObject("购买滚动", typeof(RectTransform), typeof(ScrollRect));
        滚动对象.transform.SetParent(面板, false);
        RectTransform 滚动矩形 = 滚动对象.GetComponent<RectTransform>();
        滚动矩形.anchorMin = new Vector2(0f, 0f);
        滚动矩形.anchorMax = new Vector2(1f, 1f);
        滚动矩形.offsetMin = new Vector2(14f, 18f);
        滚动矩形.offsetMax = new Vector2(-14f, -110f);

        ScrollRect 滚动组件 = 滚动对象.GetComponent<ScrollRect>();
        滚动组件.horizontal = false;
        滚动组件.vertical = true;
        滚动组件.movementType = ScrollRect.MovementType.Clamped;
        滚动组件.scrollSensitivity = 30f;

        GameObject 视口 = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        视口.transform.SetParent(滚动对象.transform, false);
        RectTransform 视口矩形 = 视口.GetComponent<RectTransform>();
        视口矩形.anchorMin = Vector2.zero;
        视口矩形.anchorMax = Vector2.one;
        视口矩形.offsetMin = Vector2.zero;
        视口矩形.offsetMax = new Vector2(-22f, 0f);
        Image 视口图 = 视口.GetComponent<Image>();
        视口图.color = new Color(0f, 0f, 0f, 0f);
        视口图.raycastTarget = true;

        GameObject 内容 = new GameObject("Content", typeof(RectTransform));
        内容.transform.SetParent(视口.transform, false);
        RectTransform 内容矩形 = 内容.GetComponent<RectTransform>();
        内容矩形.anchorMin = new Vector2(0f, 1f);
        内容矩形.anchorMax = new Vector2(1f, 1f);
        内容矩形.pivot = new Vector2(0.5f, 1f);
        内容矩形.anchoredPosition = Vector2.zero;
        内容矩形.sizeDelta = Vector2.zero;

        VerticalLayoutGroup 布局 = 内容.AddComponent<VerticalLayoutGroup>();
        布局.spacing = 10f;
        布局.childControlHeight = true;
        布局.childControlWidth = true;
        布局.childForceExpandHeight = false;
        布局.childForceExpandWidth = true;

        ContentSizeFitter 适配 = 内容.AddComponent<ContentSizeFitter>();
        适配.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        滚动组件.viewport = 视口矩形;
        滚动组件.content = 内容矩形;

        GameObject 滚动条对象 = new GameObject("滚动条", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        滚动条对象.transform.SetParent(滚动对象.transform, false);
        RectTransform 滚动条矩形 = 滚动条对象.GetComponent<RectTransform>();
        滚动条矩形.anchorMin = new Vector2(1f, 0f);
        滚动条矩形.anchorMax = new Vector2(1f, 1f);
        滚动条矩形.pivot = new Vector2(1f, 0.5f);
        滚动条矩形.sizeDelta = new Vector2(16f, 0f);
        滚动条矩形.anchoredPosition = Vector2.zero;
        滚动条对象.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.22f, 1f);

        GameObject 滑块对象 = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        滑块对象.transform.SetParent(滚动条对象.transform, false);
        RectTransform 滑块矩形 = 滑块对象.GetComponent<RectTransform>();
        滑块矩形.anchorMin = Vector2.zero;
        滑块矩形.anchorMax = Vector2.one;
        滑块矩形.offsetMin = Vector2.zero;
        滑块矩形.offsetMax = Vector2.zero;
        滑块对象.GetComponent<Image>().color = new Color(0.55f, 0.6f, 0.7f, 1f);

        Scrollbar 滚动条 = 滚动条对象.GetComponent<Scrollbar>();
        滚动条.handleRect = 滑块矩形;
        滚动条.targetGraphic = 滑块对象.GetComponent<Image>();
        滚动条.direction = Scrollbar.Direction.BottomToTop;
        滚动组件.verticalScrollbar = 滚动条;
        滚动组件.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        foreach (模块定义 定义 in 获取购买定义())
        {
            if (定义 == null)
            {
                continue;
            }

            创建购买卡片(内容.transform, 定义);
        }
    }

    private void 创建购买卡片(Transform 父对象, 模块定义 定义)
    {
        GameObject 卡片 = new GameObject(定义.显示名称 + "卡片", typeof(RectTransform), typeof(Image));
        卡片.transform.SetParent(父对象, false);
        RectTransform 卡片矩形 = 卡片.GetComponent<RectTransform>();
        卡片矩形.sizeDelta = new Vector2(0f, 250f);
        LayoutElement 布局元素 = 卡片.AddComponent<LayoutElement>();
        布局元素.preferredHeight = 250f;
        布局元素.minHeight = 250f;
        卡片.GetComponent<Image>().color = new Color(0.16f, 0.19f, 0.26f, 1f);

        GameObject 图标 = new GameObject("图标", typeof(RectTransform), typeof(Image));
        图标.transform.SetParent(卡片.transform, false);
        RectTransform 图标矩形 = 图标.GetComponent<RectTransform>();
        图标矩形.anchorMin = new Vector2(0.5f, 1f);
        图标矩形.anchorMax = new Vector2(0.5f, 1f);
        图标矩形.pivot = new Vector2(0.5f, 1f);
        图标矩形.anchoredPosition = new Vector2(0f, -10f);
        图标矩形.sizeDelta = new Vector2(56f, 56f);
        Image 图标图 = 图标.GetComponent<Image>();
        图标图.sprite = 定义.图标;
        图标图.preserveAspect = true;
        图标.SetActive(定义.图标 != null);

        创建文字(卡片.transform, 定义.显示名称, 20, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(230f, 26f), TextAnchor.MiddleCenter);
        创建文字(卡片.transform, "价格 " + 定义.价格, 18, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(230f, 24f), TextAnchor.MiddleCenter);

        Button 按钮 = 创建按钮(卡片.transform, "购买", new Vector2(0f, 30f), new Vector2(190f, 42f));
        模块定义 当前定义 = 定义;
        按钮.onClick.AddListener(() => 购买模块(当前定义));
    }

    private void 创建中面板()
    {
        RectTransform 面板 = 创建面板("装配", 界面.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(360f, 20f), new Vector2(-360f, -20f), new Color(0.07f, 0.09f, 0.13f, 0.92f));

        创建文字(面板, "装配区 (滚轮调整大小)", 24, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600f, 40f), TextAnchor.MiddleCenter);

         GameObject 网格对象 = new GameObject("网格", typeof(RectTransform));
        网格对象.transform.SetParent(面板, false);
        网格根 = 网格对象.GetComponent<RectTransform>();
        网格根.anchorMin = new Vector2(0.5f, 0.5f);
        网格根.anchorMax = new Vector2(0.5f, 0.5f);
        网格根.pivot = new Vector2(0.5f, 0.5f);
        网格根.anchoredPosition = new Vector2(0f, -20f);
        网格根.sizeDelta = new Vector2(680f, 680f);

        装配区滚动 滚动 = 面板.gameObject.AddComponent<装配区滚动>();
        滚动.商店 = this;
    }

    private void 创建右面板()
    {
        RectTransform 面板 = 创建面板("仓库", 界面.transform, new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(-340f, 20f), new Vector2(-20f, -20f), new Color(0.09f, 0.11f, 0.16f, 0.95f));

        创建文字(面板, "仓库", 30, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(280f, 40f), TextAnchor.MiddleCenter);

        GameObject 滚动对象 = new GameObject("仓库滚动", typeof(RectTransform), typeof(ScrollRect));
        滚动对象.transform.SetParent(面板, false);
        RectTransform 滚动矩形 = 滚动对象.GetComponent<RectTransform>();
        滚动矩形.anchorMin = new Vector2(0f, 0f);
        滚动矩形.anchorMax = new Vector2(1f, 1f);
        滚动矩形.offsetMin = new Vector2(16f, 20f);
        滚动矩形.offsetMax = new Vector2(-16f, -120f);

        ScrollRect 滚动组件 = 滚动对象.GetComponent<ScrollRect>();
        滚动组件.horizontal = false;
        滚动组件.vertical = true;
        滚动组件.movementType = ScrollRect.MovementType.Clamped;
        滚动组件.scrollSensitivity = 30f;

        GameObject 视口 = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        视口.transform.SetParent(滚动对象.transform, false);
        RectTransform 视口矩形 = 视口.GetComponent<RectTransform>();
        视口矩形.anchorMin = Vector2.zero;
        视口矩形.anchorMax = Vector2.one;
        视口矩形.offsetMin = Vector2.zero;
        视口矩形.offsetMax = new Vector2(-24f, 0f);
        Image 视口图 = 视口.GetComponent<Image>();
        视口图.color = new Color(0f, 0f, 0f, 0f);
        视口图.raycastTarget = true;

        GameObject 列表 = new GameObject("Content", typeof(RectTransform));
        列表.transform.SetParent(视口.transform, false);
        仓库根 = 列表.GetComponent<RectTransform>();
        仓库根.anchorMin = new Vector2(0f, 1f);
        仓库根.anchorMax = new Vector2(1f, 1f);
        仓库根.pivot = new Vector2(0.5f, 1f);
        仓库根.anchoredPosition = Vector2.zero;
        仓库根.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup 布局 = 列表.AddComponent<VerticalLayoutGroup>();
        布局.spacing = 8f;
        布局.childControlHeight = false;
        布局.childControlWidth = true;
        布局.childForceExpandHeight = false;
        布局.childForceExpandWidth = true;

        ContentSizeFitter 适配 = 列表.AddComponent<ContentSizeFitter>();
        适配.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        滚动组件.viewport = 视口矩形;
        滚动组件.content = 仓库根;

        GameObject 滚动条对象 = new GameObject("滚动条", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        滚动条对象.transform.SetParent(滚动对象.transform, false);
        RectTransform 滚动条矩形 = 滚动条对象.GetComponent<RectTransform>();
        滚动条矩形.anchorMin = new Vector2(1f, 0f);
        滚动条矩形.anchorMax = new Vector2(1f, 1f);
        滚动条矩形.pivot = new Vector2(1f, 0.5f);
        滚动条矩形.sizeDelta = new Vector2(18f, 0f);
        滚动条矩形.anchoredPosition = Vector2.zero;
        滚动条对象.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.22f, 1f);

        GameObject 滑块对象 = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        滑块对象.transform.SetParent(滚动条对象.transform, false);
        RectTransform 滑块矩形 = 滑块对象.GetComponent<RectTransform>();
        滑块矩形.anchorMin = Vector2.zero;
        滑块矩形.anchorMax = Vector2.one;
        滑块矩形.offsetMin = Vector2.zero;
        滑块矩形.offsetMax = Vector2.zero;
        滑块对象.GetComponent<Image>().color = new Color(0.55f, 0.6f, 0.7f, 1f);

        Scrollbar 滚动条 = 滚动条对象.GetComponent<Scrollbar>();
        滚动条.handleRect = 滑块矩形;
        滚动条.targetGraphic = 滑块对象.GetComponent<Image>();
        滚动条.direction = Scrollbar.Direction.BottomToTop;
        滚动条.size = 0.25f;

        滚动组件.verticalScrollbar = 滚动条;
        滚动组件.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
    }

    private void 刷新()
    {
        if (金币 == null)
        {
            金币 = FindObjectOfType<金币系统>();
        }

        if (金币文字 != null)
        {
            金币文字.text = "金币 " + (金币 != null ? 金币.当前金币 : 0);
        }

        重建网格();
        重建仓库();
    }

    private void 重建网格()
    {
        if (网格根 == null)
        {
            return;
        }

        for (int i = 网格根.childCount - 1; i >= 0; i--)
        {
            Destroy(网格根.GetChild(i).gameObject);
        }

        int 边长 = 网格半径 * 2 + 1;
        float 格子 = Mathf.Min(72f, 640f / 边长);
        float 间距 = 2f;

        for (int x = -网格半径; x <= 网格半径; x++)
        {
            for (int y = -网格半径; y <= 网格半径; y++)
            {
                Vector2Int 坐标 = new Vector2Int(x, y);
                GameObject 对象 = new GameObject("格" + x + "," + y, typeof(RectTransform), typeof(Image));
                对象.transform.SetParent(网格根, false);

                RectTransform 矩形 = 对象.GetComponent<RectTransform>();
                矩形.anchorMin = new Vector2(0.5f, 0.5f);
                矩形.anchorMax = new Vector2(0.5f, 0.5f);
                矩形.pivot = new Vector2(0.5f, 0.5f);
                矩形.sizeDelta = new Vector2(格子 - 间距, 格子 - 间距);
                矩形.anchoredPosition = new Vector2(x * 格子, y * 格子);

                Image 背景 = 对象.GetComponent<Image>();
                背景.color = new Color(0.18f, 0.2f, 0.26f, 0.9f);

                if (坐标 == Vector2Int.zero)
                {
                    背景.color = new Color(0.9f, 0.75f, 0.2f, 0.9f);
                    创建格图标(对象.transform, Resources.Load<Sprite>("核心"), 格子 * 0.9f);
                    continue;
                }

                装配格 格 = 对象.AddComponent<装配格>();
                格.商店 = this;
                格.坐标 = 坐标;

                if (装配.TryGetValue(坐标, out 模块实例 模块))
                {
                    背景.color = 等级颜色(模块.等级);
                    Sprite 模块图 = 获取模块图标(模块);
                    创建格图标(对象.transform, 模块图, 格子 * 0.9f);
                    格.模块 = 模块;
                    装配拖拽 拖 = 对象.AddComponent<装配拖拽>();
                    拖.商店 = this;
                    拖.模块 = 模块;
                }
            }
        }
    }

    private void 创建格图标(Transform 父物体, Sprite 图, float 尺寸)
    {
        if (图 == null)
        {
            return;
        }

        GameObject 图标 = new GameObject("图标", typeof(RectTransform), typeof(Image));
        图标.transform.SetParent(父物体, false);
        RectTransform 矩形 = 图标.GetComponent<RectTransform>();
        矩形.anchorMin = Vector2.zero;
        矩形.anchorMax = Vector2.one;
        矩形.offsetMin = new Vector2(4f, 4f);
        矩形.offsetMax = new Vector2(-4f, -4f);
        Image 图片 = 图标.GetComponent<Image>();
        图片.sprite = 图;
        图片.preserveAspect = true;
        图片.raycastTarget = false;
    }

    private Color 等级颜色(int 等级)
    {
        switch (等级)
        {
            case 2: return new Color(0.95f, 0.8f, 0.2f, 0.95f);
            case 3: return new Color(0.2f, 0.55f, 1f, 0.95f);
            case 4: return new Color(0.7f, 0.3f, 0.9f, 0.95f);
            case 5: return new Color(1f, 0.45f, 0.15f, 0.95f);
            default: return new Color(0.45f, 0.45f, 0.5f, 0.95f);
        }
    }

    private void 重建仓库()
    {
        if (仓库根 == null)
        {
            return;
        }

        for (int i = 仓库根.childCount - 1; i >= 0; i--)
        {
            Destroy(仓库根.GetChild(i).gameObject);
        }

        foreach (模块实例 模块 in 仓库)
        {
            GameObject 项 = new GameObject("仓库模块", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            项.transform.SetParent(仓库根, false);
            项.GetComponent<LayoutElement>().preferredHeight = 72f;

            Image 背景 = 项.GetComponent<Image>();
            背景.color = 等级颜色(模块.等级);

            Sprite 仓库图 = 获取模块图标(模块);
            创建格图标(项.transform, 仓库图, 58f);
            string 模块名 = 获取模块显示名称(模块);
            Text 标签 = 创建文字(项.transform, 模块名 + " 等级" + 模块.等级, 20,
                new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(180f, 70f), TextAnchor.MiddleLeft);
            标签.color = new Color(0.1f, 0.1f, 0.1f, 1f);

            仓库拖拽 拖拽 = 项.AddComponent<仓库拖拽>();
            拖拽.商店 = this;
            拖拽.模块 = 模块;
        }
    }

    private RectTransform 创建面板(string 名称, Transform 父, Vector2 锚点最小, Vector2 锚点最大,
        Vector2 偏移最小, Vector2 偏移最大, Color 颜色)
    {
        GameObject 对象 = new GameObject(名称, typeof(RectTransform), typeof(Image));
        对象.transform.SetParent(父, false);
        RectTransform 矩形 = 对象.GetComponent<RectTransform>();
        矩形.anchorMin = 锚点最小;
        矩形.anchorMax = 锚点最大;
        矩形.offsetMin = 偏移最小;
        矩形.offsetMax = 偏移最大;
        对象.GetComponent<Image>().color = 颜色;
        return 矩形;
    }

    private Text 创建文字(Transform 父, string 内容, int 字号, Vector2 锚点, Vector2 位置, Vector2 尺寸, TextAnchor 对齐)
    {
        GameObject 对象 = new GameObject("文字", typeof(RectTransform), typeof(Text));
        对象.transform.SetParent(父, false);
        RectTransform 矩形 = 对象.GetComponent<RectTransform>();
        矩形.anchorMin = 锚点;
        矩形.anchorMax = 锚点;
        矩形.pivot = new Vector2(0.5f, 0.5f);
        矩形.anchoredPosition = 位置;
        矩形.sizeDelta = 尺寸;

        Text 文字 = 对象.GetComponent<Text>();
        文字.font = 字体;
        文字.fontSize = 字号;
        文字.alignment = 对齐;
        文字.color = Color.white;
        文字.raycastTarget = false;
        文字.text = 内容;
        return 文字;
    }

    private Button 创建按钮(Transform 父, string 内容, Vector2 位置, Vector2 尺寸)
    {
        GameObject 对象 = new GameObject("按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        对象.transform.SetParent(父, false);
        RectTransform 矩形 = 对象.GetComponent<RectTransform>();
        矩形.anchorMin = new Vector2(0.5f, 0f);
        矩形.anchorMax = new Vector2(0.5f, 0f);
        矩形.pivot = new Vector2(0.5f, 0.5f);
        矩形.anchoredPosition = 位置;
        矩形.sizeDelta = 尺寸;

        Image 背景 = 对象.GetComponent<Image>();
        背景.color = new Color(0.15f, 0.6f, 0.9f, 1f);

        Button 按钮 = 对象.GetComponent<Button>();
        按钮.targetGraphic = 背景;

        Text 文字 = 创建文字(对象.transform, 内容, 24, new Vector2(0.5f, 0.5f), Vector2.zero, 尺寸, TextAnchor.MiddleCenter);
        文字.color = Color.white;
        return 按钮;
    }

    private void 创建事件系统()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private Font 获取字体()
    {
        Font 结果 = Resources.Load<Font>("中文字体");

        if (结果 != null)
        {
            return 结果;
        }

        try
        {
            结果 = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            结果 = null;
        }

        if (结果 == null)
        {
            try
            {
                结果 = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            catch
            {
                结果 = null;
            }
        }

        return 结果;
    }

    // ---------- 拖拽/滚动辅助类 ----------

    public void 开始拖拽(模块实例 模块, GameObject 源)
    {
        if (拖拽幽灵 != null)
        {
            Destroy(拖拽幽灵);
        }

        拖拽幽灵 = new GameObject("拖拽图标", typeof(RectTransform), typeof(Image));
        拖拽幽灵.transform.SetParent(画布.transform, false);
        RectTransform 矩形 = 拖拽幽灵.GetComponent<RectTransform>();
        矩形.sizeDelta = new Vector2(64f, 64f);

        Image 图片 = 拖拽幽灵.GetComponent<Image>();
        Sprite 拖拽图 = 获取模块图标(模块);
        图片.sprite = 拖拽图;
        图片.preserveAspect = true;
        图片.raycastTarget = false;
    }

    public void 更新拖拽位置(PointerEventData 事件)
    {
        if (拖拽幽灵 != null)
        {
            拖拽幽灵.transform.position = 事件.position;
        }
    }

    public void 结束拖拽(模块实例 模块, PointerEventData 事件)
    {
        if (拖拽幽灵 != null)
        {
            Destroy(拖拽幽灵);
            拖拽幽灵 = null;
        }

        装配格 格 = 查找格子(事件);

        if (格 != null)
        {
            尝试放置(模块, 格.坐标);
        }
    }

    public 装配格 结束拖拽已装配(模块实例 模块, PointerEventData 事件)
    {
        if (拖拽幽灵 != null)
        {
            Destroy(拖拽幽灵);
            拖拽幽灵 = null;
        }

        return 查找格子(事件);
    }

    private 装配格 查找格子(PointerEventData 事件)
    {
        List<RaycastResult> 结果 = new List<RaycastResult>();
        EventSystem.current.RaycastAll(事件, 结果);

        foreach (RaycastResult 命中 in 结果)
        {
            装配格 格 = 命中.gameObject.GetComponentInParent<装配格>();

            if (格 != null)
            {
                return 格;
            }
        }

        return null;
    }
}

/// <summary>装配区格子: 右键升级</summary>
public class 装配格 : MonoBehaviour, IPointerClickHandler
{
    public 商店系统 商店;
    public Vector2Int 坐标;
    public 模块实例 模块;

    public void OnPointerClick(PointerEventData 事件)
    {
        if (事件.button == PointerEventData.InputButton.Right && 模块 != null)
        {
            商店.打开模块菜单(模块, 事件.position);
        }
    }
}

/// <summary>仓库条目拖拽</summary>
public class 仓库拖拽 : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public 商店系统 商店;
    public 模块实例 模块;

    public void OnBeginDrag(PointerEventData 事件)
    {
        商店.开始拖拽(模块, gameObject);
    }

    public void OnDrag(PointerEventData 事件)
    {
        商店.更新拖拽位置(事件);
    }

    public void OnEndDrag(PointerEventData 事件)
    {
        商店.结束拖拽(模块, 事件);
    }
}

/// <summary>已放置模块拖拽调整位置</summary>
public class 装配拖拽 : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public 商店系统 商店;
    public 模块实例 模块;

    public void OnBeginDrag(PointerEventData 事件)
    {
        商店.开始拖拽(模块, gameObject);
    }

    public void OnDrag(PointerEventData 事件)
    {
        商店.更新拖拽位置(事件);
    }

    public void OnEndDrag(PointerEventData 事件)
    {
        装配格 格 = 商店.结束拖拽已装配(模块, 事件);

        if (格 != null)
        {
            商店.尝试移动(模块, 格.坐标);
        }
    }
}

/// <summary>装配区滚轮改网格大小</summary>
public class 装配区滚动 : MonoBehaviour, IScrollHandler
{
    public 商店系统 商店;

    public void OnScroll(PointerEventData 事件)
    {
        if (Mathf.Abs(事件.scrollDelta.y) < 0.01f)
        {
            return;
        }

        商店.调整网格(事件.scrollDelta.y > 0f ? 1 : -1);
    }
}
