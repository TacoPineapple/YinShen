/// <summary>
/// SceneTransitionData（场景切换数据）
/// Static class to pass data between scenes（用静态类在场景之间传递数据）
/// No GameObject needed, no DontDestroyOnLoad needed（不需要物体，不需要 DontDestroyOnLoad）
/// 静态变量在游戏运行期间一直存在，切场景不会丢失
/// </summary>
public static class SceneTransitionData
{
    /// <summary>
    /// The spawn point ID the new scene should use
    /// 新场景应该使用哪个出生点 ID（由 SceneDoor 设置）
    /// 例如 "FromRoom1", "FromKitchen", "Start" 等
    /// </summary>
    public static string TargetSpawnId = "";

    /// <summary>
    /// Reset all transition data（重置所有过渡数据）
    /// 通常在新游戏开始时调用
    /// </summary>
    public static void Reset()
    {
        TargetSpawnId = "";
    }
}