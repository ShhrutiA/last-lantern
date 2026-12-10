using UnityEngine;

public abstract class AutoWeaponBase : MonoBehaviour
{
    [Header("Base Stats")]
    [SerializeField] protected float cooldown = 1.0f;
    [SerializeField] protected float damage = 15f;
    [SerializeField] protected int weaponLevel = 1;

    protected float timer;

    protected virtual void OnEnable()
    {
        timer = 0f;
    }

    protected virtual void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (TryFire())
            {
                timer = Mathf.Max(0.05f, cooldown);
            }
            else
            {
                timer = 0.05f;
            }
        }
    }

    public void MultiplyDamage(float factor) { damage *= factor; }

    public virtual void LevelUp()
    {
        weaponLevel++;
        damage *= 1.2f;
        cooldown = Mathf.Max(0.15f, cooldown * 0.9f);
    }

    protected abstract bool TryFire();
}
