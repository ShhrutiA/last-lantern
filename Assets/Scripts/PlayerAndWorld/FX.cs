using UnityEngine;

// Small visual-effect helpers shared by the new features (particle bursts, a circle sprite, an unlit material).
// Everything is created in code, so nothing needs to be assigned in the Inspector.
public static class FX
{
    static Sprite circle;
    static Sprite ringSprite;
    static Material unlit;

    // A soft white circle (used for danger zones, shockwaves, glowing eyes)
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    float a = Mathf.Clamp01((1f - d) * 6f);   // crisp edge, slightly soft
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circle;
        }
    }

    // A thin circle outline (crisp edge for danger zones)
    public static Sprite RingSprite
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.94f) / 0.04f);   // a band around the edge
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return ringSprite;
        }
    }

    // A material that ignores lighting, so glows stay bright in the dark
    public static Material Unlit
    {
        get
        {
            if (unlit != null) return unlit;
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            unlit = new Material(s);
            return unlit;
        }
    }

    // A one-shot burst of little glowing dots (ember pickup, rescue, defeat...)
    public static void Burst(Vector3 position, Color color, int count = 14, float speed = 3.5f, float life = 0.6f, float size = 0.16f)
    {
        var go = new GameObject("Burst");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = life;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        r.sortingOrder = 25;

        ps.Play();
        Object.Destroy(go, life + 1.5f);
    }

    // A ring that grows and fades (the lantern burst shockwave)
    public static void Ring(Vector3 position, Color color, float radius, float seconds)
    {
        var go = new GameObject("Shockwave");
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Circle;
        sr.sharedMaterial = Unlit;
        sr.sortingOrder = 24;
        go.AddComponent<RingFade>().Setup(sr, color, radius, seconds);
    }

    class RingFade : MonoBehaviour
    {
        SpriteRenderer sr; Color color; float radius, seconds, t;
        public void Setup(SpriteRenderer s, Color c, float r, float sec) { sr = s; color = c; radius = r; seconds = sec; }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / seconds);
            float d = Mathf.Lerp(0.3f, radius * 2f, 1f - (1f - k) * (1f - k));   // fast start, slow end
            transform.localScale = new Vector3(d, d, 1f);
            sr.color = new Color(color.r, color.g, color.b, color.a * (1f - k));
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
