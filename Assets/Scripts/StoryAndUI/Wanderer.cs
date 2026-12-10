using System.Collections.Generic;
using UnityEngine;

// A lost wanderer in the dark.
// Lost → (talk to them) → Following you → (reach the Bonfire) → Rescued
[RequireComponent(typeof(NPCDialogue))]
public class Wanderer : MonoBehaviour
{
    public enum State { Lost, Following, Rescued }

    // Every wanderer in the scene (used by GuideArrow and GameManager)
    public static readonly List<Wanderer> All = new List<Wanderer>();

    [SerializeField] private float followSpeed = 7.5f;
    [SerializeField] private float followDistance = 1.4f;
    [SerializeField] private GameObject questMarker;   // the bobbing "!" above their head

    [Tooltip("What they say after they start following you")]
    [TextArea] public string[] followingLines = { "Lead the way. I'm right behind you." };
    [Tooltip("What they say once they are safe at the fire")]
    [TextArea] public string[] rescuedLines = { "Thank you... it's warm here." };

    private State state = State.Lost;
    private NPCDialogue dialogue;
    private Transform player;
    private Vector3 seat;
    private int followIndex;   // 0 = first in line behind the player, 1 = second...

    public bool IsLost => state == State.Lost;
    public bool IsFollowing => state == State.Following;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        dialogue = GetComponent<NPCDialogue>();
        dialogue.OnDialogueFinished += OnTalkedTo;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    // Used on later nights: an ally rescued earlier is already sitting by the fire
    public void StartRescued()
    {
        state = State.Rescued;
        seat = Bonfire.Instance.GetNextSeat();
        transform.position = seat;
        dialogue.lines = rescuedLines;
        if (questMarker != null) questMarker.SetActive(false);
    }

    void OnTalkedTo()
    {
        if (state != State.Lost) return;

        state = State.Following;
        followIndex = CountFollowers() - 1;
        dialogue.lines = followingLines;
        if (questMarker != null) questMarker.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.ShowMessage(dialogue.npcName + " is following you!");
    }

    void Update()
    {
        // (the "!" marker bobs by itself: it has an Animator)
        if (state == State.Following && player != null)
        {
            // Walk behind the player, keeping a little distance (followers form a line)
            float myDistance = followDistance + followIndex * 0.9f;
            Vector3 toPlayer = player.position - transform.position;
            if (toPlayer.magnitude > myDistance)
            {
                Vector3 goal = player.position - toPlayer.normalized * myDistance;
                transform.position = Vector3.MoveTowards(transform.position, goal, followSpeed * Time.deltaTime);
            }

            // Made it home! (a bit of extra range, because followers walk behind the player)
            if (Bonfire.Instance != null &&
                Vector2.Distance(transform.position, Bonfire.Instance.transform.position) < Bonfire.Instance.SafeRadius + 3f)
            {
                Rescue();
            }
        }
        else if (state == State.Rescued)
        {
            // Walk to a seat by the fire
            transform.position = Vector3.MoveTowards(transform.position, seat, 3f * Time.deltaTime);
        }
    }

    void Rescue()
    {
        state = State.Rescued;
        seat = Bonfire.Instance.GetNextSeat();
        dialogue.lines = rescuedLines;
        if (GameManager.Instance != null) GameManager.Instance.WandererRescued(dialogue.npcName);
    }

    int CountFollowers()
    {
        int count = 0;
        foreach (Wanderer w in All) if (w.IsFollowing) count++;
        return count;
    }
}
