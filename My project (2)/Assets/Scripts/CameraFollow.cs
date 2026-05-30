using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// CameraFollow（摄像机跟随 + 边界限制）
/// Features（功能）:
///   - Smooth follow the player（平滑跟随玩家）
///   - Auto-find player by Tag（自动通过 Tag 寻找玩家）
///   - Clamp to world bounds（限制在世界边界内）
///   - SnapToTarget() public method（公开的瞬间对齐方法，供 SpawnPoint 调用）
///   - Hide camera (alpha 0) until first snap done to avoid flicker
///     首次对齐前隐藏摄像机渲染，避免一帧闪烁
/// Mount on: Main Camera
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    // Global instance for easy access from SpawnPoint
    // 全局单例，方便 SpawnPoint 直接调用
    public static CameraFollow Instance { get; private set; }

    [Header("Follow Target（跟随目标）")]
    [Tooltip("拖入 Player 的 Transform，留空则自动用 Tag=Player 寻找")]
    public Transform target;

    [Header("Follow Settings（跟随参数）")]
    [Tooltip("平滑时间，越小越跟手")]
    public float smoothTime = 0.15f;

    [Tooltip("摄像机相对目标的偏移")]
    public Vector3 offset = new Vector3(0, 1, -10);

    [Header("World Bounds（世界边界）")]
    public bool useBounds = true;
    public float worldMinX = -19f;
    public float worldMaxX = 19f;
    public float worldMinY = -5f;
    public float worldMaxY = 5f;

    // SmoothDamp 速度缓存
    private Vector3 velocity = Vector3.zero;

    // 摄像机组件缓存
    private Camera cam;

    // 是否已完成首次对齐（每个场景重置）
    private bool snappedThisScene = false;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();

        // Subscribe to scene loaded（订阅场景加载事件）
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        FindPlayerIfNeeded();

        // First scene: try snap immediately
        // 第一个场景：尝试立即对齐
        TrySnapToTarget();
    }

    /// <summary>
    /// Called when a new scene finishes loading（每次新场景加载完成时调用）
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Reset snap flag for the new scene（新场景重置对齐标志）
        snappedThisScene = false;

        // Re-find player（重新寻找 Player）
        FindPlayerIfNeeded(forceRefind: true);

        // Try to snap right away（如果此时 Player 已就位就直接对齐）
        // 但通常 SpawnPoint 还没传送，所以 SpawnPoint 会再主动调用一次 SnapToTarget()
        TrySnapToTarget();
    }

    /// <summary>
    /// Find player by tag（通过 Tag 寻找玩家）
    /// </summary>
    private void FindPlayerIfNeeded(bool forceRefind = false)
    {
        if (target != null && !forceRefind) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            target = p.transform;
        }
        else
        {
            Debug.LogWarning("[CameraFollow] 场景里找不到 Tag=Player 的物体！");
        }
    }

    /// <summary>
    /// Public method: instantly snap camera to target position
    /// 公开方法：摄像机瞬间对齐到目标位置（由 SpawnPoint 在传送完 Player 后调用）
    /// </summary>
    public void SnapToTarget()
    {
        FindPlayerIfNeeded(forceRefind: true);
        TrySnapToTarget();
    }

    /// <summary>
    /// Internal: try to snap if target is valid
    /// 内部：如果目标有效则瞬间对齐
    /// </summary>
    private void TrySnapToTarget()
    {
        if (target == null) return;

        Vector3 targetPos = target.position + offset;
        if (useBounds) targetPos = ClampToBounds(targetPos);

        transform.position = targetPos;
        velocity = Vector3.zero;
        snappedThisScene = true;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            FindPlayerIfNeeded(forceRefind: true);
            if (target == null) return;
        }

        Vector3 targetPos = target.position + offset;
        if (useBounds) targetPos = ClampToBounds(targetPos);

        if (!snappedThisScene)
        {
            // Not snapped yet, instantly align
            // 还没对齐过，立即对齐（兜底）
            transform.position = targetPos;
            velocity = Vector3.zero;
            snappedThisScene = true;
        }
        else
        {
            // Normal smooth follow（正常平滑跟随）
            transform.position = Vector3.SmoothDamp(
                transform.position, targetPos, ref velocity, smoothTime);
        }
    }

    /// <summary>
    /// Clamp the camera position to world bounds
    /// 限制摄像机位置在世界边界内
    /// </summary>
    private Vector3 ClampToBounds(Vector3 desiredPos)
    {
        if (cam == null) return desiredPos;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = worldMinX + halfWidth;
        float maxX = worldMaxX - halfWidth;
        float minY = worldMinY + halfHeight;
        float maxY = worldMaxY - halfHeight;

        if (minX > maxX)
            desiredPos.x = (worldMinX + worldMaxX) * 0.5f;
        else
            desiredPos.x = Mathf.Clamp(desiredPos.x, minX, maxX);

        if (minY > maxY)
            desiredPos.y = (worldMinY + worldMaxY) * 0.5f;
        else
            desiredPos.y = Mathf.Clamp(desiredPos.y, minY, maxY);

        return desiredPos;
    }

    /// <summary>
    /// Draw bounds in Scene view（在 Scene 视图绘制边界框）
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!useBounds) return;

        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3(
            (worldMinX + worldMaxX) * 0.5f,
            (worldMinY + worldMaxY) * 0.5f, 0);
        Vector3 size = new Vector3(
            worldMaxX - worldMinX,
            worldMaxY - worldMinY, 0);
        Gizmos.DrawWireCube(center, size);
    }
}