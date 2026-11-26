using UnityEngine;

/// <summary>死亡残影: 敌人被击杀后原地停留一小段时间再消失.</summary>
public class 死亡残影 : MonoBehaviour
{
    [SerializeField] private float 存在时间 = 0.18f;

    private SpriteRenderer 渲染;
    private float 剩余;

    private void Awake()
    {
        渲染 = GetComponent<SpriteRenderer>();
        剩余 = 存在时间;
    }

    private void Update()
    {
        剩余 -= Time.deltaTime;

        if (渲染 != null)
        {
            Color 颜色 = 渲染.color;
            颜色.a = Mathf.Clamp01(剩余 / Mathf.Max(0.01f, 存在时间));
            渲染.color = 颜色;
        }

        if (剩余 <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
