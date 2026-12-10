using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Makes the Play button ALWAYS start at the Main Menu, whichever scene is open in the editor.
// (Runs automatically when Unity loads or recompiles; no setup needed.)
[InitializeOnLoad]
public static class StartFromMenu
{
    static StartFromMenu()
    {
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
        if (menu != null) EditorSceneManager.playModeStartScene = menu;
    }

    // Menu: Last Lantern > Play All Sounds  (plays every generated sound one after another so you can listen)
    [MenuItem("Last Lantern/Play All Sounds (listen test)")]
    static void PlayAll()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("Press Play first, then run this menu item."); return; }
        var go = new GameObject("SoundTest");
        go.AddComponent<SoundTestRunner>();
    }

    class SoundTestRunner : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            Sfx.StartAmbience();
            foreach (Sfx.Kind k in System.Enum.GetValues(typeof(Sfx.Kind)))
            {
                Debug.Log("[Sound] " + k);
                Sfx.Play(k);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            Destroy(gameObject);
        }
    }
}
