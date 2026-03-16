using UnityEngine;
using UnityEngine.SceneManagement;

public class ProceedToAssessment2Button : MonoBehaviour
{
    [Header("Load Target")]
    [Tooltip("Scene name that contains your AssessmentUIRoot.")]
    public string assessmentSceneName = "09_Assessment";

    [Header("Assessment 2 Data (StreamingAssets file name)")]
    [Tooltip("IMPORTANT: This MUST be a real file inside Assets/StreamingAssets/ and MUST include .json (or AssessmentUIRoot will auto-add it).")]
    public string assessment2JsonFileName = "Assessment2_questions.json";

    [Header("Assessment 2 Rewards")]
    public string completeAssessment2RewardId = "CompleteAssessment2";
    public string perfectAssessment2RewardId = "PerfectAssessment2";

    [Header("Chapter 2 Completion Reward (after assessment)")]
    public string chapter2CompletionRewardId = "CH2_COMPLETE";

    [Header("Return Scene")]
    [Tooltip("If empty, it will use the current active scene name.")]
    public string returnSceneName = "04_Gamehub";

    [Header("Hub Return Behavior")]
    [Tooltip("If true, return to the hub's default spawn flow instead of forcing a named spawn point.")]
    public bool returnToDefaultHubSpawn = true;

    [Tooltip("If true, forces a named spawn point on return. Ignored if Return To Default Hub Spawn is true.")]
    public bool useHubSpawnOverrideOnReturn = false;

    [Tooltip("Only used if Return To Default Hub Spawn is OFF and Use Hub Spawn Override On Return is ON.")]
    public string hubSpawnPointNameOnReturn = "Assessment_Return";

    [Header("High Score Key")]
    [Tooltip("Must match AssessmentUIRoot.supportedHighScoreKeys.")]
    public string highScoreKey = "CH2_ASSESS";

    [Header("Optional: Transition")]
    public bool useSceneTransitionIfAvailable = true;

    public void Proceed()
    {
        string resolvedReturnScene = string.IsNullOrWhiteSpace(returnSceneName)
            ? SceneManager.GetActiveScene().name
            : returnSceneName;

        bool finalUseSpawnOverride = !returnToDefaultHubSpawn && useHubSpawnOverrideOnReturn;
        string finalSpawnName = finalUseSpawnOverride ? (hubSpawnPointNameOnReturn ?? "") : "";

        AssessmentLaunchContext.Set(
            assessment2JsonFileName,
            completeAssessment2RewardId,
            perfectAssessment2RewardId,
            chapter2CompletionRewardId,
            finalUseSpawnOverride,
            finalSpawnName,
            highScoreKey,
            resolvedReturnScene,
            returnToDefaultHubSpawn
        );

        if (useSceneTransitionIfAvailable && SceneTransition.Instance != null)
        {
            SceneTransition.Instance.LoadScene(assessmentSceneName);
        }
        else
        {
            SceneManager.LoadScene(assessmentSceneName, LoadSceneMode.Single);
        }
    }
}