using UnityEngine;

/// <summary>
/// 通用特效工具: 在指定位置播放一次粒子爆发 (死亡、受击、枪口等).
/// </summary>
public static class 特效工具
{
    private static Material 爆发材质;
    private static float 下次允许时间;

    /// <summary>播放一次向外扩散的粒子爆发</summary>
    public static void 播放爆发(
        Vector3 位置,
        Color 颜色,
        int 数量 = 12,
        float 速度 = 3f,
        float 存活 = 0.3f,
        float 大小 = 0.12f,
        int 排序层级 = 5)
    {
        if (Time.unscaledTime < 下次允许时间)
        {
            return;
        }

        下次允许时间 = Time.unscaledTime + 0.06f;

        if (敌人行为.全部.Count > 150)
        {
            数量 = Mathf.Min(数量, 4);
        }

        GameObject 粒子对象 = new GameObject("粒子爆发");
        粒子对象.transform.position = 位置;

        ParticleSystem 粒子 = 粒子对象.AddComponent<ParticleSystem>();
        粒子.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule 主 = 粒子.main;
        主.loop = false;
        主.playOnAwake = false;
        主.duration = 0.2f;
        主.startLifetime = 存活;
        主.startSpeed = 0.5f;
        主.startSize = 大小;
        主.startColor = 颜色;
        主.simulationSpace = ParticleSystemSimulationSpace.World;
        主.maxParticles = Mathf.Max(8, 数量 * 2);

        ParticleSystem.EmissionModule 发射 = 粒子.emission;
        发射.enabled = true;
        发射.rateOverTime = 0f;
        发射.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Max(1, 数量))
        });

        ParticleSystem.ShapeModule 形状 = 粒子.shape;
        形状.enabled = true;
        形状.shapeType = ParticleSystemShapeType.Circle;
        形状.radius = 0.05f;

        ParticleSystem.VelocityOverLifetimeModule 速度模块 = 粒子.velocityOverLifetime;
        速度模块.enabled = true;
        速度模块.space = ParticleSystemSimulationSpace.Local;
        速度模块.radial = new ParticleSystem.MinMaxCurve(速度);

        ParticleSystem.ColorOverLifetimeModule 颜色模块 = 粒子.colorOverLifetime;
        颜色模块.enabled = true;
        Gradient 渐变 = new Gradient();
        渐变.SetKeys(
            new[]
            {
                new GradientColorKey(颜色, 0f),
                new GradientColorKey(颜色, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        颜色模块.color = new ParticleSystem.MinMaxGradient(渐变);

        ParticleSystemRenderer 渲染 = 粒子对象.GetComponent<ParticleSystemRenderer>();
        渲染.renderMode = ParticleSystemRenderMode.Billboard;
        渲染.sortingOrder = 排序层级;

        Material 材质 = 获取材质();

        if (材质 != null)
        {
            渲染.material = 材质;
        }

        粒子.Play();
        Object.Destroy(粒子对象, 存活 + 0.5f);
    }

    /// <summary>炮口黑烟: 短促向前的深灰粒子</summary>
    public static void 播放黑烟(Vector3 位置, Vector2 方向)
    {
        GameObject 粒子对象 = new GameObject("炮口黑烟");
        粒子对象.transform.position = 位置;

        if (方向.sqrMagnitude > 0.0001f)
        {
            粒子对象.transform.right = 方向.normalized;
        }

        ParticleSystem 粒子 = 粒子对象.AddComponent<ParticleSystem>();
        粒子.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule 主 = 粒子.main;
        主.loop = false;
        主.playOnAwake = false;
        主.duration = 0.2f;
        主.startLifetime = 0.38f;
        主.startSpeed = 1.1f;
        主.startSize = 0.18f;
        主.startColor = new Color(0.14f, 0.14f, 0.14f, 0.75f);
        主.simulationSpace = ParticleSystemSimulationSpace.World;
        主.maxParticles = 30;

        ParticleSystem.EmissionModule 发射 = 粒子.emission;
        发射.enabled = true;
        发射.rateOverTime = 0f;
        发射.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)8)
        });

        ParticleSystem.ShapeModule 形状 = 粒子.shape;
        形状.enabled = true;
        形状.shapeType = ParticleSystemShapeType.Cone;
        形状.angle = 28f;
        形状.radius = 0.05f;

        ParticleSystemRenderer 渲染 = 粒子对象.GetComponent<ParticleSystemRenderer>();
        渲染.renderMode = ParticleSystemRenderMode.Billboard;
        渲染.sortingOrder = 20;

        Material 材质 = 获取材质();

        if (材质 != null)
        {
            渲染.material = 材质;
        }

        粒子.Play();
        Object.Destroy(粒子对象, 0.8f);
    }

    private static Material 获取材质()
    {
        if (爆发材质 != null)
        {
            return 爆发材质;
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
            爆发材质 = new Material(shader);
        }

        return 爆发材质;
    }
}
