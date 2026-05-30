using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// SaveData（存档数据）
/// Stores all data needed to restore game state
/// 存储恢复游戏状态所需的全部数据
/// </summary>
[System.Serializable]
public class SaveData
{
    // Meta（元数据）
    public string saveTime;           // 存档时间
    public string sceneName;          // 当前场景名

    // Player（玩家）
    public float playerPosX;
    public float playerPosY;

    // Inventory（背包）
    public List<string> itemIds = new List<string>();

    // Container states（容器状态：哪些柜子已被打开）
    public List<ContainerSaveState> containerStates = new List<ContainerSaveState>();

    /// <summary>
    /// Create a new save with current time（创建带当前时间的新存档）
    /// </summary>
    public SaveData()
    {
        saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

/// <summary>
/// ContainerSaveState（单个容器的存档状态）
/// </summary>
[System.Serializable]
public class ContainerSaveState
{
    public string containerName;      // 物体的 name（如 "OldCabinet"）
    public bool hasBeenOpened;        // 是否已被打开
}