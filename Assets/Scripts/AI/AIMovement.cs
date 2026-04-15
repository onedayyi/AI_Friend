using UnityEngine;
using UnityEngine.AI;

public class AIMovement : MonoBehaviour
{
    [Header("移动设置")]
    public float moveSpeed = 5f;
    public float stoppingDistance = 0.5f;

    [Header("地图引用")]
    public MapManager mapManager;

    // NavMesh组件
    private NavMeshAgent navMeshAgent;

    // 移动状态
    private bool isMoving = false;
    private Vector3Int targetGridPos;

    // 移动完成事件
    public System.Action<Vector3Int> OnMoveCompleted;

    void Start()
    {
        // 获取或添加NavMeshAgent组件
        navMeshAgent = GetComponent<NavMeshAgent>();
        if (navMeshAgent == null)
        {
            navMeshAgent = gameObject.AddComponent<NavMeshAgent>();
        }

        // 配置NavMeshAgent
        navMeshAgent.speed = moveSpeed;
        navMeshAgent.stoppingDistance = stoppingDistance;
        navMeshAgent.autoBraking = true;

        if (mapManager == null)
            mapManager = FindObjectOfType<MapManager>();

        if (mapManager == null)
            Debug.LogError("[AIMovement] 找不到MapManager！");
    }

    void Update()
    {
        // 检查是否到达目标
        if (isMoving && navMeshAgent != null)
        {
            // 判断是否到达目的地
            if (!navMeshAgent.pathPending && navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance)
            {
                isMoving = false;
                //Debug.Log($"[AIMovement] 已到达目标位置: {targetGridPos}");
                OnMoveCompleted?.Invoke(targetGridPos);
            }
        }
    }

    /// <summary>
    /// 移动到指定的世界坐标
    /// </summary>
    public void MoveToPosition(Vector3 targetWorldPosition)
    {
        if (navMeshAgent == null)
        {
            Debug.LogError("[AIMovement] NavMeshAgent未初始化");
            return;
        }

        // 边界检查
        if (mapManager != null)
        {
            int x = Mathf.RoundToInt(targetWorldPosition.x / mapManager.tileSize);
            int z = Mathf.RoundToInt(targetWorldPosition.z / mapManager.tileSize);
            int y = Mathf.RoundToInt(targetWorldPosition.y / mapManager.tileSize);

            if (x < 0 || x >= mapManager.mapWidth ||
                z < 0 || z >= mapManager.mapDepth ||
                y < 0 || y >= mapManager.mapHeight)
            {
                Debug.LogWarning($"[AIMovement] 目标坐标 ({x},{y},{z}) 超出地图范围！");
                return;
            }
        }

        // 检查目标点是否在NavMesh上
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetWorldPosition, out hit, 2f, NavMesh.AllAreas))
        {
            targetWorldPosition = hit.position;
        }
        else
        {
            Debug.LogWarning($"[AIMovement] 目标位置 {targetWorldPosition} 不在NavMesh上");
            return;
        }

        targetGridPos = new Vector3Int(
            Mathf.RoundToInt(targetWorldPosition.x / mapManager.tileSize),
            Mathf.RoundToInt(targetWorldPosition.y / mapManager.tileSize),
            Mathf.RoundToInt(targetWorldPosition.z / mapManager.tileSize)
        );

        // 设置NavMesh目标
        navMeshAgent.SetDestination(targetWorldPosition);
        isMoving = true;

        Debug.Log($"[AIMovement] 开始移动到: {targetGridPos}, 世界位置: {targetWorldPosition}");
    }

    /// <summary>
    /// 移动到指定的网格坐标
    /// </summary>
    public void MoveToGridPosition(Vector3Int targetGridPos)
    {
        Vector3 worldPos = new Vector3(
            targetGridPos.x * mapManager.tileSize + (mapManager.tileSize * 0.5f),
            targetGridPos.y * mapManager.tileSize + 0.5f,
            targetGridPos.z * mapManager.tileSize + (mapManager.tileSize * 0.5f)
        );
        MoveToPosition(worldPos);
    }

    /// <summary>
    /// 通过X,Z坐标移动（自动找地面）
    /// </summary>
    public void MoveToGroundPosition(int x, int z)
    {
        if (mapManager == null) return;

        // 从最高层往下查找可行走方块
        for (int y = mapManager.mapHeight - 1; y >= 0; y--)
        {
            Vector3Int gridPos = new Vector3Int(x, y, z);
            TileData tile = mapManager.GetTileAtGrid(gridPos);
            if (tile != null && tile.isWalkable)
            {
                MoveToGridPosition(gridPos);
                return;
            }
        }

        Debug.LogWarning($"[AIMovement] 在 ({x}, {z}) 找不到可行走的方块");
    }

    /// <summary>
    /// 获取AI当前位置（网格坐标）
    /// </summary>
    public Vector3Int GetCurrentPosition()
    {
        if (mapManager == null) return Vector3Int.zero;

        Vector3 worldPos = transform.position;
        int x = Mathf.RoundToInt(worldPos.x / mapManager.tileSize);
        int y = Mathf.RoundToInt(worldPos.y / mapManager.tileSize);
        int z = Mathf.RoundToInt(worldPos.z / mapManager.tileSize);

        // 边界裁剪
        x = Mathf.Clamp(x, 0, mapManager.mapWidth - 1);
        y = Mathf.Clamp(y, 0, mapManager.mapHeight - 1);
        z = Mathf.Clamp(z, 0, mapManager.mapDepth - 1);

        return new Vector3Int(x, y, z);
    }

    /// <summary>
    /// 获取AI世界坐标
    /// </summary>
    public Vector3 GetCurrentWorldPosition()
    {
        return transform.position;
    }

    /// <summary>
    /// 检查是否正在移动
    /// </summary>
    public bool IsMoving()
    {
        return isMoving;
    }

    /// <summary>
    /// 停止移动
    /// </summary>
    public void StopMoving()
    {
        if (navMeshAgent != null)
            navMeshAgent.ResetPath();
        isMoving = false;
        Debug.Log("[AIMovement] 已停止移动");
    }

    /// <summary>
    /// 设置移动速度
    /// </summary>
    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
        if (navMeshAgent != null)
            navMeshAgent.speed = speed;
    }
}