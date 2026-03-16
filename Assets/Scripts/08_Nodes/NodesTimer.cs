using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class NodesTimer : MonoBehaviour
{
    [Header("Timer UI")]
    public TextMeshProUGUI timerText;

    [Header("Completion UI")]
    public GameObject completionPanel;
    public TextMeshProUGUI completionTimeText;

    [Header("Stars")]
    public Image[] stars;
    public Sprite filledStar;
    public Sprite emptyStar;

    [Header("Time Limits")]
    public float timeLimit = 60f;

    float currentTime;
    bool timerRunning = false;

    void Start()
    {
        currentTime = 0f;
        timerRunning = true;

        completionPanel.SetActive(false);
    }

    void Update()
    {
        if (!timerRunning) return;

        currentTime += Time.deltaTime;

        UpdateTimerUI();
    }

    void UpdateTimerUI()
    {
        int minutes = Mathf.FloorToInt(currentTime / 60f);
        int seconds = Mathf.FloorToInt(currentTime % 60f);

        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void FinishLevel()
    {
        timerRunning = false;

        float completionTime = currentTime;

        completionPanel.SetActive(true);

        int minutes = Mathf.FloorToInt(completionTime / 60f);
        int seconds = Mathf.FloorToInt(completionTime % 60f);

        completionTimeText.text =
            string.Format("Completion Time: {0:00}:{1:00}", minutes, seconds);

        int starsEarned = CalculateStars(completionTime);

        UpdateStars(starsEarned);
    }

    int CalculateStars(float completionTime)
    {
        if (completionTime <= 15f) return 3;   // fast
        if (completionTime <= 30f) return 2;   // medium
        return 1;                              // slow
    }

    void UpdateStars(int starCount)
    {
        StartCoroutine(AnimateStars(starCount));
    }

    IEnumerator AnimateStars(int starCount)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (i < starCount)
                stars[i].sprite = filledStar;
            else
                stars[i].sprite = emptyStar;

            stars[i].transform.localScale = Vector3.zero;

            float t = 0;
            float duration = 0.2f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float scale = Mathf.Lerp(0, 1, t / duration);
                stars[i].transform.localScale = Vector3.one * scale;
                yield return null;
            }

            stars[i].transform.localScale = Vector3.one;

            yield return new WaitForSeconds(0.2f);
        }
    }
}