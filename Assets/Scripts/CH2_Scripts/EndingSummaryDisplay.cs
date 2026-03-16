using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class EndingSummaryDisplay : MonoBehaviour
{
    [Header("Minigame Grade Images")]
    public Image minHeapGradeImage;
    public Image maxHeapGradeImage;
    public Image quickSortGradeImage;

    [Header("Overall Grade")]
    public Image overallGradeImage;

    [Header("Grade Sprites")]
    public Sprite gradeA;
    public Sprite gradeB;
    public Sprite gradeC;
    public Sprite gradeD;
    public Sprite gradeF;

    [Header("Animation")]
    public float revealDelay = 0.6f;

    [Header("Proceed Button")]
    public ProceedToAssessment2Button proceedButton;

    void OnEnable()
    {

        Debug.Log("MinHeap Score: " + Chapter2ScoreManager.Instance.minHeapScore);
        Debug.Log("MaxHeap Score: " + Chapter2ScoreManager.Instance.maxHeapScore);
        Debug.Log("QuickSort Score: " + Chapter2ScoreManager.Instance.quickSortScore);


        if (proceedButton != null)
            StartCoroutine(FadeInProceedButton());

        StartCoroutine(RevealResults());
    }

    IEnumerator RevealResults()
    {
        yield return new WaitForSeconds(0.5f);

        // MIN HEAP
        float minHeapScore = Chapter2ScoreManager.Instance.minHeapScore;
        string minHeapGrade = ConvertScoreToLetter(minHeapScore);

        minHeapGradeImage.sprite = GetGradeSprite(minHeapGrade);
        yield return StartCoroutine(PopAnimation(minHeapGradeImage.rectTransform));

        yield return new WaitForSeconds(revealDelay);

        // MAX HEAP
        float maxHeapScore = Chapter2ScoreManager.Instance.maxHeapScore;
        string maxHeapGrade = ConvertScoreToLetter(maxHeapScore);

        maxHeapGradeImage.sprite = GetGradeSprite(maxHeapGrade);
        yield return StartCoroutine(PopAnimation(maxHeapGradeImage.rectTransform));

        yield return new WaitForSeconds(revealDelay);

        // QUICK SORT
        float quickSortScore = Chapter2ScoreManager.Instance.quickSortScore;
        string quickSortGrade = ConvertScoreToLetter(quickSortScore);

        quickSortGradeImage.sprite = GetGradeSprite(quickSortGrade);
        yield return StartCoroutine(PopAnimation(quickSortGradeImage.rectTransform));

        yield return new WaitForSeconds(revealDelay);

        // OVERALL GRADE
        float average = Chapter2ScoreManager.Instance.GetMinigameAverage();
        string overallGrade = ConvertScoreToLetter(average);

        overallGradeImage.sprite = GetGradeSprite(overallGrade);
        yield return StartCoroutine(BigPop(overallGradeImage.rectTransform));

        yield return new WaitForSeconds(0.8f);

        if (proceedButton != null)
            proceedButton.gameObject.SetActive(true);
    }

    Sprite GetGradeSprite(string grade)
    {
        switch (grade)
        {
            case "A": return gradeA;
            case "B": return gradeB;
            case "C": return gradeC;
            case "D": return gradeD;
            default: return gradeF;
        }
    }

    string ConvertScoreToLetter(float score)
    {
        if (score >= 93) return "A";
        if (score >= 80) return "B";
        if (score >= 75) return "C";
        if (score >= 60) return "D";
        return "F";
    }

    IEnumerator PopAnimation(RectTransform rect)
    {
        rect.localScale = Vector3.zero;

        float time = 0f;
        float duration = 0.3f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float scale = Mathf.Lerp(0, 1.2f, time / duration);
            rect.localScale = new Vector3(scale, scale, 1);
            yield return null;
        }

        rect.localScale = Vector3.one;
    }

    IEnumerator BigPop(RectTransform rect)
    {
        rect.localScale = Vector3.zero;

        float t = 0;
        float duration = 0.6f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float scale = Mathf.Lerp(0, 1.4f, t / duration);
            rect.localScale = new Vector3(scale, scale, 1);
            yield return null;
        }

        rect.localScale = Vector3.one;
    }

    IEnumerator FadeInProceedButton()
    {
        CanvasGroup cg = proceedButton.GetComponent<CanvasGroup>();

        if (cg == null)
        {
            proceedButton.gameObject.SetActive(true);
            yield break;
        }

        proceedButton.gameObject.SetActive(true);

        cg.alpha = 0f;

        float t = 0f;
        float duration = 0.4f;

        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(0, 1, t / duration);
            yield return null;
        }

        cg.alpha = 1f;
    }

}