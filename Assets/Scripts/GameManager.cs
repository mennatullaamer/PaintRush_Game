using System;
using PaintRush;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public const string MainMenuSceneName = "MainMenu";
    public static GameManager Instance;
    public float timeLimit = 120f;
    public GameState state = GameState.Playing;

    public float RemainingTime => timeLeft;
    public int EnergyCellCount { get; private set; }
    public int TotalEnergyCells => FactoryCoreConsole.RequiredEnergy;
    public bool IsPaused => paused;
    public string EndMessage { get; private set; }
    public bool CinematicActive { get; set; }
    public bool GameplayInputBlocked => paused || state != GameState.Playing ||
        CinematicActive || PaintRushNavigation.IsLoading || Time.frameCount == resumedFrame;

    public event Action PresentationChanged;

    private float timeLeft;
    private bool completing;
    private bool paused;
    private int resumedFrame = -1;
    private ThirdPersonController controller;
    private StarterAssetsInputs inputs;
    private PlayerInput playerInput;
    private VictoryPresentation menus;

    private void Awake()
    {
        Instance = this;
        state = GameState.Playing;
        timeLeft = timeLimit;
        MenuAudio.EnterScene(false);
        if (!TryGetComponent(out menus))
            menus = gameObject.AddComponent<VictoryPresentation>();
        ApplyPresentation();
    }

    private void Start()
    {
        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            player.TryGetComponent(out controller);
            player.TryGetComponent(out inputs);
            player.TryGetComponent(out playerInput);
        }
        ApplyPresentation();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (PaintRushNavigation.IsLoading) return;
        var keyboard = Keyboard.current;
        if (state != GameState.Playing)
        {
            if (keyboard?.rKey.wasPressedThisFrame == true) RestartCurrentScene();
            return;
        }

        if (!CinematicActive && !completing && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (!paused) Pause();
            else if (menus == null || !menus.TryBack()) Resume();
            return;
        }
        if (paused || completing) return;

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        if (timeLeft <= 0f) Lose("Time ran out before the factory was restored.");
    }

    public void CollectEnergyCell() => EnergyCellCount++;
    public void BeginCompletion() => completing = true;

    public void Pause()
    {
        if (state != GameState.Playing || paused || completing || CinematicActive || PaintRushNavigation.IsLoading) return;
        paused = true;
        MenuAudio.Play(MenuCue.Pause);
        RefreshPresentation();
    }

    public void Resume()
    {
        if (!paused || PaintRushNavigation.IsLoading) return;
        paused = false;
        resumedFrame = Time.frameCount;
        MenuAudio.Play(MenuCue.Resume);
        RefreshPresentation();
    }

    public void RestartCurrentScene() => PaintRushNavigation.Load(gameObject.scene.path, ApplyPresentation);

    public void GoToMainMenu() => PaintRushNavigation.Load(PaintRushNavigation.MainMenuPath, ApplyPresentation);

    public void Win(string completionMessage = "The factory is back online.")
    {
        if (CinematicActive) return;
        EndRun(GameState.Won, completionMessage, MenuCue.Victory);
    }

    public void Lose(string reason) => EndRun(GameState.Lost, reason, MenuCue.Defeat);

    private void EndRun(GameState result, string message, MenuCue cue)
    {
        if (state != GameState.Playing || paused || PaintRushNavigation.IsLoading) return;
        state = result;
        EndMessage = string.IsNullOrWhiteSpace(message) ? "The mission could not be completed." : message;
        CinematicActive = false;
        MenuAudio.Play(cue);
        RefreshPresentation();
    }

    public void RefreshPresentation()
    {
        ApplyPresentation();
        PresentationChanged?.Invoke();
    }

    private void ApplyPresentation()
    {
        bool locked = paused || state != GameState.Playing || PaintRushNavigation.IsLoading;
        Time.timeScale = locked ? 0f : 1f;
        AudioListener.pause = locked;
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;

        if (controller != null) controller.MovementLocked = locked || CinematicActive;
        if (inputs != null)
        {
            inputs.cursorLocked = !locked;
            inputs.move = inputs.look = Vector2.zero;
            inputs.jump = inputs.sprint = false;
        }
        if (playerInput != null)
        {
            if (locked && playerInput.inputIsActive) playerInput.DeactivateInput();
            else if (!locked && !playerInput.inputIsActive) playerInput.ActivateInput();
        }
    }
}
