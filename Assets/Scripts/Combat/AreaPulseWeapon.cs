using System.Collections;
using UnityEngine;

public class AreaPulseWeapon : AutoWeaponBase
{
    [Header("Pulse Settings")]
    [SerializeField] private float pulseRadius = 2.6f;
    [SerializeField] private float visualDuration = 0.14f;
    [SerializeField] private Color pulseColor = new Color(0.2f, 0.85f, 1f, 0.35f);
    [Tooltip("Use an Unlit material so the pulse glows in the dark")]
    [SerializeField] private Material pulseMaterial;

    private GameObject pulseVisual;
    private SpriteRenderer pulseRenderer;
    private Coroutine visualRoutine;

    protected override void OnEnable()
    {
        base.OnEnable();
        EnsurePulseVisual();
    }

    public override void LevelUp()
    {
        base.LevelUp();
        pulseRadius += 0.3f;
    }

    protected override bool TryFire()
    {
        EnsurePulseVisual();

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, pulseRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].CompareTag("Enemy"))
            {
                EnemyHealth enemyHealth = hits[i].GetComponentInParent<EnemyHealth>();
                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(damage);
                }
            }
        }

        if (visualRoutine != null)
        {
            StopCoroutine(visualRoutine);
        }
        visualRoutine = StartCoroutine(ShowPulseRing());
        return true;
    }

    private void EnsurePulseVisual()
    {
        if (pulseVisual != null)
        {
            return;
        }

        pulseVisual = new GameObject("PulseVisual");
        pulseVisual.transform.SetParent(transform, false);
        pulseVisual.transform.localPosition = Vector3.zero;

        pulseRenderer = pulseVisual.AddComponent<SpriteRenderer>();
        pulseRenderer.sprite = CreateCircleSprite(128);
        if (pulseMaterial != null) pulseRenderer.sharedMaterial = pulseMaterial;
        pulseRenderer.color = pulseColor;
        pulseRenderer.sortingOrder = 5;

        float diameter = pulseRadius * 2f;
        pulseVisual.transform.localScale = new Vector3(diameter, diameter, 1f);
        pulseVisual.SetActive(false);
    }

    private IEnumerator ShowPulseRing()
    {
        float diameter = pulseRadius * 2f;
        pulseVisual.transform.localScale = new Vector3(diameter * 0.4f, diameter * 0.4f, 1f);
        pulseVisual.SetActive(true);

        float elapsed = 0f;
        while (elapsed < visualDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / visualDuration);
            float currentDiameter = Mathf.Lerp(diameter * 0.4f, diameter, t);
            pulseVisual.transform.localScale = new Vector3(currentDiameter, currentDiameter, 1f);
            yield return null;
        }

        pulseVisual.SetActive(false);
        visualRoutine = null;
    }

    private static Sprite CreateCircleSprite(int resolution)
    {
        Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        float radius = resolution * 0.5f;
        float center = radius - 0.5f;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                // A bright ring at the edge with a faint fill inside (looks like a shockwave)
                float ring = Mathf.Clamp01(1f - Mathf.Abs(dist - radius * 0.88f) / (radius * 0.12f));
                float alpha = dist <= radius ? Mathf.Max(ring, 0.25f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(
            tex,
            new Rect(0, 0, resolution, resolution),
            new Vector2(0.5f, 0.5f),
            resolution
        );
    }
}
