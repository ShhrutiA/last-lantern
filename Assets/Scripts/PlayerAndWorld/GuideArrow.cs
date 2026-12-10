using UnityEngine;

// A small arrow circling the player that points to where you should go:
// - to the nearest lost wanderer, or
// - back to the Bonfire if wanderers are following you.
public class GuideArrow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float orbitDistance = 1.3f;
    [SerializeField] private float hideWhenCloserThan = 4f;   // target is already on screen

    private SpriteRenderer arrowRenderer;

    void Awake()
    {
        arrowRenderer = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        Transform target = FindTarget();
        bool show = target != null && player != null && player.gameObject.activeInHierarchy &&
                    Vector2.Distance(player.position, target.position) > hideWhenCloserThan;

        arrowRenderer.enabled = show;
        if (!show) return;

        Vector2 dir = ((Vector2)(target.position - player.position)).normalized;
        transform.position = player.position + (Vector3)(dir * orbitDistance);

        // The triangle sprite points up, so subtract 90 degrees
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // Gentle pulse so it catches the eye
        float s = 0.35f + Mathf.Sin(Time.time * 6f) * 0.04f;
        transform.localScale = new Vector3(s, s, 1f);
    }

    Transform FindTarget()
    {
        if (player == null) return null;

        // Story Mode: point at the next mission
        if (MissionManager.Instance != null && MissionManager.Instance.HasMissions)
            return MissionManager.Instance.CurrentTarget;

        // Endless Mode has no missions: when the light runs low, point back to the Bonfire
        if (GameSettings.Mode == GameMode.Endless && Bonfire.Instance != null)
        {
            PlayerHealth ph = player.GetComponent<PlayerHealth>();
            if (ph != null && ph.FuelPercent < 0.5f) return Bonfire.Instance.transform;
        }

        // Someone is following you → head home
        foreach (Wanderer w in Wanderer.All)
            if (w.IsFollowing && Bonfire.Instance != null) return Bonfire.Instance.transform;

        // Otherwise → nearest wanderer still lost in the dark
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Wanderer w in Wanderer.All)
        {
            if (!w.IsLost) continue;
            float d = Vector2.Distance(player.position, w.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = w.transform;
            }
        }
        return best;
    }
}
