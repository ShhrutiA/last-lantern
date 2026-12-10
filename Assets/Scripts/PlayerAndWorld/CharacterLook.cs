using UnityEngine;

// Builds a "Lanternling" out of simple shapes: a bean body, big eyes, little feet and a hat.
// Used by the player (with the choices from the Character screen), the wanderers and the Keeper.
// It also animates them: waddle when walking, breathe when idle, eyes look where they walk.
public class CharacterLook : MonoBehaviour
{
    [Header("Look (ignored if Use Player Data is on)")]
    public bool usePlayerData;
    public int colorIndex;
    public int hatIndex;
    public int eyesIndex;
    public Color? customColor;   // set from code for NPCs with special colours

    [Header("Shapes")]
    [SerializeField] private Sprite circle;
    [SerializeField] private Sprite square;
    [SerializeField] private Sprite triangle;
    [SerializeField] private Sprite capsule;
    [SerializeField] private Material litMaterial;
    [SerializeField] private Material unlitMaterial;
    [SerializeField] private int sortingOrder = 1;

    private Transform visual;           // everything we build goes under this
    private Transform leftFoot, rightFoot;
    private Transform leftPupil, rightPupil;
    private Vector3 lastPosition;
    private float walkTime;
    private float facing = 1f;
    private SpriteRenderer rootRenderer;
    private float lastAlpha = 1f;
    private readonly System.Collections.Generic.Dictionary<SpriteRenderer, float> baseAlpha = new System.Collections.Generic.Dictionary<SpriteRenderer, float>();

    public SpriteRenderer Body { get; private set; }

    void Start()
    {
        if (visual == null) Build();
        lastPosition = transform.position;
    }

    public void Build()
    {
        if (usePlayerData)
        {
            CharacterData.Load();
            colorIndex = CharacterData.ColorIndex;
            hatIndex = CharacterData.HatIndex;
            eyesIndex = CharacterData.EyesIndex;
        }

        baseAlpha.Clear();
        lastAlpha = 1f;
        if (visual != null) DestroyImmediate(visual.gameObject);
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        Color bodyColor = customColor ?? CharacterData.Colors[Mathf.Clamp(colorIndex, 0, CharacterData.Colors.Length - 1)];
        Color darker = bodyColor * 0.7f; darker.a = 1f;

        // Feet (drawn behind the body)
        leftFoot = Part("LeftFoot", circle, darker, new Vector2(-0.2f, -0.55f), new Vector2(0.28f, 0.18f), -1, true).transform;
        rightFoot = Part("RightFoot", circle, darker, new Vector2(0.2f, -0.55f), new Vector2(0.28f, 0.18f), -1, true).transform;

        // Bean body + a little shine
        Body = Part("Body", capsule, bodyColor, Vector2.zero, new Vector2(0.9f, 0.58f), 0, true);
        Part("Shine", circle, new Color(1, 1, 1, 0.25f), new Vector2(-0.22f, 0.25f), new Vector2(0.15f, 0.22f), 1, true);

        BuildEyes(bodyColor);
        BuildHat(bodyColor);
    }

    void BuildEyes(Color bodyColor)
    {
        // Eyes are UNLIT so they glow softly in the dark, like the Shades' red eyes
        Color eyeWhite = new Color(1f, 1f, 0.95f);
        Color pupil = new Color(0.1f, 0.08f, 0.12f);

        if (eyesIndex == 1) // Happy: ^ ^
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var a = Part("HappyEye", square, pupil, new Vector2(s * 0.17f - 0.05f, 0.17f), new Vector2(0.14f, 0.045f), 2, false);
                a.transform.localRotation = Quaternion.Euler(0, 0, 40);
                var b = Part("HappyEye", square, pupil, new Vector2(s * 0.17f + 0.05f, 0.17f), new Vector2(0.14f, 0.045f), 2, false);
                b.transform.localRotation = Quaternion.Euler(0, 0, -40);
            }
            return;
        }

        Part("LeftEye", circle, eyeWhite, new Vector2(-0.17f, 0.15f), Vector2.one * 0.3f, 2, false);
        Part("RightEye", circle, eyeWhite, new Vector2(0.17f, 0.15f), Vector2.one * 0.3f, 2, false);
        leftPupil = Part("LeftPupil", circle, pupil, new Vector2(-0.17f, 0.15f), Vector2.one * 0.14f, 3, false).transform;
        rightPupil = Part("RightPupil", circle, pupil, new Vector2(0.17f, 0.15f), Vector2.one * 0.14f, 3, false).transform;

        if (eyesIndex == 2) // Sleepy: eyelids cover the top half
        {
            Color lid = bodyColor * 0.85f; lid.a = 1f;
            Part("Lid", square, lid, new Vector2(-0.17f, 0.24f), new Vector2(0.32f, 0.16f), 4, true);
            Part("Lid", square, lid, new Vector2(0.17f, 0.24f), new Vector2(0.32f, 0.16f), 4, true);
        }
        else if (eyesIndex == 3) // Angry: slanted brows
        {
            var l = Part("Brow", square, pupil, new Vector2(-0.16f, 0.33f), new Vector2(0.26f, 0.06f), 4, false);
            l.transform.localRotation = Quaternion.Euler(0, 0, -20);
            var r = Part("Brow", square, pupil, new Vector2(0.16f, 0.33f), new Vector2(0.26f, 0.06f), 4, false);
            r.transform.localRotation = Quaternion.Euler(0, 0, 20);
        }
    }

    void BuildHat(Color bodyColor)
    {
        switch (hatIndex)
        {
            case 1: // Leaf
                var leaf = Part("Leaf", circle, new Color(0.35f, 0.85f, 0.35f), new Vector2(0.08f, 0.66f), new Vector2(0.22f, 0.4f), 5, true);
                leaf.transform.localRotation = Quaternion.Euler(0, 0, -35);
                Part("Stem", square, new Color(0.3f, 0.5f, 0.2f), new Vector2(0f, 0.56f), new Vector2(0.05f, 0.12f), 5, true);
                break;
            case 2: // Beanie with a pom-pom
                Color wool = new Color(0.9f, 0.25f, 0.3f);
                Part("Beanie", circle, wool, new Vector2(0, 0.45f), new Vector2(0.86f, 0.5f), 5, true);
                Part("Band", square, wool * 0.8f + new Color(0, 0, 0, 1), new Vector2(0, 0.38f), new Vector2(0.9f, 0.12f), 6, true);
                Part("PomPom", circle, Color.white, new Vector2(0, 0.74f), Vector2.one * 0.2f, 6, true);
                break;
            case 3: // Crown
                Color gold = new Color(1f, 0.82f, 0.25f);
                Part("CrownBase", square, gold, new Vector2(0, 0.6f), new Vector2(0.55f, 0.14f), 5, false);
                for (int i = -1; i <= 1; i++)
                    Part("CrownSpike", triangle, gold, new Vector2(i * 0.19f, 0.73f), new Vector2(0.17f, 0.2f), 5, false);
                Part("Gem", circle, new Color(1f, 0.3f, 0.4f), new Vector2(0, 0.6f), Vector2.one * 0.08f, 6, false);
                break;
            case 4: // Horns
                Color horn = new Color(0.75f, 0.2f, 0.2f);
                var hl = Part("Horn", triangle, horn, new Vector2(-0.26f, 0.62f), new Vector2(0.16f, 0.3f), 5, true);
                hl.transform.localRotation = Quaternion.Euler(0, 0, 20);
                var hr = Part("Horn", triangle, horn, new Vector2(0.26f, 0.62f), new Vector2(0.16f, 0.3f), 5, true);
                hr.transform.localRotation = Quaternion.Euler(0, 0, -20);
                break;
            case 5: // Flower
                Vector2 c = new Vector2(0.22f, 0.58f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    Part("Petal", circle, new Color(1f, 0.55f, 0.8f), c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.09f, Vector2.one * 0.13f, 5, true);
                }
                Part("FlowerCentre", circle, new Color(1f, 0.85f, 0.3f), c, Vector2.one * 0.1f, 6, true);
                break;
            case 6: // Hood (worn by the Keeper)
                Color hood = new Color(0.35f, 0.22f, 0.18f);
                Part("Hood", circle, hood, new Vector2(0, 0.32f), new Vector2(1.02f, 0.75f), -1, true);
                Part("HoodTip", triangle, hood, new Vector2(0, 0.72f), new Vector2(0.3f, 0.25f), -1, true);
                break;
        }
    }

    // Creates one shape as a child of "Visual"
    SpriteRenderer Part(string name, Sprite sprite, Color color, Vector2 pos, Vector2 scale, int order, bool lit)
    {
        var go = new GameObject(name);
        go.transform.SetParent(visual, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sharedMaterial = lit ? litMaterial : unlitMaterial;
        sr.sortingOrder = sortingOrder + order;
        return sr;
    }

    void LateUpdate()
    {
        if (visual == null) return;

        // The player blinks after a hit by changing the alpha of the (empty) root sprite: copy it to every part
        if (rootRenderer == null) rootRenderer = GetComponent<SpriteRenderer>();
        if (rootRenderer != null && rootRenderer.sprite == null)
        {
            float a = rootRenderer.color.a;
            if (Mathf.Abs(a - lastAlpha) > 0.001f)
            {
                lastAlpha = a;
                foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>())
                {
                    Color c = sr.color;
                    if (!baseAlpha.TryGetValue(sr, out float original)) { original = c.a; baseAlpha[sr] = original; }
                    c.a = original * a;
                    sr.color = c;
                }
            }
        }

        // How fast are we moving? (works for the player and NPCs alike)
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        float speed = Time.deltaTime > 0 ? delta.magnitude / Time.deltaTime : 0f;
        bool walking = speed > 0.5f;

        if (Mathf.Abs(delta.x) > 0.001f) facing = Mathf.Sign(delta.x);

        if (walking)
        {
            // Waddle: bounce, tilt side to side, feet step
            walkTime += Time.deltaTime * 14f;
            visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(walkTime)) * 0.07f, 0);
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(walkTime) * 7f);
            leftFoot.localPosition = new Vector3(-0.2f, -0.55f + Mathf.Max(0, Mathf.Sin(walkTime)) * 0.08f, 0);
            rightFoot.localPosition = new Vector3(0.2f, -0.55f + Mathf.Max(0, -Mathf.Sin(walkTime)) * 0.08f, 0);
        }
        else
        {
            // Idle: gentle breathing
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.Lerp(visual.localRotation, Quaternion.identity, 10f * Time.deltaTime);
        }
        float breathe = walking ? 1f : 1f + Mathf.Sin(Time.time * 3f) * 0.025f;
        visual.localScale = new Vector3(facing, breathe, 1f);

        // Pupils look in the walking direction
        if (leftPupil != null)
        {
            Vector2 look = walking ? new Vector2(Mathf.Abs(delta.x) > 0.001f ? 1f : 0f, Mathf.Sign(delta.y) * (Mathf.Abs(delta.y) > 0.001f ? 1f : 0f)) * 0.05f : Vector2.zero;
            leftPupil.localPosition = new Vector3(-0.17f + look.x, 0.15f + look.y, 0);
            rightPupil.localPosition = new Vector3(0.17f + look.x, 0.15f + look.y, 0);
        }
    }
}
