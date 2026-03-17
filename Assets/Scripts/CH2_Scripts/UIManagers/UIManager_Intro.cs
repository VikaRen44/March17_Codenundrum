using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class UIManager_Intro : MonoBehaviour
{
    [Header("Refs")]
    public HeapManager heapManager;
    public Transform numbersContainer;
    public GameObject numberButtonPrefab;
    public TextMeshProUGUI statusText;
    public CanvasGroup continuePrompt;

    [SerializeField] CanvasGroup textsDisplay;
    [SerializeField] CanvasGroup completionPanel;

    [Header("Screen Fade")]
    public Image fadeOverlay;
    public float fadeDuration = 1.8f;

    [Header("Instruction UI")]
    public GameObject instructionPanel;

    [Header("Sort Key UI")]
    [Tooltip("Displays the current sorting rule/content type.")]
    public TextMeshProUGUI sortKeyText;

    [Header("Game Rounds")]
    public int totalPhases = 3;

    private int currentPhase = 1;

    [Header("Rounds UI")]
    public TextMeshProUGUI phaseText;

    [Header("Round Transition")]
    public CanvasGroup roundTransitionPanel;
    public TextMeshProUGUI roundTransitionText;
    public float roundTransitionFade = 0.35f;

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

    [Header("Heap Generation")]
    public int[] nodesPerRound = { 7, 7, 15 };
    public int minRandomValue = 1;
    public int maxRandomValue = 999;

    [Header("Runtime Content Randomization")]
    public bool randomizeContentEachPlay = true;

    [Header("Swap Animation")]
    public float swapAnimDuration = 0.28f;

    [Header("UI Root")]
    public Canvas mainCanvas;

    [Header("Timer")]
    public GameTimer gameTimer;

    [Header("Penalty Popup")]
    public GameObject penaltyPopupPrefab;

    [Header("Timer UI")]
    public TextMeshProUGUI timerText;

    [Header("Proceed UI")]
    public GameObject proceedPanel;

    [Header("Hub Return Proceed UI (shown only if launched from HubMinigameNavigatorUI)")]
    public GameObject hubReturnProceedPanel;

    [Header("Story / Return Defaults")]
    public string storyProceedSceneName = "03_Faith_PostMinHeapDialogue";
    public string fallbackHubSceneName = "04_Gamehub";
    public bool fallbackHubForceWhiteFade = true;

    [Header("Game Over UI")]
    public CanvasGroup timeUpPanel;
    public float timeUpFadeDuration = 0.4f;

    [Header("Lose Panel Stats")]
    public TextMeshProUGUI loseRound1Time;
    public TextMeshProUGUI loseRound2Time;
    public TextMeshProUGUI loseRound3Time;

    public TextMeshProUGUI loseRound1Mistakes;
    public TextMeshProUGUI loseRound2Mistakes;
    public TextMeshProUGUI loseRound3Mistakes;

    [Header("Focus Glow Panel")]
    public RectTransform focusGlowPanel;
    public float glowPadding = 120f;

    [Header("Flash Feedback")]
    public Image winFlash;
    public float winFlashDuration = 0.6f;

    [Header("Node Colors")]
    public Color defaultNodeColor = Color.white;
    public Color selectedNodeColor = new Color(1f, 1f, 0.5f);
    public Color completedNodeColor = new Color(0.6f, 1f, 0.6f);

    [Header("Heap Completion Glow")]
    public Color completionGlowColor = new Color(1f, 0.9f, 0.35f);
    public float completionGlowDuration = 0.5f;
    public float completionGlowScale = 1.2f;

    [Tooltip("Color shown when player selects the wrong child.")]
    public Color wrongNodeColor = new Color(1f, 0.3f, 0.3f);

    [Tooltip("Color shown briefly when the correct node is selected.")]
    public Color correctNodeColor = new Color(0.3f, 1f, 0.3f);

    public float correctFlashDuration = 0.35f;

    [Header("Heap Focus Colors")]
    public Color parentNodeColor = new Color(1f, 0.75f, 0.3f);
    public Color childNodeColor = new Color(0.6f, 1f, 0.6f);

    [Header("Heap Connections")]
    public HeapConnectionRenderer connectionRenderer;

    [Header("Focus Animation")]
    public float focusScale = 1.15f;
    public float focusSpeed = 8f;

    [Header("Wrong Selection Feedback")]
    public float shakeDuration = 0.5f;
    public float shakeStrength = 10f;

    [Header("Saved Score Key")]
    [Tooltip("Overall saved key for this full Chapter 2 heap minigame.")]
    public string overallScoreKey = "CH2_MINHEAP";

    // ROUNDS
    public float[] roundTimeLimits = { 120f, 120f, 240f };
    private float[] roundCompletionTimes = new float[3];
    private int[] roundStars = new int[3];
    private int[] roundMistakes = new int[3];
    private float[] roundScores = new float[3];
    private float minigameScore;

    public bool useEaseInOut = true;
    public bool blockInputDuringSwap = true;

    private bool _isSwapping = false;
    private bool _isFeedbackPlaying = false;

    private Coroutine statusRoutine;
    private Coroutine delayedStatusRoutine;
    private string baseInstructionText = "";
    private Color originalStatusColor;

    private int currentParent;
    private int heapSize;

    private bool heapIsComplete = false;

    private readonly List<Button> _nodeButtons = new();
    private readonly List<Image> _nodeImages = new();
    private readonly List<TextMeshProUGUI> _nodeTexts = new();
    private readonly List<RectTransform> _nodeRects = new();
    private readonly List<int> _uiIndexAtHeapIndex = new();

    private enum DisplayContentType
    {
        PlainNumber,
        WeightKg,
        StorageHours
    }

    private DisplayContentType currentContentType = DisplayContentType.PlainNumber;

    public void ShowInstructions()
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(true);
    }

    public void HideInstructions()
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(false);
    }

    void Start()
    {
        if (statusText != null)
            originalStatusColor = statusText.color;

        if (timeUpPanel != null)
        {
            timeUpPanel.alpha = 0f;
            timeUpPanel.interactable = false;
            timeUpPanel.blocksRaycasts = false;
            timeUpPanel.gameObject.SetActive(true);
        }

        if (proceedPanel != null)
            proceedPanel.SetActive(false);

        if (hubReturnProceedPanel != null)
            hubReturnProceedPanel.SetActive(false);

        if (fadeOverlay != null)
            fadeOverlay.color = new Color(0f, 0f, 0f, 1f);

        if (PlayerPrefs.GetInt("IntroHeapTutorialShown", 0) == 0)
        {
            ShowInstructions();
        }
        else
        {
            HideInstructions();
        }

        heapIsComplete = false;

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
    }

    public void OnPressPlay()
    {
        PlayerPrefs.SetInt("IntroHeapTutorialShown", 1);
        PlayerPrefs.Save();

        HideInstructions();
        StartIntroGame();
    }

    void Update()
    {
        foreach (RectTransform rect in _nodeRects)
        {
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one, Time.deltaTime * focusSpeed);
        }
    }

    void SelectRandomContentType()
    {
        if (!randomizeContentEachPlay)
        {
            currentContentType = DisplayContentType.PlainNumber;
            return;
        }

        int pick = UnityEngine.Random.Range(0, 3);
        currentContentType = (DisplayContentType)pick;
    }

    void BuildUIOnce(int count)
    {
        foreach (Transform child in numbersContainer)
            Destroy(child.gameObject);

        _nodeButtons.Clear();
        _nodeImages.Clear();
        _nodeTexts.Clear();
        _nodeRects.Clear();
        _uiIndexAtHeapIndex.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject btnGO = Instantiate(numberButtonPrefab, numbersContainer);

            Button b = btnGO.GetComponent<Button>();
            Image img = btnGO.GetComponent<Image>();
            TextMeshProUGUI txt = btnGO.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform rect = btnGO.GetComponent<RectTransform>();

            rect.anchoredPosition = GetNodePosition(i);

            _nodeButtons.Add(b);
            _nodeImages.Add(img);
            _nodeTexts.Add(txt);
            _nodeRects.Add(rect);

            _uiIndexAtHeapIndex.Add(i);
        }
    }

    Vector2 GetNodePosition(int heapIndex)
    {
        float verticalSpacing = heapSize > 7 ? 100f : 120f;

        int level = Mathf.FloorToInt(Mathf.Log(heapIndex + 1, 2));
        int levelStartIndex = (1 << level) - 1;
        int indexInLevel = heapIndex - levelStartIndex;

        int maxDepth = Mathf.FloorToInt(Mathf.Log(heapSize, 2));
        int maxNodes = 1 << maxDepth;

        float totalWidth = heapSize > 7 ? 900f : 600f;
        float spacing = totalWidth / maxNodes;

        float xPos = (indexInLevel - ((1 << level) - 1) / 2f) * spacing * Mathf.Pow(2, maxDepth - level);

        float yPos = -level * verticalSpacing;

        if (heapSize > 7)
            yPos += 40f;

        return new Vector2(xPos, yPos);
    }

    void UpdateFocusGlow(int parent, int left, int right)
    {
        if (focusGlowPanel == null)
            return;

        List<RectTransform> targets = new List<RectTransform>();

        targets.Add(_nodeRects[_uiIndexAtHeapIndex[parent]]);

        if (left < heapSize)
            targets.Add(_nodeRects[_uiIndexAtHeapIndex[left]]);

        if (right < heapSize)
            targets.Add(_nodeRects[_uiIndexAtHeapIndex[right]]);

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        foreach (RectTransform rect in targets)
        {
            Vector2 pos = rect.anchoredPosition;
            Vector2 size = rect.sizeDelta * rect.localScale;

            float leftEdge = pos.x - size.x / 4f;
            float rightEdge = pos.x + size.x / 4f;
            float bottomEdge = pos.y - size.y / 4f;
            float topEdge = pos.y + size.y / 4f;

            minX = Mathf.Min(minX, leftEdge);
            maxX = Mathf.Max(maxX, rightEdge);
            minY = Mathf.Min(minY, bottomEdge);
            maxY = Mathf.Max(maxY, topEdge);
        }

        float width = (maxX - minX) + glowPadding;
        float height = (maxY - minY) + glowPadding;

        Vector2 center = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);

        center.y += 170f;
        center.x -= 15f;

        focusGlowPanel.anchoredPosition = center;
        focusGlowPanel.sizeDelta = new Vector2(width, height);
    }

    public void RefreshUI()
    {
        for (int heapIndex = 0; heapIndex < heapSize; heapIndex++)
        {
            int uiIndex = _uiIndexAtHeapIndex[heapIndex];
            _nodeTexts[uiIndex].text = FormatDisplayValue(heapManager.heap[heapIndex]);
        }

        if (connectionRenderer != null)
        {
            connectionRenderer.DrawConnections(
                _nodeRects,
                _uiIndexAtHeapIndex,
                heapSize);
        }

        ApplyHighlightAndClicks();
        UpdateSortKeyText();
        DelayedUpdateStatus(1f);
    }

    string FormatDisplayValue(int value)
    {
        switch (currentContentType)
        {
            case DisplayContentType.WeightKg:
                return value + " kg";
            case DisplayContentType.StorageHours:
                return value + " hr";
            default:
                return value.ToString();
        }
    }

    void UpdateSortKeyText()
    {
        if (sortKeyText == null)
            return;

        switch (currentContentType)
        {
            case DisplayContentType.WeightKg:
                sortKeyText.text = "Sort key: WEIGHT [lighter values on top]";
                break;
            case DisplayContentType.StorageHours:
                sortKeyText.text = "Sort key: STORAGE TIME [shorter time on top]";
                break;
            default:
                sortKeyText.text = "Sort key: VALUE [smaller numbers on top]";
                break;
        }
    }

    void ApplyHighlightAndClicks()
    {
        for (int ui = 0; ui < _nodeButtons.Count; ui++)
        {
            _nodeButtons[ui].onClick.RemoveAllListeners();
            _nodeButtons[ui].interactable = false;

            if (_nodeImages[ui] != null)
                _nodeImages[ui].color = defaultNodeColor;
        }

        if (heapIsComplete) return;
        if (_isSwapping) return;

        int left = 2 * currentParent + 1;
        int right = 2 * currentParent + 2;

        UpdateFocusGlow(currentParent, left, right);

        int smallest = currentParent;

        if (left < heapSize && heapManager.heap[left] < heapManager.heap[smallest])
            smallest = left;

        if (right < heapSize && heapManager.heap[right] < heapManager.heap[smallest])
            smallest = right;

        int parentUI = _uiIndexAtHeapIndex[currentParent];

        _nodeImages[parentUI].color = parentNodeColor;
        _nodeImages[parentUI].canvasRenderer.SetAlpha(1f);
        FocusNode(currentParent);

        if (left < heapSize)
        {
            int ui = _uiIndexAtHeapIndex[left];
            _nodeImages[ui].color = childNodeColor;
            _nodeButtons[ui].interactable = true;
            _nodeButtons[ui].onClick.AddListener(() => OnNodeClicked(left));
            FocusNode(left);
        }

        if (right < heapSize)
        {
            int ui = _uiIndexAtHeapIndex[right];
            _nodeImages[ui].color = childNodeColor;
            _nodeButtons[ui].interactable = true;
            _nodeButtons[ui].onClick.AddListener(() => OnNodeClicked(right));
            FocusNode(right);
        }

        _nodeButtons[parentUI].interactable = true;
        _nodeButtons[parentUI].onClick.AddListener(() => OnNodeClicked(currentParent));
    }

    void FocusNode(int heapIndex)
    {
        int ui = _uiIndexAtHeapIndex[heapIndex];
        _nodeRects[ui].localScale = Vector3.Lerp(
            _nodeRects[ui].localScale,
            Vector3.one * focusScale,
            Time.deltaTime * focusSpeed
        );
    }

    void OnNodeClicked(int index)
    {
        if (_isSwapping || _isFeedbackPlaying)
            return;

        int left = 2 * currentParent + 1;
        int right = 2 * currentParent + 2;

        int smallest = currentParent;

        if (left < heapSize && heapManager.heap[left] < heapManager.heap[smallest])
            smallest = left;

        if (right < heapSize && heapManager.heap[right] < heapManager.heap[smallest])
            smallest = right;

        if (smallest == currentParent)
        {
            if (index == currentParent)
            {
                StartCoroutine(CorrectParent(index));
            }
            else
            {
                int uiIndex = _uiIndexAtHeapIndex[index];
                StartCoroutine(ShakeNode(_nodeRects[uiIndex], uiIndex));
                ShowStatus("This box is already correct. Select the parent box.");

                SpawnPenaltyPopup(_nodeRects[uiIndex]);

                if (gameTimer != null)
                    gameTimer.RegisterMistake();
            }

            return;
        }

        if (index == smallest)
        {
            StartCoroutine(CorrectChildThenSwap(index, currentParent));
        }
        else if (index == currentParent)
        {
            int uiIndex = _uiIndexAtHeapIndex[index];
            StartCoroutine(ShakeNode(_nodeRects[uiIndex], uiIndex));
            ShowStatus("This box is heavier. Choose the smaller box below.");

            SpawnPenaltyPopup(_nodeRects[uiIndex]);

            if (gameTimer != null)
                gameTimer.RegisterMistake();
        }
        else
        {
            int uiIndex = _uiIndexAtHeapIndex[index];
            StartCoroutine(ShakeNode(_nodeRects[uiIndex], uiIndex));
            ShowStatus("Look carefully. Which box should go above?");

            SpawnPenaltyPopup(_nodeRects[uiIndex]);

            if (gameTimer != null)
                gameTimer.RegisterMistake();
        }
    }

    IEnumerator StartGameSequence()
    {
        HideInstructions();

        SelectRandomContentType();

        int nodeCount = nodesPerRound[currentPhase - 1];

        int maxExclusive = Mathf.Max(minRandomValue + 1, maxRandomValue + 1);
        heapManager.GenerateRandomHeap(nodeCount, minRandomValue, maxExclusive);

        heapSize = heapManager.heap.Count;
        currentParent = heapSize / 2 - 1;

        BuildUIOnce(heapSize);
        RefreshUI();
        UpdateStatus();
        UpdateSortKeyText();
        UpdatePhaseText();

        gameTimer.timeLimit = roundTimeLimits[currentPhase - 1];
        gameTimer.StartTimer();

        yield return StartCoroutine(FadeFromBlack());
    }

    IEnumerator FadeFromBlack()
    {
        if (fadeOverlay == null)
            yield break;

        float t = 0f;
        Color c = fadeOverlay.color;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;

            float alpha = Mathf.Lerp(1f, 0f, t / fadeDuration);
            fadeOverlay.color = new Color(c.r, c.g, c.b, alpha);

            yield return null;
        }

        fadeOverlay.color = new Color(c.r, c.g, c.b, 0f);
    }

    IEnumerator CorrectParent(int parentIndex)
    {
        int uiIndex = _uiIndexAtHeapIndex[parentIndex];

        ShowStatus("Good. This box is already in the correct place.", 2f);

        yield return StartCoroutine(FlashCorrectNode(uiIndex));

        currentParent--;

        if (currentParent < 0)
        {
            heapIsComplete = true;
            CompleteIntroHeap();
            yield break;
        }

        RefreshUI();
    }

    IEnumerator CorrectChildThenSwap(int childIndex, int parentIndex)
    {
        _isFeedbackPlaying = true;

        int uiIndex = _uiIndexAtHeapIndex[childIndex];

        ShowStatus("Correct!", 2f);

        yield return StartCoroutine(FlashCorrectNode(uiIndex));

        _isFeedbackPlaying = false;

        yield return StartCoroutine(SwapIndicesAnimated(parentIndex, childIndex));
    }

    IEnumerator ShakeNode(RectTransform rect, int uiIndex)
    {
        _isFeedbackPlaying = true;

        Vector2 start = rect.anchoredPosition;
        float elapsed = 0f;

        if (_nodeImages[uiIndex] != null)
            _nodeImages[uiIndex].color = wrongNodeColor;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            rect.anchoredPosition = start + new Vector2(
                UnityEngine.Random.Range(-shakeStrength, shakeStrength),
                UnityEngine.Random.Range(-shakeStrength, shakeStrength)
            );

            yield return null;
        }

        rect.anchoredPosition = start;

        _isFeedbackPlaying = false;

        RefreshUI();
    }

    IEnumerator FlashCorrectNode(int uiIndex)
    {
        _isFeedbackPlaying = true;

        Image img = _nodeImages[uiIndex];
        RectTransform rect = _nodeRects[uiIndex];

        Vector3 startScale = rect.localScale;
        Vector3 pulseScale = startScale * 1.2f;

        if (img != null)
            img.color = correctNodeColor;

        float t = 0f;
        float duration = correctFlashDuration;

        while (t < duration)
        {
            t += Time.deltaTime;
            float normalized = t / duration;

            float pulse = Mathf.Sin(normalized * Mathf.PI);

            rect.localScale = Vector3.Lerp(startScale, pulseScale, pulse);

            yield return null;
        }

        rect.localScale = startScale;

        _isFeedbackPlaying = false;
    }

    IEnumerator SwapIndicesAnimated(int a, int b)
    {
        _isSwapping = true;

        int uiA = _uiIndexAtHeapIndex[a];
        int uiB = _uiIndexAtHeapIndex[b];

        RectTransform rectA = _nodeRects[uiA];
        RectTransform rectB = _nodeRects[uiB];

        Vector2 startA = rectA.anchoredPosition;
        Vector2 startB = rectB.anchoredPosition;

        Vector2 targetA = GetNodePosition(b);
        Vector2 targetB = GetNodePosition(a);

        float dur = Mathf.Max(0.01f, swapAnimDuration);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float eased = useEaseInOut ? EaseInOut(t) : t;

            rectA.anchoredPosition = Vector2.Lerp(startA, targetA, eased);
            rectB.anchoredPosition = Vector2.Lerp(startB, targetB, eased);

            yield return null;
        }

        rectA.anchoredPosition = targetA;
        rectB.anchoredPosition = targetB;

        int temp = heapManager.heap[a];
        heapManager.heap[a] = heapManager.heap[b];
        heapManager.heap[b] = temp;

        int tempUI = _uiIndexAtHeapIndex[a];
        _uiIndexAtHeapIndex[a] = _uiIndexAtHeapIndex[b];
        _uiIndexAtHeapIndex[b] = tempUI;

        currentParent = b;

        _isSwapping = false;

        RefreshUI();
    }

    IEnumerator PlayHeapCompletionGlow()
    {
        _isFeedbackPlaying = true;

        for (int i = 0; i < heapSize; i++)
        {
            int ui = _uiIndexAtHeapIndex[i];

            if (_nodeImages[ui] != null)
            {
                _nodeImages[ui].canvasRenderer.SetAlpha(1f);
            }

            yield return new WaitForSeconds(0.05f);
        }

        List<Color> startColors = new List<Color>();
        List<Vector3> startScales = new List<Vector3>();

        for (int i = 0; i < heapSize; i++)
        {
            int ui = _uiIndexAtHeapIndex[i];

            startColors.Add(_nodeImages[ui].color);
            startScales.Add(_nodeRects[ui].localScale);
        }

        float fadeDuration = 0.15f;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float progress = t / fadeDuration;

            for (int i = 0; i < heapSize; i++)
            {
                int ui = _uiIndexAtHeapIndex[i];

                _nodeImages[ui].color = Color.Lerp(startColors[i], completionGlowColor, progress);

                _nodeRects[ui].localScale =
                    Vector3.Lerp(startScales[i], startScales[i] * completionGlowScale, progress);
            }

            yield return null;
        }

        yield return new WaitForSeconds(completionGlowDuration);

        for (int i = 0; i < heapSize; i++)
        {
            int ui = _uiIndexAtHeapIndex[i];

            _nodeRects[ui].localScale = startScales[i];
            _nodeImages[ui].color = completedNodeColor;
        }

        _isFeedbackPlaying = false;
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
            winFlash.color = new Color(c.r, c.g, c.b, alpha * 0.6f);

            yield return null;
        }

        winFlash.color = new Color(c.r, c.g, c.b, 0f);
        winFlash.gameObject.SetActive(false);
    }

    IEnumerator FlashStatusGold(float duration = 1.2f)
    {
        if (statusText == null)
            yield break;

        Color gold = new Color(1f, 0.85f, 0.2f);

        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;

            float pulse = Mathf.Sin((t / duration) * Mathf.PI);

            statusText.color = Color.Lerp(originalStatusColor, gold, pulse);

            yield return null;
        }

        statusText.color = originalStatusColor;
    }

    IEnumerator RoundTransition()
    {
        if (roundTransitionPanel == null)
            yield break;

        _isFeedbackPlaying = true;
        roundTransitionPanel.blocksRaycasts = true;

        if (roundTransitionText != null)
        {
            roundTransitionText.text =
               "Preparing Round " + currentPhase;
        }

        float t = 0f;

        while (t < roundTransitionFade)
        {
            t += Time.deltaTime;
            roundTransitionPanel.alpha = Mathf.Lerp(0, 1, t / roundTransitionFade);
            yield return null;
        }

        roundTransitionPanel.alpha = 1;

        yield return new WaitForSeconds(0.9f);

        t = 0f;

        while (t < roundTransitionFade)
        {
            t += Time.deltaTime;
            roundTransitionPanel.alpha = Mathf.Lerp(1, 0, t / roundTransitionFade);
            yield return null;
        }

        roundTransitionPanel.blocksRaycasts = false;
        _isFeedbackPlaying = false;

        roundTransitionPanel.alpha = 0;
    }

    public IEnumerator FadeInTimeUpPanel()
    {
        if (timeUpPanel == null)
            yield break;

        gameTimer.StopTimer();

        UpdateLosePanelStats();

        float t = 0f;

        while (t < timeUpFadeDuration)
        {
            t += Time.deltaTime;

            float alpha = Mathf.Lerp(0f, 1f, t / timeUpFadeDuration);
            timeUpPanel.alpha = alpha;

            yield return null;
        }

        timeUpPanel.alpha = 1f;
        timeUpPanel.interactable = true;
        timeUpPanel.blocksRaycasts = true;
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
            else if (i == 2)
            {
                timeText = loseRound3Time;
                mistakeText = loseRound3Mistakes;
            }

            if (i < currentPhase - 1)
            {
                timeText.text = gameTimer.FormatTimeLong(roundCompletionTimes[i]);
                mistakeText.text = roundMistakes[i].ToString();
            }
            else if (i == currentPhase - 1)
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

    public void StartIntroGame()
    {
        StartCoroutine(StartGameSequence());
    }

    float EaseInOut(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    void CompleteIntroHeap()
    {
        if (focusGlowPanel != null)
            focusGlowPanel.gameObject.SetActive(false);

        float remainingTime = gameTimer.GetRemainingTime();
        float totalTime = gameTimer.timeLimit;
        float completionTime = totalTime - remainingTime;

        roundCompletionTimes[currentPhase - 1] = completionTime;
        roundScores[currentPhase - 1] = (remainingTime / totalTime) * 100f;
        roundStars[currentPhase - 1] = CalculateStars(completionTime, totalTime);
        roundMistakes[currentPhase - 1] = gameTimer.mistakeCount;

        ShowStatus("Great work! The boxes are now perfectly stacked.", 3f);
        StartCoroutine(FlashStatusGold());
        UpdatePhaseText();

        StartCoroutine(RoundCompleteFlow());
    }

    IEnumerator ShowCompletionThenProceed()
    {
        yield return new WaitForSeconds(.5f);

        if (completionPanel != null)
            yield return StartCoroutine(ShowCompletion());

        while (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            yield return null;

        if (completionPanel != null)
        {
            completionPanel.alpha = 0;
            completionPanel.interactable = false;
            completionPanel.blocksRaycasts = false;
        }

        ShowProceedPanelForCurrentLaunch();
    }

    IEnumerator ShowCompletion()
    {
        float duration = 0.4f;
        float time = 0;

        while (time < duration)
        {
            time += Time.deltaTime;

            textsDisplay.alpha = Mathf.Lerp(1, 0, time / duration);
            completionPanel.alpha = Mathf.Lerp(0, 1, time / duration);

            yield return null;
        }

        textsDisplay.alpha = 0;
        completionPanel.alpha = 1;
        completionPanel.interactable = true;
        completionPanel.blocksRaycasts = true;
    }

    IEnumerator HeapWinSequence()
    {
        yield return StartCoroutine(PlayHeapCompletionGlow());
        yield return StartCoroutine(PlayWinFlash());
        StartCoroutine(ShowCompletionThenProceed());
    }

    void UpdatePhaseText()
    {
        if (phaseText == null) return;
        phaseText.text = "Round " + currentPhase + " / " + totalPhases;
    }

    void UpdateStatus()
    {
        if (statusText == null)
            return;

        if (heapIsComplete)
        {
            baseInstructionText = "All boxes are safely stacked!";
            statusText.text = baseInstructionText;
            return;
        }

        if (currentParent < 0 || currentParent >= heapManager.heap.Count)
            return;

        int parentValue = heapManager.heap[currentParent];
        string parentDisplay = FormatDisplayValue(parentValue);

        int left = 2 * currentParent + 1;
        int right = 2 * currentParent + 2;

        bool leftExists = left < heapSize;
        bool rightExists = right < heapSize;

        switch (currentContentType)
        {
            case DisplayContentType.WeightKg:
                if (leftExists || rightExists)
                    baseInstructionText = "Which box should go above " + parentDisplay + "? Choose the lightest box.";
                else
                    baseInstructionText = "Check if " + parentDisplay + " is already in the correct place.";
                break;

            case DisplayContentType.StorageHours:
                if (leftExists || rightExists)
                    baseInstructionText = "Which box should go above " + parentDisplay + "? Choose the shortest storage time.";
                else
                    baseInstructionText = "Check if " + parentDisplay + " is already in the correct place.";
                break;

            default:
                if (leftExists || rightExists)
                    baseInstructionText = "Which box should go above " + parentDisplay + "? Choose the smallest number.";
                else
                    baseInstructionText = "Check if " + parentDisplay + " is already in the correct place.";
                break;
        }

        statusText.text = baseInstructionText;
    }

    void ShowStatus(string message, float duration = 2f)
    {
        if (statusText == null)
            return;

        if (statusRoutine != null)
            StopCoroutine(statusRoutine);

        statusRoutine = StartCoroutine(StatusRoutine(message, duration));
    }

    void DelayedUpdateStatus(float delay = 0.5f)
    {
        if (delayedStatusRoutine != null)
            StopCoroutine(delayedStatusRoutine);

        delayedStatusRoutine = StartCoroutine(DelayedStatusRoutine(delay));
    }

    IEnumerator DelayedStatusRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        UpdateStatus();
    }

    IEnumerator StatusRoutine(string message, float duration)
    {
        statusText.text = message;
        yield return new WaitForSeconds(duration);
        statusText.text = baseInstructionText;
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

    public void OnAskFaith()
    {
        if (ShouldShowHubReturnProceed())
        {
            ReturnToHubFromNavigator();
            return;
        }

        HubMinigameReturnContext.Clear();
        SceneManager.LoadScene(storyProceedSceneName);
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

    IEnumerator StartNextPhase()
    {
        if (textsDisplay != null)
            textsDisplay.alpha = 1;

        yield return StartCoroutine(RoundTransition());

        heapIsComplete = false;
        SelectRandomContentType();

        int nodeCount = nodesPerRound[currentPhase - 1];
        int maxExclusive = Mathf.Max(minRandomValue + 1, maxRandomValue + 1);

        heapManager.GenerateRandomHeap(nodeCount, minRandomValue, maxExclusive);

        heapSize = heapManager.heap.Count;
        currentParent = heapSize / 2 - 1;

        BuildUIOnce(heapSize);

        if (focusGlowPanel != null)
            focusGlowPanel.gameObject.SetActive(true);

        RefreshUI();
        UpdateStatus();
        UpdatePhaseText();

        gameTimer.timeLimit = roundTimeLimits[currentPhase - 1];
        gameTimer.StartTimer();
    }

    public void RestartMinigame()
    {
        currentPhase = 1;

        if (completionPanel != null)
        {
            completionPanel.alpha = 0;
            completionPanel.interactable = false;
            completionPanel.blocksRaycasts = false;
        }

        if (textsDisplay != null)
            textsDisplay.alpha = 1;

        HideAllProceedPanels();
        HubMinigameReturnContext.Clear();

        if (timeUpPanel != null)
        {
            timeUpPanel.alpha = 0f;
            timeUpPanel.interactable = false;
            timeUpPanel.blocksRaycasts = false;
        }

        heapIsComplete = false;
        StartIntroGame();
    }

    public void RetryCurrentRound()
    {
        if (timeUpPanel != null)
        {
            timeUpPanel.alpha = 0f;
            timeUpPanel.interactable = false;
            timeUpPanel.blocksRaycasts = false;
        }

        heapIsComplete = false;
        StartCoroutine(StartNextPhase());
    }

    float EaseOutBack(float x)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    float EaseInBack(float x)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return c3 * x * x * x - c1 * x * x;
    }

    int CalculateStars(float completionTime, float roundLimit)
    {
        float percent = completionTime / roundLimit;

        if (percent <= 0.40f) return 3;
        if (percent <= 0.75f) return 2;
        return 1;
    }

    IEnumerator RoundCompleteFlow()
    {
        gameTimer.StopTimer();

        yield return StartCoroutine(PlayHeapCompletionGlow());
        yield return StartCoroutine(PlayWinFlash());
        yield return StartCoroutine(ShowCompletion());

        while (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            yield return null;

        completionPanel.alpha = 0;
        completionPanel.interactable = false;
        completionPanel.blocksRaycasts = false;

        currentPhase++;

        if (currentPhase <= totalPhases)
        {
            yield return StartCoroutine(StartNextPhase());
        }
        else
        {
            yield return StartCoroutine(FinalSummaryFlow());
        }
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
            Chapter2ScoreManager.Instance.minHeapScore = minigameScore;

        SaveOverallChapter2Score();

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

    void SetGradeSprite(float score)
    {
        if (score >= 93)
            gradeImage.sprite = gradeA;
        else if (score >= 92)
            gradeImage.sprite = gradeB;
        else if (score >= 80)
            gradeImage.sprite = gradeC;
        else if (score >= 60)
            gradeImage.sprite = gradeD;
        else
            gradeImage.sprite = gradeF;
    }

    public void RestartCurrentRound()
    {
        StartCoroutine(StartNextPhase());
    }

    IEnumerator FinalSummaryFlow()
    {
        yield return StartCoroutine(FadeInSummary());

        while (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            yield return null;

        yield return StartCoroutine(FadeOutSummary());
        ShowProceedPanelForCurrentLaunch();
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

    void UpdateStarImages(Image[] stars, int starCount)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (i < starCount)
                stars[i].sprite = filledStar;
            else
                stars[i].sprite = emptyStar;
        }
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

    // =========================================================
    // Chapter 2 overall score saving helpers
    // =========================================================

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

    private void SaveOverallChapter2Score()
    {
        if (string.IsNullOrWhiteSpace(overallScoreKey))
            return;

        MinigameScoreManager.EnsureInstance();

        if (MinigameScoreManager.Instance == null)
            return;

        int displayStars = CalculateDisplayStarsFromAverage();
        float storedValue = Mathf.Max(0f, minigameScore);

        MinigameScoreManager.Instance.RecordResult(overallScoreKey, displayStars, storedValue);

        Debug.Log($"[UIManager_Intro] Saved Chapter 2 overall result key='{overallScoreKey}' stars={displayStars} score={storedValue:0.0}");
    }

    // =========================================================
    // Proceed routing based on HubMinigameNavigatorUI launch
    // =========================================================

    private void ShowProceedPanelForCurrentLaunch()
    {
        HideAllProceedPanels();

        if (ShouldShowHubReturnProceed())
        {
            if (hubReturnProceedPanel != null)
                hubReturnProceedPanel.SetActive(true);
            else if (proceedPanel != null)
                proceedPanel.SetActive(true);
        }
        else
        {
            if (proceedPanel != null)
                proceedPanel.SetActive(true);
        }
    }

    private void HideAllProceedPanels()
    {
        if (proceedPanel != null)
            proceedPanel.SetActive(false);

        if (hubReturnProceedPanel != null)
            hubReturnProceedPanel.SetActive(false);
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