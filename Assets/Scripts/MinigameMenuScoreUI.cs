using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MinigamesMenuScoreUI : MonoBehaviour
{
    [Header("Gallery UI")]
    [Tooltip("Optional text for gallery best time.")]
    public TMP_Text galleryTimeText;

    [Tooltip("Assign the 3 star Images for the gallery minigame UI.")]
    public Image[] galleryStars;

    [Header("Nodes UI")]
    [Tooltip("Optional text for nodes best time.")]
    public TMP_Text nodesTimeText;

    [Tooltip("Assign the 3 star Images for the nodes/path minigame UI.")]
    public Image[] nodesStars;

    [Header("Shared Star Sprites")]
    [Tooltip("Filled star sprite.")]
    public Sprite filledStar;

    [Tooltip("Empty star sprite.")]
    public Sprite emptyStar;

    [Header("Keys (must match MinigameScoreManager keys)")]
    public string galleryKey = "GALLERY_GAME";
    public string nodesKey = "NODES_GAME";

    [Header("Display")]
    public string timePrefix = "Best Time:";
    public string missingValueText = "--";

    private void OnEnable()
    {
        MinigameScoreManager.EnsureInstance();

        Refresh();
        StartCoroutine(RefreshNextFrame());

        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged += HandleScoresChanged;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (MinigameScoreManager.Instance != null)
            MinigameScoreManager.Instance.OnScoresChanged -= HandleScoresChanged;

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void HandleScoresChanged()
    {
        Refresh();
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        StartCoroutine(RefreshNextFrame());
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        Refresh();
    }

    public void Refresh()
    {
        SetStars(galleryStars, galleryKey);
        SetTime(galleryTimeText, galleryKey);

        SetStars(nodesStars, nodesKey);
        SetTime(nodesTimeText, nodesKey);
    }

    private void SetStars(Image[] starImages, string key)
    {
        if (starImages == null || starImages.Length == 0) return;

        MinigameScoreManager.EnsureInstance();
        var mgr = MinigameScoreManager.Instance;

        int bestStars = 0;

        if (mgr != null && !string.IsNullOrWhiteSpace(key))
            mgr.TryGetBest(key, out bestStars, out _);

        bestStars = Mathf.Clamp(bestStars, 0, starImages.Length);

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null) continue;

            starImages[i].sprite = (i < bestStars) ? filledStar : emptyStar;
            starImages[i].enabled = true;
        }
    }

    private void SetTime(TMP_Text t, string key)
    {
        if (t == null) return;

        MinigameScoreManager.EnsureInstance();
        var mgr = MinigameScoreManager.Instance;

        string p = string.IsNullOrWhiteSpace(timePrefix) ? "" : timePrefix.Trim();

        if (mgr == null || string.IsNullOrWhiteSpace(key))
        {
            t.text = $"{p} {missingValueText}".Trim();
            return;
        }

        if (mgr.TryGetBest(key, out int bestStars, out float bestTime) && bestTime > 0f)
        {
            int minutes = Mathf.FloorToInt(bestTime / 60f);
            int seconds = Mathf.FloorToInt(bestTime % 60f);
            t.text = $"{p} {minutes:00}:{seconds:00}".Trim();
        }
        else
        {
            t.text = $"{p} {missingValueText}".Trim();
        }
    }
}