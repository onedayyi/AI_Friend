using UnityEngine;

[CreateAssetMenu(fileName = "NewBlock", menuName = "Inventory/Block")]
public class BlockDataSO : ItemDataSO
{
    [Header("方块属性")]
    public Vector3Int blockSize = Vector3Int.one;  // 方块尺寸
    public Material blockMaterial;                  // 方块材质
    public bool isDestructible = true;              // 是否可破坏
    public int durability = 5;                      // 耐久度

    public override string GetDescription()
    {
        return $"{itemName} (方块)\n尺寸: {blockSize.x}x{blockSize.y}x{blockSize.z}";
    }

    public override string GetPickupText()
    {
        return $"获得方块: {itemName}";
    }
}