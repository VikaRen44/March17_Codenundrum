using System;

public static class AssessmentLaunchContext
{
    public struct Launch
    {
        public string jsonFileName;
        public string completionRewardId;
        public string perfectRewardId;
        public string chapterCompletionRewardId;

        public bool useHubSpawnOverrideOnReturn;
        public string hubSpawnPointNameOnReturn;

        public string highScoreKey;

        // ✅ NEW: fallback return support for story-launched assessments
        public string returnSceneName;

        // ✅ NEW: if true, do NOT force a named spawn point on return
        public bool returnToDefaultHubSpawn;
    }

    private static bool _has;
    private static Launch _launch;

    public static void Set(
        string jsonFileName,
        string completionRewardId,
        string perfectRewardId,
        string chapterCompletionRewardId,
        bool useHubSpawnOverrideOnReturn,
        string hubSpawnPointNameOnReturn,
        string highScoreKey,
        string returnSceneName = "",
        bool returnToDefaultHubSpawn = false
    )
    {
        _has = true;
        _launch = new Launch
        {
            jsonFileName = jsonFileName ?? "",
            completionRewardId = completionRewardId ?? "",
            perfectRewardId = perfectRewardId ?? "",
            chapterCompletionRewardId = chapterCompletionRewardId ?? "",
            useHubSpawnOverrideOnReturn = useHubSpawnOverrideOnReturn,
            hubSpawnPointNameOnReturn = hubSpawnPointNameOnReturn ?? "",
            highScoreKey = highScoreKey ?? "",

            // ✅ NEW
            returnSceneName = returnSceneName ?? "",
            returnToDefaultHubSpawn = returnToDefaultHubSpawn
        };
    }

    public static bool TryConsume(out Launch launch)
    {
        launch = default;

        if (!_has) return false;

        launch = _launch;
        _has = false;
        _launch = default;
        return true;
    }
}