using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemDataSO : ScriptableObject
{
    [Header("基础信息")]
    public string itemId;           // 物品唯一ID
    public string itemName;         // 物品名称
    public ItemType itemType;       // 物品类型
    public Sprite itemIcon;         // 物品图标
    public GameObject worldPrefab;  // 世界中的模型预制体

    [Header("拾取设置")]
    public float pickupRange = 0.5f;  // 拾取范围
    public bool canPickup = true;     // 是否可拾取

    [Header("堆叠设置")]
    public int maxStack = 1;          // 最大堆叠数

    // 获取物品描述
    public virtual string GetDescription()
    {
        return $"{itemName} ({itemType})";
    }

    // 获取拾取时的提示文字
    public virtual string GetPickupText()
    {
        return $"拾取 {itemName}";
    }
}

public enum ItemType
{
    Weapon,     // 武器
    Block,      // 方块
    Tool,       // 工具
    Food,       // 食物
    Material    // 材料
}