using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class QuickSortManager : MonoBehaviour
{
    [Header("Zones")]
    public Transform propsContainer;
    public Transform leftZone;
    public Transform pivotZone;
    public Transform rightZone;

    [SerializeField] Image leftZoneImage;
    [SerializeField] Image rightZoneImage;

    [Header("Mini Array Display")]
    [SerializeField] Transform miniArrayContainer;
    [SerializeField] GameObject miniPropPrefab;

    [Header("Sorted Array Glow")]
    [SerializeField] Color sortedGlowColor = new Color(1f, 0.9f, 0.3f);
    [SerializeField] float sortedGlowDuration = 0.25f;
    [SerializeField] float sortedGlowDelay = 0.08f;

    [Header("Penalty Popup")]
    public GameObject penaltyPopupPrefab;
    public Canvas mainCanvas;

    [Header("Game Rounds")]
    public int totalRounds = 3;
    private int currentRound = 1;

    [Header("Rounds UI")]
    public TextMeshProUGUI roundText;

    [Header("Round Scoring")]
    public float[] roundTimeLimits = { 120f, 120f, 240f };

    private float[] roundCompletionTimes = new float[3];
    private int[] roundStars = new int[3];
    private int[] roundMistakes = new int[3];
    private float[] roundScores = new float[3];

    private float minigameScore;

    [Header("Saved Score Key")]
    [Tooltip("Overall saved key for this full QuickSort minigame.")]
    public string overallScoreKey = "CH2_QUICKSORT";

    [Header("Round Transition")]
    public CanvasGroup roundTransitionPanel;
    public TextMeshProUGUI roundTransitionText;
    public float roundTransitionFade = 0.35f;

    [Header("Feedback Settings")]
    [SerializeField] Color correctFlashColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] float flashDuration = 0.2f;

    public GameObject propPrefab;
    public PropDatabase propDatabase;

    [Header("UI")]
    public GameObject classificationPanel;
    public TextMeshProUGUI stageText;

    [Header("Completion UI")]
    public CanvasGroup completionCanvasGroup;
    public TextMeshProUGUI finalTimeText;

    [Header("Win Flash")]
    public Image winFlash;
    public float winFlashDuration = 0.6f;

    [Header("Win Background")]
    public CanvasGroup winBackground;

    [Header("Lose UI")]
    public CanvasGroup timeUpPanel;

    [Header("Fade Settings")]
    public float fadeDuration = 0.5f;

    [Header("Lose Panel Stats")]
    public TextMeshProUGUI loseRound1Time;
    public TextMeshProUGUI loseRound2Time;
    public TextMeshProUGUI loseRound3Time;

    public TextMeshProUGUI loseRound1Mistakes;
    public TextMeshProUGUI loseRound2Mistakes;
    public TextMeshProUGUI loseRound3Mistakes;

    [Header("Proceed UI")]
    public GameObject proceedPanel;
    public CanvasGroup proceedCanvasGroup;

    [Header("Hub Return Proceed UI (shown only if launched from HubMinigameNavigatorUI)")]
    public GameObject hubReturnProceedPanel;
    public CanvasGroup hubReturnProceedCanvasGroup;

    [Header("Story / Return Defaults")]
    public string storyProceedSceneName = "06_After_QuickSort";
    public string fallbackHubSceneName = "04_Gamehub";
    public bool fallbackHubForceWhiteFade = true;

    [Header("Summary Panel")]
    public GameObject summaryPanel;

    public TextMeshProUGUI round1Text;
    public TextMeshProUGUI round2Text;
    public TextMeshProUGUI round3Text;

    [Header("Summary Rows")]
    public CanvasGroup round1Row;
    public CanvasGroup round2Row;
    public CanvasGroup round3Row;
    public CanvasGroup gradeRow;

    [Header("Summary Stars")]
    public Image[] round1Stars;
    public Image[] round2Stars;
    public Image[] round3Stars;

    [Header("Star Sprites")]
    public Sprite filledStar;
    public Sprite emptyStar;

    [Header("Grade Display")]
    public Image gradeImage;
    public Sprite gradeA;
    public Sprite gradeB;
    public Sprite gradeC;
    public Sprite gradeD;
    public Sprite gradeF;

    [Header("Screen Feedback")]
    [SerializeField] Image screenGlow;

    [SerializeField] float glowAlpha = 0.55f;
    [SerializeField] float glowDuration = 0.45f;
    [SerializeField] float glowFadeSpeed = 4f;

    [Header("Pivot Feedback")]
    [SerializeField] float pivotPulseSpeed = 2.5f;
    [SerializeField] float pivotPulseStrength = 0.15f;

    private bool sortingComplete = false;

    private bool completionVisible = false;
    private bool proceedVisible = false;
    private bool sceneLoading = false;

    private List<int> numbers = new List<int>();
    private Stack<(int low, int high)> rangeStack = new Stack<(int, int)>();

    Dictionary<int, Sprite> numberSprites = new Dictionary<int, Sprite>();

    private int currentLow;
    private int currentHigh;

    private int pivotValue;
    private int pivotIndex;

    private PropItem currentPivot;
    private PropItem selectedItem;

    private List<int> leftPartition = new List<int>();
    private List<int> rightPartition = new List<int>();

    private bool waitingForCompletionInput = false;
    private bool allowCompletionInput = false;
    private bool blockProceedInput = false;

    public GameTimer gameTimer;

    private Dictionary<PropItem, Vector3> originalPropScales = new Dictionary<PropItem, Vector3>();
    private HashSet<PropItem> scalingItems = new HashSet<PropItem>();

    private Coroutine proceedFadeRoutine;
    private GameObject activeProceedPanel;
    private CanvasGroup activeProceedCanvasGroup;

    void Start()
    {
        if (gameTimer != null)
        {
            gameTimer.timeLimit = roundTimeLimits[currentRound - 1];
        }

        classificationPanel.SetActive(false);

        if (completionCanvasGroup != null)
        {
            completionCanvasGroup.alpha = 0f;
            completionCanvasGroup.interactable = false;
            completionCanvasGroup.blocksRaycasts = false;
        }

        numbers = GenerateUniqueNumbers(6, 1, 20);

        foreach (int num in numbers)
        {
            numberSprites[num] = propDatabase.propSprites[
                Random.Range(0, propDatabase.propSprites.Count)
            ];
        }

        rangeStack.Push((0, numbers.Count - 1));

        StartCoroutine(ProcessNextRange());

        InitializeProceedPanelState(proceedPanel, proceedCanvasGroup);
        InitializeProceedPanelState(hubReturnProceedPanel, hubReturnProceedCanvasGroup);

        if (winFlash != null)
        {
            Color c = winFlash.color;
            c.a = 0f;
            winFlash.color = c;
            winFlash.gameObject.SetActive(false);
        }

        if (winBackground != null)
        {
            winBackground.alpha = 0f;
            winBackground.interactable = false;
            winBackground.blocksRaycasts = false;
            winBackground.gameObject.SetActive(false);
        }

        if (summaryPanel != null)
        {
            CanvasGroup cg = summaryPanel.GetComponent<CanvasGroup>();

            if (cg != null)
            {
                cg.alpha = 0;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }

            summaryPanel.SetActive(false);
        }

        UpdateRoundText();
    }

    private void InitializeProceedPanelState(GameObject panel, CanvasGroup cg)
    {
        if (panel != null)
            panel.SetActive(false);

        if (cg != null)
        {
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }
    }

    private CanvasGroup ResolveCanvasGroup(GameObject panel, CanvasGroup assignedCanvasGroup)
    {
        if (assignedCanvasGroup != null)
            return assignedCanvasGroup;

        if (panel != null)
            return panel.GetComponent<CanvasGroup>();

        return null;
    }

    List<int> GenerateUniqueNumbers(int count, int min, int max)
    {
        HashSet<int> set = new HashSet<int>();

        while (set.Count < count)
        {
            set.Add(Random.Range(min, max));
        }

        return new List<int>(set);
    }

    void Update()
    {
        if (!sortingComplete || Keyboard.current == null)
            return;

        if (!blockProceedInput && allowCompletionInput && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (waitingForCompletionInput)
            {
                waitingForCompletionInput = false;
                ShowProceedPanelForCurrentLaunch();
            }
        }
    }

    void UpdateMiniArray()
    {
        foreach (Transform child in miniArrayContainer)
            Destroy(child.gameObject);

        int count = numbers.Count;

        float maxWidth = 500f;
        float spacing = maxWidth / Mathf.Max(count, 1);

        float size = Mathf.Clamp(spacing * 0.8f, 35f, 70f);

        float totalWidth = (count - 1) * spacing;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(miniPropPrefab, miniArrayContainer);

            RectTransform rect = obj.GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(size, size);

            float xPos = (i * spacing) - (totalWidth / 2f);
            rect.anchoredPosition = new Vector2(xPos, 0);

            obj.GetComponent<PropItem>().Initialize(
                numbers[i],
                numberSprites[numbers[i]]
            );
        }
    }

    public void CloseTutorial()
    {
        if (gameTimer != null)
            gameTimer.StartTimer();
    }

    IEnumerator ProcessNextRange()
    {
        if (rangeStack.Count == 0)
        {
            float remainingTime = 0f;
            float totalTime = 1f;

            if (gameTimer != null)
            {
                remainingTime = gameTimer.GetRemainingTime();
                totalTime = gameTimer.timeLimit;
            }

            float completionTime = totalTime - remainingTime;

            roundCompletionTimes[currentRound - 1] = completionTime;
            roundScores[currentRound - 1] = (remainingTime / totalTime) * 100f;
            roundStars[currentRound - 1] = CalculateStars(completionTime, totalTime);
            roundMistakes[currentRound - 1] = gameTimer != null ? gameTimer.mistakeCount : 0;

            sortingComplete = true;

            ClearZones();
            SpawnFullArray();

            yield return StartCoroutine(SortedArrayGlow());

            if (gameTimer != null)
                gameTimer.StopTimer();

            if (currentRound == totalRounds)
            {
                stageText.text = "Everything is in the right place. Sort Complete!";

                yield return new WaitForSeconds(0.35f);

                yield return StartCoroutine(ScreenGlowFlash(new Color(1f, 0.9f, 0.3f)));
                yield return StartCoroutine(PlayWinFlash());
                yield return StartCoroutine(FadeInWinBackground());

                yield return new WaitForSeconds(0.3f);

                ShowCompletionPanel();

                yield return new WaitUntil(() =>
                    Keyboard.current != null &&
                    Keyboard.current.eKey.wasPressedThisFrame);

                completionCanvasGroup.alpha = 0;
                completionCanvasGroup.interactable = false;
                completionCanvasGroup.blocksRaycasts = false;

                StartCoroutine(FinalSummaryFlow());

                yield break;
            }

            ShowCompletionPanel();

            yield return new WaitForSeconds(0.2f);

            while (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                yield return null;

            completionCanvasGroup.alpha = 0;
            completionCanvasGroup.interactable = false;
            completionCanvasGroup.blocksRaycasts = false;

            currentRound++;
            UpdateRoundText();

            PrepareNextRound();

            yield return StartCoroutine(RoundTransition());

            stageText.text = "Group sorted! Preparing next round.";

            yield return new WaitForSeconds(0.5f);

            StartNextRound();

            yield break;
        }

        var range = rangeStack.Pop();
        currentLow = range.low;
        currentHigh = range.high;

        if (currentLow >= currentHigh)
        {
            yield return StartCoroutine(ProcessNextRange());
            yield break;
        }

        ClearZones();

        int groupSize = currentHigh - currentLow + 1;
        stageText.text = "Choose a pivot to compare with the group.";

        SpawnCurrentSubarray();
    }

    void SpawnCurrentSubarray()
    {
        int count = currentHigh - currentLow + 1;

        float maxWidth = 1200f;
        float spacing = maxWidth / Mathf.Max(count, 1);

        float size = Mathf.Clamp(spacing * 0.7f, 110f, 200f);

        float totalWidth = (count - 1) * spacing;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(propPrefab, propsContainer);
            RectTransform rect = obj.GetComponent<RectTransform>();

            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(size, size);

            float xPos = (i * spacing) - (totalWidth / 2f);
            rect.anchoredPosition = new Vector2(xPos, 0);

            Sprite sprite = numberSprites[numbers[currentLow + i]];

            obj.GetComponent<PropItem>().Initialize(
                numbers[currentLow + i],
                sprite
            );
        }
    }

    void SpawnFullArray()
    {
        foreach (Transform child in propsContainer)
            Destroy(child.gameObject);

        int count = numbers.Count;

        float maxWidth = 1200f;
        float spacing = maxWidth / Mathf.Max(count, 1);

        float size = Mathf.Clamp(spacing * 0.7f, 110f, 200f);

        float totalWidth = (count - 1) * spacing;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(propPrefab, propsContainer);
            RectTransform rect = obj.GetComponent<RectTransform>();

            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(size, size);

            float xPos = (i * spacing) - (totalWidth / 2f);
            rect.anchoredPosition = new Vector2(xPos, 0);

            Sprite sprite = numberSprites[numbers[i]];

            obj.GetComponent<PropItem>().Initialize(
                numbers[i],
                sprite
            );
        }
    }

    public void OnPropClicked(PropItem item)
    {
        if (sortingComplete)
            return;

        if (currentPivot == null)
        {
            SetPivot(item);
        }
        else if (item != currentPivot)
        {
            if (selectedItem != null && selectedItem != item)
            {
                ResetPropToOriginalScale(selectedItem);
            }

            selectedItem = item;
            StartCoroutine(ScaleSelectedProp(item));
            classificationPanel.SetActive(true);
        }
    }

    void SetPivot(PropItem item)
    {
        currentPivot = item;
        pivotValue = item.value;

        item.transform.SetParent(pivotZone, false);

        RectTransform rect = item.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.sizeDelta = rect.sizeDelta;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        Image img = item.GetComponent<Image>();
        if (img != null)
            img.color = new Color(1f, 0.8f, 0.2f);

        StartCoroutine(PivotPulse(item));

        leftPartition.Clear();
        rightPartition.Clear();

        stageText.text = "Now compare the others to this one.";
    }

    public void ChooseLess()
    {
        if (selectedItem == null) return;

        if (selectedItem.value < pivotValue)
        {
            PlaceItem(selectedItem, leftZone, leftPartition);
        }
        else
        {
            StartCoroutine(ScreenGlowFlash(new Color(1f, 0.2f, 0.2f)));
            StartCoroutine(WrongItemFlash(selectedItem));
            StartCoroutine(ShakeProp(selectedItem));

            SpawnPenaltyPopup(selectedItem.GetComponent<RectTransform>());

            if (gameTimer != null)
                gameTimer.RegisterMistake();
        }
    }

    public void ChooseGreater()
    {
        if (selectedItem == null) return;

        if (selectedItem.value > pivotValue)
        {
            PlaceItem(selectedItem, rightZone, rightPartition);
        }
        else
        {
            StartCoroutine(ScreenGlowFlash(new Color(1f, 0.2f, 0.2f)));
            StartCoroutine(WrongItemFlash(selectedItem));
            StartCoroutine(ShakeProp(selectedItem));

            SpawnPenaltyPopup(selectedItem.GetComponent<RectTransform>());

            if (gameTimer != null)
                gameTimer.RegisterMistake();
        }
    }

    void PlaceItem(PropItem item, Transform zone, List<int> targetList)
    {
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;

        item.transform.SetParent(zone, false);
        targetList.Add(item.value);

        classificationPanel.SetActive(false);
        selectedItem = null;

        StartCoroutine(ScreenGlowFlash(new Color(0.3f, 1f, 0.6f)));

        CheckPartitionComplete();
    }

    void CheckPartitionComplete()
    {
        if (propsContainer.childCount == 0)
        {
            StartCoroutine(PartitionCompleteSequence());
        }
    }

    IEnumerator ZoneFlash(Transform zone)
    {
        Image targetImage = null;

        if (zone == leftZone)
            targetImage = leftZoneImage;
        else if (zone == rightZone)
            targetImage = rightZoneImage;

        if (targetImage == null)
            yield break;

        Color original = targetImage.color;
        targetImage.color = correctFlashColor;

        yield return new WaitForSeconds(flashDuration);

        targetImage.color = original;
    }

    IEnumerator PartitionCompleteSequence()
    {
        stageText.text = "Group sorted. Moving on.";
        yield return new WaitForSeconds(1f);

        int index = currentLow;

        foreach (int val in leftPartition)
            numbers[index++] = val;

        numbers[index] = pivotValue;
        pivotIndex = index;
        index++;

        foreach (int val in rightPartition)
            numbers[index++] = val;

        UpdateMiniArray();

        rangeStack.Push((pivotIndex + 1, currentHigh));
        rangeStack.Push((currentLow, pivotIndex - 1));

        yield return new WaitForSeconds(1f);

        StartCoroutine(ProcessNextRange());
    }

    IEnumerator ScaleSelectedProp(PropItem item)
    {
        if (item == null) yield break;

        RectTransform rect = item.GetComponent<RectTransform>();
        if (rect == null) yield break;

        if (!originalPropScales.ContainsKey(item))
            originalPropScales[item] = rect.localScale;

        if (scalingItems.Contains(item))
            yield break;

        scalingItems.Add(item);

        Vector3 baseScale = originalPropScales[item];
        Vector3 targetScale = baseScale * 1.15f;

        if (Vector3.Distance(rect.localScale, targetScale) <= 0.001f)
        {
            rect.localScale = targetScale;
            scalingItems.Remove(item);
            yield break;
        }

        Vector3 startScale = rect.localScale;

        float t = 0f;
        float duration = 0.15f;

        while (t < duration)
        {
            if (rect == null)
            {
                scalingItems.Remove(item);
                yield break;
            }

            t += Time.deltaTime;
            rect.localScale = Vector3.Lerp(startScale, targetScale, t / duration);
            yield return null;
        }

        rect.localScale = targetScale;
        scalingItems.Remove(item);
    }

    void ResetPropToOriginalScale(PropItem item)
    {
        if (item == null)
            return;

        RectTransform rect = item.GetComponent<RectTransform>();
        if (rect == null)
            return;

        if (originalPropScales.TryGetValue(item, out Vector3 originalScale))
        {
            rect.localScale = originalScale;
        }
        else
        {
            rect.localScale = Vector3.one;
        }

        scalingItems.Remove(item);
    }

    IEnumerator ShakeProp(PropItem item)
    {
        if (item == null) yield break;

        RectTransform rect = item.GetComponent<RectTransform>();
        Vector2 startPos = rect.anchoredPosition;

        float duration = 0.35f;
        float strength = 12f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;

            rect.anchoredPosition = startPos + new Vector2(
                Random.Range(-strength, strength),
                Random.Range(-strength, strength)
            );

            yield return null;
        }

        rect.anchoredPosition = startPos;
    }

    IEnumerator SortedArrayGlow()
    {
        List<Image> items = new List<Image>();

        foreach (Transform child in propsContainer)
        {
            Image img = child.GetComponent<Image>();
            if (img != null)
                items.Add(img);
        }

        foreach (Image img in items)
        {
            Color original = img.color;

            img.color = sortedGlowColor;

            yield return new WaitForSeconds(sortedGlowDuration);

            img.color = original;

            yield return new WaitForSeconds(sortedGlowDelay);
        }
    }

    void ClearZones()
    {
        foreach (Transform child in propsContainer)
            Destroy(child.gameObject);

        foreach (Transform child in leftZone)
            Destroy(child.gameObject);

        foreach (Transform child in pivotZone)
            Destroy(child.gameObject);

        foreach (Transform child in rightZone)
            Destroy(child.gameObject);

        currentPivot = null;
        selectedItem = null;
        originalPropScales.Clear();
        scalingItems.Clear();
    }

    void UpdateRoundText()
    {
        if (roundText != null)
            roundText.text = "Round " + currentRound + " / " + totalRounds;
    }

    void ShowCompletionPanel()
    {
        completionVisible = true;
        waitingForCompletionInput = true;

        allowCompletionInput = false;

        if (gameTimer != null && finalTimeText != null)
        {
            finalTimeText.text = "Completion Time: " + gameTimer.GetFormattedTime();
        }

        StartCoroutine(FadeInCompletion());
        StartCoroutine(EnableCompletionInputDelay());
    }

    IEnumerator EnableCompletionInputDelay()
    {
        yield return new WaitForSeconds(0.5f);
        allowCompletionInput = true;
    }

    IEnumerator FadeInCompletion()
    {
        float elapsed = 0f;

        completionCanvasGroup.alpha = 0f;
        completionCanvasGroup.interactable = false;
        completionCanvasGroup.blocksRaycasts = false;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            completionCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        completionCanvasGroup.alpha = 1f;
        completionCanvasGroup.interactable = true;
        completionCanvasGroup.blocksRaycasts = true;
    }

    IEnumerator FadeInWinBackground()
    {
        if (winBackground == null)
            yield break;

        winBackground.gameObject.SetActive(true);

        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            winBackground.alpha = Mathf.Lerp(0f, 1f, t / fadeDuration);
            yield return null;
        }

        winBackground.alpha = 1f;
    }

    IEnumerator PlayWinFlash()
    {
        if (winFlash == null)
            yield break;

        winFlash.gameObject.SetActive(true);

        float t = 0f;
        Color c = winFlash.color;

        while (t < winFlashDuration)
        {
            t += Time.deltaTime;

            float alpha = Mathf.Sin((t / winFlashDuration) * Mathf.PI);

            winFlash.color = new Color(c.r, c.g, c.b, alpha * 0.8f);

            yield return null;
        }

        winFlash.color = new Color(c.r, c.g, c.b, 0f);
        winFlash.gameObject.SetActive(false);
    }

    IEnumerator ScreenGlowFlash(Color glowColor)
    {
        if (screenGlow == null)
            yield break;

        Color c = glowColor;
        c.a = glowAlpha;

        screenGlow.color = c;

        yield return new WaitForSeconds(glowDuration);

        while (screenGlow.color.a > 0.01f)
        {
            Color fade = screenGlow.color;
            fade.a = Mathf.Lerp(fade.a, 0f, Time.deltaTime * glowFadeSpeed);
            screenGlow.color = fade;

            yield return null;
        }

        Color final = screenGlow.color;
        final.a = 0f;
        screenGlow.color = final;
    }

    IEnumerator WrongItemFlash(PropItem item)
    {
        if (item == null)
            yield break;

        Image img = item.GetComponent<Image>();
        if (img == null)
            yield break;

        Color original = img.color;

        img.color = new Color(1f, 0.3f, 0.3f);

        yield return new WaitForSeconds(0.2f);

        img.color = original;
    }

    IEnumerator PivotPulse(PropItem pivot)
    {
        if (pivot == null)
            yield break;

        Image img = pivot.GetComponent<Image>();
        if (img == null)
            yield break;

        Color baseColor = img.color;

        while (pivot != null && pivot == currentPivot && pivot.gameObject != null)
        {
            float pulse = Mathf.Sin(Time.time * pivotPulseSpeed) * pivotPulseStrength;

            Color c = baseColor;
            c.r = Mathf.Clamp01(baseColor.r + pulse);
            c.g = Mathf.Clamp01(baseColor.g + pulse);

            img.color = c;

            yield return null;
        }

        img.color = baseColor;
    }

    public IEnumerator FadeInTimeUpPanel()
    {
        if (timeUpPanel == null)
            yield break;

        if (completionCanvasGroup != null)
            completionCanvasGroup.gameObject.SetActive(false);

        HideAllProceedPanels();

        UpdateLosePanelStats();
        timeUpPanel.gameObject.SetActive(true);

        timeUpPanel.alpha = 0f;
        timeUpPanel.interactable = false;
        timeUpPanel.blocksRaycasts = false;

        float t = 0f;
        float duration = 0.4f;

        while (t < duration)
        {
            t += Time.deltaTime;
            timeUpPanel.alpha = Mathf.Lerp(0f, 1f, t / duration);
            yield return null;
        }

        timeUpPanel.alpha = 1f;
        timeUpPanel.interactable = true;
        timeUpPanel.blocksRaycasts = true;
    }

    IEnumerator RoundTransition()
    {
        HideAllProceedPanels();

        if (roundTransitionPanel == null)
            yield break;

        roundTransitionPanel.blocksRaycasts = true;

        if (roundTransitionText != null)
        {
            roundTransitionText.text = "Preparing Round " + currentRound;
        }

        float t = 0f;

        while (t < roundTransitionFade)
        {
            t += Time.deltaTime;
            roundTransitionPanel.alpha = Mathf.Lerp(0, 1, t / roundTransitionFade);
            yield return null;
        }

        yield return new WaitForSeconds(1.5f);

        t = 0f;

        while (t < roundTransitionFade)
        {
            t += Time.deltaTime;
            roundTransitionPanel.alpha = Mathf.Lerp(1, 0, t / roundTransitionFade);
            yield return null;
        }

        roundTransitionPanel.blocksRaycasts = false;
        roundTransitionPanel.alpha = 0;
    }

    void ShowProceedPanel()
    {
        ShowProceedPanelInternal(proceedPanel, ResolveCanvasGroup(proceedPanel, proceedCanvasGroup));
    }

    void ShowHubReturnProceedPanel()
    {
        GameObject panelToShow = hubReturnProceedPanel != null ? hubReturnProceedPanel : proceedPanel;
        CanvasGroup canvasGroupToShow = hubReturnProceedPanel != null
            ? ResolveCanvasGroup(hubReturnProceedPanel, hubReturnProceedCanvasGroup)
            : ResolveCanvasGroup(proceedPanel, proceedCanvasGroup);

        ShowProceedPanelInternal(panelToShow, canvasGroupToShow);
    }

    void ShowProceedPanelInternal(GameObject panel, CanvasGroup canvasGroup)
    {
        if (panel == null)
            return;

        if (proceedFadeRoutine != null)
        {
            StopCoroutine(proceedFadeRoutine);
            proceedFadeRoutine = null;
        }

        if (activeProceedPanel != null && activeProceedPanel != panel)
        {
            HidePanelImmediate(activeProceedPanel, activeProceedCanvasGroup);
        }

        proceedVisible = true;
        waitingForCompletionInput = false;

        if (completionCanvasGroup != null)
        {
            completionCanvasGroup.alpha = 0f;
            completionCanvasGroup.interactable = false;
            completionCanvasGroup.blocksRaycasts = false;
        }

        activeProceedPanel = panel;
        activeProceedCanvasGroup = canvasGroup;

        panel.SetActive(true);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            proceedFadeRoutine = StartCoroutine(FadeInProceedPanel(canvasGroup));
        }
        else
        {
            proceedFadeRoutine = null;
        }
    }

    public void ReplayLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitLevel()
    {
        SceneManager.LoadScene("07_Ending");
    }

    IEnumerator FadeInProceedPanel(CanvasGroup targetCanvasGroup)
    {
        if (targetCanvasGroup == null)
            yield break;

        float elapsed = 0f;

        targetCanvasGroup.alpha = 0f;
        targetCanvasGroup.interactable = false;
        targetCanvasGroup.blocksRaycasts = false;

        while (elapsed < fadeDuration)
        {
            if (targetCanvasGroup == null)
                yield break;

            elapsed += Time.deltaTime;
            targetCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        targetCanvasGroup.alpha = 1f;
        targetCanvasGroup.interactable = true;
        targetCanvasGroup.blocksRaycasts = true;

        proceedFadeRoutine = null;
    }

    void PrepareNextRound()
    {
        int count = 6;

        if (currentRound == 3)
            count = 9;

        numbers = GenerateUniqueNumbers(count, 1, 20);

        numberSprites.Clear();

        foreach (int num in numbers)
        {
            numberSprites[num] =
                propDatabase.propSprites[
                    Random.Range(0, propDatabase.propSprites.Count)
                ];
        }

        rangeStack.Clear();
        rangeStack.Push((0, numbers.Count - 1));
    }

    void StartNextRound()
    {
        HideAllProceedPanels();

        sortingComplete = false;

        waitingForCompletionInput = false;
        allowCompletionInput = false;
        proceedVisible = false;
        completionVisible = false;
        blockProceedInput = false;

        if (gameTimer != null)
        {
            gameTimer.timeLimit = roundTimeLimits[currentRound - 1];
            gameTimer.mistakeCount = 0;
            gameTimer.StartTimer();
        }

        foreach (Transform child in miniArrayContainer)
        {
            Destroy(child.gameObject);
        }

        rangeStack.Clear();
        rangeStack.Push((0, numbers.Count - 1));

        UpdateRoundText();

        StartCoroutine(ProcessNextRange());
    }

    void SpawnPenaltyPopup(RectTransform node)
    {
        if (penaltyPopupPrefab == null || mainCanvas == null)
            return;

        GameObject popup = Instantiate(penaltyPopupPrefab, mainCanvas.transform);

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        Vector3 worldPos = node.position;
        popupRect.position = worldPos + new Vector3(0f, 80f, 0f);

        PenaltyPopup popupScript = popup.GetComponent<PenaltyPopup>();

        if (popupScript != null && gameTimer != null)
            popupScript.SetText("-" + gameTimer.mistakePenalty + "s");
    }

    public void ProceedToNextScene()
    {
        if (sceneLoading) return;

        sceneLoading = true;
        SceneManager.LoadScene("06_After_QuickSort");
    }

    public void OnContinueStory()
    {
        HideAllProceedPanels();
        HubMinigameReturnContext.Clear();
        SceneManager.LoadScene(storyProceedSceneName);
    }

    public void OnReturnToHub()
    {
        HideAllProceedPanels();
        ReturnToHubFromNavigator();
    }

    int CalculateStars(float completionTime, float roundLimit)
    {
        float percent = completionTime / roundLimit;

        if (percent <= 0.40f) return 3;
        if (percent <= 0.75f) return 2;
        return 1;
    }

    float CalculateMinigameScore()
    {
        float r1 = (roundStars[0] / 3f) * 100f;
        float r2 = (roundStars[1] / 3f) * 100f;
        float r3 = (roundStars[2] / 3f) * 100f;

        return
            (r1 * 0.25f) +
            (r2 * 0.25f) +
            (r3 * 0.50f);
    }

    void UpdateStarDisplay(Image[] stars, int starCount)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (i < starCount)
                stars[i].sprite = filledStar;
            else
                stars[i].sprite = emptyStar;
        }
    }

    IEnumerator FinalSummaryFlow()
    {
        yield return StartCoroutine(FadeInSummary());

        while (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            yield return null;

        blockProceedInput = true;
        yield return new WaitForSeconds(0.2f);

        yield return StartCoroutine(FadeOutSummary());

        allowCompletionInput = false;
        waitingForCompletionInput = false;

        StartCoroutine(ShowProceedPanelDelayed());
    }

    void SetGradeSprite(float score)
    {
        if (score >= 93)
            gradeImage.sprite = gradeA;
        else if (score >= 80)
            gradeImage.sprite = gradeB;
        else if (score >= 75)
            gradeImage.sprite = gradeC;
        else if (score >= 60)
            gradeImage.sprite = gradeD;
        else
            gradeImage.sprite = gradeF;
    }

    void UpdateLosePanelStats()
    {
        float timeUsed = gameTimer.timeLimit - gameTimer.GetRemainingTime();

        for (int i = 0; i < 3; i++)
        {
            TextMeshProUGUI timeText = null;
            TextMeshProUGUI mistakeText = null;

            if (i == 0)
            {
                timeText = loseRound1Time;
                mistakeText = loseRound1Mistakes;
            }
            else if (i == 1)
            {
                timeText = loseRound2Time;
                mistakeText = loseRound2Mistakes;
            }
            else
            {
                timeText = loseRound3Time;
                mistakeText = loseRound3Mistakes;
            }

            if (i < currentRound - 1)
            {
                timeText.text = gameTimer.FormatTimeLong(roundCompletionTimes[i]);
                mistakeText.text = roundMistakes[i].ToString();
            }
            else if (i == currentRound - 1)
            {
                timeText.text = gameTimer.FormatTimeLong(timeUsed);
                mistakeText.text = gameTimer.mistakeCount.ToString();
            }
            else
            {
                timeText.text = "--";
                mistakeText.text = "--";
            }
        }
    }

    IEnumerator FadeInSummary()
    {
        CanvasGroup cg = summaryPanel.GetComponent<CanvasGroup>();

        summaryPanel.SetActive(true);
        StartCoroutine(ShowMinigameSummaryAnimated());

        cg.interactable = true;
        cg.blocksRaycasts = true;

        float t = 0f;
        float duration = 0.4f;

        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(0, 1, t / duration);
            yield return null;
        }

        cg.alpha = 1;
    }

    IEnumerator FadeOutSummary()
    {
        CanvasGroup cg = summaryPanel.GetComponent<CanvasGroup>();

        cg.interactable = false;
        cg.blocksRaycasts = false;

        float t = 0f;
        float duration = 0.4f;

        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1, 0, t / duration);
            yield return null;
        }

        cg.alpha = 0;
        summaryPanel.SetActive(false);
    }

    IEnumerator FadeRow(CanvasGroup row)
    {
        row.alpha = 0;
        row.gameObject.SetActive(true);

        float t = 0;
        float duration = 0.45f;

        while (t < duration)
        {
            t += Time.deltaTime;
            row.alpha = Mathf.Lerp(0, 1, t / duration);
            yield return null;
        }

        row.alpha = 1;
    }

    IEnumerator ShowMinigameSummaryAnimated()
    {
        summaryPanel.SetActive(true);

        round1Row.alpha = 0;
        round2Row.alpha = 0;
        round3Row.alpha = 0;
        gradeRow.alpha = 0;

        round1Row.gameObject.SetActive(false);
        round2Row.gameObject.SetActive(false);
        round3Row.gameObject.SetActive(false);
        gradeRow.gameObject.SetActive(false);

        round1Text.text = gameTimer.FormatTimeLong(roundCompletionTimes[0]);
        round2Text.text = gameTimer.FormatTimeLong(roundCompletionTimes[1]);
        round3Text.text = gameTimer.FormatTimeLong(roundCompletionTimes[2]);

        yield return new WaitForSeconds(0.3f);

        yield return StartCoroutine(FadeRow(round1Row));
        yield return StartCoroutine(AnimateStars(round1Stars, roundStars[0]));

        yield return new WaitForSeconds(0.25f);

        yield return StartCoroutine(FadeRow(round2Row));
        yield return StartCoroutine(AnimateStars(round2Stars, roundStars[1]));

        yield return new WaitForSeconds(0.25f);

        yield return StartCoroutine(FadeRow(round3Row));
        yield return StartCoroutine(AnimateStars(round3Stars, roundStars[2]));

        yield return new WaitForSeconds(0.4f);

        minigameScore = CalculateMinigameScore();
        SetGradeSprite(minigameScore);

        if (Chapter2ScoreManager.Instance != null)
        {
            Chapter2ScoreManager.Instance.quickSortScore = minigameScore;
        }

        SaveOverallQuickSortScore();

        if (gradeImage != null)
        {
            RectTransform rect = gradeImage.GetComponent<RectTransform>();
            rect.localScale = Vector3.zero;
        }

        yield return new WaitForSeconds(0.4f);

        yield return StartCoroutine(FadeRow(gradeRow));

        yield return new WaitForSeconds(0.1f);

        yield return StartCoroutine(PopGrade());
    }

    IEnumerator AnimateStars(Image[] stars, int starCount)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (i < starCount)
                stars[i].sprite = filledStar;
            else
                stars[i].sprite = emptyStar;

            stars[i].transform.localScale = Vector3.zero;

            float t = 0;
            float duration = 0.18f;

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

    IEnumerator PopGrade()
    {
        if (gradeImage == null)
            yield break;

        RectTransform rect = gradeImage.GetComponent<RectTransform>();
        rect.localScale = Vector3.zero;

        float t = 0;
        float duration = 0.35f;

        while (t < duration)
        {
            t += Time.deltaTime;

            float progress = t / duration;
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scale = 1 + c3 * Mathf.Pow(progress - 1, 3) + c1 * Mathf.Pow(progress - 1, 2);

            rect.localScale = Vector3.one * scale;
            yield return null;
        }

        rect.localScale = Vector3.one;
    }

    public void RetryCurrentRound()
    {
        if (timeUpPanel != null)
        {
            timeUpPanel.alpha = 0f;
            timeUpPanel.interactable = false;
            timeUpPanel.blocksRaycasts = false;
        }

        sortingComplete = false;

        if (gameTimer != null)
        {
            gameTimer.mistakeCount = 0;
            gameTimer.timeLimit = roundTimeLimits[currentRound - 1];
            gameTimer.StartTimer();
        }

        PrepareNextRound();

        foreach (Transform child in miniArrayContainer)
            Destroy(child.gameObject);

        rangeStack.Clear();
        rangeStack.Push((0, numbers.Count - 1));

        StartCoroutine(ProcessNextRange());
    }

    IEnumerator ShowProceedPanelDelayed()
    {
        blockProceedInput = true;
        allowCompletionInput = false;

        yield return new WaitForSeconds(0.4f);

        ShowProceedPanelForCurrentLaunch();

        yield return null;

        blockProceedInput = false;
        allowCompletionInput = true;
    }

    private float CalculateAverageRoundStars()
    {
        int total = 0;
        int count = 0;

        for (int i = 0; i < roundStars.Length; i++)
        {
            if (roundStars[i] > 0)
            {
                total += roundStars[i];
                count++;
            }
        }

        if (count <= 0)
            return 0f;

        return (float)total / count;
    }

    private int CalculateDisplayStarsFromAverage()
    {
        float avg = CalculateAverageRoundStars();

        if (avg <= 0f)
            return 0;

        return Mathf.Clamp(Mathf.RoundToInt(avg), 1, 3);
    }

    private void SaveOverallQuickSortScore()
    {
        if (string.IsNullOrWhiteSpace(overallScoreKey))
            return;

        MinigameScoreManager.EnsureInstance();

        if (MinigameScoreManager.Instance == null)
            return;

        int displayStars = CalculateDisplayStarsFromAverage();
        float storedValue = Mathf.Max(0f, minigameScore);

        MinigameScoreManager.Instance.RecordResult(overallScoreKey, displayStars, storedValue);

        Debug.Log($"[QuickSortManager] Saved overall result key='{overallScoreKey}' stars={displayStars} score={storedValue:0.0}");
    }

    private void ShowProceedPanelForCurrentLaunch()
    {
        HideAllProceedPanels();

        if (ShouldShowHubReturnProceed())
            ShowHubReturnProceedPanel();
        else
            ShowProceedPanel();
    }

    private void HidePanelImmediate(GameObject panel, CanvasGroup cg)
    {
        if (cg != null)
        {
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }

        if (panel != null)
            panel.SetActive(false);
    }

    private void HideAllProceedPanels()
    {
        if (proceedFadeRoutine != null)
        {
            StopCoroutine(proceedFadeRoutine);
            proceedFadeRoutine = null;
        }

        HidePanelImmediate(proceedPanel, ResolveCanvasGroup(proceedPanel, proceedCanvasGroup));
        HidePanelImmediate(hubReturnProceedPanel, ResolveCanvasGroup(hubReturnProceedPanel, hubReturnProceedCanvasGroup));

        activeProceedPanel = null;
        activeProceedCanvasGroup = null;
    }

    private bool ShouldShowHubReturnProceed()
    {
        return HubMinigameReturnContext.hasData &&
               !string.IsNullOrWhiteSpace(HubMinigameReturnContext.returnSceneName);
    }

    private void ReturnToHubFromNavigator()
    {
        if (HubMinigameReturnContext.hasData &&
            !string.IsNullOrWhiteSpace(HubMinigameReturnContext.returnSceneName))
        {
            HubMinigameReturnContext.ReturnToWorld();
            return;
        }

        if (SceneTransition.Instance != null)
        {
            if (fallbackHubForceWhiteFade)
                SceneTransition.Instance.LoadSceneWhite(fallbackHubSceneName);
            else
                SceneTransition.Instance.LoadScene(fallbackHubSceneName);
        }
        else
        {
            SceneManager.LoadScene(fallbackHubSceneName);
        }
    }
}