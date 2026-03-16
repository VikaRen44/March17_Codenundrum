using UnityEngine;

public class Chapter2ScoreManager : MonoBehaviour
{
    public static Chapter2ScoreManager Instance;

    [Header("Minigame Scores")]
    public float minHeapScore;
    public float maxHeapScore;
    public float quickSortScore;

    [Header("Assessment Score")]
    public float assessmentScore;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public float GetMinigameAverage()
    {
        return (minHeapScore + maxHeapScore + quickSortScore) / 3f;
    }

    public float GetFinalChapterScore()
    {
        float minigamePart = GetMinigameAverage() * 0.5f;
        float assessmentPart = assessmentScore * 0.5f;

        return minigamePart + assessmentPart;
    }
}