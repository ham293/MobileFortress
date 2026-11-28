using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 游戏流程: 开始界面 (点击 START 开始) + 屏幕正上方计时器 (从 0 开始, 显示到毫秒).
/// 挂在场景里任意空物体上; 开始前暂停游戏并禁用玩家操作/刷怪.
/// </summary>
public class 游戏流程 : MonoBehaviour
{
    private bool 已开始;
    private double 开始时间;
    private GameObject 开始界面;
    private Text 计时文字;
    private 主角生命 主角生命;
    private Transform 画布根;
    private GameObject 结束界面;
    private bool 已结束;

    [SerializeField, Tooltip("通关时间(秒); 1200 = 20分钟")]
    private float 通关时间 = 1200f;

    [SerializeField, Tooltip("每局开始/重新开始时的初始金币")]
    private int 初始金币 = 100;

    private 移动[] 移动组件;
    private 冲刺[] 冲刺组件;
    private 发射子弹[] 发射组件;
    private 刷怪器[] 刷怪组件;

    private Font 字体;
    private Button[] 倍速按钮;
    private Image[] 倍速按钮图;

    private void Awake()
    {
        字体 = 获取字体();
        敌人行为.重置统计();
        主角生命 = FindObjectOfType<主角生命>();

        移动组件 = FindObjectsOfType<移动>();
        冲刺组件 = FindObjectsOfType<冲刺>();
        发射组件 = FindObjectsOfType<发射子弹>();
        刷怪组件 = FindObjectsOfType<刷怪器>();

        禁用玩家操作();
        Time.timeScale = 0f;

        创建界面();
        音频管理.播放音乐("BGM_开始", 0.28f);
    }

    private void Start()
    {
        金币系统 金币 = FindObjectOfType<金币系统>();

        if (金币 == null)
        {
            GameObject 金币对象 = new GameObject("金币系统");
            金币 = 金币对象.AddComponent<金币系统>();
        }

        金币.设置初始金币(初始金币 > 0 ? 初始金币 : 100);

        if (FindObjectOfType<金币显示>() == null)
        {
            new GameObject("金币HUD").AddComponent<金币显示>();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void 禁用玩家操作()
    {
        foreach (移动 组件 in 移动组件)
        {
            if (组件 != null)
            {
                组件.enabled = false;
            }
        }

        foreach (冲刺 组件 in 冲刺组件)
        {
            if (组件 != null)
            {
                组件.enabled = false;
            }
        }

        foreach (发射子弹 组件 in 发射组件)
        {
            if (组件 != null)
            {
                组件.enabled = false;
            }
        }

        foreach (刷怪器 组件 in 刷怪组件)
        {
            if (组件 != null)
            {
                组件.enabled = false;
            }
        }
    }

    private void 启用玩家操作()
    {
        foreach (移动 组件 in 移动组件)
        {
            if (组件 != null)
            {
                组件.enabled = true;
            }
        }

        foreach (冲刺 组件 in 冲刺组件)
        {
            if (组件 != null)
            {
                组件.enabled = true;
            }
        }

        foreach (发射子弹 组件 in 发射组件)
        {
            if (组件 != null)
            {
                组件.enabled = true;
            }
        }

        foreach (刷怪器 组件 in 刷怪组件)
        {
            if (组件 != null)
            {
                组件.enabled = true;
            }
        }
    }

    private void 开始游戏()
    {
        if (已开始)
        {
            return;
        }

        已开始 = true;
        开始时间 = Time.timeAsDouble;
        音频管理.播放音效("点击", 0.6f);
        敌人行为.重置统计();
        游戏速度.应用到运行中();

        启用玩家操作();
        音频管理.播放音乐("BGM_战斗", 0.32f);

        if (开始界面 != null)
        {
            开始界面.SetActive(false);
        }

        if (计时文字 != null)
        {
            计时文字.gameObject.SetActive(true);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            退出游戏();
            return;
        }

        if (已开始 && !已结束)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) 设置倍速(1f);
            if (Input.GetKeyDown(KeyCode.Alpha2)) 设置倍速(2f);
            if (Input.GetKeyDown(KeyCode.Alpha3)) 设置倍速(3f);
            if (Input.GetKeyDown(KeyCode.Alpha4)) 设置倍速(4f);
            if (Input.GetKeyDown(KeyCode.Alpha5)) 设置倍速(5f);
        }

        if (!已开始 || 计时文字 == null)
        {
            return;
        }

        if (主角生命 != null && 主角生命.已死亡)
        {
            if (!已结束)
            {
                已结束 = true;
                计时文字.color = new Color(1f, 0.35f, 0.35f, 1f);
                显示结束界面();
            }

            return;
        }

        double 秒数 = Time.timeAsDouble - 开始时间;

        if (秒数 < 0)
        {
            秒数 = 0;
        }

        if (秒数 >= 通关时间)
        {
            已结束 = true;
            计时文字.text = 格式化时间(通关时间);
            计时文字.color = new Color(1f, 0.85f, 0.3f, 1f);
            显示通关界面();
            return;
        }

        计时文字.text = 格式化时间(秒数);
    }

    private string 格式化时间(double 秒数)
    {
        int 分钟 = (int)(秒数 / 60.0);
        double 剩余秒 = 秒数 - 分钟 * 60.0;
        int 秒 = (int)剩余秒;
        int 毫秒 = (int)((剩余秒 - 秒) * 1000.0);
        return string.Format("{0:00}:{1:00}.{2:000}", 分钟, 秒, 毫秒);
    }

    private void 创建界面()
    {
        创建事件系统();

        GameObject 画布对象 = new GameObject("游戏流程UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas 画布 = 画布对象.GetComponent<Canvas>();
        画布.renderMode = RenderMode.ScreenSpaceOverlay;
        画布.sortingOrder = 200;

        CanvasScaler 缩放 = 画布对象.GetComponent<CanvasScaler>();
        缩放.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        缩放.referenceResolution = new Vector2(1920f, 1080f);
        缩放.matchWidthOrHeight = 0.5f;
        画布根 = 画布对象.transform;

        创建开始界面(画布对象.transform);
        创建计时器(画布对象.transform);
        创建倍速条(画布对象.transform);
    }

    private void 显示通关界面()
    {
        Time.timeScale = 0f;
        音频管理.停止音乐();
        音频管理.播放音效("通关", 0.85f);
        禁用玩家操作();

        if (画布根 == null)
        {
            return;
        }

        结束界面 = new GameObject("通关界面", typeof(RectTransform), typeof(Image));
        结束界面.transform.SetParent(画布根, false);

        RectTransform 面板矩形 = 结束界面.GetComponent<RectTransform>();
        面板矩形.anchorMin = Vector2.zero;
        面板矩形.anchorMax = Vector2.one;
        面板矩形.offsetMin = Vector2.zero;
        面板矩形.offsetMax = Vector2.zero;

        Image 面板 = 结束界面.GetComponent<Image>();
        面板.color = new Color(0f, 0f, 0f, 0.86f);
        面板.raycastTarget = true;

        Text 标题 = 创建文字("通关标题", 结束界面.transform, "成功通关", 56,
            TextAnchor.MiddleCenter, new Vector2(0f, 230f), new Vector2(900f, 90f));
        标题.color = new Color(1f, 0.85f, 0.3f, 1f);

        创建文字("存活时间", 结束界面.transform, "存活时间：" + 格式化时间(通关时间), 30,
            TextAnchor.MiddleCenter, new Vector2(0f, 135f), new Vector2(800f, 45f));

        创建文字("击杀统计", 结束界面.transform, "击杀怪物：" + 敌人行为.总击杀, 30,
            TextAnchor.MiddleCenter, new Vector2(0f, 85f), new Vector2(800f, 45f));

        int 最高等级 = 0;
        string 模块文本 = "无";
        商店系统 商店 = FindObjectOfType<商店系统>();

        if (商店 != null)
        {
            商店.获取模块统计(out _, out _, out 最高等级, out _);
            模块文本 = 商店.获取模块统计文本();
        }

        创建文字("模块统计", 结束界面.transform,
            "拥有模块：" + 模块文本, 30,
            TextAnchor.MiddleCenter, new Vector2(0f, 35f), new Vector2(950f, 45f));

        创建文字("最高等级", 结束界面.transform, "模块最高等级：" + 最高等级, 28,
            TextAnchor.MiddleCenter, new Vector2(0f, -10f), new Vector2(800f, 45f));

        int 获得金币 = 金币系统.实例 != null ? 金币系统.实例.累计获得 : 0;
        创建文字("金币统计", 结束界面.transform, "获得金币：" + 获得金币, 30,
            TextAnchor.MiddleCenter, new Vector2(0f, -60f), new Vector2(800f, 45f));

        GameObject 按钮对象 = new GameObject("再来一局按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(结束界面.transform, false);

        RectTransform 按钮矩形 = 按钮对象.GetComponent<RectTransform>();
        按钮矩形.anchorMin = new Vector2(0.5f, 0.5f);
        按钮矩形.anchorMax = new Vector2(0.5f, 0.5f);
        按钮矩形.pivot = new Vector2(0.5f, 0.5f);
        按钮矩形.anchoredPosition = new Vector2(0f, -170f);
        按钮矩形.sizeDelta = new Vector2(320f, 90f);

        Image 按钮背景 = 按钮对象.GetComponent<Image>();
        按钮背景.color = new Color(0.2f, 0.65f, 0.35f, 1f);

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 按钮背景;
        按钮.onClick.AddListener(重新开始);

        Text 按钮文字 = 创建文字("按钮文字", 按钮对象.transform, "再来一局", 36,
            TextAnchor.MiddleCenter, Vector2.zero, new Vector2(320f, 90f));
        按钮文字.color = Color.white;
    }

    private void 显示结束界面()
    {
        Time.timeScale = 0f;
        音频管理.停止音乐();
        音频管理.播放音效("失败", 0.85f);

        if (画布根 == null)
        {
            return;
        }

        结束界面 = new GameObject("结束界面", typeof(RectTransform), typeof(Image));
        结束界面.transform.SetParent(画布根, false);

        RectTransform 面板矩形 = 结束界面.GetComponent<RectTransform>();
        面板矩形.anchorMin = Vector2.zero;
        面板矩形.anchorMax = Vector2.one;
        面板矩形.offsetMin = Vector2.zero;
        面板矩形.offsetMax = Vector2.zero;

        Image 面板 = 结束界面.GetComponent<Image>();
        面板.color = new Color(0f, 0f, 0f, 0.82f);
        面板.raycastTarget = true;

        Text 标题 = 创建文字("结束标题", 结束界面.transform, "游戏结束", 56,
            TextAnchor.MiddleCenter, new Vector2(0f, 100f), new Vector2(800f, 90f));
        标题.color = new Color(1f, 0.35f, 0.35f, 1f);

        GameObject 按钮对象 = new GameObject("重新开始按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(结束界面.transform, false);

        RectTransform 按钮矩形 = 按钮对象.GetComponent<RectTransform>();
        按钮矩形.anchorMin = new Vector2(0.5f, 0.5f);
        按钮矩形.anchorMax = new Vector2(0.5f, 0.5f);
        按钮矩形.pivot = new Vector2(0.5f, 0.5f);
        按钮矩形.anchoredPosition = new Vector2(0f, -20f);
        按钮矩形.sizeDelta = new Vector2(320f, 90f);

        Image 按钮背景 = 按钮对象.GetComponent<Image>();
        按钮背景.color = new Color(0.15f, 0.6f, 0.9f, 1f);

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 按钮背景;
        按钮.onClick.AddListener(重新开始);

        Text 按钮文字 = 创建文字("按钮文字", 按钮对象.transform, "重新开始", 36,
            TextAnchor.MiddleCenter, Vector2.zero, new Vector2(320f, 90f));
        按钮文字.color = Color.white;

        创建退出按钮(结束界面.transform, -130f);
    }

    private void 退出游戏()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void 创建退出按钮(Transform 父物体, float 纵坐标)
    {
        GameObject 按钮对象 = new GameObject("退出按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(父物体, false);

        RectTransform 按钮矩形 = 按钮对象.GetComponent<RectTransform>();
        按钮矩形.anchorMin = new Vector2(0.5f, 0.5f);
        按钮矩形.anchorMax = new Vector2(0.5f, 0.5f);
        按钮矩形.pivot = new Vector2(0.5f, 0.5f);
        按钮矩形.anchoredPosition = new Vector2(0f, 纵坐标);
        按钮矩形.sizeDelta = new Vector2(220f, 60f);

        Image 按钮背景 = 按钮对象.GetComponent<Image>();
        按钮背景.color = new Color(0.25f, 0.28f, 0.35f, 1f);

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 按钮背景;
        按钮.onClick.AddListener(退出游戏);

        Text 按钮文字 = 创建文字("按钮文字", 按钮对象.transform, "退出游戏", 26,
            TextAnchor.MiddleCenter, Vector2.zero, new Vector2(220f, 60f));
        按钮文字.color = Color.white;
    }

    private void 重新开始()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void 创建开始界面(Transform 父物体)
    {
        开始界面 = new GameObject("开始界面", typeof(RectTransform), typeof(Image));
        开始界面.transform.SetParent(父物体, false);

        RectTransform 面板矩形 = 开始界面.GetComponent<RectTransform>();
        面板矩形.anchorMin = Vector2.zero;
        面板矩形.anchorMax = Vector2.one;
        面板矩形.offsetMin = Vector2.zero;
        面板矩形.offsetMax = Vector2.zero;

        Image 面板 = 开始界面.GetComponent<Image>();
        面板.color = new Color(0f, 0f, 0f, 0.78f);
        面板.raycastTarget = true;

        Text 游戏标题 = 创建文字("游戏标题", 开始界面.transform, "移动堡垒", 64,
            TextAnchor.MiddleCenter, new Vector2(0f, 200f), new Vector2(900f, 100f));
        游戏标题.color = new Color(1f, 0.82f, 0.3f, 1f);

        Text 标题 = 创建文字("标题", 开始界面.transform, "点击开始", 48,
            TextAnchor.MiddleCenter, new Vector2(0f, 80f), new Vector2(800f, 80f));
        标题.color = Color.white;

        GameObject 按钮对象 = new GameObject("开始按钮", typeof(RectTransform), typeof(Image), typeof(Button));
        按钮对象.transform.SetParent(开始界面.transform, false);

        RectTransform 按钮矩形 = 按钮对象.GetComponent<RectTransform>();
        按钮矩形.anchorMin = new Vector2(0.5f, 0.5f);
        按钮矩形.anchorMax = new Vector2(0.5f, 0.5f);
        按钮矩形.pivot = new Vector2(0.5f, 0.5f);
        按钮矩形.anchoredPosition = new Vector2(0f, -20f);
        按钮矩形.sizeDelta = new Vector2(320f, 90f);

        Image 按钮背景 = 按钮对象.GetComponent<Image>();
        按钮背景.color = new Color(0.15f, 0.6f, 0.9f, 1f);

        Button 按钮 = 按钮对象.GetComponent<Button>();
        按钮.targetGraphic = 按钮背景;
        按钮.onClick.AddListener(开始游戏);

        Text 按钮文字 = 创建文字("按钮文字", 按钮对象.transform, "开始游戏", 36,
            TextAnchor.MiddleCenter, Vector2.zero, new Vector2(320f, 90f));
        按钮文字.color = Color.white;

        创建退出按钮(开始界面.transform, -120f);
    }

    private void 创建倍速条(Transform 父物体)
    {
        float[] 倍速 = { 1f, 2f, 3f, 4f, 5f };
        string[] 标签 = { "1x", "2x", "3x", "4x", "5x" };
        倍速按钮 = new Button[倍速.Length];
        倍速按钮图 = new Image[倍速.Length];

        GameObject 根 = new GameObject("倍速条", typeof(RectTransform));
        根.transform.SetParent(父物体, false);
        RectTransform 根矩形 = 根.GetComponent<RectTransform>();
        根矩形.anchorMin = new Vector2(0f, 1f);
        根矩形.anchorMax = new Vector2(0f, 1f);
        根矩形.pivot = new Vector2(0f, 1f);
        根矩形.anchoredPosition = new Vector2(20f, -16f);
        根矩形.sizeDelta = new Vector2(380f, 40f);

        for (int i = 0; i < 倍速.Length; i++)
        {
             GameObject 按钮对象 = new GameObject("倍速" + 标签[i], typeof(RectTransform), typeof(Image), typeof(Button));
            按钮对象.transform.SetParent(根.transform, false);
            RectTransform 矩形 = 按钮对象.GetComponent<RectTransform>();
            矩形.anchorMin = new Vector2(0f, 1f);
            矩形.anchorMax = new Vector2(0f, 1f);
            矩形.pivot = new Vector2(0f, 1f);
            矩形.anchoredPosition = new Vector2(i * 72f, 0f);
            矩形.sizeDelta = new Vector2(64f, 36f);

            Image 图 = 按钮对象.GetComponent<Image>();
            图.color = new Color(0.12f, 0.16f, 0.22f, 0.92f);
            Button 按钮 = 按钮对象.GetComponent<Button>();
            按钮.targetGraphic = 图;
            float 当前 = 倍速[i];
            按钮.onClick.AddListener(() => 设置倍速(当前));

            Text 文字 = 创建文字("文字", 按钮对象.transform, 标签[i], 20,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(64f, 36f));
            文字.color = Color.white;

            倍速按钮[i] = 按钮;
            倍速按钮图[i] = 图;
        }

        根.transform.SetAsFirstSibling();

        刷新倍速按钮();
    }

    private void 设置倍速(float 倍速)
    {
        游戏速度.设置(倍速);
        刷新倍速按钮();
    }

    private void 刷新倍速按钮()
    {
        if (倍速按钮图 == null)
        {
            return;
        }

        float[] 倍速 = { 1f, 2f, 3f, 4f, 5f };

        for (int i = 0; i < 倍速按钮图.Length; i++)
        {
            if (倍速按钮图[i] == null)
            {
                continue;
            }

            bool 选中 = Mathf.Approximately(游戏速度.当前倍速, 倍速[i]);
            倍速按钮图[i].color = 选中
                ? new Color(1f, 0.68f, 0.18f, 1f)
                : new Color(0.12f, 0.16f, 0.22f, 0.92f);
        }
    }

    private void 创建计时器(Transform 父物体)
    {
        GameObject 计时对象 = new GameObject("计时器", typeof(RectTransform), typeof(Text));
        计时对象.transform.SetParent(父物体, false);

        RectTransform 矩形 = 计时对象.GetComponent<RectTransform>();
        矩形.anchorMin = new Vector2(0.5f, 1f);
        矩形.anchorMax = new Vector2(0.5f, 1f);
        矩形.pivot = new Vector2(0.5f, 1f);
        矩形.anchoredPosition = new Vector2(0f, -16f);
        矩形.sizeDelta = new Vector2(600f, 60f);

        计时文字 = 计时对象.GetComponent<Text>();
        计时文字.font = 字体;
        计时文字.fontSize = 36;
        计时文字.alignment = TextAnchor.MiddleCenter;
        计时文字.color = Color.white;
        计时文字.raycastTarget = false;
        计时文字.text = "00:00.000";
        计时对象.SetActive(false);
    }

    private Text 创建文字(string 名称, Transform 父物体, string 内容, int 字号,
        TextAnchor 对齐, Vector2 位置, Vector2 尺寸)
    {
        GameObject 对象 = new GameObject(名称, typeof(RectTransform), typeof(Text));
        对象.transform.SetParent(父物体, false);

        RectTransform 矩形 = 对象.GetComponent<RectTransform>();
        矩形.anchorMin = new Vector2(0.5f, 0.5f);
        矩形.anchorMax = new Vector2(0.5f, 0.5f);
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
        Font 字体资产 = Resources.Load<Font>("中文字体");

        if (字体资产 != null)
        {
            return 字体资产;
        }

        try
        {
            字体资产 = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            字体资产 = null;
        }

        if (字体资产 == null)
        {
            try
            {
                字体资产 = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            catch
            {
                字体资产 = null;
            }
        }

        return 字体资产;
    }
}
