using UnityEngine;

// J = punch, K = kick, L = push: usable in the normal game (for example against the Hollow King).
// During a COMBAT TIME duel, CombatTime handles these keys itself, so this stays quiet.
public class PlayerMelee : MonoBehaviour
{
    float cdPunch, cdKick, cdPush;

    void Update()
    {
        cdPunch -= Time.deltaTime; cdKick -= Time.deltaTime; cdPush -= Time.deltaTime;
        if (CombatTime.Active || Time.timeScale <= 0f || DialogueUI.IsOpen || LevelUpUI.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.J) && cdPunch <= 0f) { cdPunch = 0.35f; Hit(3.0f, 6f, 1.1f, false); }
        if (Input.GetKeyDown(KeyCode.K) && cdKick <= 0f)  { cdKick = 0.9f;  Hit(3.5f, 14f, 1.6f, false); }
        if (Input.GetKeyDown(KeyCode.L) && cdPush <= 0f)  { cdPush = 3.0f;  Hit(3.6f, 3f, 2.2f, true); }
    }

    // hits every enemy within 'reach' of the player's body edge (the huge Hollow King counts from its edge)
    void Hit(float reach, float damage, float ringSize, bool push)
    {
        Sfx.Play(Sfx.Kind.Swing, 0.7f);
        FX.Ring(transform.position, push ? new Color(0.6f, 0.9f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.55f), ringSize, 0.18f);
        foreach (Collider2D c in Physics2D.OverlapCircleAll(transform.position, reach))
        {
            EnemyHealth h = c.GetComponent<EnemyHealth>();
            if (h == null) continue;
            h.TakeDamage(damage);
            Sfx.Play(Sfx.Kind.Hit, 0.8f);
            FX.Burst(c.transform.position, new Color(1f, 0.95f, 0.8f), 8, 4f, 0.3f, 0.15f);
            if (push && !h.IsElite)
            {
                Enemy e = c.GetComponent<Enemy>();
                if (e != null) e.Knockback(((Vector2)c.transform.position - (Vector2)transform.position).normalized, 22f, 0.25f);
            }
        }
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.08f, 0.08f);
    }
}
