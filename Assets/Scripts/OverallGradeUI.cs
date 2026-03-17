using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OverallGradeUI : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Image that will display the final grade sprite (A/B/C/D/F).")]
    public Image overallGradeImage;

    [Tooltip("Optional text to show the computed overall percent.")]
    public TMP_Text overallPercentText;

    [Header("Grade Sprites")]
    public Sprite gradeA;
    public Sprite gradeB;
    public Sprite gradeC;
    public Sprite gradeD;
    public Sprite gradeF;

    [Header("Assessment Keys (50% total)")]
    [Tooltip("These use AssessmentScoreManager. Example: CH1_ASSESS, CH2_ASSESS")]
    public List<string> assessmentKeys = new List<string> { "CH1_ASSESS", "CH2_ASSESS" };

    [Header("Minigame Keys (25% total)")]
    [Tooltip("These use MinigameScoreManager star values. Example: GALLERY_GAME, NODES_GAME")]
    public List<string> minigameKeys = new List<string> { "GALLERY_GAME", "NODES_GAME" };

    [Tooltip("Maximum stars possible per minigame.")]
    public int maxStarsPerMinigame = 3;

    [Header("CH2 Score Keys (25% total)")]
    [Tooltip("These use MinigameScoreManager score values that are already percentages.")]
    public List<string> ch2ScoreKeys = new List<string>();

    [Header("Weights")]
    [Range(0f, 1f)] public float assessmentWeight = 0.50f;
    [Range(0f, 1f)] public float minigameWeight = 0.25f;
    [Range(0f, 1f)] public float ch2Weight = 0.25f;

    [Header("Grade Thresholds")]
    [Tooltip("A if overall >= this value")]
    [Range(0f, 100f)] public float gradeAThreshold = 90f;

    [Tooltip("B if overall >= this value")]
    [Range(0f, 100f)] public float gradeBThreshold = 80f;

    [Tooltip("C if overall >= this value")]
    [Range(0f, 100f)] public float gradeCThreshold = 70f;

    [Tooltip("D if overall >= this value")]
    [Range(0f, 100f)] public float gradeDThreshold = 60f;

    [Header("Display")]
    public string percentPrefix = "Overall:";
    public bool roundToWholeNumber = true;
    public string missingValueText = "--";

    [Header("Refresh")]
    public bool retryRefreshAfterEnable = true;
    public int retryCount = 20;
    public float retryInterval = 0.15f;

    [Header("Debug")]
    public bool verboseLogs = false;

    private Coroutine _retryRoutine;

    private void Awake()
    {
        AssessmentScoreManager.EnsureInstance();
        MinigameScoreManager.EnsureInstance();
    }

    private void Start()
    {
        Refresh();
        BeginRetryRefresh();
    }

    private void OnEnable()
    {
        AssessmentScoreManager.EnsureInstance();
        MinigameScoreManager.EnsureInstance();

        Refresh();
        StartCoroutine(RefreshNextFrame());

        if (AssessmentScoreManager.Instance != null)
            AssessmentScoreManager.Instance.OnScoresChanged += HandleAnyScoresChanged;

        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged += HandleAnyScoresChanged;

        SceneManager.sceneLoaded += OnSceneLoaded;

        BeginRetryRefresh();
    }

    private void OnDisable()
    {
        if (AssessmentScoreManager.Instance != null)
            AssessmentScoreManager.Instance.OnScoresChanged -= HandleAnyScoresChanged;

        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged -= HandleAnyScoresChanged;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (_retryRoutine != null)
        {
            StopCoroutine(_retryRoutine);
            _retryRoutine = null;
        }
    }

    private void HandleAnyScoresChanged()
    {
        if (verboseLogs)
            Debug.Log("[OverallGradeUI] Score change detected -> Refresh()");

        Refresh();
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (verboseLogs)
            Debug.Log($"[OverallGradeUI] Scene loaded: {s.name} -> scheduling refresh");

        StartCoroutine(RefreshNextFrame());
        BeginRetryRefresh();
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        Refresh();
    }

    private void BeginRetryRefresh()
    {
        if (!retryRefreshAfterEnable)
            return;

        if (_retryRoutine != null)
            StopCoroutine(_retryRoutine);

        _retryRoutine = StartCoroutine(RetryRefreshRoutine());
    }

    private IEnumerator RetryRefreshRoutine()
    {
        for (int i = 0; i < retryCount; i++)
        {
            yield return new WaitForSeconds(retryInterval);
            Refresh();
        }

        _retryRoutine = null;
    }

    public void Refresh()
    {
        AssessmentScoreManager.EnsureInstance();
        MinigameScoreManager.EnsureInstance();

        float assessmentPercent = CalculateAssessmentAveragePercent();
        float minigamePercent = CalculateMinigameAveragePercent();
        float ch2Percent = CalculateCh2AveragePercent();

        float overall =
            (assessmentPercent * assessmentWeight) +
            (minigamePercent * minigameWeight) +
            (ch2Percent * ch2Weight);

        overall = Mathf.Clamp(overall, 0f, 100f);

        if (verboseLogs)
        {
            Debug.Log(
                $"[OverallGradeUI] Assessment={assessmentPercent:0.00}% * {assessmentWeight:0.00}, " +
                $"Minigame={minigamePercent:0.00}% * {minigameWeight:0.00}, " +
                $"CH2={ch2Percent:0.00}% * {ch2Weight:0.00} => Overall={overall:0.00}%"
            );
        }

        UpdatePercentText(overall);
        UpdateGradeSprite(overall);
    }

    private float CalculateAssessmentAveragePercent()
    {
        var mgr = AssessmentScoreManager.Instance;
        if (mgr == null || assessmentKeys == null || assessmentKeys.Count == 0)
            return 0f;

        float totalPercent = 0f;
        int validCount = 0;

        foreach (string rawKey in assessmentKeys)
        {
            string key = NormalizeKey(rawKey);
            if (string.IsNullOrEmpty(key))
                continue;

            if (mgr.TryGetBest(key, out int best, out int total) && total > 0 && best > 0)
            {
                float percent = (best / (float)total) * 100f;
                totalPercent += percent;
                validCount++;

                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] Assessment key '{key}' => {best}/{total} = {percent:0.00}%");
            }
            else
            {
                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] Assessment key '{key}' => no score yet, counted as 0%");
            }
            // Missing entries count as 0, so we do not increment validCount here.
        }

        // Important:
        // We divide by total configured keys so that missing/new-game entries count as 0.
        int divisor = assessmentKeys.Count;
        if (divisor <= 0) return 0f;

        return totalPercent / divisor;
    }

    private float CalculateMinigameAveragePercent()
    {
        var mgr = MinigameScoreManager.Instance;
        if (mgr == null || minigameKeys == null || minigameKeys.Count == 0 || maxStarsPerMinigame <= 0)
            return 0f;

        float totalPercent = 0f;

        foreach (string rawKey in minigameKeys)
        {
            string key = NormalizeKey(rawKey);
            if (string.IsNullOrEmpty(key))
                continue;

            int bestStars = 0;

            if (mgr.TryGetBest(key, out bestStars, out _))
            {
                bestStars = Mathf.Clamp(bestStars, 0, maxStarsPerMinigame);
                float percent = (bestStars / (float)maxStarsPerMinigame) * 100f;
                totalPercent += percent;

                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] Minigame key '{key}' => {bestStars}/{maxStarsPerMinigame} stars = {percent:0.00}%");
            }
            else
            {
                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] Minigame key '{key}' => no score yet, counted as 0%");
            }
        }

        int divisor = minigameKeys.Count;
        if (divisor <= 0) return 0f;

        return totalPercent / divisor;
    }

    private float CalculateCh2AveragePercent()
    {
        var mgr = MinigameScoreManager.Instance;
        if (mgr == null || ch2ScoreKeys == null || ch2ScoreKeys.Count == 0)
            return 0f;

        float totalPercent = 0f;

        foreach (string rawKey in ch2ScoreKeys)
        {
            string key = NormalizeKey(rawKey);
            if (string.IsNullOrEmpty(key))
                continue;

            if (mgr.TryGetBest(key, out _, out float bestScore))
            {
                float percent = Mathf.Clamp(bestScore, 0f, 100f);
                totalPercent += percent;

                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] CH2 key '{key}' => {percent:0.00}%");
            }
            else
            {
                if (verboseLogs)
                    Debug.Log($"[OverallGradeUI] CH2 key '{key}' => no score yet, counted as 0%");
            }
        }

        int divisor = ch2ScoreKeys.Count;
        if (divisor <= 0) return 0f;

        return totalPercent / divisor;
    }

    private void UpdatePercentText(float overall)
    {
        if (overallPercentText == null)
            return;

        string p = string.IsNullOrWhiteSpace(percentPrefix) ? "" : percentPrefix.Trim();

        string value = roundToWholeNumber
            ? $"{Mathf.RoundToInt(overall)}%"
            : $"{overall:0.0}%";

        overallPercentText.text = string.IsNullOrEmpty(p) ? value : $"{p} {value}";
    }

    private void UpdateGradeSprite(float overall)
    {
        if (overallGradeImage == null)
            return;

        Sprite target = GetGradeSprite(overall);
        if (target != null)
        {
            overallGradeImage.sprite = target;
            overallGradeImage.enabled = true;
        }
        else
        {
            overallGradeImage.enabled = false;
        }
    }

    private Sprite GetGradeSprite(float overall)
    {
        // New game / no scores / everything zero = F
        if (overall <= 0f)
            return gradeF;

        if (overall >= gradeAThreshold) return gradeA;
        if (overall >= gradeBThreshold) return gradeB;
        if (overall >= gradeCThreshold) return gradeC;
        if (overall >= gradeDThreshold) return gradeD;

        return gradeF;
    }

    private string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        return key.Trim();
    }
}