using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The dialogue box at the bottom of the screen.
// Text appears letter by letter (typewriter effect). E / Enter / Click to continue.
public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance;
    public static bool IsOpen { get; private set; }
    public static int ClosedFrame = -1;   // NPCs ignore the E press that just closed a dialogue

    [SerializeField] private GameObject panel;
    [SerializeField] private Text nameText;
    [SerializeField] private Text bodyText;
    [SerializeField] private float lettersPerSecond = 45f;

    private string[] lines;
    private int lineIndex;
    private bool isTyping;
    private int openedFrame;
    private System.Action onFinished;
    private Coroutine typingRoutine;

    void Awake()
    {
        Instance = this;
        IsOpen = false;
        panel.SetActive(false);
    }

    // ── Choices: the game pauses and the player picks one option (click it, or press 1 / 2 / 3) ──
    private GameObject choiceRoot;
    private UnityEngine.UI.Text choiceSpeaker, choicePrompt;
    private UnityEngine.UI.Button[] choiceButtons;
    private System.Action<int> onChoice;
    private int choiceCount;

    public void ShowChoice(string speaker, string prompt, string[] options, System.Action<int> picked)
    {
        if (choiceRoot == null) BuildChoiceUI();
        choiceSpeaker.text = speaker;
        choicePrompt.text = prompt;
        choiceCount = Mathf.Min(options.Length, choiceButtons.Length);
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            choiceButtons[i].gameObject.SetActive(i < choiceCount);
            if (i < choiceCount) UIKit.SetButtonLabel(choiceButtons[i], (i + 1) + "   " + options[i]);
        }
        onChoice = picked;
        choiceRoot.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
        Time.timeScale = 0f;
    }

    void BuildChoiceUI()
    {
        Canvas canvas = UIKit.MakeCanvas("ChoiceCanvas", 30);
        choiceRoot = canvas.gameObject;
        var c = new Vector2(0.5f, 0.5f);
        UIKit.Panel(canvas.transform, "Dim", new Color(0, 0, 0, 0.65f), c, Vector2.zero, new Vector2(2400, 1400));
        choiceSpeaker = UIKit.Label(canvas.transform, "", 40, UIKit.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 250), new Vector2(1500, 60));
        choicePrompt = UIKit.Label(canvas.transform, "", 34, Color.white, TextAnchor.MiddleCenter, c, new Vector2(0, 170), new Vector2(1400, 90));
        choiceButtons = new UnityEngine.UI.Button[3];
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            choiceButtons[i] = UIKit.Button(canvas.transform, "", 32, c, new Vector2(0, 40 - i * 110), new Vector2(1100, 90), () => PickChoice(idx));
        }
    }

    void PickChoice(int index)
    {
        if (choiceRoot == null || !choiceRoot.activeSelf) return;
        choiceRoot.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
        onChoice?.Invoke(index);
    }

    public void Show(string speaker, string[] newLines, System.Action whenFinished = null)
    {
        if (newLines == null || newLines.Length == 0) return;

        lines = newLines;
        lineIndex = 0;
        onFinished = whenFinished;
        nameText.text = speaker;
        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;   // ignore the same key press that opened it
        Time.timeScale = 0f;             // freeze the game while talking

        ShowLine();
    }

    void Update()
    {
        if (choiceRoot != null && choiceRoot.activeSelf)
        {
            if (Time.frameCount == openedFrame) return;
            if (Input.GetKeyDown(KeyCode.Alpha1) && choiceCount > 0) PickChoice(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) && choiceCount > 1) PickChoice(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3) && choiceCount > 2) PickChoice(2);
            return;
        }

        if (!IsOpen || Time.frameCount == openedFrame) return;

        bool next = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
        if (!next) return;

        if (isTyping)
        {
            // First press: show the whole line at once
            StopCoroutine(typingRoutine);
            bodyText.text = lines[lineIndex];
            isTyping = false;
        }
        else
        {
            lineIndex++;
            if (lineIndex < lines.Length) ShowLine();
            else Close();
        }
    }

    void ShowLine()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(lines[lineIndex]));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;
        bodyText.text = "";
        foreach (char c in line)
        {
            bodyText.text += c;
            yield return new WaitForSecondsRealtime(1f / lettersPerSecond);   // realtime: game is paused
        }
        isTyping = false;
    }

    void Close()
    {
        panel.SetActive(false);
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        Time.timeScale = 1f;
        onFinished?.Invoke();
    }
}
