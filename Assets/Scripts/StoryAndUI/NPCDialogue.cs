using UnityEngine;

// Makes any character talkable: walk close, press E, and their lines appear in the dialogue box.
// Used by the Keeper at the Bonfire and by every Wanderer.
public class NPCDialogue : MonoBehaviour
{
    public string npcName = "Stranger";
    public bool locked;   // true = cannot be talked to yet (e.g. Mira while her guardian is alive)
    [TextArea(2, 4)] public string[] lines = { "..." };
    [SerializeField] private float talkRadius = 2f;

    // Other scripts can react when a conversation ends (e.g. Wanderer starts following)
    public event System.Action OnDialogueFinished;

    private Transform player;
    private bool showingPrompt;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null || DialogueUI.Instance == null) return;

        bool canTalk = !locked && !CombatTime.Active && !DialogueUI.IsOpen && Time.frameCount != DialogueUI.ClosedFrame && !LevelUpUI.IsOpen && Time.timeScale > 0f &&
                       player.gameObject.activeInHierarchy &&
                       Vector2.Distance(transform.position, player.position) < talkRadius;

        // Show / hide the "Press E" hint at the bottom of the screen
        if (canTalk != showingPrompt && GameHUD.Instance != null)
        {
            GameHUD.Instance.SetPrompt(canTalk ? "Press  E  to talk to " + npcName : null, this);
            showingPrompt = canTalk;
        }

        if (canTalk && Input.GetKeyDown(KeyCode.E))
        {
            Talk();
        }
    }

    public void Talk()
    {
        if (GameHUD.Instance != null) GameHUD.Instance.SetPrompt(null, this);
        showingPrompt = false;
        DialogueUI.Instance.Show(npcName, lines, () => OnDialogueFinished?.Invoke());
    }
}
