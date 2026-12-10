using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 8f;

    [Header("Dash (Space)")]
    public float dashSpeed = 24f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.8f;
    public float ghostInterval = 0.03f;   // how often an afterimage is left behind
    public float ghostFadeTime = 0.25f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveInput;
    private Vector2 lastMoveDir = Vector2.right;

    private float dashTimeLeft;
    private float dashCooldownLeft;
    private float ghostTimer;

    public bool IsDashing => dashTimeLeft > 0f;

    // Night 2: ice patches count how many are under the player. On ice we slide (slow steering) and move a bit slower.
    public int IceContacts;
    private Vector2 velocity;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;   // enemies bumping us must not spin the player
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // Reads WASD and Arrow keys (-1, 0, or 1)
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        // .normalized ensures diagonal speed equals straight speed
        moveInput = new Vector2(x, y).normalized;
        if (moveInput != Vector2.zero) lastMoveDir = moveInput;

        // Dash: a short burst in the direction you are moving
        dashCooldownLeft -= Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.Space) && dashCooldownLeft <= 0f)
        {
            dashTimeLeft = dashDuration;
            dashCooldownLeft = dashCooldown;
            ghostTimer = 0f;
        }
    }

    void FixedUpdate()
    {
        if (IsDashing)
        {
            rb.MovePosition(rb.position + lastMoveDir * dashSpeed * Time.fixedDeltaTime);
            dashTimeLeft -= Time.fixedDeltaTime;

            ghostTimer -= Time.fixedDeltaTime;
            if (ghostTimer <= 0f)
            {
                SpawnGhost();
                ghostTimer = ghostInterval;
            }
            return;
        }

        Vector2 wanted = moveInput * moveSpeed;
        if (IceContacts > 0)
            velocity = Vector2.Lerp(velocity, wanted * 0.85f, 2.2f * Time.fixedDeltaTime);   // slippery: slow to change direction
        else
            velocity = wanted;                                                              // normal: instant control
        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
    }

    // Leaves a fading copy of the player's sprite behind (the "afterimage" dash effect)
    void SpawnGhost()
    {
        if (spriteRenderer == null) return;

        // The player may be drawn by CharacterLook (the root sprite is empty): copy its body instead
        CharacterLook look = GetComponent<CharacterLook>();
        SpriteRenderer body = look != null ? look.Body : null;
        bool useBody = spriteRenderer.sprite == null && body != null;

        GameObject ghost = new GameObject("DashGhost");
        ghost.transform.SetPositionAndRotation(useBody ? body.transform.position : transform.position, transform.rotation);
        ghost.transform.localScale = useBody ? body.transform.lossyScale : transform.lossyScale;

        SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
        sr.sprite = useBody ? body.sprite : spriteRenderer.sprite;
        sr.sharedMaterial = spriteRenderer.sharedMaterial;
        sr.sortingLayerID = spriteRenderer.sortingLayerID;
        sr.sortingOrder = spriteRenderer.sortingOrder - 1;

        Color c = useBody ? body.color : spriteRenderer.color;
        c.a = 0.5f;
        sr.color = c;

        StartCoroutine(FadeGhost(sr));
    }

    IEnumerator FadeGhost(SpriteRenderer sr)
    {
        float startAlpha = sr.color.a;
        float t = 0f;
        while (t < ghostFadeTime)
        {
            t += Time.deltaTime;
            Color c = sr.color;
            c.a = Mathf.Lerp(startAlpha, 0f, t / ghostFadeTime);
            sr.color = c;
            yield return null;
        }
        Destroy(sr.gameObject);
    }
}
