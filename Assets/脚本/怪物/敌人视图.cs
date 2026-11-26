using System.Collections;
using UnityEngine;

/// <summary>
/// 中央模拟器使用的轻量敌人视图: 只有 SpriteRenderer, 不挂 Rigidbody2D/Collider2D.
/// </summary>
public class 敌人视图 : MonoBehaviour
{
    public int 编号 { get; private set; }
    public 敌人模拟器 管理器 { get; private set; }

    private SpriteRenderer 渲染;
    private Color 基础颜色 = Color.white;

    public void 初始化(敌人模拟器 新管理器, int 新编号, Sprite 图, Color 颜色, int 排序)
    {
        管理器 = 新管理器;
        编号 = 新编号;

        if (渲染 == null)
        {
            渲染 = GetComponent<SpriteRenderer>();
        }

        if (渲染 == null)
        {
            渲染 = gameObject.AddComponent<SpriteRenderer>();
        }

        渲染.sprite = 图;
        基础颜色 = 颜色;
        渲染.color = 颜色;
        渲染.sortingOrder = 排序;
        渲染.enabled = true;
    }

    public void 设置位置(Vector2 位置)
    {
        transform.position = 位置;
    }

    public void 设置朝向(Vector2 方向)
    {
        if (方向.sqrMagnitude > 0.0001f)
        {
            transform.right = 方向;
        }
    }

    public void 闪烁()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        StopAllCoroutines();
        StartCoroutine(闪烁协程());
    }

    private IEnumerator 闪烁协程()
    {
        if (渲染 == null)
        {
            yield break;
        }

        渲染.color = Color.white;
        yield return new WaitForSeconds(0.06f);
        渲染.color = 基础颜色;
    }

    public void 播放死亡残影()
    {
        if (渲染 == null || 渲染.sprite == null)
        {
            return;
        }

        GameObject 影子 = new GameObject("敌人死亡残影");
        影子.transform.position = transform.position;
        影子.transform.localScale = transform.localScale;

        SpriteRenderer 影子渲染 = 影子.AddComponent<SpriteRenderer>();
        影子渲染.sprite = 渲染.sprite;
        影子渲染.color = Color.white;
        影子渲染.sortingOrder = 渲染.sortingOrder;
        影子.AddComponent<死亡残影>();
    }

    public void 设置显示(bool 显示)
    {
        if (渲染 != null)
        {
            渲染.enabled = 显示;
        }

        gameObject.SetActive(显示);
    }
}
