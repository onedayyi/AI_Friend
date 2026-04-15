using UnityEngine;

/// <summary>
/// 可拾取物品 - 只负责展示和存储物品信息
/// 拾取逻辑由 AI 的 ItemPickupDetector 完成
/// </summary>
public class PickupItem : MonoBehaviour
{
    [Header("物品数据")]
    public ItemDataSO itemData;      // 物品数据（SO引用）
    public int itemCount = 1;        // 物品数量

    [Header("视觉效果")]
    public float floatSpeed = 1f;        // 浮动速度
    public float floatHeight = 0.2f;     // 浮动高度
    public float rotationSpeed = 90f;    // 旋转速度（度/秒）

    private Vector3 startPosition;
    private bool isInitialized = false;
    private GameObject visualChild;      // 保存生成的视觉子物体，用于清理

    void Awake()
    {
        // 确保标签正确
        if (!CompareTag("DroppedItem"))
        {
            tag = "DroppedItem";
        }
    }

    void Start()
    {
        if (!isInitialized && itemData != null)
        {
            Initialize();
        }
    }

    void OnDestroy()
    {
        // 清理视觉子物体，避免残留
        if (visualChild != null)
        {
            Destroy(visualChild);
        }
    }

    /// <summary>
    /// 初始化物品
    /// </summary>
    public void Initialize()
    {
        if (isInitialized) return;

        startPosition = transform.position;

        // 设置外观
        SetupAppearance();

        isInitialized = true;
    }

    void Update()
    {
        if (itemData != null && isInitialized)
        {
            FloatAnimation();
            RotateAnimation();
        }
    }

    void FloatAnimation()
    {
        float newY = startPosition.y + Mathf.Sin(Time.time * floatSpeed) * floatHeight;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    void RotateAnimation()
    {
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
    }

    void SetupAppearance()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null) return;

        // 根据物品类型设置颜色和材质
        if (itemData is WeaponDataSO)
        {
            renderer.material.color = new Color(1f, 0.3f, 0.3f);  // 红色（武器）
            transform.localScale = Vector3.one * 0.5f;            // 武器小一点
        }
        else if (itemData is BlockDataSO)
        {
            renderer.material.color = new Color(0.5f, 0.5f, 0.5f); // 灰色（方块）
            transform.localScale = Vector3.one * 0.8f;             // 方块正常大小
        }
        else
        {
            renderer.material.color = Color.yellow;                // 黄色（其他）
        }

    }

    /// <summary>
    /// 获取物品信息（供AI拾取时调用）
    /// </summary>
    public (ItemDataSO item, int count) GetItemInfo()
    {
        return (itemData, itemCount);
    }

    /// <summary>
    /// 获取物品名称
    /// </summary>
    public string GetItemName()
    {
        return itemData != null ? itemData.itemName : "未知物品";
    }

    /// <summary>
    /// 获取物品描述
    /// </summary>
    public string GetItemDescription()
    {
        return itemData != null ? itemData.GetDescription() : "未知物品";
    }

    /// <summary>
    /// 设置物品数据（运行时动态设置）
    /// </summary>
    public void SetItemData(ItemDataSO data, int count = 1)
    {
        itemData = data;
        itemCount = count;

        // 重新初始化外观
        isInitialized = false;
        Initialize();
    }
}