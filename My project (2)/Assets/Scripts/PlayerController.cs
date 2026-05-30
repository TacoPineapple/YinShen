using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings（移动参数）")]
    public float moveSpeed = 2.5f;

    [Header("Block Conditions（屏蔽输入的条件）")]
    public bool blockDuringDialogue = true;
    public bool blockDuringPause = true;
    public bool blockDuringAcquire = true;

    private Rigidbody2D rb;
    private bool facingRight = true;

    void Awake() { rb = GetComponent<Rigidbody2D>(); }

    void Update()
    {
        if (IsBlocked()) return;

        float h = Input.GetAxisRaw("Horizontal");
        if (h > 0.01f && !facingRight) Flip();
        else if (h < -0.01f && facingRight) Flip();
    }

    void FixedUpdate()
    {
        if (IsBlocked()) { rb.velocity = Vector2.zero; return; }
        float h = Input.GetAxisRaw("Horizontal");
        rb.velocity = new Vector2(h * moveSpeed, 0f);
    }

    private bool IsBlocked()
    {
        if (blockDuringPause && PauseManager.Instance != null && PauseManager.Instance.IsPaused)
            return true;

        if (blockDuringDialogue && DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return true;

        if (blockDuringAcquire && ItemAcquireUI.IsAcquiring)
            return true;

        // ⭐ LockedContainer sequence（互动序列中禁止移动）
        if (LockedContainer.IsInSequence)
            return true;

        return false;
    }

    private void Flip()
    {
        facingRight = !facingRight;
        Vector3 s = transform.localScale;
        s.x *= -1;
        transform.localScale = s;
    }
}