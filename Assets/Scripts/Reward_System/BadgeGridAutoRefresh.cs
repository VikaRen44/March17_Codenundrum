using System.Collections;
using UnityEngine;

public class BadgeGridAutoRefresh : MonoBehaviour
{
    [Header("Target Root")]
    [Tooltip("Optional. If left empty, this object's transform will be used.")]
    public Transform badgesRoot;

    [Header("Refresh Timing")]
    [Tooltip("Refresh once on Start.")]
    public bool refreshOnStart = true;

    [Tooltip("Refresh whenever this object becomes enabled.")]
    public bool refreshOnEnable = true;

    [Tooltip("Refresh again after a short delay in case rewards finish loading one frame later.")]
    public bool delayedRefresh = true;

    [Tooltip("Delay before the second refresh.")]
    public float delayedRefreshTime = 0.15f;

    [Tooltip("Optional extra refresh every few seconds. Useful if another system updates rewards later.")]
    public bool continuousRefresh = false;

    [Tooltip("Seconds between automatic refreshes when Continuous Refresh is enabled.")]
    public float refreshInterval = 1f;

    [Header("Debug")]
    public bool verboseLogs = false;

    private Coroutine _delayedRoutine;
    private Coroutine _continuousRoutine;

    private void Awake()
    {
        if (badgesRoot == null)
            badgesRoot = transform;
    }

    private void OnEnable()
    {
        if (refreshOnEnable)
            RefreshNow();

        if (delayedRefresh)
        {
            StopDelayedRoutine();
            _delayedRoutine = StartCoroutine(DelayedRefreshRoutine());
        }

        if (continuousRefresh)
        {
            StopContinuousRoutine();
            _continuousRoutine = StartCoroutine(ContinuousRefreshRoutine());
        }
    }

    private void Start()
    {
        if (refreshOnStart)
            RefreshNow();
    }

    private void OnDisable()
    {
        StopDelayedRoutine();
        StopContinuousRoutine();
    }

    private void StopDelayedRoutine()
    {
        if (_delayedRoutine != null)
        {
            StopCoroutine(_delayedRoutine);
            _delayedRoutine = null;
        }
    }

    private void StopContinuousRoutine()
    {
        if (_continuousRoutine != null)
        {
            StopCoroutine(_continuousRoutine);
            _continuousRoutine = null;
        }
    }

    private IEnumerator DelayedRefreshRoutine()
    {
        yield return null; // wait 1 frame first

        if (delayedRefreshTime > 0f)
            yield return new WaitForSecondsRealtime(delayedRefreshTime);

        RefreshNow();
        _delayedRoutine = null;
    }

    private IEnumerator ContinuousRefreshRoutine()
    {
        var wait = new WaitForSecondsRealtime(Mathf.Max(0.1f, refreshInterval));

        while (true)
        {
            yield return wait;
            RefreshNow();
        }
    }

    [ContextMenu("Refresh Badges Now")]
    public void RefreshNow()
    {
        Transform root = badgesRoot != null ? badgesRoot : transform;
        if (root == null) return;

        var icons = root.GetComponentsInChildren<BadgeIconUI>(true);

        if (icons == null || icons.Length == 0)
        {
            if (verboseLogs)
                Debug.LogWarning("[BadgeGridAutoRefresh] No BadgeIconUI found under: " + root.name, this);
            return;
        }

        if (verboseLogs)
            Debug.Log("[BadgeGridAutoRefresh] Refreshing " + icons.Length + " badge icons under: " + root.name, this);

        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] != null)
                icons[i].Refresh();
        }
    }
}