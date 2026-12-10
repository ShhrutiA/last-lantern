using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// A friendly step-by-step tutorial on Night 1. Each step waits until the player actually does it.
// 1 walk  ->  2 dash  ->  3 defeat a Shade  ->  4 collect an ember  ->  5 missions.   (TAB skips it.)
public class TutorialGuide : MonoBehaviour
{
    public static bool Active;   // while true the night timer waits (new players shouldn't lose time learning)

    private Text title, body, step;
    private GameObject panel;
    private Transform player;
    private PlayerHealth health;

    void Start()
    {
        Active = false;
        if (GameSettings.Mode != GameMode.Story || GameSettings.Night != 1) { enabled = false; return; }

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        player = p.transform;
        health = p.GetComponent<PlayerHealth>();

        Active = true;
        BuildPanel();
        panel.SetActive(false);
        StartCoroutine(Run());
    }

    void BuildPanel()
    {
        Canvas canvas = UIKit.MakeCanvas("TutorialCanvas", 8);
        panel = canvas.gameObject;
        var bottom = new Vector2(0.5f, 0f);
        var top = new Vector2(0.5f, 1f);
        var bg = UIKit.Panel(canvas.transform, "TutorialPanel", new Color(0.04f, 0.04f, 0.08f, 0.88f), bottom, new Vector2(0, 380), new Vector2(980, 170));
        bg.rectTransform.pivot = new Vector2(0.5f, 0f);
        bg.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.35f, 0.7f);
        step = UIKit.Label(bg.transform, "", 24, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(24, -10), new Vector2(500, 32));
        title = UIKit.Label(bg.transform, "", 40, UIKit.Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(24, -42), new Vector2(930, 56));
        body = UIKit.Label(bg.transform, "", 28, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -100), new Vector2(930, 60));
        UIKit.Label(bg.transform, "TAB  skip tutorial", 20, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-20, -10), new Vector2(300, 30));
    }

    void Show(int n, string heading, string text)
    {
        panel.SetActive(true);
        step.text = "TUTORIAL  " + n + " / 5";
        title.text = heading;
        body.text = text;
    }

    bool Skipped => Input.GetKeyDown(KeyCode.Tab);

    IEnumerator Run()
    {
        // Wait for the Keeper's introduction to finish
        yield return new WaitForSeconds(1f);
        while (DialogueUI.IsOpen) yield return null;

        // 1. Walk
        Show(1, "Walk with  W  A  S  D", "Move around with the W, A, S and D keys. Try it!");
        Vector3 start = player.position;
        float walked = 0f;
        Vector3 last = start;
        while (walked < 5f)
        {
            if (Skipped) { Finish(true); yield break; }
            walked += Vector3.Distance(player.position, last);
            last = player.position;
            yield return null;
        }

        // 2. Dash
        yield return Done("Nice!");
        Show(2, "Press  SPACE  to dash", "A quick burst of speed. You cannot be hurt while dashing!");
        while (!Input.GetKeyDown(KeyCode.Space))
        {
            if (Skipped) { Finish(true); yield break; }
            yield return null;
        }

        // 3. Fight (the Shades start coming now)
        yield return Done("Great dash!");
        if (EnemySpawner.Instance != null) EnemySpawner.Instance.Resume();
        Show(3, "Your lantern fights for you", "Shades are coming! Your lantern shoots sparks at the nearest one automatically. Keep moving and defeat one.");
        while (GameManager.Instance.Kills < 1)
        {
            if (Skipped) { Finish(false); yield break; }
            yield return null;
        }

        // 4. Embers
        yield return Done("Shade banished!");
        Show(4, "Collect the glowing embers", "Shades drop embers. Walk over them to refuel your lantern (the orange bar) and gain XP.");
        float lastFuel = health.CurrentFuel;
        float timeout = 20f;
        while (timeout > 0f)
        {
            if (Skipped) { Finish(false); yield break; }
            float now = health.CurrentFuel;
            if (now > lastFuel + 1.5f) break;   // an ember was collected
            lastFuel = now;
            timeout -= Time.deltaTime;
            yield return null;
        }

        // 5. Missions
        yield return Done("You've got it!");
        Show(5, "Now finish your missions", "The list on the right shows your missions. The golden arrow points the way. Finish them all before the timer runs out!");
        yield return new WaitForSeconds(9f);
        Finish(false);
    }

    IEnumerator Done(string praise)
    {
        title.text = praise;
        body.text = "";
        if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage(praise);
        yield return new WaitForSeconds(1.2f);
    }

    void Finish(bool startSpawning)
    {
        if (startSpawning && EnemySpawner.Instance != null) EnemySpawner.Instance.Resume();
        if (EnemySpawner.Instance != null) EnemySpawner.Instance.Resume();
        Active = false;
        Destroy(panel);
        enabled = false;
    }
}
