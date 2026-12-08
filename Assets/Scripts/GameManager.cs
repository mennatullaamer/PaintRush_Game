using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public const string MainMenuSceneName = "MainMenu";

    public static GameManager Instance;
    public float timeLimit = 120f;
    public GameState state = GameState.Playing;

    public float RemainingTime => timeLeft;
    public int EnergyCellCount { get; private set; }
    public bool IsPaused => paused;

    public int TotalEnergyCells => 5;
    public void CollectEnergyCell() => EnergyCellCount++;

    private float timeLeft;
    private bool completing;
    private bool paused;
    public bool CinematicActive { get; set; }

    public void BeginCompletion() => completing = true;
    private string message = "";
    private GUIStyle messageStyle;
    private PaintRush.GameplayHud hud;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        paused = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        timeLeft = timeLimit;
        TryGetComponent(out hud);
    }

    void Update()
    {
        if (state == GameState.Playing)
        {
            if (!CinematicActive && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (paused) Resume();
                else Pause();
            }

            if (paused) return;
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
            RestartCurrentScene();
        }
    }

    public void Pause()
    {
        if (state != GameState.Playing || paused || completing || CinematicActive) return;

        paused = true;
        Time.timeScale = 0f;
        SetPlayerPauseState(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        if (!paused) return;

        paused = false;
        Time.timeScale = 1f;
        SetPlayerPauseState(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void RestartCurrentScene()
    {
        paused = false;
        Time.timeScale = 1f;
        SetPlayerPauseState(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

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

    public void GoToMainMenu()
    {
        paused = false;
        Time.timeScale = 1f;
        SetPlayerPauseState(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(MainMenuSceneName);
    }

    private static void SetPlayerPauseState(bool isPaused)
    {
        StarterAssets.ThirdPersonController controller =
            FindFirstObjectByType<StarterAssets.ThirdPersonController>();
        if (controller != null)
            controller.MovementLocked = isPaused;

        StarterAssets.StarterAssetsInputs input =
            FindFirstObjectByType<StarterAssets.StarterAssetsInputs>();
        if (input != null)
        {
            input.cursorLocked = !isPaused;
            input.move = Vector2.zero;
            input.look = Vector2.zero;
            input.jump = false;
            input.sprint = false;
        }
    }

    public void Win(string completionMessage = "Room 1 complete! Colors restored!")
    {
        if (state != GameState.Playing) return;
        state = GameState.Won;
        message = completionMessage;
        paused = false;
        Time.timeScale = 0f;
        SetPlayerPauseState(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Lose(string reason)
    {
        if (state != GameState.Playing) return;
        state = GameState.Lost;
        message = reason;
        paused = false;
        CinematicActive = false;
        Time.timeScale = 0f;
        SetPlayerPauseState(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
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
            if (state == GameState.Lost && TryGetComponent<PaintRush.VictoryPresentation>(out var defeat)) { defeat.DrawLoss(this, message); return; }
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 - 40, 600, 40), message, messageStyle);
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height / 2 + 10, 600, 40), "Press R to restart", messageStyle);
        }
    }
}
