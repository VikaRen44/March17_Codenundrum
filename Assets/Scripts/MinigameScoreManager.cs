using System;
using System.Collections.Generic;
using UnityEngine;

public class MinigameScoreManager : MonoBehaviour
{
    public static MinigameScoreManager Instance { get; private set; }

    [Header("Debug")]
    public bool verboseLogs = false;

    public event Action OnScoresChanged;

    [Serializable]
    public class MinigameEntry
    {
        public string key;
        public int bestStars;
        public float bestTimeSeconds;
        public int lastStars;
        public float lastTimeSeconds;
    }

    [Serializable]
    private class SavePayload
    {
        public List<MinigameEntry> entries = new List<MinigameEntry>();
    }

    private readonly Dictionary<string, MinigameEntry> _map =
        new Dictionary<string, MinigameEntry>(StringComparer.Ordinal);

    // =========================================================
    // Ensure Instance Exists
    // =========================================================
    public static MinigameScoreManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        Instance = FindObjectOfType<MinigameScoreManager>();
        if (Instance != null) return Instance;

        var go = new GameObject("MinigameScoreManager");
        Instance = go.AddComponent<MinigameScoreManager>();
        return Instance;
    }

    private void Awake()
    {
        if (transform.parent != null) transform.SetParent(null);

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // =========================================================
    // Public API
    // =========================================================
    public void ClearAll()
    {
        _map.Clear();
        if (verboseLogs) Debug.Log("[MinigameScoreManager] Cleared all minigame results.");
        NotifyChanged();
    }

    /// <summary>
    /// Records a minigame result.
    /// Best result logic:
    /// - Higher stars is better
    /// - If stars tie, lower time is better
    /// Last result is always updated
    /// </summary>
    public void RecordResult(string key, int stars, float timeSeconds)
    {
        if (string.IsNullOrWhiteSpace(key)) return;

        key = key.Trim();
        stars = Mathf.Max(0, stars);
        timeSeconds = Mathf.Max(0f, timeSeconds);

        bool changed = false;

        if (!_map.TryGetValue(key, out var e) || e == null)
        {
            e = new MinigameEntry
            {
                key = key,
                bestStars = stars,
                bestTimeSeconds = timeSeconds,
                lastStars = stars,
                lastTimeSeconds = timeSeconds
            };
            _map[key] = e;
            changed = true;

            if (verboseLogs)
                Debug.Log($"[MinigameScoreManager] New result key='{key}' best={stars} stars @ {timeSeconds:0.00}s");
        }
        else
        {
            e.lastStars = stars;
            e.lastTimeSeconds = timeSeconds;
            changed = true;

            bool shouldImproveBest = false;

            if (stars > e.bestStars)
            {
                shouldImproveBest = true;
            }
            else if (stars == e.bestStars)
            {
                if (e.bestTimeSeconds <= 0f || timeSeconds < e.bestTimeSeconds)
                    shouldImproveBest = true;
            }

            if (shouldImproveBest)
            {
                e.bestStars = stars;
                e.bestTimeSeconds = timeSeconds;

                if (verboseLogs)
                    Debug.Log($"[MinigameScoreManager] Improved key='{key}' => {stars} stars @ {timeSeconds:0.00}s");
            }
            else
            {
                if (verboseLogs)
                    Debug.Log($"[MinigameScoreManager] Not improved key='{key}' kept best={e.bestStars} stars @ {e.bestTimeSeconds:0.00}s");
            }
        }

        if (changed) NotifyChanged();
    }

    public bool TryGetBest(string key, out int bestStars, out float bestTimeSeconds)
    {
        bestStars = 0;
        bestTimeSeconds = 0f;

        if (string.IsNullOrWhiteSpace(key)) return false;
        key = key.Trim();

        if (_map.TryGetValue(key, out var e) && e != null)
        {
            bestStars = e.bestStars;
            bestTimeSeconds = e.bestTimeSeconds;
            return true;
        }

        return false;
    }

    public bool TryGetLast(string key, out int lastStars, out float lastTimeSeconds)
    {
        lastStars = 0;
        lastTimeSeconds = 0f;

        if (string.IsNullOrWhiteSpace(key)) return false;
        key = key.Trim();

        if (_map.TryGetValue(key, out var e) && e != null)
        {
            lastStars = e.lastStars;
            lastTimeSeconds = e.lastTimeSeconds;
            return true;
        }

        return false;
    }

    // =========================================================
    // Save / Load
    // =========================================================
    public string ExportSaveStateJson()
    {
        var payload = new SavePayload();

        foreach (var kv in _map)
        {
            var e = kv.Value;
            if (e == null || string.IsNullOrWhiteSpace(e.key)) continue;

            payload.entries.Add(new MinigameEntry
            {
                key = e.key,
                bestStars = e.bestStars,
                bestTimeSeconds = e.bestTimeSeconds,
                lastStars = e.lastStars,
                lastTimeSeconds = e.lastTimeSeconds
            });
        }

        return JsonUtility.ToJson(payload);
    }

    public void ImportSaveStateJson(string json)
    {
        _map.Clear();

        if (string.IsNullOrWhiteSpace(json))
        {
            if (verboseLogs) Debug.Log("[MinigameScoreManager] Import: empty -> cleared");
            NotifyChanged();
            return;
        }

        try
        {
            var payload = JsonUtility.FromJson<SavePayload>(json);
            if (payload == null || payload.entries == null)
            {
                NotifyChanged();
                return;
            }

            for (int i = 0; i < payload.entries.Count; i++)
            {
                var e = payload.entries[i];
                if (e == null || string.IsNullOrWhiteSpace(e.key)) continue;

                e.key = e.key.Trim();
                e.bestStars = Mathf.Max(0, e.bestStars);
                e.bestTimeSeconds = Mathf.Max(0f, e.bestTimeSeconds);
                e.lastStars = Mathf.Max(0, e.lastStars);
                e.lastTimeSeconds = Mathf.Max(0f, e.lastTimeSeconds);

                _map[e.key] = e;
            }

            if (verboseLogs) Debug.Log($"[MinigameScoreManager] Imported {payload.entries.Count} entries");
            NotifyChanged();
        }
        catch (Exception ex)
        {
            Debug.LogError("[MinigameScoreManager] Import failed: " + ex.Message);
            _map.Clear();
            NotifyChanged();
        }
    }

    private void NotifyChanged()
    {
        try { OnScoresChanged?.Invoke(); } catch { }
    }
}