using UnityEngine;
using UnityEngine.SceneManagement;

public class GameControls : MonoBehaviour
{
    public Survivor survivor;
    static bool humanMode = false;

    void Start() { survivor.aiControlled = !humanMode; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            humanMode = !humanMode;
            survivor.aiControlled = !humanMode;
        }
        if (Input.GetKeyDown(KeyCode.Alpha1)) LoadLevel("GameScene");
        if (Input.GetKeyDown(KeyCode.Alpha2)) LoadLevel("Level_2");
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
    }

    void LoadLevel(string level)
    {
        RoundManager.ResetScores();
        SceneManager.LoadScene(level);
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize = 20;
        GUI.Label(new Rect(15, 10, 1200, 30), "H: AI / Human   C: Camera   1 / 2: Level   Esc: Quit");
        if (humanMode) GUI.Label(new Rect(15, 40, 1200, 30), "WASD: Move   Shift: Run   E: Locker");
        GUI.Label(new Rect(15, 70, 1200, 30), RoundManager.lastResult);
    }
}
