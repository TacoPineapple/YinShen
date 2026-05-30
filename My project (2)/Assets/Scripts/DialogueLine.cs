using UnityEngine;

/// <summary>
/// DialogueLine（单行对话数据）
/// One line of a multi-line dialogue（多句对话中的一句）
/// Used by DialogueManager.ShowDialogueLines()
/// 由 DialogueManager.ShowDialogueLines() 使用
/// 
/// [System.Serializable] makes it editable in Unity Inspector
/// [System.Serializable] 让它可以在 Unity 检查器中编辑
/// </summary>
[System.Serializable]
public class DialogueLine
{
    [Header("Speaker（说话人）")]
    [Tooltip("说话人姓名（留空则不显示姓名行）")]
    public string speakerName = "";

    [Header("Content（对话内容）")]
    [Tooltip("对话内容，支持富文本，如 <color=#ff0000>红字</color>")]
    [TextArea(2, 5)]
    public string message = "";

    [Header("Optional Overrides（可选覆盖参数）")]
    [Tooltip("此句的字速（秒/字），<=0 则用默认值")]
    public float typeSpeedOverride = 0f;

    [Tooltip("此句说完后额外停顿（秒），增加节奏感")]
    public float pauseAfter = 0f;

    [Tooltip("此句说完后是否自动进入下一句（不需要玩家按空格）")]
    public bool autoAdvance = false;
}