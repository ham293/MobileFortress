using UnityEngine;

/// <summary>
/// 大炮模块: 转向最近敌人, 发射带范围伤害的炮弹.
/// 1~5 级: 伤害 +10, 爆炸半径 ×1.5, 射击间隔 -0.15 秒.
/// </summary>
public class 模块大炮 : 模块行为
{
    [Header("基础数值")]
    [SerializeField] private float 基础伤害 = 30f;
    [SerializeField] private float 基础间隔 = 0.6666667f;
    [SerializeField] private float 每级伤害增加 = 10f;
    [SerializeField] private float 每级间隔减少 = 0.15f;
    [SerializeField] private float 基础爆炸半径 = 5f;
    [SerializeField] private float 每级半径倍率 = 1.5f;
    [SerializeField] private float 索敌范围 = 12f;

    [Header("发射")]
    [SerializeField] private GameObject 炮弹模板;
    [SerializeField] private float 炮弹速度 = 10f;
    [SerializeField] private float 炮弹存活时间 = 2f;

    [Header("转向/后坐力")]
    [SerializeField] private float 旋转速度 = 720f;
    [SerializeField] private float 后坐力距离 = 0.12f;
    [SerializeField] private float 后坐力恢复速度 = 4f;

    private int 等级 = 1;
    private float 冷却;
    private float 当前后坐力;
    private Transform 炮管;
    private Vector3 炮管初始位置;
    private Transform 当前目标;
    private int 模拟目标编号 = -1;
    private Vector2 模拟目标位置;
    private float 索敌计时;

    private const float 索敌间隔 = 0.2f;
    private const float 开火角度 = 8f;

    public override int 当前等级 => 等级;
    public float 当前伤害 => 基础伤害 + 每级伤害增加 * (等级 - 1);
    public float 当前间隔 => Mathf.Max(0.15f, 基础间隔 - 每级间隔减少 * (等级 - 1));
    public float 当前爆炸半径 => 基础爆炸半径 * Mathf.Pow(每级半径倍率, 等级 - 1);

    public override void 设置等级(int 新等级)
    {
        等级 = Mathf.Clamp(新等级, 1, 5);
    }

    private void Awake()
    {
        炮管 = transform.Find("炮管");

        if (炮管 == null)
        {
            Debug.LogError("模块大炮: prefab 缺少子物体 炮管。");
            enabled = false;
            return;
        }

        SpriteRenderer 炮管渲染 = 炮管.GetComponent<SpriteRenderer>();

        if (炮管渲染 != null)
        {
            炮管渲染.sprite = Resources.Load<Sprite>("大炮炮管");
            炮管渲染.color = Color.white;
            炮管渲染.sortingOrder = 5;
        }

        炮管初始位置 = 炮管.localPosition;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || 炮管 == null)
        {
            return;
        }

        冷却 -= Time.deltaTime;
        当前后坐力 = Mathf.MoveTowards(当前后坐力, 0f, 后坐力恢复速度 * Time.deltaTime);
        炮管.localPosition = 炮管初始位置 - 炮管.right * 当前后坐力;

        索敌计时 -= Time.deltaTime;

        bool 有目标 = 获取目标位置(out Vector2 目标位置);

        if (!有目标)
        {
            return;
        }

        Vector2 到目标 = 目标位置 - (Vector2)transform.position;

        if (到目标.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector2 瞄准方向 = 到目标.normalized;
        float 目标角度 = Mathf.Atan2(瞄准方向.y, 瞄准方向.x) * Mathf.Rad2Deg;
        Quaternion 目标旋转 = Quaternion.Euler(0f, 0f, 目标角度);
        炮管.rotation = Quaternion.RotateTowards(炮管.rotation, 目标旋转, 旋转速度 * Time.deltaTime);

        float 角度差 = Vector3.Angle(炮管.right, 瞄准方向);

        if (冷却 <= 0f && 角度差 <= 开火角度)
        {
            发射(炮管.right);
        }
    }

    private bool 获取目标位置(out Vector2 位置)
    {
        位置 = Vector2.zero;

        if (敌人模拟器.实例 != null && 敌人模拟器.实例.已启用)
        {
            bool 失效 = 模拟目标编号 < 0
                || !敌人模拟器.实例.是否有效(模拟目标编号)
                || (模拟目标位置 - (Vector2)transform.position).sqrMagnitude > 索敌范围 * 索敌范围 * 2.25f;

            if (失效 || 索敌计时 <= 0f)
            {
                索敌计时 = 索敌间隔;

                if (!敌人模拟器.实例.查询最近(transform.position, 索敌范围, out 模拟目标编号, out 模拟目标位置))
                {
                    模拟目标编号 = -1;
                }
            }

            if (模拟目标编号 < 0)
            {
                return false;
            }

            位置 = 模拟目标位置;
            return true;
        }

        bool 目标失效 = 当前目标 == null
            || !当前目标.gameObject.activeInHierarchy
            || (当前目标.position - transform.position).sqrMagnitude > 索敌范围 * 索敌范围 * 2.25f;

        if (目标失效 || 索敌计时 <= 0f)
        {
            当前目标 = 找最近目标();
            索敌计时 = 索敌间隔;
        }

        if (当前目标 == null)
        {
            return false;
        }

        位置 = 当前目标.position;
        return true;
    }

    private Transform 找最近目标()
    {
        Transform 最近 = null;
        float 最近距离 = 索敌范围 * 索敌范围;

        foreach (敌人行为 敌人 in 敌人行为.全部)
        {
            if (敌人 == null || !敌人.gameObject.activeInHierarchy || 敌人.血量 <= 0f)
            {
                continue;
            }

            float 距离 = ((Vector2)敌人.transform.position - (Vector2)transform.position).sqrMagnitude;

            if (距离 < 最近距离)
            {
                最近距离 = 距离;
                最近 = 敌人.transform;
            }
        }

        return 最近;
    }

    private void 发射(Vector3 方向)
    {
        音频管理.播放音效("射击_炮", 0.75f);
        冷却 = 当前间隔;
        当前后坐力 = 后坐力距离;

        Vector3 炮口位置 = 炮管.position + 方向 * 0.45f;
        特效工具.播放黑烟(炮口位置, 方向);

        if (炮弹模板 == null)
        {
            Debug.LogError("模块大炮: 没有配置 炮弹模板。");
            return;
        }

        GameObject 炮弹对象 = Instantiate(炮弹模板, 炮口位置, Quaternion.identity);
        炮弹 炮 = 炮弹对象.GetComponent<炮弹>();

        if (炮 == null)
        {
            Debug.LogError("模块大炮: 炮弹模板 上没有挂 炮弹 组件。");
            Destroy(炮弹对象);
            return;
        }

        炮.初始化(方向, 炮弹速度, 当前伤害, 当前爆炸半径, 炮弹存活时间);
    }
}
