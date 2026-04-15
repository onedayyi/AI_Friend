using UnityEngine;
using System.Collections.Generic;

public class Backpack : MonoBehaviour
{
    [Header("背包设置")]
    public int maxSlots = 10;

    [Header("物品管理器")]
    public ItemManagerSO itemManager;  // 引用物品管理器

    // 物品存储（使用SO引用，支持堆叠）
    [System.Serializable]
    public class ItemStack
    {
        public ItemDataSO item;
        public int count;

        public ItemStack(ItemDataSO item, int count = 1)
        {
            this.item = item;
            this.count = count;
        }
    }

    public List<ItemStack> items = new List<ItemStack>();

    [Header("调试")]
    public bool showDebugInfo = true;

    public System.Action OnBackpackChanged;

    void Start()
    {
        // 自动查找ItemManager
        if (itemManager == null)
        {
            itemManager = Resources.Load<ItemManagerSO>("ItemManager");
            if (itemManager == null)
                Debug.LogWarning("[背包] 未找到ItemManager，请在Resources文件夹下创建ItemManager");
        }
    }
    /// <summary>
    /// 添加物品
    /// </summary>
    public bool AddItem(ItemDataSO item, int count = 1)
    {
        if (item == null) return false;

        // 检查是否可以堆叠
        if (item.maxStack > 1)
        {
            // 查找已有的相同物品
            ItemStack existing = items.Find(s => s.item == item);
            if (existing != null && existing.count < item.maxStack)
            {
                int canAdd = Mathf.Min(count, item.maxStack - existing.count);
                existing.count += canAdd;
                count -= canAdd;

                if (count <= 0)
                {
                    OnBackpackChanged?.Invoke();
                    Debug.Log($"[背包] 堆叠 {item.itemName} x{canAdd}");
                    return true;
                }
            }
        }

        // 添加新格子
        while (count > 0 && items.Count < maxSlots)
        {
            int addCount = Mathf.Min(count, item.maxStack);
            items.Add(new ItemStack(item, addCount));
            count -= addCount;
            Debug.Log($"[背包] 拾取 {item.itemName} x{addCount}");
        }

        if (count > 0)
        {
            Debug.LogWarning($"[背包] 背包已满，无法拾取 {item.itemName} x{count}");
            return false;
        }

        OnBackpackChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 通过ID添加物品
    /// </summary>
    public bool AddItemById(string itemId, int count = 1)
    {
        if (itemManager == null) return false;

        ItemDataSO item = itemManager.GetItemById(itemId);
        if (item == null) return false;

        return AddItem(item, count);
    }

    /// <summary>
    /// 移除物品
    /// </summary>
    public bool RemoveItem(ItemDataSO item, int count = 1)
    {
        ItemStack stack = items.Find(s => s.item == item);
        if (stack == null) return false;

        if (stack.count > count)
        {
            stack.count -= count;
        }
        else
        {
            items.Remove(stack);
        }

        Debug.Log($"[背包] 移除 {item.itemName} x{count}");
        OnBackpackChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 获取物品数量
    /// </summary>
    public int GetItemCount(ItemDataSO item)
    {
        ItemStack stack = items.Find(s => s.item == item);
        return stack != null ? stack.count : 0;
    }

    /// <summary>
    /// 检查是否拥有物品
    /// </summary>
    public bool HasItem(ItemDataSO item)
    {
        return items.Exists(s => s.item == item);
    }

    /// <summary>
    /// 获取所有物品（展开堆叠）
    /// </summary>
    public List<ItemDataSO> GetAllItems()
    {
        List<ItemDataSO> all = new List<ItemDataSO>();
        foreach (var stack in items)
        {
            for (int i = 0; i < stack.count; i++)
                all.Add(stack.item);
        }
        return all;
    }

    /// <summary>
    /// 获取背包信息字符串（给AI用）
    /// </summary>
    public string GetBackpackInfo()
    {
        if (items.Count == 0) return "背包为空";

        string info = $"背包({GetTotalCount()}/{maxSlots}): ";
        foreach (var stack in items)
        {
            info += $"{stack.item.itemName} x{stack.count} ";
        }
        return info;
    }

    /// <summary>
    /// 获取总物品数量
    /// </summary>
    public int GetTotalCount()
    {
        int total = 0;
        foreach (var stack in items)
            total += stack.count;
        return total;
    }

    public void Clear()
    {
        items.Clear();
        Debug.Log("[背包] 背包已清空");
        OnBackpackChanged?.Invoke();
    }

    void OnGUI()
    {
        if (!showDebugInfo) return;

        GUIStyle style = new GUIStyle();
        style.normal.textColor = Color.white;
        style.fontSize = 14;
        style.fontStyle = FontStyle.Bold;

        string info = GetBackpackInfo();
        GUI.Label(new Rect(10, 10, 400, 30), info, style);
    }
}