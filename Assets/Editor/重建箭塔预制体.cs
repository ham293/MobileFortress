#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 重建 模块_箭塔.prefab: 根节点是底板(黑框灰底)，子物体「弓」是透明黄弓，
/// 只有子物体旋转/后坐力，根节点保持方块不转.
/// </summary>
[InitializeOnLoad]
public static class 重建箭塔预制体
{
    private const string 已配置键 = "MySecondGame_箭塔预制体_已配置_v3";
    private const string 箭塔路径 = "Assets/实体/模块_箭塔.prefab";
    private const string 箭矢路径 = "Assets/实体/箭矢.prefab";

    static 重建箭塔预制体()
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

        Sprite 底板 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/箭塔底板.png");
        Sprite 弓图 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/箭塔透明.png");
        GameObject 箭矢预制体 = AssetDatabase.LoadAssetAtPath<GameObject>(箭矢路径);

        if (底板 == null || 弓图 == null)
        {
            return;
        }

        GameObject 箭塔 = new GameObject("模块_箭塔");
        SpriteRenderer 根渲染 = 箭塔.AddComponent<SpriteRenderer>();
        根渲染.sprite = 底板;
        根渲染.sortingOrder = 4;
        箭塔.transform.localScale = Vector3.one * 0.55f;

        GameObject 弓 = new GameObject("弓");
        弓.transform.SetParent(箭塔.transform, false);
        弓.transform.localPosition = Vector3.zero;
        弓.transform.localScale = Vector3.one;

        SpriteRenderer 弓渲染 = 弓.AddComponent<SpriteRenderer>();
        弓渲染.sprite = 弓图;
        弓渲染.sortingOrder = 5;

        箭塔.AddComponent<模块箭塔>();

        BoxCollider2D 碰撞 = 箭塔.AddComponent<BoxCollider2D>();
        碰撞.isTrigger = true;
        碰撞.size = Vector2.one;

        模块生命 生命 = 箭塔.AddComponent<模块生命>();
        生命.初始化(null, null, 3);

        GameObject 预制体 = PrefabUtility.SaveAsPrefabAsset(箭塔, 箭塔路径);
        Object.DestroyImmediate(箭塔);

        if (预制体 == null)
        {
            return;
        }

        if (箭矢预制体 != null)
        {
            模块箭塔 塔组件 = 预制体.GetComponent<模块箭塔>();

            if (塔组件 != null)
            {
                SerializedObject 序列 = new SerializedObject(塔组件);
                序列.FindProperty("箭矢模板").objectReferenceValue = 箭矢预制体;
                序列.ApplyModifiedProperties();
            }
        }

        AssetDatabase.SaveAssets();
        EditorPrefs.SetBool(已配置键, true);
        EditorApplication.update -= 轮询;
        Debug.Log("模块_箭塔.prefab 已重建: 底板+子物体弓，只有弓会转向/后坐力。");
    }
}
#endif
