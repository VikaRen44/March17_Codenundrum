using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuScoreCh2UI : MonoBehaviour
{
    [System.Serializable]
    public class ScoreDisplayEntry
    {
        [Header("Saved Key (MUST MATCH MANAGER)")]
        public string scoreKey;

        [Header("UI")]
        public TMP_Text scoreText;
        public Image[] stars;

        [Header("Display")]
        public string scorePrefix = "Best Score:";
        public string missingValueText = "--";
    }

    [Header("Entries (Heap, QuickSort, etc)")]
    public List<ScoreDisplayEntry> entries = new List<ScoreDisplayEntry>();

    [Header("Shared Star Sprites")]
    public Sprite filledStar;
    public Sprite emptyStar;

    [Header("Auto Refresh")]
    [Tooltip("Retries refreshing for a short time after scene load in case score data loads a bit later.")]
    public bool retryRefreshAfterEnable = true;

    [Tooltip("How many retry attempts to do after enable/scene load.")]
    public int retryCount = 20;

    [Tooltip("Delay between retry attempts.")]
    public float retryInterval = 0.15f;

    [Header("Debug")]
    public bool verboseLogs = true;

    private Coroutine _retryRoutine;

    private void Awake()
    {
        MinigameScoreManager.EnsureInstance();
    }

    private void Start()
    {
        Refresh();
        BeginRetryRefresh();
    }

    private void OnEnable()
    {
        MinigameScoreManager.EnsureInstance();

        Refresh();
        StartCoroutine(RefreshNextFrame());

        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged += HandleScoresChanged;

        SceneManager.sceneLoaded += OnSceneLoaded;

        BeginRetryRefresh();
    }

    private void OnDisable()
    {
        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged -= HandleScoresChanged;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (_retryRoutine != null)
        {
            StopCoroutine(_retryRoutine);
            _retryRoutine = null;
        }
    }

    private void HandleScoresChanged()
    {
        if (verboseLogs)
            Debug.Log("[CH2 UI] OnScoresChanged received -> Refresh()");

        Refresh();
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (verboseLogs)
            Debug.Log($"[CH2 UI] Scene loaded: {s.name} -> scheduling refresh");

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
        var mgr = MinigameScoreManager.Instance;

        if (mgr == null)
        {
            if (verboseLogs)
                Debug.LogWarning("[CH2 UI] MinigameScoreManager.Instance is NULL during Refresh()");
        }

        foreach (var entry in entries)
        {
            if (entry == null)
                continue;

            string key = NormalizeKey(entry.scoreKey);

            int bestStars = 0;
            float bestScore = 0f;
            bool hasScore = false;

            if (mgr != null && !string.IsNullOrEmpty(key))
            {
                hasScore = mgr.TryGetBest(key, out bestStars, out bestScore);

                if (verboseLogs)
                {
                    Debug.Log(
                        $"[CH2 UI] Key='{key}' Found={hasScore} Stars={bestStars} Score={bestScore:0.0}"
                    );
                }
            }
            else
            {
                if (verboseLogs)
                {
                    Debug.LogWarning(
                        $"[CH2 UI] Skipped lookup. Manager null? {mgr == null}, Key empty? {string.IsNullOrEmpty(key)}"
                    );
                }
            }

            SetStars(entry.stars, hasScore ? bestStars : 0);
            SetText(entry.scoreText, entry, hasScore, bestScore);
        }
    }

    private string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        return key.Trim();
    }

    private void SetStars(Image[] starImages, int starCount)
    {
        if (starImages == null || starImages.Length == 0)
            return;

        starCount = Mathf.Clamp(starCount, 0, starImages.Length);

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null)
                continue;

            if (i < starCount)
            {
                if (filledStar != null)
                    starImages[i].sprite = filledStar;
            }
            else
            {
                if (emptyStar != null)
                    starImages[i].sprite = emptyStar;
            }

            starImages[i].enabled = true;
        }
    }

    private void SetText(TMP_Text t, ScoreDisplayEntry entry, bool hasScore, float score)
    {
        if (t == null || entry == null)
            return;

        string p = string.IsNullOrWhiteSpace(entry.scorePrefix)
            ? ""
            : entry.scorePrefix.Trim();

        if (!hasScore)
        {
            string missing = string.IsNullOrWhiteSpace(entry.missingValueText)
                ? "--"
                : entry.missingValueText.Trim();

            t.text = string.IsNullOrEmpty(p) ? missing : $"{p} {missing}";
            return;
        }

        string scoreString = $"{score:0.0}%";
        t.text = string.IsNullOrEmpty(p) ? scoreString : $"{p} {scoreString}";
    }
}