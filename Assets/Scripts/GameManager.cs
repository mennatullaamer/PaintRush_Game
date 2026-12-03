using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public float timeLimit = 120f;
    public GameState state = GameState.Playing;

    private float timeLeft;
    private string message = "";

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        timeLeft = timeLimit;
    }

    void Update()
    {
        if (state == GameState.Playing)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                Lose("Time is up!");
            }
        }
        else if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void Win()
    {
        if (state != GameState.Playing) return;
        state = GameState.Won;
        message = "Room 1 complete! Colors restored!";
        Time.timeScale = 0f;
    }

    public void Lose(string reason)
    {
        if (state != GameState.Playing) return;
        state = GameState.Lost;
        message = reason;
        Time.timeScale = 0f;
    }

    void OnGUI()
    {
        GUIStyle big = new GUIStyle(GUI.skin.label);
        big.fontSize = 28;
        big.normal.textColor = Color.white;

        int minutes = Mathf.FloorToInt(timeLeft / 60f);
        int seconds = Mathf.FloorToInt(timeLeft % 60f);
        GUI.Label(new Rect(20, 50, 400, 40), string.Format("Time: {0:00}:{1:00}", minutes, seconds), big);

        if (state != GameState.Playing)
        {
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 - 40, 600, 40), message, big);
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 + 10, 600, 40), "Press R to restart", big);
        }
    }
}