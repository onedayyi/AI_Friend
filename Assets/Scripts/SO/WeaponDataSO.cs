using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Inventory/Weapon")]
public class WeaponDataSO : ItemDataSO
{
    [Header("ÎäÆ÷ÊôĞÔ")]
    public int damage = 10;           // ¹¥»÷Á¦
    public float attackSpeed = 1f;    // ¹¥»÷ËÙ¶È
    public float attackRange = 2f;    // ¹¥»÷·¶Î§

    public override string GetDescription()
    {
        return $"{itemName} (ÎäÆ÷)\n¹¥»÷Á¦: {damage}\n¹¥ËÙ: {attackSpeed}";
    }

    public override string GetPickupText()
    {
        return $"»ñµÃÎäÆ÷: {itemName} (¹¥»÷Á¦ {damage})";
    }
}