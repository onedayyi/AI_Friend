using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "ItemManager", menuName = "Inventory/ItemManager")]
public class ItemManagerSO : ScriptableObject
{
    [Header("物品列表")]
    public List<ItemDataSO> allItems = new List<ItemDataSO>();

    [Header("按类型分类")]
    public List<WeaponDataSO> weapons = new List<WeaponDataSO>();
    public List<BlockDataSO> blocks = new List<BlockDataSO>();

    // 物品字典（用于快速查找）
    private Dictionary<string, ItemDataSO> itemDictionary;

    /// <summary>
    /// 初始化字典（在游戏启动时调用）
    /// </summary>
    public void Initialize()
    {
        itemDictionary = new Dictionary<string, ItemDataSO>();

        foreach (var item in allItems)
        {
            if (!string.IsNullOrEmpty(item.itemId) && !itemDictionary.ContainsKey(item.itemId))
            {
                itemDictionary.Add(item.itemId, item);
            }
            else
            {
                Debug.LogWarning($"物品ID重复或为空: {item.itemName}");
            }
        }

        Debug.Log($"ItemManager初始化完成，共加载 {allItems.Count} 个物品");
    }

    /// <summary>
    /// 通过ID获取物品
    /// </summary>
    public ItemDataSO GetItemById(string itemId)
    {
        if (itemDictionary == null) Initialize();

        if (itemDictionary.TryGetValue(itemId, out ItemDataSO item))
            return item;

        Debug.LogWarning($"未找到物品ID: {itemId}");
        return null;
    }

    /// <summary>
    /// 通过名称获取物品
    /// </summary>
    public ItemDataSO GetItemByName(string itemName)
    {
        return allItems.Find(item => item.itemName == itemName);
    }

    /// <summary>
    /// 获取所有武器
    /// </summary>
    public List<WeaponDataSO> GetAllWeapons()
    {
        return weapons;
    }

    /// <summary>
    /// 获取所有方块
    /// </summary>
    public List<BlockDataSO> GetAllBlocks()
    {
        return blocks;
    }

    /// <summary>
    /// 添加新物品（运行时）
    /// </summary>
    public void AddItem(ItemDataSO item)
    {
        if (!allItems.Contains(item))
        {
            allItems.Add(item);

            if (item is WeaponDataSO weapon)
                weapons.Add(weapon);
            else if (item is BlockDataSO block)
                blocks.Add(block);

            // 更新字典
            if (itemDictionary != null && !itemDictionary.ContainsKey(item.itemId))
                itemDictionary.Add(item.itemId, item);
        }
    }

    /// <summary>
    /// 获取随机物品
    /// </summary>
    public ItemDataSO GetRandomItem()
    {
        if (allItems.Count == 0) return null;
        return allItems[Random.Range(0, allItems.Count)];
    }

    /// <summary>
    /// 获取随机武器
    /// </summary>
    public WeaponDataSO GetRandomWeapon()
    {
        if (weapons.Count == 0) return null;
        return weapons[Random.Range(0, weapons.Count)];
    }

    /// <summary>
    /// 获取随机方块
    /// </summary>
    public BlockDataSO GetRandomBlock()
    {
        if (blocks.Count == 0) return null;
        return blocks[Random.Range(0, blocks.Count)];
    }

    /// <summary>
    /// 重新分类（编辑器中使用）
    /// </summary>
    public void RefreshCategories()
    {
        weapons.Clear();
        blocks.Clear();

        foreach (var item in allItems)
        {
            if (item is WeaponDataSO weapon)
                weapons.Add(weapon);
            else if (item is BlockDataSO block)
                blocks.Add(block);
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    /// <summary>
    /// 获取所有物品的摘要信息（给AI用）
    /// </summary>
    public string GetItemsSummary()
    {
        if (allItems.Count == 0) return "无可用物品";

        string summary = $"共有{allItems.Count}种物品: ";
        foreach (var item in allItems)
        {
            summary += $"{item.itemName} ";
        }
        return summary;
    }
}