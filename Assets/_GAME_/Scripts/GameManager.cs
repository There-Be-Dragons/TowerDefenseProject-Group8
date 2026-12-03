using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] private float dayLength = 60f;
    [SerializeField] private float nightLength = 90f;
    [SerializeField, Min(0f)] private float endDayDelay = 2f;
    [SerializeField] private SpriteRenderer nightSprite;
    [SerializeField, Range(0f, 1f)] private float nightAlpha = 0.6f;
    [SerializeField, Min(0.01f)] private float nightFadeSpeed = 2f;
    

    public bool isNight;
    public int nightNumber;
    public float timeLeft;

    private static GameManager instance;

    public UnityEvent OnNightStart;


    private bool hasStarted = false;
    private bool isGameOver;

    public bool HasStarted => hasStarted;
    public bool CanBuild => hasStarted && !isGameOver && !isNight && Time.timeScale > 0f;
    public int DaysSurvived => nightNumber;
    public int ZombiesKilled { get; internal set; }
    public int TowersBuilt { get; internal set; }
    public int UpgradesPurchased { get; internal set; }

    public static GameManager Instance
    {
        get
        {            
            return instance;
        }
    }

    public void Pause()
    {
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        Time.timeScale = 1f;
    }

    public void GameOver()
    {
        isGameOver = true;
        Pause();
        Debug.Log("Game Over");
        UIController.Instance.TogglePauseMenu(false);
        UIController.Instance.ToggleGameOverMenu(true);
    }

    public void StartGame()
    {
        if (hasStarted) return;

        UIController.Instance.ToggleStartMenu(false);
        UIController.Instance.ToggleGameplayUI(true);
        StartDay();
        hasStarted = true;
        Resume();
        
    }

    public void PauseGame()
    {
        if (!hasStarted || isGameOver) return;

        Pause();
        UIController.Instance.TogglePauseMenu(true);
    }

    public void ResumeGame()
    {
        if (!hasStarted || isGameOver) return;

        UIController.Instance.TogglePauseMenu(false);
        Resume();
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        RestartGame();
#else
        Application.Quit();
#endif

    }

    public int GetClockMinutes()
    {
        const int dawn = 8 * 60;
        const int minutesPerPhase = 12 * 60;

        if (!hasStarted) return dawn;

        float phaseLength = isNight ? nightLength : dayLength;
        float progress = phaseLength > 0f ? Mathf.Clamp01(1f - timeLeft / phaseLength) : 0f;
        int elapsedMinutes = Mathf.Min(minutesPerPhase - 1, Mathf.FloorToInt(progress * minutesPerPhase));
        int phaseStart = isNight ? dawn + minutesPerPhase : dawn;
        return (phaseStart + elapsedMinutes) % (24 * 60);
    }

    private void Awake()
    {
        instance = this;

        if (nightSprite != null)
        {
            Color color = nightSprite.color;
            color.a = 0f;
            nightSprite.color = color;
        }
    }

    private void Start()
    {        
        Pause();
        UIController.Instance.ToggleStartMenu(true);    

    }

    private void Update()
    {
        if (!hasStarted || isGameOver) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Time.timeScale > 0f) PauseGame();
            else ResumeGame();
        }

        if (Time.timeScale <= 0f) return;

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0f)
        {
            if (isNight) StartDay();
            else StartNight();
        }

        if (nightSprite != null)
        {
            Color color = nightSprite.color;
            color.a = Mathf.Lerp(color.a, isNight ? nightAlpha : 0f, nightFadeSpeed * Time.deltaTime);
            nightSprite.color = color;
        }
    }

    

    public void EndDay()
    {
        if (CanBuild && timeLeft > endDayDelay)
        {
            timeLeft = endDayDelay;
            UIController.Instance.ToggleEndDayButton(false);
        }
    }

    public void StartDay()
    {
        isNight = false;
        timeLeft = dayLength;
        UIController.Instance.ToggleEndDayButton(true);
    }

    public void StartNight()
    {
        isNight = true;
        nightNumber++;
        timeLeft = nightLength;
        UIController.Instance.ToggleEndDayButton(false);
        OnNightStart?.Invoke();
    }

}
