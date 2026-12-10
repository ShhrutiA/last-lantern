using UnityEngine;

// A ScriptableObject: a little data file (an "asset") describing one wanderer.
// Designers can edit the name, story lines, look and gift in the Inspector without touching code.
// Create more with:  right-click in Project > Create > Last Lantern > Wanderer
public enum AllyGift { Warmth, Shelter, Lucky }

[CreateAssetMenu(fileName = "NewWanderer", menuName = "Last Lantern/Wanderer")]
public class WandererData : ScriptableObject
{
    public string displayName = "Wanderer";
    [TextArea(2, 4)] public string[] storyLines = { "..." };
    public int colorIndex;
    public int hatIndex;
    public int eyesIndex;
    public float distanceFromFire = 25f;

    [Header("Gift once they are safe at the fire")]
    public AllyGift gift;
    public string giftDescription = "";
}
