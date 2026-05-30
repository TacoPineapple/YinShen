using UnityEngine;

/// <summary>
/// PlayerFootstep（主角脚步声）
/// Plays footstep audio at intervals while moving（移动时按间隔播放脚步声）
/// Mount on: Player GameObject
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerFootstep : MonoBehaviour
{
    [Header("Footstep Audio（脚步声）")]
    [Tooltip("脚步声音效，建议短促的木地板单步声")]
    public AudioClip footstepClip;

    [Header("Timing（节奏）")]
    [Tooltip("两次脚步之间的间隔（秒），越小走得越急")]
    public float stepInterval = 0.5f;

    [Header("Volume（音量）")]
    [Tooltip("脚步声音量")]
    [Range(0f, 1f)]
    public float volume = 0.6f;

    // Private（私有）
    private Rigidbody2D rb;
    private AudioSource audioSource;
    private float stepTimer = 0f;  // 计时器

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // Auto-create AudioSource（自动创建音源）
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;  // 2D 音效
        audioSource.volume = volume;
    }

    void Update()
    {
        // Check if moving（判断是否在移动）
        // Use velocity magnitude（用速度大小判断，避免按键松开瞬间还在响）
        bool isMoving = Mathf.Abs(rb.velocity.x) > 0.1f;

        if (isMoving)
        {
            stepTimer += Time.deltaTime;

            // Time to play next step（到达间隔时间，播放下一步）
            if (stepTimer >= stepInterval)
            {
                PlayStep();
                stepTimer = 0f;
            }
        }
        else
        {
            // Reset when stop（停止时重置计时器，下次一启动就立即响）
            stepTimer = stepInterval;
        }
    }

    private void PlayStep()
    {
        if (footstepClip == null || audioSource == null) return;

        // Slight pitch variation to avoid robotic feel（轻微随机音调，让脚步声不那么机械）
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(footstepClip, volume);
    }
}