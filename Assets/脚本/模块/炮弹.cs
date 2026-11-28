using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 大炮炮弹: 直线飞行, 命中/到期后爆炸, 对范围内敌人造成伤害.
/// 同时支持旧小怪（Physics2D）和中央模拟器（空间网格）.
/// </summary>
public class 炮弹 : MonoBehaviour
{
    [SerializeField] private float 默认伤害 = 30f;
    [SerializeField] private float 默认爆炸半径 = 1.5f;
    [SerializeField] private float 默认速度 = 10f;
    [SerializeField] private float 默认存活时间 = 2f;

    private Vector2 方向 = Vector2.right;
    private float 速度;
    private float 伤害;
    private float 爆炸半径;
    private float 剩余时间;
    private bool 已爆炸;
    private Rigidbody2D 刚体;
    private Vector2 上一帧位置;

    private readonly List<int> 模拟目标 = new List<int>(32);
    private TrailRenderer 拖尾;

    public void 初始化(Vector2 飞行方向, float 飞行速度, float 新伤害, float 新半径, float 存活时间)
    {
        方向 = 飞行方向.sqrMagnitude > 0.0001f ? 飞行方向.normalized : Vector2.right;
        速度 = 飞行速度 > 0f ? 飞行速度 : 默认速度;
        伤害 = 新伤害 > 0f ? 新伤害 : 默认伤害;
        爆炸半径 = 新半径 > 0f ? 新半径 : 默认爆炸半径;
        剩余时间 = 存活时间 > 0f ? 存活时间 : 默认存活时间;
        已爆炸 = false;
        上一帧位置 = transform.position;

        if (刚体 == null)
        {
            刚体 = GetComponent<Rigidbody2D>();
        }

        if (刚体 == null)
        {
            刚体 = gameObject.AddComponent<Rigidbody2D>();
        }

        刚体.gravityScale = 0f;
        刚体.bodyType = RigidbodyType2D.Kinematic;
        刚体.velocity = 方向 * 速度;
        transform.right = 方向;
        启用拖尾();
    }

    private void 启用拖尾()
    {
        if (拖尾 == null)
        {
            拖尾 = GetComponent<TrailRenderer>();

            if (拖尾 == null)
            {
                拖尾 = gameObject.AddComponent<TrailRenderer>();
            }
        }

        拖尾.time = 0.22f;
        拖尾.startWidth = 0.16f;
        拖尾.endWidth = 0f;
        拖尾.numCapVertices = 2;
        拖尾.material = new Material(Shader.Find("Sprites/Default"));
        拖尾.startColor = Color.black;
        拖尾.endColor = new Color(0f, 0f, 0f, 0f);
        拖尾.sortingOrder = 30;
        拖尾.alignment = LineAlignment.View;
        拖尾.Clear();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || 已爆炸)
        {
            return;
        }

        剩余时间 -= Time.deltaTime;

        if (剩余时间 <= 0f)
        {
            爆炸();
            return;
        }

        检查接触();
    }

    private void 检查接触()
    {
        if (敌人模拟器.实例 != null && 敌人模拟器.实例.已启用)
        {
            敌人模拟器.实例.查询范围(transform.position, 0.45f, 模拟目标);

            if (模拟目标.Count > 0)
            {
                爆炸();
            }
        }
        else
        {
            Collider2D[] 命中 = Physics2D.OverlapCircleAll(transform.position, 0.45f);

            foreach (Collider2D 碰撞 in 命中)
            {
                if (碰撞 != null && 碰撞.GetComponentInParent<敌人行为>() != null)
                {
                    爆炸();
                    return;
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (已爆炸)
        {
            return;
        }

        if (敌人模拟器.实例 != null && 敌人模拟器.实例.已启用)
        {
            Vector2 当前位置 = transform.position;
            int 编号 = 敌人模拟器.实例.查询线段命中(上一帧位置, 当前位置, 0.3f, null, out Vector2 命中位置);

            if (编号 >= 0)
            {
                transform.position = 命中位置;
                爆炸();
                return;
            }

            上一帧位置 = 当前位置;
        }

        刚体.velocity = 方向 * 速度;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (已爆炸 || other == null)
        {
            return;
        }

        if (other.GetComponentInParent<敌人行为>() != null)
        {
            爆炸();
        }
    }

    private void 爆炸()
    {
        音频管理.播放音效("爆炸", 0.85f);
        if (已爆炸)
        {
            return;
        }

        已爆炸 = true;
        Vector2 位置 = transform.position;

        if (敌人模拟器.实例 != null && 敌人模拟器.实例.已启用)
        {
            敌人模拟器.实例.查询范围(位置, 爆炸半径, 模拟目标);

            for (int i = 0; i < 模拟目标.Count; i++)
            {
                敌人模拟器.实例.受击(模拟目标[i], 伤害, 方向);
            }
        }
        else
        {
            Collider2D[] 命中 = Physics2D.OverlapCircleAll(位置, 爆炸半径);
            HashSet<敌人行为> 已伤害 = new HashSet<敌人行为>();

            foreach (Collider2D 碰撞 in 命中)
            {
                敌人行为 敌人 = 碰撞 != null ? 碰撞.GetComponentInParent<敌人行为>() : null;

                if (敌人 != null && 已伤害.Add(敌人))
                {
                    敌人.受击(伤害, 方向);
                }
            }
        }

        GameObject 环对象 = new GameObject("爆炸范围");
        环对象.transform.position = 位置;
        SpriteRenderer 环渲染 = 环对象.AddComponent<SpriteRenderer>();
        环渲染.sprite = Resources.Load<Sprite>("爆炸环");
        环渲染.color = Color.white;
        环渲染.sortingOrder = 21;
        环对象.AddComponent<爆炸环>().初始化(爆炸半径, Color.white);

        特效工具.播放爆发(
            位置,
            new Color(1f, 0.55f, 0.15f, 1f),
            24,
            5f,
            0.35f,
            0.22f,
            20);

        Destroy(gameObject);
    }
}
