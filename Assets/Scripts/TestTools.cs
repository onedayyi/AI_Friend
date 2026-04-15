using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 测试工具 - 用于各种测试功能
/// </summary>
public class TestTools : MonoBehaviour
{
    [Header("=== 掉落物刷新设置 ===")]
    public bool autoSpawnOnStart = false;           // 是否在启动时自动生成
    public float spawnInterval = 5f;                // 自动生成间隔（秒）
    public bool enableAutoSpawn = false;            // 是否启用自动生成

    [Header("刷新范围")]
    public Vector3 spawnAreaMin = new Vector3(-5, 0, -5);  // 最小坐标
    public Vector3 spawnAreaMax = new Vector3(15, 2, 15);   // 最大坐标
    public bool showSpawnAreaGizmo = true;                  // 显示生成区域Gizmo
    public Color spawnAreaColor = Color.green;               // 区域颜色

    [Header("掉落物配置")]
    public ItemManagerSO itemManager;               // 物品管理器
    public List<ItemDataSO> customItems = new List<ItemDataSO>();  // 自定义物品列表
    public int minSpawnCount = 1;                   // 每次生成最小数量
    public int maxSpawnCount = 5;                   // 每次生成最大数量
    public int minItemCount = 1;                    // 单个物品最小数量
    public int maxItemCount = 3;                    // 单个物品最大数量

    [Header("掉落物预制体")]
    public GameObject pickupItemPrefab;              // PickupItem预制体

    [Header("调试")]
    public bool logDebugInfo = true;                 // 是否输出调试信息

    // 存储生成的掉落物
    private List<GameObject> spawnedItems = new List<GameObject>();

    void Start()
    {
        if (autoSpawnOnStart)
        {
            SpawnRandomItems();
        }

        if (enableAutoSpawn)
        {
            InvokeRepeating("SpawnRandomItems", spawnInterval, spawnInterval);
        }
    }

    /// <summary>
    /// 生成随机数量的掉落物
    /// </summary>
    [ContextMenu("生成随机掉落物")]
    public void SpawnRandomItems()
    {
        int spawnCount = Random.Range(minSpawnCount, maxSpawnCount + 1);
        SpawnItems(spawnCount);
    }

    /// <summary>
    /// 生成指定数量的掉落物
    /// </summary>
    [ContextMenu("生成1个掉落物")]
    public void SpawnOneItem() => SpawnItems(1);

    [ContextMenu("生成3个掉落物")]
    public void SpawnThreeItems() => SpawnItems(3);

    [ContextMenu("生成5个掉落物")]
    public void SpawnFiveItems() => SpawnItems(5);

    /// <summary>
    /// 生成指定数量的掉落物
    /// </summary>
    public void SpawnItems(int count)
    {
        if (pickupItemPrefab == null)
        {
            Debug.LogError("[TestTools] 未设置 pickupItemPrefab！");
            return;
        }

        if (itemManager == null && customItems.Count == 0)
        {
            Debug.LogWarning("[TestTools] 没有设置任何物品源！");
            return;
        }

        int successCount = 0;

        for (int i = 0; i < count; i++)
        {
            if (TrySpawnSingleItem())
                successCount++;
        }

        if (logDebugInfo)
            Debug.Log($"[TestTools] 生成了 {successCount}/{count} 个掉落物");
    }

    /// <summary>
    /// 尝试生成单个掉落物
    /// </summary>
    bool TrySpawnSingleItem()
    {
        // 获取随机物品
        ItemDataSO item = GetRandomItem();
        if (item == null) return false;

        // 获取随机位置
        Vector3 spawnPos = GetRandomPosition();

        // 生成掉落物
        GameObject itemObj = Instantiate(pickupItemPrefab, spawnPos, Quaternion.identity);

        // 设置物品数据
        PickupItem pickup = itemObj.GetComponent<PickupItem>();
        if (pickup == null)
        {
            pickup = itemObj.AddComponent<PickupItem>();
        }

        int itemCount = Random.Range(minItemCount, maxItemCount + 1);
        pickup.SetItemData(item, itemCount);

        // 记录生成的物体
        spawnedItems.Add(itemObj);

        return true;
    }

    /// <summary>
    /// 获取随机物品
    /// </summary>
    ItemDataSO GetRandomItem()
    {
        // 优先使用自定义列表
        if (customItems.Count > 0)
        {
            return customItems[Random.Range(0, customItems.Count)];
        }

        // 使用ItemManager
        if (itemManager != null)
        {
            return itemManager.GetRandomItem();
        }

        return null;
    }

    /// <summary>
    /// 获取随机位置
    /// </summary>
    Vector3 GetRandomPosition()
    {
        float x = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
        float y = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
        float z = Random.Range(spawnAreaMin.z, spawnAreaMax.z);

        // 可选：射线检测地面，确保物品在地面上
        if (Physics.Raycast(new Vector3(x, spawnAreaMax.y + 1, z), Vector3.down, out RaycastHit hit, 10f))
        {
            y = hit.point.y + 0.5f;
        }

        return new Vector3(x, y, z);
    }

    /// <summary>
    /// 清除所有生成的掉落物
    /// </summary>
    [ContextMenu("清除所有掉落物")]
    public void ClearAllItems()
    {
        foreach (var item in spawnedItems)
        {
            if (item != null)
                Destroy(item);
        }
        spawnedItems.Clear();

        // 也清除场景中所有Tag为DroppedItem的物体
        GameObject[] allItems = GameObject.FindGameObjectsWithTag("DroppedItem");
        foreach (var item in allItems)
        {
            Destroy(item);
        }

        if (logDebugInfo)
            Debug.Log($"[TestTools] 清除了所有掉落物");
    }

    /// <summary>
    /// 刷新掉落物（先清除再生成）
    /// </summary>
    [ContextMenu("刷新掉落物")]
    public void RefreshItems()
    {
        ClearAllItems();
        SpawnRandomItems();
    }

    /// <summary>
    /// 生成指定类型的物品
    /// </summary>
    public void SpawnSpecificItem(ItemDataSO item, int count = 1, Vector3? position = null)
    {
        if (item == null) return;

        Vector3 spawnPos = position ?? GetRandomPosition();
        GameObject itemObj = Instantiate(pickupItemPrefab, spawnPos, Quaternion.identity);

        PickupItem pickup = itemObj.GetComponent<PickupItem>();
        if (pickup == null) pickup = itemObj.AddComponent<PickupItem>();

        pickup.SetItemData(item, count);
        spawnedItems.Add(itemObj);

        if (logDebugInfo)
            Debug.Log($"[TestTools] 生成指定物品: {item.itemName} x{count}");
    }

    /// <summary>
    /// 在AI周围生成物品
    /// </summary>
    public void SpawnItemNearAI(AIMovement ai, ItemDataSO item, int count = 1, float distance = 1.5f)
    {
        if (ai == null) return;

        Vector3 aiPos = ai.GetCurrentWorldPosition();
        Vector3 offset = new Vector3(Random.Range(-distance, distance), 0, Random.Range(-distance, distance));
        Vector3 spawnPos = aiPos + offset;

        SpawnSpecificItem(item, count, spawnPos);
    }

    void OnDrawGizmosSelected()
    {
        if (!showSpawnAreaGizmo) return;

        Gizmos.color = spawnAreaColor;
        Vector3 center = (spawnAreaMin + spawnAreaMax) / 2;
        Vector3 size = spawnAreaMax - spawnAreaMin;
        Gizmos.DrawWireCube(center, size);
    }

    // ========== 按钮方法（方便调试） ==========

    /// <summary>
    /// 生成一堆石头
    /// </summary>
    [ContextMenu("生成一堆石头")]
    public void SpawnStonePile()
    {
        for (int i = 0; i < 10; i++)
        {
            ItemDataSO stone = itemManager?.GetItemByName("石头");
            if (stone != null)
                SpawnSpecificItem(stone, Random.Range(1, 5));
        }
    }

    /// <summary>
    /// 生成一堆武器
    /// </summary>
    [ContextMenu("生成一堆武器")]
    public void SpawnWeaponPile()
    {
        var weapons = itemManager?.GetAllWeapons();
        if (weapons != null && weapons.Count > 0)
        {
            foreach (var weapon in weapons)
            {
                SpawnSpecificItem(weapon, 1);
            }
        }
    }
}

#if UNITY_EDITOR
/// <summary>
/// 编辑器扩展 - 在Inspector中添加按钮
/// </summary>
[CustomEditor(typeof(TestTools))]
public class TestToolsEditor : Editor
{
    private TestTools testTools;

    void OnEnable()
    {
        testTools = (TestTools)target;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("=== 快捷操作 ===", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("生成随机物品", GUILayout.Height(30)))
        {
            testTools.SpawnRandomItems();
        }

        if (GUILayout.Button("生成1个物品", GUILayout.Height(30)))
        {
            testTools.SpawnOneItem();
        }

        if (GUILayout.Button("生成3个物品", GUILayout.Height(30)))
        {
            testTools.SpawnThreeItems();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("生成5个物品", GUILayout.Height(30)))
        {
            testTools.SpawnFiveItems();
        }

        if (GUILayout.Button("清除所有物品", GUILayout.Height(30)))
        {
            testTools.ClearAllItems();
        }

        if (GUILayout.Button("刷新物品", GUILayout.Height(30)))
        {
            testTools.RefreshItems();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "提示：\n" +
            "1. 需要先设置 PickupItemPrefab\n" +
            "2. 需要设置 ItemManager 或自定义物品列表\n" +
            "3. 绿色线框显示生成范围",
            MessageType.Info
        );
    }
}
#endif