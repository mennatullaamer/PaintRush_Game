using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public float timeLimit = 120f;
    public GameState state = GameState.Playing;

    public float RemainingTime => timeLeft;
    public int EnergyCellCount { get; private set; }

    public int TotalEnergyCells => 5;
    public void CollectEnergyCell() => EnergyCellCount++;

    private float timeLeft;
    private bool completing;
    public bool CinematicActive { get; set; }

    public void BeginCompletion() => completing = true;
    private string message = "";
    private GUIStyle messageStyle;
    private PaintRush.GameplayHud hud;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        timeLeft = timeLimit;
        TryGetComponent(out hud);
    }

    void Update()
    {
        if (state == GameState.Playing)
        {
            if (completing) return;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                Lose("Time is up!");
            }
        }
        else if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            if (scene.buildIndex < 0 && !string.IsNullOrEmpty(scene.path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.buildIndex);
        }
    }

    public void Win(string completionMessage = "Room 1 complete! Colors restored!")
    {
        if (state != GameState.Playing) return;
        state = GameState.Won;
        message = completionMessage;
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
        bool hasGameplayHud = hud != null && hud.isActiveAndEnabled;
        if (state == GameState.Playing && hasGameplayHud)
            return;

        if (messageStyle == null)
            messageStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, normal = { textColor = Color.white } };

        int minutes = Mathf.FloorToInt(timeLeft / 60f);
        int seconds = Mathf.FloorToInt(timeLeft % 60f);
        if (!hasGameplayHud)
            GUI.Label(new Rect(20, 50, 400, 40), string.Format("Time: {0:00}:{1:00}", minutes, seconds), messageStyle);

        if (state != GameState.Playing)
        {
            if (state == GameState.Won && TryGetComponent<PaintRush.VictoryPresentation>(out var victory)) { victory.Draw(this); return; }
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 - 40, 600, 40), message, messageStyle);
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 + 10, 600, 40), "Press R to restart", messageStyle);
        }
    }
}