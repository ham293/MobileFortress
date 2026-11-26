#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性创建 Assets/实体/模块_箭塔.prefab 和 Assets/实体/箭矢.prefab,
/// 并把它们互相引用 / 挂到场景 商店系统, 然后保存.
/// </summary>
[InitializeOnLoad]
public static class 创建模块预制体
{
    private const string 已配置键 = "MySecondGame_模块预制体_已配置_v1";
    private const string 箭塔路径 = "Assets/实体/模块_箭塔.prefab";
    private const string 箭矢路径 = "Assets/实体/箭矢.prefab";

    static 创建模块预制体()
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

        bool 成功 = 配置();

        if (!成功)
        {
            return;
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询;
        Debug.Log("模块_箭塔.prefab / 箭矢.prefab 已创建并互相引用。");
    }

    private static bool 配置()
    {
        Sprite 箭塔图 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/箭塔透明.png");

        if (箭塔图 == null)
        {
            return false;
        }

        GameObject 箭塔 = new GameObject("模块_箭塔");
        SpriteRenderer 渲染 = 箭塔.AddComponent<SpriteRenderer>();
        渲染.sprite = 箭塔图;
        渲染.sortingOrder = 4;
        箭塔.transform.localScale = Vector3.one * 0.55f;
        箭塔.AddComponent<模块箭塔>();
        GameObject 箭塔预制体 = PrefabUtility.SaveAsPrefabAsset(箭塔, 箭塔路径);
        Object.DestroyImmediate(箭塔);

        GameObject 箭矢 = new GameObject("箭矢");
        Rigidbody2D 刚体 = 箭矢.AddComponent<Rigidbody2D>();
        刚体.bodyType = RigidbodyType2D.Kinematic;
        刚体.gravityScale = 0f;
        CircleCollider2D 碰撞 = 箭矢.AddComponent<CircleCollider2D>();
        碰撞.isTrigger = true;
        碰撞.radius = 0.08f;
        箭矢.AddComponent<子弹>();
        GameObject 箭矢预制体 = PrefabUtility.SaveAsPrefabAsset(箭矢, 箭矢路径);
        Object.DestroyImmediate(箭矢);

        if (箭塔预制体 == null || 箭矢预制体 == null)
        {
            return false;
        }

        模块箭塔 塔组件 = 箭塔预制体.GetComponent<模块箭塔>();

        if (塔组件 != null)
        {
            SerializedObject 塔序列 = new SerializedObject(塔组件);
            塔序列.FindProperty("箭矢模板").objectReferenceValue = 箭矢预制体;
            塔序列.ApplyModifiedProperties();
        }

        GameObject 商店对象 = GameObject.Find("商店系统");

        if (商店对象 == null)
        {
            商店对象 = new GameObject("商店系统");
        }

        商店系统 商店 = 商店对象.GetComponent<商店系统>();

        if (商店 == null)
        {
            商店 = 商店对象.AddComponent<商店系统>();
        }

        GameObject 场景占位 = GameObject.Find("模块_箭塔");

        if (场景占位 != null && !PrefabUtility.IsPartOfPrefabAsset(场景占位))
        {
            Object.DestroyImmediate(场景占位);
        }

        AssetDatabase.SaveAssets();
        return true;
    }
}
#endif
