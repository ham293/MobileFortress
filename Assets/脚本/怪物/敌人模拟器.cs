using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 中央敌人模拟器: 数据存在数组中, 场景里只同步轻量 SpriteRenderer 视图.
/// 不依赖敌人的 Rigidbody2D/Collider2D, 目标几千同屏.
/// </summary>
public class 敌人模拟器 : MonoBehaviour
{
    public static 敌人模拟器 实例 { get; private set; }

    private struct 敌人数据
    {
        public bool 活跃;
        public 怪物定义 定义;
        public Vector2 位置;
        public float 血量;
        public float 最大血量;
        public float 移动速度;
        public float 攻击距离;
        public int 金币奖励;
        public float 攻击计时;
        public Vector2 回弹方向;
        public float 回弹剩余;
        public float 回弹冷却;
        public 敌人视图 视图;
    }

    [Header("开关与容量")]
    [SerializeField] private bool 启用 = true;
    [SerializeField] private int 最大数量 = 3000;
    [SerializeField] private float 视图大小 = 1f;

    [Header("默认数值 (定义未覆盖时)")]
    [SerializeField] private float 默认血量 = 30f;
    [SerializeField] private float 默认速度 = 2f;
    [SerializeField] private float 默认攻击距离 = 0.6f;
    [SerializeField] private float 默认金币奖励 = 1f;
    [SerializeField] private float 攻击间隔 = 2f;

    [Header("软分离")]
    [SerializeField] private float 分离半径 = 0.75f;
    [SerializeField] private float 分离力度 = 1.5f;
    [SerializeField] private float 模块阻挡距离 = 1.25f;

    [Header("接触回弹")]
    [SerializeField] private float 接触回弹速度 = 5f;
    [SerializeField] private float 接触回弹时间 = 0.18f;

    [Header("离相机重置")]
    [SerializeField] private float 离相机最大距离 = 80f;
    [SerializeField] private float 距离检查间隔 = 0.5f;

    [Header("空间网格")]
    [SerializeField] private float 网格间隔 = 0.15f;
    [SerializeField] private float 格子大小 = 1.5f;

    private 敌人数据[] 数据;
    private int 活跃数量;
    private Stack<int> 空闲;
    private Camera cam;
    private 主角生命 玩家生命;
    private Sprite 回退精灵;
    private Color 回退颜色 = Color.white;
    private Vector3 回退缩放 = Vector3.one;
    private float 网格计时;
    private float 距离检查计时;
    private float 玩家刷新计时;

    private readonly Dictionary<Vector2Int, List<int>> 网格 = new Dictionary<Vector2Int, List<int>>();
    private readonly List<int> 查询缓存 = new List<int>(64);
    private readonly Stack<敌人视图> 视图池 = new Stack<敌人视图>();

    public bool 已启用 => 启用 && isActiveAndEnabled;
    public int 当前数量 => 活跃数量;

    public void 设置启用(bool 值)
    {
        启用 = 值;
    }

    private void Awake()
    {
        实例 = this;
        最大数量 = Mathf.Max(1, 最大数量);
        数据 = new 敌人数据[最大数量];
        空闲 = new Stack<int>(最大数量);

        for (int i = 最大数量 - 1; i >= 0; i--)
        {
            空闲.Push(i);
        }

        cam = Camera.main;
        玩家生命 = FindObjectOfType<主角生命>();
        模块阻挡距离 = Mathf.Max(1.2f, 模块阻挡距离);
        接触回弹速度 = Mathf.Max(4f, 接触回弹速度);
        接触回弹时间 = Mathf.Max(0.12f, 接触回弹时间);
    }

    private void OnDestroy()
    {
        if (实例 == this)
        {
            实例 = null;
        }
    }

    public void 设置回退外观(Sprite 图)
    {
        设置回退外观(图, Color.white);
    }

    public void 设置回退外观(Sprite 图, Color 颜色)
    {
        设置回退外观(图, 颜色, Vector3.one);
    }

    public void 设置回退外观(Sprite 图, Color 颜色, Vector3 缩放)
    {
        回退精灵 = 图;
        回退颜色 = 颜色;
        回退缩放 = 缩放;
    }

    public bool 是否有效(int 编号)
    {
        return 编号 >= 0 && 编号 < 数据.Length && 数据[编号].活跃;
    }

    public int 生成(Vector2 位置, 怪物定义 定义, float 血量倍率 = 1f)
    {
        if (!已启用 || 活跃数量 >= 最大数量 || 空闲.Count == 0)
        {
            return -1;
        }

        int 编号 = 空闲.Pop();
        敌人数据 敌人 = new 敌人数据();
        敌人.活跃 = true;
        敌人.定义 = 定义;
        敌人.位置 = 位置;
        敌人.最大血量 = 定义 != null && 定义.最大血量 > 0f ? 定义.最大血量 : 默认血量;
        敌人.最大血量 = Mathf.Max(1f, 敌人.最大血量 * Mathf.Max(0.1f, 血量倍率));
        敌人.血量 = 敌人.最大血量;
        敌人.移动速度 = 定义 != null && 定义.移动速度 > 0f ? 定义.移动速度 : 默认速度;
        敌人.攻击距离 = 定义 != null && 定义.攻击距离 > 0f ? 定义.攻击距离 : 默认攻击距离;
        敌人.金币奖励 = 定义 != null && 定义.金币奖励 >= 0 ? 定义.金币奖励 : Mathf.RoundToInt(默认金币奖励);
        敌人.攻击计时 = 0f;
        敌人.回弹剩余 = 0f;
        敌人.回弹冷却 = 0f;

        Sprite 图 = 定义 != null && 定义.图标 != null ? 定义.图标 : 回退精灵;
        Color 颜色 = 定义 != null && 定义.图标 != null ? 定义.颜色 : 回退颜色;
        Vector3 缩放 = 回退缩放;

        if (定义 != null)
        {
            缩放 = 定义.预制体 != null ? 定义.预制体.transform.localScale : 定义.缩放;
        }

        敌人.视图 = 获取视图(编号, 图, 颜色);
        敌人.视图.设置位置(位置);
        敌人.视图.设置显示(true);
        敌人.视图.transform.localScale = 缩放 * 视图大小;

        数据[编号] = 敌人;
        活跃数量++;
        return 编号;
    }

    private 敌人视图 获取视图(int 编号, Sprite 图, Color 颜色)
    {
        敌人视图 视图 = null;

        while (视图池.Count > 0)
        {
            视图 = 视图池.Pop();

            if (视图 != null)
            {
                break;
            }
        }

        if (视图 == null)
        {
            GameObject 对象 = new GameObject("敌人视图");
            对象.transform.SetParent(transform, false);
            对象.AddComponent<SpriteRenderer>();
            视图 = 对象.AddComponent<敌人视图>();
        }

        视图.初始化(this, 编号, 图, 颜色, 4);
        return 视图;
    }

    private void Update()
    {
        if (!已启用 || Time.timeScale <= 0f)
        {
            return;
        }

        float dt = Time.deltaTime;
        网格计时 += dt;
        距离检查计时 += dt;
        玩家刷新计时 += dt;

        if (玩家刷新计时 >= 0.5f)
        {
            玩家刷新计时 = 0f;

            if (玩家生命 == null)
            {
                玩家生命 = FindObjectOfType<主角生命>();
            }

            if (cam == null)
            {
                cam = Camera.main;
            }
        }

        if (网格计时 >= 网格间隔)
        {
            网格计时 = 0f;
            重建网格();
        }

        Vector2 玩家位置 = 玩家生命 != null ? (Vector2)玩家生命.transform.position : Vector2.zero;
        bool 有玩家 = 玩家生命 != null && !玩家生命.已死亡;

        for (int i = 0; i < 数据.Length; i++)
        {
            if (!数据[i].活跃)
            {
                continue;
            }

            敌人数据 敌人 = 数据[i];

            if (敌人.回弹冷却 > 0f)
            {
                敌人.回弹冷却 -= dt;
            }

            if (敌人.回弹剩余 > 0f)
            {
                敌人.回弹剩余 -= dt;
                敌人.位置 += 敌人.回弹方向 * (接触回弹速度 * dt);
                数据[i] = 敌人;
                数据[i].视图.设置位置(敌人.位置);
                continue;
            }

            Vector2 到玩家 = 玩家位置 - 敌人.位置;
            float 玩家距离 = 到玩家.magnitude;
            Vector2 朝向方向 = 玩家距离 > 0.0001f ? 到玩家 / 玩家距离 : Vector2.right;

            bool 已攻击 = false;

            if (有玩家)
            {
                for (int m = 0; m < 模块生命.全部.Count; m++)
                {
                    模块生命 模块 = 模块生命.全部[m];

                    if (模块 == null || !模块.isActiveAndEnabled)
                    {
                        continue;
                    }

                    float 模块距离 = ((Vector2)模块.transform.position - 敌人.位置).magnitude;

                    if (模块距离 <= Mathf.Max(敌人.攻击距离 + 0.2f, 模块阻挡距离))
                    {
                        敌人.攻击计时 -= dt;

                        if (敌人.攻击计时 <= 0f)
                        {
                            敌人.攻击计时 = 攻击间隔;
                            模块.碰到怪物();

                            if (敌人.回弹冷却 <= 0f)
                            {
                                敌人.回弹冷却 = 0.35f;
                                设置回弹(ref 敌人, 模块.transform.position);
                            }
                        }

                        已攻击 = true;
                        break;
                    }
                }
            }

            if (已攻击)
            {
                数据[i] = 敌人;
                数据[i].视图.设置位置(敌人.位置);
                continue;
            }

            if (!有玩家)
            {
                数据[i] = 敌人;
                continue;
            }

            if (玩家距离 <= 敌人.攻击距离)
            {
                敌人.攻击计时 -= dt;

                if (敌人.攻击计时 <= 0f)
                {
                    敌人.攻击计时 = 攻击间隔;
                    玩家生命.受伤(1f);

                    if (敌人.回弹冷却 <= 0f)
                    {
                        敌人.回弹冷却 = 0.35f;
                        设置回弹(ref 敌人, 玩家位置);
                    }
                }
            }
            else
            {
                Vector2 分离 = 计算分离(i, 敌人.位置);

                if (分离.sqrMagnitude > 0.0001f)
                {
                    Vector2 合力 = 朝向方向 + 分离 * 分离力度;

                    if (合力.sqrMagnitude > 0.0001f)
                    {
                        朝向方向 = 合力.normalized;
                    }
                }

                敌人.位置 += 朝向方向 * (敌人.移动速度 * dt);
                敌人.攻击计时 = 0f;
            }

            if (cam != null && 距离检查计时 >= 距离检查间隔)
            {
                float 视野半径 = cam.orthographicSize * Mathf.Max(1f, cam.aspect);
                float 阈值 = Mathf.Max(离相机最大距离, 视野半径 * 2.5f);

                if (((Vector2)cam.transform.position - 敌人.位置).sqrMagnitude > 阈值 * 阈值)
                {
                    敌人.位置 = 随机相机外位置();
                    敌人.攻击计时 = 0f;
                }
            }

            数据[i] = 敌人;
            数据[i].视图.设置位置(敌人.位置);
            数据[i].视图.设置朝向(朝向方向);
        }

        if (距离检查计时 >= 距离检查间隔)
        {
            距离检查计时 = 0f;
        }
    }

    private void 设置回弹(ref 敌人数据 敌人, Vector3 来源位置)
    {
        Vector2 方向 = 敌人.位置 - (Vector2)来源位置;

        if (方向.sqrMagnitude < 0.0001f)
        {
            方向 = Random.insideUnitCircle.normalized;
        }

        if (方向.sqrMagnitude < 0.0001f)
        {
            方向 = Vector2.right;
        }

        敌人.回弹方向 = 方向.normalized;
        敌人.回弹剩余 = 接触回弹时间;
    }

    private Vector2 计算分离(int 编号, Vector2 位置)
    {
        if (分离半径 <= 0f)
        {
            return Vector2.zero;
        }

        收集附近(位置, 查询缓存);
        Vector2 推 = Vector2.zero;

        for (int i = 0; i < 查询缓存.Count; i++)
        {
            int 其他编号 = 查询缓存[i];

            if (其他编号 == 编号 || !数据[其他编号].活跃)
            {
                continue;
            }

            Vector2 差 = 位置 - 数据[其他编号].位置;
            float 距离 = 差.magnitude;

            if (距离 < 0.0001f)
            {
                推 += Random.insideUnitCircle.normalized * 0.5f;
            }
            else if (距离 < 分离半径)
            {
                推 += 差 / 距离 * (1f - 距离 / 分离半径);
            }
        }

        return Vector2.ClampMagnitude(推, 1f);
    }

    private void 重建网格()
    {
        foreach (List<int> 列表 in 网格.Values)
        {
            列表.Clear();
        }

        for (int i = 0; i < 数据.Length; i++)
        {
            if (!数据[i].活跃)
            {
                continue;
            }

            Vector2Int 格子 = 坐标转格子(数据[i].位置);

            if (!网格.TryGetValue(格子, out List<int> 列表))
            {
                列表 = new List<int>(8);
                网格[格子] = 列表;
            }

            列表.Add(i);
        }
    }

    private void 收集附近(Vector2 位置, List<int> 结果)
    {
        结果.Clear();
        Vector2Int 中心 = 坐标转格子(位置);
        float 半径 = 分离半径;

        int 格数 = Mathf.Max(1, Mathf.CeilToInt(半径 / Mathf.Max(0.1f, 格子大小)));

        for (int x = -格数; x <= 格数; x++)
        {
            for (int y = -格数; y <= 格数; y++)
            {
                if (网格.TryGetValue(new Vector2Int(中心.x + x, 中心.y + y), out List<int> 列表))
                {
                    结果.AddRange(列表);
                }
            }
        }
    }

    private Vector2Int 坐标转格子(Vector2 位置)
    {
        return new Vector2Int(
            Mathf.FloorToInt(位置.x / 格子大小),
            Mathf.FloorToInt(位置.y / 格子大小));
    }

    public bool 查询最近(Vector2 位置, float 范围, out int 编号, out Vector2 目标位置)
    {
        编号 = -1;
        目标位置 = Vector2.zero;

        if (范围 <= 0f)
        {
            return false;
        }

        Vector2Int 中心 = 坐标转格子(位置);
        int 格数 = Mathf.Max(1, Mathf.CeilToInt(范围 / Mathf.Max(0.1f, 格子大小)));
        float 最近距离 = 范围 * 范围;

        for (int x = -格数; x <= 格数; x++)
        {
            for (int y = -格数; y <= 格数; y++)
            {
                if (!网格.TryGetValue(new Vector2Int(中心.x + x, 中心.y + y), out List<int> 列表))
                {
                    continue;
                }

                for (int j = 0; j < 列表.Count; j++)
                {
                    int 候选 = 列表[j];

                    if (!数据[候选].活跃)
                    {
                        continue;
                    }

                    float 距离 = (数据[候选].位置 - 位置).sqrMagnitude;

                    if (距离 < 最近距离)
                    {
                        最近距离 = 距离;
                        编号 = 候选;
                        目标位置 = 数据[候选].位置;
                    }
                }
            }
        }

        return 编号 >= 0;
    }

    public void 查询范围(Vector2 位置, float 半径, List<int> 结果)
    {
        结果.Clear();

        if (半径 <= 0f)
        {
            return;
        }

        if (网格.Count == 0)
        {
            float 半径平方 = 半径 * 半径;

            for (int i = 0; i < 数据.Length; i++)
            {
                if (数据[i].活跃 && (数据[i].位置 - 位置).sqrMagnitude <= 半径平方)
                {
                    结果.Add(i);
                }
            }

            return;
        }

        Vector2Int 中心 = 坐标转格子(位置);
        int 格数 = Mathf.Max(1, Mathf.CeilToInt(半径 / Mathf.Max(0.1f, 格子大小)));
        float 半径平方2 = 半径 * 半径;

        for (int x = -格数; x <= 格数; x++)
        {
            for (int y = -格数; y <= 格数; y++)
            {
                if (!网格.TryGetValue(new Vector2Int(中心.x + x, 中心.y + y), out List<int> 列表))
                {
                    continue;
                }

                for (int j = 0; j < 列表.Count; j++)
                {
                    int 候选 = 列表[j];

                    if (数据[候选].活跃 && (数据[候选].位置 - 位置).sqrMagnitude <= 半径平方2)
                    {
                        结果.Add(候选);
                    }
                }
            }
        }
    }

    public int 查询线段命中(Vector2 起点, Vector2 终点, float 半径, HashSet<int> 排除, out Vector2 命中位置)
    {
        命中位置 = Vector2.zero;
        int 最近编号 = -1;
        float 最近进度 = float.MaxValue;

        float 最小X = Mathf.Min(起点.x, 终点.x) - 半径;
        float 最大X = Mathf.Max(起点.x, 终点.x) + 半径;
        float 最小Y = Mathf.Min(起点.y, 终点.y) - 半径;
        float 最大Y = Mathf.Max(起点.y, 终点.y) + 半径;

        Vector2Int 最小格 = 坐标转格子(new Vector2(最小X, 最小Y));
        Vector2Int 最大格 = 坐标转格子(new Vector2(最大X, 最大Y));

        for (int x = 最小格.x; x <= 最大格.x; x++)
        {
            for (int y = 最小格.y; y <= 最大格.y; y++)
            {
                if (!网格.TryGetValue(new Vector2Int(x, y), out List<int> 列表))
                {
                    continue;
                }

                for (int j = 0; j < 列表.Count; j++)
                {
                    int 候选 = 列表[j];

                    if (!数据[候选].活跃 || (排除 != null && 排除.Contains(候选)))
                    {
                        continue;
                    }

                    Vector2 点 = 数据[候选].位置;
                    Vector2 线段 = 终点 - 起点;
                    float 长度平方 = 线段.sqrMagnitude;
                    float 进度 = 长度平方 > 0.0001f
                        ? Mathf.Clamp01(Vector2.Dot(点 - 起点, 线段) / 长度平方)
                        : 0f;
                    Vector2 投影 = 起点 + 线段 * 进度;

                    if ((点 - 投影).sqrMagnitude <= 半径 * 半径 && 进度 < 最近进度)
                    {
                        最近进度 = 进度;
                        最近编号 = 候选;
                        命中位置 = 点;
                    }
                }
            }
        }

        return 最近编号;
    }

    public void 受击(int 编号, float 伤害, Vector2 方向)
    {
        if (!是否有效(编号))
        {
            return;
        }

        敌人数据 敌人 = 数据[编号];
        敌人.血量 -= 伤害;

        if (敌人.血量 > 0f)
        {
            敌人.位置 += (方向.sqrMagnitude > 0.0001f ? 方向.normalized : Vector2.right) * 0.12f;
            敌人.视图.闪烁();
            数据[编号] = 敌人;

            特效工具.播放爆发(
                敌人.位置,
                new Color(1f, 0.9f, 0.4f, 1f),
                6,
                2.5f,
                0.15f,
                0.1f,
                6);
            return;
        }

        if (金币系统.实例 != null)
        {
            金币系统.实例.添加(敌人.金币奖励);
        }

        敌人行为.记录击杀();
        敌人.视图.播放死亡残影();
        音频管理.播放音效("死亡", 0.5f);

        特效工具.播放爆发(
            敌人.位置,
            new Color(1f, 0.25f, 0.2f, 1f),
            12,
            3.5f,
            0.3f,
            0.14f,
            6);

        回收视图(敌人.视图);
        敌人.活跃 = false;
        敌人.视图 = null;
        数据[编号] = 敌人;
        活跃数量--;
        空闲.Push(编号);
    }

    private void 回收视图(敌人视图 视图)
    {
        if (视图 == null)
        {
            return;
        }

        视图.设置显示(false);

        if (视图池.Count < 最大数量)
        {
            视图池.Push(视图);
        }
        else
        {
            Destroy(视图.gameObject);
        }
    }

    private Vector2 随机相机外位置()
    {
        if (cam == null)
        {
            return Random.insideUnitCircle * 10f;
        }

        float 半高 = cam.orthographicSize;
        float 半宽 = 半高 * Mathf.Max(1f, cam.aspect);
        Vector2 中心 = cam.transform.position;

        switch (Random.Range(0, 4))
        {
            case 0:
                return new Vector2(中心.x - 半宽 - 1.5f, 中心.y + Random.Range(-半高, 半高));
            case 1:
                return new Vector2(中心.x + 半宽 + 1.5f, 中心.y + Random.Range(-半高, 半高));
            case 2:
                return new Vector2(中心.x + Random.Range(-半宽, 半宽), 中心.y - 半高 - 1.5f);
            default:
                return new Vector2(中心.x + Random.Range(-半宽, 半宽), 中心.y + 半高 + 1.5f);
        }
    }
}
