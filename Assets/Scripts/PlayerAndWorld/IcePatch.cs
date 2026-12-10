using UnityEngine;

// Night 2 hazard: a patch of ice. While the player stands on it, steering becomes slippery and slower.
// It is just a trigger Collider2D: OnTriggerEnter2D / OnTriggerExit2D tell PlayerMovement when we step on / off.
[RequireComponent(typeof(CircleCollider2D))]
public class IcePatch : MonoBehaviour
{
    static bool warned;

    // Scatters some patches around the camp (called by GameManager on the snow night)
    public static void Scatter(int count)
    {
        var rng = new System.Random(12345);   // fixed seed: same layout every run
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float dist = 9f + (float)rng.NextDouble() * 22f;
            var go = new GameObject("IcePatch");
            go.transform.position = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * dist;
            go.transform.localScale = Vector3.one * (3.2f + (float)rng.NextDouble() * 1.6f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FX.Circle;
            sr.sharedMaterial = FX.Unlit;
            sr.color = new Color(0.55f, 0.85f, 1f, 0.45f);
            sr.sortingOrder = 1;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            go.AddComponent<IcePatch>();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || !other.TryGetComponent(out PlayerMovement move)) return;
        move.IceContacts++;
        if (!warned && GameManager.Instance != null)
        {
            warned = true;
            GameManager.Instance.ShowMessage("Ice! You slide when you steer.");
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || !other.TryGetComponent(out PlayerMovement move)) return;
        move.IceContacts = Mathf.Max(0, move.IceContacts - 1);
    }
}
