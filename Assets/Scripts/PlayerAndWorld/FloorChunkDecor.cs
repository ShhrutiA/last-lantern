using UnityEngine;
using UnityEngine.Rendering.Universal;

// Sits on each FloorChunk. Colours the ground for the chosen World Theme
// and scatters trees/rocks and a few glowing plants so the world feels alive.
public class FloorChunkDecor : MonoBehaviour
{
    [SerializeField] private Sprite treeSprite;    // circle
    [SerializeField] private Sprite rockSprite;    // square
    [SerializeField] private Sprite glowSprite;    // soft glow
    [SerializeField] private Material unlitMaterial;

    [SerializeField] private int decorCount = 18;
    [SerializeField] private int glowCount = 3;

    void Start()
    {
        GameSettings.ThemeColors colors = GameSettings.Colors;

        // 1) Tint the ground (keeps the original light/dark pattern of the tiles)
        SpriteRenderer[] tiles = GetComponentsInChildren<SpriteRenderer>();
        int baseOrder = int.MinValue;   // decorations go just above the highest floor tile
        foreach (SpriteRenderer tile in tiles)
        {
            float shade = tile.color.grayscale + 0.5f;
            tile.color = colors.floor * shade;
            baseOrder = Mathf.Max(baseOrder, tile.sortingOrder);
        }

        // The chunk is scaled up (e.g. 20x), so divide by its scale to place things in world units
        float chunkSize = transform.lossyScale.x;
        // 2) Trees and rocks
        for (int i = 0; i < decorCount; i++)
        {
            bool isTree = Random.value < 0.6f;
            float size = isTree ? Random.Range(0.8f, 1.8f) : Random.Range(0.3f, 0.7f);
            Color c = colors.decor * Random.Range(0.8f, 1.2f);
            c.a = 1f;

            SpriteRenderer sr = CreateChild(isTree ? "Tree" : "Rock", isTree ? treeSprite : rockSprite,
                                            size, chunkSize, baseOrder + 1);
            sr.color = c;
            sr.sharedMaterial = tiles[0].sharedMaterial;   // lit: only visible in the light
            if (!isTree) sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
        }

        // 3) Glowing plants / crystals: little lights scattered in the dark
        for (int i = 0; i < glowCount; i++)
        {
            SpriteRenderer sr = CreateChild("Glow", glowSprite, 0.6f, chunkSize, baseOrder + 2);
            sr.color = colors.glow;
            sr.sharedMaterial = unlitMaterial;   // unlit: always visible, like it glows

            Light2D light = sr.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = colors.glow;
            light.intensity = 0.8f;
            light.pointLightOuterRadius = 2.2f;
            light.pointLightInnerRadius = 0.2f;
        }
    }

    SpriteRenderer CreateChild(string name, Sprite sprite, float worldSize, float chunkSize, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(Random.Range(-0.48f, 0.48f), Random.Range(-0.48f, 0.48f), 0f);
        float s = worldSize / chunkSize;
        go.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }
}
