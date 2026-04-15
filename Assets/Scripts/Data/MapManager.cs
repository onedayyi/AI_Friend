using UnityEngine;
using System.Collections.Generic;
using Unity.AI.Navigation;
public class MapManager : MonoBehaviour
{
    [Header("地图尺寸 (X=长度, Y=高度, Z=深度)")]
    public int mapWidth = 10;
    public int mapHeight = 3;
    public int mapDepth = 10;

    [Header("方块设置")]
    public float tileSize = 1f;
    public GameObject tilePrefab;
    public Transform tilesContainer;

    [Header("障碍物设置")]
    public List<Vector3Int> obstacles = new List<Vector3Int>();

    [Header("NavMesh设置")]
    public bool bakeNavMeshOnStart = true;  // 是否自动烘焙NavMesh

    private Dictionary<Vector3Int, TileData> tiles = new Dictionary<Vector3Int, TileData>();

    void Start()
    {
        GenerateMap();

        if (bakeNavMeshOnStart)
        {
            // 延迟烘焙，确保所有方块都已生成
            Invoke("BakeNavMesh", 0.1f);
        }
    }

    void GenerateMap()
    {
        if (tilesContainer == null)
        {
            GameObject container = new GameObject("Tiles");
            tilesContainer = container.transform;
            tilesContainer.SetParent(transform);
        }

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                for (int z = 0; z < mapDepth; z++)
                {
                    Vector3Int gridPos = new Vector3Int(x, y, z);
                    Vector3 worldPos = new Vector3(x * tileSize, y * tileSize, z * tileSize);

                    GameObject tileObj = Instantiate(tilePrefab, worldPos, Quaternion.identity, tilesContainer);
                    tileObj.name = $"Tile_{x}_{y}_{z}";

                    TileData tile = tileObj.GetComponent<TileData>();
                    if (tile == null)
                        tile = tileObj.AddComponent<TileData>();

                    tile.gridPosition = gridPos;

                    // 设置是否可行走
                    bool isObstacle = obstacles.Contains(gridPos);
                    tile.isWalkable = !isObstacle;

                    // 设置NavMesh静态标记（重要！）
                    if (tile.isWalkable)
                    {
                        tileObj.isStatic = true;
                        // 设置NavMesh区域（0 = Walkable）
                        GameObjectUtility.SetNavMeshArea(tileObj, 0);
                    }

                    // 障碍物颜色标记
                    if (isObstacle)
                    {
                        Renderer renderer = tileObj.GetComponent<Renderer>();
                        if (renderer != null)
                            renderer.material.color = Color.red;
                    }

                    tiles[gridPos] = tile;
                }
            }
        }

        Debug.Log($"地图生成完成！共生成 {tiles.Count} 个方块");
    }

    /// <summary>
    /// 烘焙NavMesh（需要Unity AI包）
    /// </summary>
    void BakeNavMesh()
    {
        // 收集所有可行走的方块
        List<MeshFilter> meshes = new List<MeshFilter>();

        foreach (var tile in tiles.Values)
        {
            if (tile.isWalkable)
            {
                MeshFilter mf = tile.GetComponent<MeshFilter>();
                if (mf != null)
                    meshes.Add(mf);
            }
        }

        if (meshes.Count == 0)
        {
            Debug.LogWarning("没有找到可行走的方块，无法烘焙NavMesh");
            return;
        }

        // 合并Mesh
        CombineInstance[] combine = new CombineInstance[meshes.Count];
        for (int i = 0; i < meshes.Count; i++)
        {
            combine[i].mesh = meshes[i].mesh;
            combine[i].transform = meshes[i].transform.localToWorldMatrix;
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.CombineMeshes(combine);

        // 创建NavMeshSurface并烘焙
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = gameObject.AddComponent<NavMeshSurface>();

        surface.collectObjects = CollectObjects.Children;
        surface.BuildNavMesh();

        Debug.Log("NavMesh烘焙完成！");
    }

    public TileData GetTileAtGrid(Vector3Int gridPos)
    {
        return tiles.ContainsKey(gridPos) ? tiles[gridPos] : null;
    }

    public List<TileData> GetWalkableTiles()
    {
        List<TileData> walkable = new List<TileData>();
        foreach (var tile in tiles.Values)
        {
            if (tile.isWalkable)
                walkable.Add(tile);
        }
        return walkable;
    }

    public void SetWalkable(Vector3Int gridPos, bool walkable)
    {
        TileData tile = GetTileAtGrid(gridPos);
        if (tile != null)
        {
            tile.isWalkable = walkable;

            if (!walkable && !obstacles.Contains(gridPos))
                obstacles.Add(gridPos);
            else if (walkable && obstacles.Contains(gridPos))
                obstacles.Remove(gridPos);

            // 重新烘焙NavMesh
            BakeNavMesh();
        }
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.gray;
        for (int x = 0; x <= mapWidth; x++)
        {
            for (int z = 0; z <= mapDepth; z++)
            {
                Vector3 start = new Vector3(x * tileSize, 0, z * tileSize);
                Vector3 end = new Vector3(x * tileSize, mapHeight * tileSize, z * tileSize);
                Gizmos.DrawLine(start, end);
            }
        }
    }
}

// 辅助类（如果没有UnityEditor命名空间）
#if UNITY_EDITOR
public static class GameObjectUtility
{
    public static void SetNavMeshArea(GameObject go, int areaIndex)
    {
        UnityEditor.GameObjectUtility.SetNavMeshArea(go, areaIndex);
    }
}
#else
public static class GameObjectUtility
{
    public static void SetNavMeshArea(GameObject go, int areaIndex)
    {
        // 运行时不做处理
    }
}
#endif