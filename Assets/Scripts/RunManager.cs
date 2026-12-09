
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    private HashSet<string> timerPauseReasons = new HashSet<string>();

    public bool IsTimerPaused
    {
        get { return timerPauseReasons.Count > 0; }
    }

    public void PauseTimer(string reason)
    {
        timerPauseReasons.Add(reason);
    }

    public void ResumeTimer(string reason)
    {
        timerPauseReasons.Remove(reason);
    }

    public enum RunPhase
    {
        Day,
        DayEnd,
        GameOver
    }

    [Header("Day Settings")]
    [SerializeField] private float dayDuration = 120f;
    [SerializeField] private int baitPerDay = 10;

    [Header("References")]
    [SerializeField] private PlayerFishing playerFishing;

    [Header("HUD")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text baitText;
    [SerializeField] private TMP_Text quotaText;
    [SerializeField] private Button endDayButton;

    [Header("Pause Menu")]
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;

    public bool IsPaused { get; private set; }

    [Header("Upgrade Menu")]
    [SerializeField] private GameObject upgradeMenuPrefab;
    [SerializeField] private Transform upgradeMenuParent;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverMenu;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float gameOverDelay = 1.5f;

    private bool gameOverTriggered;
    private GameObject upgradeMenuInstance;

    public int CurrentDay =>
        EconomyManager.Instance != null ? EconomyManager.Instance.CurrentDay : 1;

    public int RemainingBait { get; private set; }
    public float TimeRemaining { get; private set; }
    public RunPhase CurrentPhase { get; private set; }
    public bool IsDayActive => CurrentPhase == RunPhase.Day;

    private bool CanEndDayEarly
    {
        get
        {
            if (!IsDayActive || IsTimerPaused || EconomyManager.Instance == null)
                return false;

            EconomyManager economy = EconomyManager.Instance;

            bool quotaMet =
                economy.TodayEarned >= economy.DailyQuota &&
                economy.Money >= economy.DailyQuota;

            return RemainingBait <= 0 || quotaMet;
        }
    }

    public event Action<int> OnDayStarted;
    public event Action<int> OnBaitChanged;
    public event Action<bool> OnDayEnded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (playerFishing == null)
            playerFishing = FindObjectOfType<PlayerFishing>();
    }

    private void Start()
    {
        if (endDayButton != null)
        {
            endDayButton.onClick.AddListener(EndDayEarly);
            endDayButton.gameObject.SetActive(false);
        }

        if (pauseButton != null)
            pauseButton.onClick.AddListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (gameOverMenu != null)
            gameOverMenu.SetActive(false);

        StartDay();
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }

        if (CurrentPhase != RunPhase.GameOver &&
            PlayerManager.Instance != null &&
            PlayerManager.Instance.CurrentState == PlayerState.Dead)
        {
            TriggerGameOver();
            return;
        }

        if (!IsDayActive || IsPaused)
            return;

        if (!IsTimerPaused)
        {
            TimeRemaining -= Time.deltaTime;

            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                EndDay();
            }
        }

        UpdateUI();
    }

    private void StartDay()
    {
        if (EconomyManager.Instance == null)
        {
            Debug.LogError("RunManager: EconomyManager is missing!");
            return;
        }

        if (EconomyManager.Instance.IsGameOver ||
            EconomyManager.Instance.HasEscaped)
        {
            CurrentPhase = RunPhase.GameOver;

            if (EconomyManager.Instance.IsGameOver)
                TriggerGameOver();

            return;
        }

        CurrentPhase = RunPhase.Day;

        FishingStats stats = PlayerManager.Instance != null
            ? PlayerManager.Instance.GetComponent<FishingStats>()
            : null;

        float timerBonus = stats != null ? stats.gameTimerBonus : 0f;
        float baitBonus = stats != null ? stats.playerBaitBonus : 0f;

        TimeRemaining = dayDuration + timerBonus;
        RemainingBait = baitPerDay + Mathf.RoundToInt(baitBonus);

        UpdateUI();

        OnBaitChanged?.Invoke(RemainingBait);
        OnDayStarted?.Invoke(CurrentDay);

        Debug.Log($"Day {CurrentDay} started! Quota: ${EconomyManager.Instance.DailyQuota}");
    }

    public void UseBait()
    {
        if (!IsDayActive || RemainingBait <= 0)
            return;

        RemainingBait--;

        OnBaitChanged?.Invoke(RemainingBait);

        Debug.Log($"Bait remaining: {RemainingBait}");

        UpdateUI();
    }

    public void EndDayEarly()
    {
        if (!CanEndDayEarly)
            return;

        EndDay();
    }

    private void OpenUpgradeMenu()
    {
        if (upgradeMenuInstance != null)
            return;

        if (upgradeMenuPrefab == null)
        {
            Debug.LogError("Upgrade Menu Prefab is missing!");
            return;
        }

        upgradeMenuInstance = Instantiate(upgradeMenuPrefab, upgradeMenuParent);
    }

    private void EndDay()
    {
        if (!IsDayActive)
            return;

        CurrentPhase = RunPhase.DayEnd;
        TimeRemaining = 0f;

        if (playerFishing != null)
            playerFishing.EndFishingForDay();

        bool quotaMet = EconomyManager.Instance.EndDay();

        if (!quotaMet)
        {
            TriggerGameOver();
            OnDayEnded?.Invoke(false);
            return;
        }

        OpenUpgradeMenu();

        UpdateUI();

        OnDayEnded?.Invoke(true);
    }

    private void TriggerGameOver()
    {
        if (gameOverTriggered)
            return;

        gameOverTriggered = true;
        CurrentPhase = RunPhase.GameOver;

        // Ensure the game-over sequence can progress.
        IsPaused = false;
        AudioListener.pause = false;
        Time.timeScale = 1f;

        ResumeTimer("PauseMenu");

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(false);

        if (playerFishing != null)
            playerFishing.EndFishingForDay();

        if (endDayButton != null)
            endDayButton.gameObject.SetActive(false);

        Debug.Log("GAME OVER! Waiting for explosion...");

        StartCoroutine(ShowGameOverAfterDelay());
    }

    private IEnumerator ShowGameOverAfterDelay()
    {
        yield return new WaitForSecondsRealtime(gameOverDelay);

        if (gameOverMenu != null)
            gameOverMenu.SetActive(true);
        else
            Debug.LogWarning("RunManager: Game Over Menu is missing!");

        UpdateUI();

        Debug.Log("Game Over screen displayed!");
    }

    public void RetryRun()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        IsPaused = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        IsPaused = false;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("Main Menu scene is not in the build list!");
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void StartNextDay()
    {
        if (CurrentPhase != RunPhase.DayEnd)
            return;

        if (upgradeMenuInstance != null)
        {
            Destroy(upgradeMenuInstance);
            upgradeMenuInstance = null;
        }

        StartDay();
    }

    private void UpdateUI()
    {
        if (dayText != null)
            dayText.text = $"DAY {CurrentDay}";

        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(TimeRemaining / 60f);
            int seconds = Mathf.FloorToInt(TimeRemaining % 60f);

            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        if (baitText != null)
            baitText.text = $"BAIT: {RemainingBait}";

        if (EconomyManager.Instance != null && quotaText != null)
        {
            EconomyManager economy = EconomyManager.Instance;

            quotaText.text =
                $"QUOTA: ${economy.TodayEarned} / ${economy.DailyQuota}";
        }

        if (endDayButton != null)
            endDayButton.gameObject.SetActive(CanEndDayEarly);
    }

    private void OnDestroy()
    {
        if (endDayButton != null)
            endDayButton.onClick.RemoveListener(EndDayEarly);

        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (Instance == this)
        {
            if (IsPaused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }

            Instance = null;
        }
    }

    public void TogglePause()
    {
        if (IsPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (!IsDayActive || IsPaused)
            return;

        IsPaused = true;

        AudioListener.pause = true;

        PauseTimer("PauseMenu");

        Time.timeScale = 0f;

        if (pauseMenu != null)
            pauseMenu.SetActive(true);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(false);

        UpdateUI();
    }

    public void ResumeGame()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        AudioListener.pause = false;

        ResumeTimer("PauseMenu");

        Time.timeScale = 1f;

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(true);

        UpdateUI();
    }
}
