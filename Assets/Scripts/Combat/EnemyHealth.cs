using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float flashDuration = 0.08f;

    [Header("On Death")]
    [SerializeField] private GameObject emberPrefab;       // dropped ember (fuel + XP)
    [SerializeField] private GameObject deathBurstPrefab;  // particle explosion
    [SerializeField] private int embersDropped = 1;

    private float currentHealth;
    private bool dead;

    public bool IsElite { get; private set; }
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine flashRoutine;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void OnEnable()
    {
        currentHealth = maxHealth;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }

    public float HealthPercent => maxHealth > 0 ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

    // Set by the spawner from Balance.cs
    public void SetMaxHealth(float health)
    {
        maxHealth = health;
        currentHealth = health;
    }

    // Used by the spawner to make tougher "elite" Shades
    public void MakeElite(float healthMultiplier, int embers, Color tint)
    {
        IsElite = true;
        maxHealth *= healthMultiplier;
        currentHealth = maxHealth;
        embersDropped = embers;
        originalColor = tint;
        if (spriteRenderer != null) spriteRenderer.color = tint;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f)
        {
            return;
        }

        currentHealth -= amount;

        if (spriteRenderer != null && gameObject.activeInHierarchy)
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(FlashWhite());
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private IEnumerator FlashWhite()
    {
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
        flashRoutine = null;
    }

    // Dawn: the Shade dissolves into light. No embers, and it does not count as a kill.
    public void Banish()
    {
        if (dead) return;
        dead = true;
        if (deathBurstPrefab != null) Instantiate(deathBurstPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        Sfx.Play(Sfx.Kind.EnemyDie, 0.6f);
        // Explosion of particles
        if (deathBurstPrefab != null)
        {
            Instantiate(deathBurstPrefab, transform.position, Quaternion.identity);
        }

        // Drop embers, spread out a little
        if (emberPrefab != null)
        {
            for (int i = 0; i < embersDropped; i++)
            {
                Vector2 offset = embersDropped > 1 ? Random.insideUnitCircle * 0.6f : Vector2.zero;
                Instantiate(emberPrefab, transform.position + (Vector3)offset, Quaternion.identity);
            }
        }

        if (GameManager.Instance != null) GameManager.Instance.AddKill();
        Destroy(gameObject);
    }
}
