#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 创建 模块_金矿.prefab, 绑定到商店, 并把普通小怪击杀金币改为 1.
/// </summary>
[InitializeOnLoad]
public static class 创建金矿预制体
{
    private const string 已配置键 = "MySecondGame_金矿预制体_已配置_v1";
    private const string 金矿路径 = "Assets/实体/模块_金矿.prefab";
    private const string 小怪路径 = "Assets/实体/小怪（普通）.prefab";

    static 创建金矿预制体()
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

        Sprite 图标 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/金币.png");

        if (图标 == null)
        {
            return;
        }

        GameObject 金矿 = new GameObject("模块_金矿");
        SpriteRenderer 渲染 = 金矿.AddComponent<SpriteRenderer>();
        渲染.sprite = 图标;
        渲染.sortingOrder = 4;
        金矿.transform.localScale = Vector3.one * 0.55f;

        BoxCollider2D 碰撞 = 金矿.AddComponent<BoxCollider2D>();
        碰撞.isTrigger = true;
        碰撞.size = Vector2.one;

        模块生命 生命 = 金矿.AddComponent<模块生命>();
        生命.初始化(null, null, 3);

        金矿.AddComponent<模块金矿>();

        GameObject 预制体 = PrefabUtility.SaveAsPrefabAsset(金矿, 金矿路径);
        Object.DestroyImmediate(金矿);

        if (预制体 == null)
        {
            return;
        }

        GameObject 小怪预制体 = AssetDatabase.LoadAssetAtPath<GameObject>(小怪路径);

        if (小怪预制体 != null)
        {
            小怪 敌人 = 小怪预制体.GetComponent<小怪>();

            if (敌人 != null)
            {
                SerializedObject 敌人序列 = new SerializedObject(敌人);
                敌人序列.FindProperty("金币奖励").intValue = 1;
                敌人序列.ApplyModifiedProperties();
                EditorUtility.SetDirty(小怪预制体);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorPrefs.SetBool(已配置键, true);
        EditorApplication.update -= 轮询;
        Debug.Log("模块_金矿.prefab 已创建并绑定商店; 普通小怪击杀金币改为 1。");
    }
}
#endif
