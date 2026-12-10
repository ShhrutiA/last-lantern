using System.Collections.Generic;
using UnityEngine;

// A "Shade": a creature of the dark that hunts the player.
// - Chases the player and keeps a little space from other Shades (separation)
// - Is SLOWED inside the lantern's light (light = safety)
// - Cannot enter the Bonfire's safe zone
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float separationRadius = 1.1f;
    [SerializeField] private float separationForce = 4.5f;
    [SerializeField] private int contactDamage = 1;

    [Header("Fear of Light")]
    [Tooltip("Speed multiplier while inside the player's lantern light")]
    [SerializeField] private float speedInLight = 0.6f;

    private Rigidbody2D rb;
    private Transform playerTransform;
    private LanternLight playerLantern;
    private float speedMultiplier = 1f;   // elites are slower
    private readonly List<Collider2D> nearbyHits = new List<Collider2D>(24);
    private readonly ContactFilter2D contactFilter = ContactFilter2D.noFilter;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerLantern = playerObj.GetComponent<LanternLight>();
        }
    }

    public void SetContactDamage(int hits) { contactDamage = hits; }

    // Lantern Burst: shove this Shade away. While "knockTimeLeft" runs, normal chasing is paused.
    private Vector2 knockVelocity;
    private float knockTimeLeft;
    public void Knockback(Vector2 direction, float speed, float seconds)
    {
        knockVelocity = direction.normalized * speed;
        knockTimeLeft = seconds;
    }

    // Set by the spawner from Balance.cs
    public void SetBaseSpeed(float speed)
    {
        moveSpeed = speed;
    }

    // Used by the spawner to create bigger, slower "elite" Shades
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    private void FixedUpdate()
    {
        if (playerTransform == null || !playerTransform.gameObject.activeInHierarchy)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Being knocked back: fly in the pushed direction for a moment, then go back to chasing
        if (knockTimeLeft > 0f)
        {
            knockTimeLeft -= Time.fixedDeltaTime;
            rb.linearVelocity = knockVelocity;
            return;
        }

        // Safety: a Shade that ended up very far away is removed, so it can't clog the spawn cap
        if (Vector2.Distance(rb.position, playerTransform.position) > Balance.MaxSpawnDistanceFromPlayer)
        {
            Destroy(gameObject);
            return;
        }

        // The Bonfire is a safe zone: Shades are pushed out of it
        Bonfire fire = Bonfire.Instance;
        if (fire != null)
        {
            Vector2 fromFire = rb.position - (Vector2)fire.transform.position;
            if (fromFire.magnitude < fire.SafeRadius)
            {
                rb.linearVelocity = fromFire.normalized * moveSpeed * 1.5f;
                return;
            }
        }

        Vector2 toPlayer = (Vector2)playerTransform.position - rb.position;
        Vector2 seekDir = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.zero;

        // Inside the lantern light, Shades slow down
        float speed = moveSpeed * speedMultiplier;
        if (playerLantern != null && toPlayer.magnitude < playerLantern.Radius * 0.8f)
        {
            speed *= speedInLight;
        }

        Vector2 separationDir = ComputeSeparation();
        Vector2 desiredVelocity = (seekDir * speed) + (separationDir * separationForce);

        rb.linearVelocity = desiredVelocity;
    }

    private Vector2 ComputeSeparation()
    {
        nearbyHits.Clear();
        int count = Physics2D.OverlapCircle(rb.position, separationRadius, contactFilter, nearbyHits);
        Vector2 push = Vector2.zero;
        int neighbors = 0;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = nearbyHits[i];
            if (hit == null || hit.attachedRigidbody == rb) continue;
            if (!hit.CompareTag("Enemy")) continue;

            Vector2 away = rb.position - (Vector2)hit.transform.position;
            float dist = away.magnitude;
            if (dist > 0.0001f && dist < separationRadius)
            {
                float weight = (separationRadius - dist) / separationRadius;
                push += away.normalized * weight;
                neighbors++;
            }
        }

        return neighbors > 0 ? push / neighbors : Vector2.zero;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (collision.gameObject.TryGetComponent<PlayerHealth>(out PlayerHealth health))
            {
                health.TakeDamage(contactDamage);
            }
        }
    }
}
