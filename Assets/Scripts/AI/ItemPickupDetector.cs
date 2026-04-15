using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 物品拾取检测器 - 挂载到AI角色上
/// 周期性检测周围 Tag 为 "DroppedItem" 的物品并拾取
/// </summary>
public class ItemPickupDetector : MonoBehaviour
{
    [Header("拾取设置")]
    public Backpack backpack;           // 背包引用
    public float detectRadius = 1.5f;   // 检测半径
    public float scanInterval = 0.3f;   // 扫描间隔（秒）

    [Header("拾取反馈")]
    public bool showPickupMessage = true;   // 是否显示拾取消息
    public AudioClip pickupSound;           // 拾取音效（可选）

    [Header("调试")]
    public bool showDebugGizmo = true;
    public Color debugGizmoColor = Color.yellow;

    private float nextScanTime = 0f;
    private List<PickupItem> nearbyItems = new List<PickupItem>();

    void Start()
    {
        // 自动查找背包组件
        if (backpack == null)
            backpack = GetComponent<Backpack>();

        if (backpack == null)
            Debug.LogError("[ItemPickupDetector] 找不到背包组件！请将Backpack脚本挂载到同一物体上");
    }

    void Update()
    {
        // 定时扫描
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            ScanAndPickup();
        }
    }

    /// <summary>
    /// 扫描并拾取周围物品
    /// </summary>
    void ScanAndPickup()
    {
        if (backpack == null) return;

        // 检测周围所有物体
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, detectRadius);
        bool anyPickup = false;

        foreach (var hit in hitColliders)
        {
            // 检查标签是否为 DroppedItem
            if (hit.CompareTag("DroppedItem"))
            {
                PickupItem pickup = hit.GetComponent<PickupItem>();
                if (pickup != null)
                {
                    if (TryPickupItem(pickup))
                    {
                        anyPickup = true;
                    }
                }
            }
        }

        if (anyPickup)
        {
            // 触发背包变化事件
            backpack.OnBackpackChanged?.Invoke();
        }
    }

    /// <summary>
    /// 尝试拾取单个物品
    /// </summary>
    bool TryPickupItem(PickupItem pickup)
    {
        if (pickup == null) return false;

        var (itemData, count) = pickup.GetItemInfo();

        if (itemData == null)
        {
            Debug.LogWarning($"[拾取] {pickup.name} 没有设置物品数据");
            return false;
        }

        // 检查背包空间
        if (backpack.GetTotalCount() >= backpack.maxSlots)
        {
            if (showPickupMessage)
                Debug.Log($"[拾取] 背包已满，无法拾取 {itemData.itemName}");
            return false;
        }

        // 添加到背包
        if (backpack.AddItem(itemData, count))
        {
            // 拾取成功后的反馈
            OnPickupSuccess(pickup, itemData, count);
            return true;
        }

        return false;
    }

    /// <summary>
    /// 拾取成功后的处理
    /// </summary>
    void OnPickupSuccess(PickupItem pickup, ItemDataSO itemData, int count)
    {
        // 显示拾取消息
        if (showPickupMessage)
        {
            Debug.Log($"[拾取] 获得 {itemData.itemName} x{count}");

            // 可选：在AI头顶显示文字（需要TextMeshPro）
            // ShowFloatingText($"+{itemData.itemName}");
        }

        // 播放音效
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        // 销毁拾取的物品
        Destroy(pickup.gameObject);
    }

    /// <summary>
    /// 手动强制扫描一次
    /// </summary>
    public void ForceScan()
    {
        ScanAndPickup();
    }

    /// <summary>
    /// 获取周围物品列表（供AI决策）
    /// </summary>
    public List<PickupItem> GetNearbyItems()
    {
        nearbyItems.Clear();

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, detectRadius);
        foreach (var hit in hitColliders)
        {
            if (hit.CompareTag("DroppedItem"))
            {
                PickupItem pickup = hit.GetComponent<PickupItem>();
                if (pickup != null)
                    nearbyItems.Add(pickup);
            }
        }

        return nearbyItems;
    }

    /// <summary>
    /// 获取周围物品信息（给AI用）
    /// </summary>
    public string GetNearbyItemsInfo()
    {
        var items = GetNearbyItems();
        if (items.Count == 0) return "周围没有可拾取的物品";

        string info = $"周围有 {items.Count} 个物品: ";
        foreach (var item in items)
        {
            info += $"{item.GetItemName()} ";
        }
        return info;
    }

    void OnDrawGizmosSelected()
    {
        if (showDebugGizmo)
        {
            Gizmos.color = debugGizmoColor;
            Gizmos.DrawWireSphere(transform.position, detectRadius);
        }
    }
}