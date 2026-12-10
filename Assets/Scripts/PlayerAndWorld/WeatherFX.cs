using UnityEngine;

// Weather that matches the world theme, made with a ParticleSystem that follows the camera:
//   Forest  -> floating fireflies      Snow -> falling snowflakes      Crimson -> rising embers
public class WeatherFX : MonoBehaviour
{
    [SerializeField] private Sprite particleSprite;
    [SerializeField] private Material unlitMaterial;

    void Start()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        var go = new GameObject("Weather");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0, 0, 5f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var emission = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(cam.orthographicSize * cam.aspect * 2.2f, cam.orthographicSize * 2.2f, 0.1f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        GameSettings.ThemeColors c = GameSettings.Colors;
        switch (GameSettings.Theme)
        {
            case WorldTheme.Snow:       // snowflakes drift down and sideways
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startColor = new Color(0.95f, 0.98f, 1f, 0.9f);
                emission.rateOverTime = 28f;
                vel.x = new ParticleSystem.MinMaxCurve(-1.2f, -0.2f);
                vel.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.2f);
                break;
            case WorldTheme.Crimson:    // embers float up
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.15f), new Color(1f, 0.25f, 0.1f));
                emission.rateOverTime = 20f;
                vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                break;
            default:                    // fireflies wander slowly
                main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
                main.startColor = new ParticleSystem.MinMaxGradient(c.glow, new Color(1f, 0.95f, 0.5f));
                emission.rateOverTime = 10f;
                vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.5f);
                break;
        }

        // Fade in and out so particles never pop
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.8f), new GradientAlphaKey(0, 1) });
        col.color = grad;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        if (sheet.spriteCount > 0) sheet.SetSprite(0, particleSprite); else sheet.AddSprite(particleSprite);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = unlitMaterial;
        r.sortingOrder = 20;

        ps.Play();
        // Start with the screen already full of particles
        ps.Simulate(4f, true, true);
        ps.Play();
    }
}
