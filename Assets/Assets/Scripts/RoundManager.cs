using UnityEngine;
using UnityEngine.SceneManagement;

public class RoundManager : MonoBehaviour
{
    public static RoundManager instance;

    //static
    static int rounds, escapes, catches, timeouts;

    //3min timer
    public float roundTimeLimit = 180f;
    float timer;
    bool roundOver;

    void Awake() { instance = this; }

    // Update is called once per frame
    void Update()
    {
        if (roundOver) return;
        timer += Time.deltaTime;
        if (timer > roundTimeLimit) EndRound("Timeout");
    }

    public void EndRound(string result)
    {
        if (roundOver) return;
        roundOver = true;
        rounds++;

        if (result == "Escaped") escapes++;
        else if (result == "Caught") catches++;
        else timeouts++;

        float rate = (float)escapes / rounds * 100f;
        lastResult = "Round " + rounds + ": " + result + "   |   Escaped " + escapes + ", Caught " + catches + ", Timeout " + timeouts + "   |   Escape rate " + rate.ToString("F0") + "%";
        Debug.Log("Round " + rounds + ": " + result + " after " + timer.ToString("F1") + "s | Escaped " + escapes +
                  ", Caught " + catches + ", Timeout " + timeouts + " | Escape rate " + rate.ToString("F0") + "%");

        //restart in 2sec
        Invoke(nameof(Restart), 2f);
    }

    public static string lastResult = "";

    public static void ResetScores()
    {
        rounds = escapes = catches = timeouts = 0;
        lastResult = "";
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
