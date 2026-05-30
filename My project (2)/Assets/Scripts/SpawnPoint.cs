using UnityEngine;

/// <summary>
/// SpawnPoint（出生点）
/// Place these in each scene where the Player should appear after entering through a door
/// 在每个场景里放置，玩家通过门进入时会出现在对应 ID 的出生点
/// 
/// Execution order: uses [DefaultExecutionOrder(-100)] to run BEFORE CameraFollow
/// 执行顺序：通过 DefaultExecutionOrder(-100) 比 CameraFollow 提前执行
/// 这样 Player 先被传送到位，再触发 CameraFollow 对齐
/// </summary>
[DefaultExecutionOrder(-100)]  // 比默认 0 更早执行，确保传送先于摄像机对齐
public class SpawnPoint : MonoBehaviour
{
    [Header("Spawn ID（出生点 ID）")]
    [Tooltip("唯一标识，SceneDoor 通过这个 ID 找到对应出生点")]
    public string spawnId = "Default";

    [Header("Settings（设置）")]
    [Tooltip("如果 SceneTransitionData 的目标 ID 为空，是否把此点作为默认出生点")]
    public bool isDefaultSpawn = false;

    void Awake()
    {
        // Move player in Awake (earliest possible)
        // 在 Awake 阶段就传送 Player，比 Start 更早
        TryMovePlayerHere();
    }

    /// <summary>
    /// Check transition data and move player if id matches
    /// 检查切换数据，如果 ID 匹配就把 Player 传送到这里
    /// </summary>
    private void TryMovePlayerHere()
    {
        string target = SceneTransitionData.TargetSpawnId;

        bool shouldSpawnHere = (target == spawnId);
        if (string.IsNullOrEmpty(target) && isDefaultSpawn)
        {
            shouldSpawnHere = true;
        }

        if (!shouldSpawnHere) return;

        // Find player（找玩家）
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[SpawnPoint] 场景里找不到 Tag=Player 的物体！");
            return;
        }

        // Teleport player（传送玩家）
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = transform.position;
            rb.velocity = Vector2.zero;
        }
        // 同时更新 transform，确保即时位置就绪
        player.transform.position = transform.position;

        Debug.Log($"[SpawnPoint] 玩家已传送到出生点：{spawnId}（位置：{transform.position}）");

        // Notify camera to snap immediately（通知摄像机立即对齐）
        if (CameraFollow.Instance != null)
        {
            CameraFollow.Instance.SnapToTarget();
            Debug.Log("[SpawnPoint] 已通知摄像机对齐");
        }

        // Consume the target id（消耗目标 ID，防止重复触发）
        SceneTransitionData.TargetSpawnId = "";
    }
}