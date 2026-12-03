using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameFlowController : MonoBehaviour
{
    public static GameFlowController Instance { get; private set; }

    private JouleCameraFollow cameraRig;
    private GameUIController ui;
    private bool paused;
    private bool finished;

    public bool IsPaused => paused;
    public bool IsFinished => finished;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        cameraRig = FindFirstObjectByType<JouleCameraFollow>();
        ui = FindFirstObjectByType<GameUIController>();
        Time.timeScale = 1f;
    }

    private void Start()
    {
        GameplayInputRouter input = FindFirstObjectByType<GameplayInputRouter>();
        if (input != null)
        {
            input.PausePerformed += TogglePause;
        }

        cameraRig?.SetGameplayActive(true);
    }

    private void OnDestroy()
    {
        GameplayInputRouter input = FindFirstObjectByType<GameplayInputRouter>();
        if (input != null)
        {
            input.PausePerformed -= TogglePause;
        }
    }

    public void TogglePause()
    {
        if (finished)
        {
            return;
        }

        SetPaused(!paused);
    }

    public void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0f : 1f;
        cameraRig?.SetGameplayActive(!paused);
        ui?.SetPauseVisible(paused);
    }

    public void TriggerVictory()
    {
        if (finished)
        {
            return;
        }

        finished = true;
        Time.timeScale = 0f;
        cameraRig?.SetGameplayActive(false);
        ui?.ShowVictory();
    }

    public void TriggerGameOver()
    {
        if (finished)
        {
            return;
        }

        finished = true;
        Time.timeScale = 0f;
        cameraRig?.SetGameplayActive(false);
        ui?.ShowGameOver();
    }

    public void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
