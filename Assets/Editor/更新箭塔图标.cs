#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一次性把 模块_箭塔.prefab 的 Sprite 换成带黑框灰底的 箭塔.png.
/// </summary>
[InitializeOnLoad]
public static class 更新箭塔图标
{
    private const string 已配置键 = "MySecondGame_箭塔图标_已配置_v1";
    private const string 箭塔路径 = "Assets/实体/模块_箭塔.prefab";

    static 更新箭塔图标()
    {
        EditorApplication.update += 轮询;
    }

    private static void 轮询()
    {
        if (EditorPrefs.GetBool(已配置键, false))
        {
            EditorApplication.update -= 轮询;
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        GameObject 预制体 = AssetDatabase.LoadAssetAtPath<GameObject>(箭塔路径);
        Sprite 图标 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/美术/游戏图标/箭塔.png");

        if (预制体 == null || 图标 == null)
        {
            return;
        }

        SpriteRenderer 渲染 = 预制体.GetComponent<SpriteRenderer>();

        if (渲染 == null)
        {
            return;
        }

        渲染.sprite = 图标;
        EditorUtility.SetDirty(预制体);
        AssetDatabase.SaveAssets();

        EditorPrefs.SetBool(已配置键, true);
        EditorApplication.update -= 轮询;
        Debug.Log("模块_箭塔.prefab 的 Sprite 已换成带黑框灰底的 箭塔.png。");
    }
}
#endif
