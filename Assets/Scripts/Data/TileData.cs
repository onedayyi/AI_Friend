using UnityEngine;

public class TileData : MonoBehaviour
{
    public Vector3Int gridPosition;  // 3D网格坐标 (x, y, z)
    public bool isWalkable = true;   // 是否可行走
    public Material normalMaterial;   // 正常材质
    public Material highlightMaterial; // 高亮材质

    private MeshRenderer meshRenderer;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null && normalMaterial != null)
        {
            meshRenderer.material = normalMaterial;
        }
    }

    // 高亮显示（用于AI目标指示）
    public void SetHighlight(bool highlight)
    {
        if (meshRenderer != null)
        {
            meshRenderer.material = highlight ? highlightMaterial : normalMaterial;
        }
    }
}