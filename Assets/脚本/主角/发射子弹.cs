using UnityEngine;

/// <summary>
/// 发射子弹: 按攻击键, 朝鼠标光标方向生成子弹 (子弹预制体上需要挂「子弹」脚本).
/// 子弹粒子使用 prefab 里自己调好的 ParticleSystem; 枪口额外生成一次粒子爆发.
/// </summary>
public class 发射子弹 : MonoBehaviour
{
    [Header("引用")]
    [SerializeField, Tooltip("子弹模板: 把做好的子弹预制体/场景里的子弹对象拖进来 (可以是未激活的)")]
    private GameObject 子弹模板;

    [SerializeField, Tooltip("枪口位置: 从这里生成子弹; 留空则从主角位置生成")]
    private Transform 枪口;

    [SerializeField, Tooltip("用于把鼠标屏幕坐标转世界坐标; 留空自动用 Camera.main")]
    private Camera 世界相机;

    [Header("操作")]
    [SerializeField, Tooltip("攻击键 (KeyCode.Mouse0 = 鼠标左键)")]
    private KeyCode 攻击键 = KeyCode.Mouse0;

    [SerializeField, Tooltip("勾选 = 按住连续发射; 不勾 = 每次点击发一发")]
    private bool 按住连发 = false;

    [SerializeField, Tooltip("两次发射的最小间隔 (秒)")]
    private float 射击间隔 = 0.2f;

    [Header("子弹参数")]
    [SerializeField, Tooltip("子弹飞行速度 (单位/秒)")]
    private float 子弹速度 = 15f;

    [SerializeField, Tooltip("子弹存活时间 (秒), 到时间自动消失")]
    private float 存活时间 = 3f;

    [SerializeField, Tooltip("生成点沿发射方向偏移的距离, 避免和主角碰撞体重叠")]
    private float 发射偏移 = 0.3f;

    [SerializeField, Tooltip("子弹攻击力, 命中敌人时扣除的血量")]
    private float 子弹攻击力 = 10f;

    [SerializeField, Tooltip("生成时忽略子弹与发射者 (主角) 的碰撞, 避免子弹把主角挤开 (后坐力)")]
    private bool 忽略发射者碰撞 = true;

    [Header("枪口粒子")]
    [SerializeField, Tooltip("发射时在枪口生成一次粒子爆发")]
    private bool 启用枪口粒子 = true;

    [SerializeField, Tooltip("一次爆发的粒子数量")]
    private int 粒子数量 = 10;

    [SerializeField, Tooltip("粒子颜色")]
    private Color 粒子颜色 = new Color(1f, 0.75f, 0.35f, 1f);

    [SerializeField, Tooltip("粒子向外扩散速度")]
    private float 粒子速度 = 1.2f;

    [SerializeField, Tooltip("粒子存活时间 (秒)")]
    private float 粒子存活 = 0.18f;

    [SerializeField, Tooltip("粒子初始大小")]
    private float 粒子大小 = 0.08f;

    [SerializeField, Tooltip("粒子在 Sorting Order 上的层级")]
    private int 粒子层级 = 5;

    private float 冷却剩余;

    private static Material 粒子材质;

    // =====================================================
    // 先声明被调用的方法, 再声明调用它们的方法
    // =====================================================

    private void 更新冷却()
    {
        冷却剩余 = Mathf.Max(0f, 冷却剩余 - Time.deltaTime);
    }

    private bool 攻击键按下()
    {
        return 按住连发 ? Input.GetKey(攻击键) : Input.GetKeyDown(攻击键);
    }

    private Camera 获取世界相机()
    {
        return 世界相机 != null ? 世界相机 : Camera.main;
    }

    private Vector2 计算发射方向(Vector2 起点)
    {
        Camera cam = 获取世界相机();

        if (cam == null)
        {
            Debug.LogWarning("发射子弹: 找不到相机, 无法计算鼠标方向.", this);
            return transform.right;
        }

        Vector3 鼠标世界 = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 方向 = (Vector2)鼠标世界 - 起点;

        if (方向.sqrMagnitude < 0.0001f)
        {
            return transform.right;
        }

        return 方向.normalized;
    }

    private void 忽略与自身碰撞(GameObject 实例)
    {
        if (!忽略发射者碰撞)
        {
            return;
        }

        Collider2D[] 子弹碰撞体 = 实例.GetComponentsInChildren<Collider2D>();
        Collider2D[] 自身碰撞体 = GetComponentsInChildren<Collider2D>();

        foreach (Collider2D 子弹碰撞 in 子弹碰撞体)
        {
            foreach (Collider2D 自身碰撞 in 自身碰撞体)
            {
                if (子弹碰撞 != null && 自身碰撞 != null)
                {
                    Physics2D.IgnoreCollision(子弹碰撞, 自身碰撞, true);
                }
            }
        }
    }

    private static Material 创建无光材质(ref Material 缓存)
    {
        if (缓存 != null)
        {
            return 缓存;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        }

        if (shader != null)
        {
            缓存 = new Material(shader);
        }

        return 缓存;
    }

    private void 播放子弹自带粒子(GameObject 实例)
    {
        ParticleSystem[] 粒子列表 = 实例.GetComponentsInChildren<ParticleSystem>(true);
        Material mat = 创建无光材质(ref 粒子材质);

        foreach (ParticleSystem 粒子 in 粒子列表)
        {
            ParticleSystemRenderer 渲染 = 粒子.GetComponent<ParticleSystemRenderer>();

            if (渲染 != null)
            {
                渲染.sortingOrder = Mathf.Max(渲染.sortingOrder, 2);

                if (mat != null)
                {
                    渲染.material = mat;
                }
            }

            粒子.Clear();
            粒子.Play();
        }
    }

    private void 生成枪口粒子(Vector2 位置)
    {
        if (!启用枪口粒子)
        {
            return;
        }

        GameObject 粒子对象 = new GameObject("枪口粒子");
        粒子对象.transform.position = 位置;

        ParticleSystem 粒子 = 粒子对象.AddComponent<ParticleSystem>();
        粒子.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule 主 = 粒子.main;
        主.loop = false;
        主.playOnAwake = false;
        主.duration = 0.2f;
        主.startLifetime = 粒子存活;
        主.startSpeed = 0.2f;
        主.startSize = 粒子大小;
        主.startColor = 粒子颜色;
        主.simulationSpace = ParticleSystemSimulationSpace.World;
        主.maxParticles = Mathf.Max(8, 粒子数量 * 2);

        ParticleSystem.EmissionModule 发射 = 粒子.emission;
        发射.enabled = true;
        发射.rateOverTime = 0f;
        发射.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Max(1, 粒子数量))
        });

        ParticleSystem.ShapeModule 形状 = 粒子.shape;
        形状.enabled = true;
        形状.shapeType = ParticleSystemShapeType.Circle;
        形状.radius = 0.02f;

        ParticleSystem.VelocityOverLifetimeModule 速度 = 粒子.velocityOverLifetime;
        速度.enabled = true;
        速度.space = ParticleSystemSimulationSpace.Local;
        速度.radial = new ParticleSystem.MinMaxCurve(粒子速度);

        ParticleSystem.ColorOverLifetimeModule 颜色 = 粒子.colorOverLifetime;
        颜色.enabled = true;
        Gradient 粒子渐变 = new Gradient();
        粒子渐变.SetKeys(
            new[]
            {
                new GradientColorKey(粒子颜色, 0f),
                new GradientColorKey(粒子颜色, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        颜色.color = new ParticleSystem.MinMaxGradient(粒子渐变);

        ParticleSystemRenderer 渲染 = 粒子对象.GetComponent<ParticleSystemRenderer>();
        渲染.renderMode = ParticleSystemRenderMode.Billboard;
        渲染.sortingOrder = 粒子层级;

        Material mat = 创建无光材质(ref 粒子材质);

        if (mat != null)
        {
            渲染.material = mat;
        }

        粒子.Play();
        Destroy(粒子对象, 粒子存活 + 0.5f);
    }

    private void 生成子弹(Vector2 起点, Vector2 方向)
    {
        Vector3 生成位置 = 起点 + 方向 * 发射偏移;
        GameObject 实例 = Instantiate(子弹模板, 生成位置, Quaternion.identity);
        实例.SetActive(true);
        忽略与自身碰撞(实例);
        播放子弹自带粒子(实例);

        子弹 子弹脚本 = 实例.GetComponent<子弹>();

        if (子弹脚本 != null)
        {
            子弹脚本.初始化(方向, 子弹速度, 存活时间, 子弹攻击力);
        }
        else
        {
            Debug.LogWarning("发射子弹: 子弹模板上没有挂「子弹」脚本, 子弹不会移动.", 实例);
        }
    }

    private void 发射()
    {
        音频管理.播放音效("射击_箭", 0.35f);
        Vector2 起点 = 枪口 != null ? (Vector2)枪口.position : (Vector2)transform.position;
        Vector2 方向 = 计算发射方向(起点);

        生成枪口粒子(起点 + 方向 * 发射偏移);
        生成子弹(起点, 方向);
    }

    private void 尝试发射()
    {
        if (!攻击键按下() || 冷却剩余 > 0f)
        {
            return;
        }

        if (子弹模板 == null)
        {
            Debug.LogWarning("发射子弹: 还没有设置「子弹模板」.", this);
            return;
        }

        冷却剩余 = Mathf.Max(0.01f, 射击间隔);
        发射();
    }

    // ---------- Unity 回调 ----------

    private void Update()
    {
        更新冷却();
        尝试发射();
    }

    private void OnValidate()
    {
        射击间隔 = Mathf.Max(0.01f, 射击间隔);
        子弹速度 = Mathf.Max(0f, 子弹速度);
        存活时间 = Mathf.Max(0.01f, 存活时间);
        发射偏移 = Mathf.Max(0f, 发射偏移);
    }
}
