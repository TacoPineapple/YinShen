using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// ButtonHoverSound（按钮悬停音效）
/// Plays a sound when mouse enters the button
/// 鼠标移到按钮上时播放音效
/// Mount on（挂载于）: Each Button GameObject（每个按钮物体）
/// </summary>
public class ButtonHoverSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [Header("Sound Clips（音效）")]
    [Tooltip("Mouse enter sound（鼠标进入音效，咔哒声）")]
    public AudioClip hoverClip;

    [Tooltip("Mouse click sound（鼠标点击音效，可选）")]
    public AudioClip clickClip;

    [Header("Volume（音量）")]
    [Range(0f, 1f)]
    public float volume = 0.5f;

    /// <summary>
    /// Called when mouse enters the button area
    /// 鼠标进入按钮范围时被调用
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        PlayClip(hoverClip);
    }

    /// <summary>
    /// Called when button is clicked
    /// 按钮被点击时调用
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        PlayClip(clickClip);
    }

    /// <summary>
    /// Play a clip via AmbientPlayer (cross-scene safe)
    /// 通过 AmbientPlayer 播放音效（跨场景安全）
    /// </summary>
    private void PlayClip(AudioClip clip)
    {
        if (clip == null) return;

        if (AmbientPlayer.Instance != null)
        {
            AmbientPlayer.Instance.PlaySFX(clip, volume);
        }
        else
        {
            // Fallback: log warning（兜底：警告）
            Debug.LogWarning("[ButtonHoverSound] AmbientPlayer 不存在，无法播放按钮音效");
        }
    }
}