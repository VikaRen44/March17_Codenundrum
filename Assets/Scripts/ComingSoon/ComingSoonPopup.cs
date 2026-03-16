using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ComingSoonHubPopup : MonoBehaviour
{
    [Header("Modal Root")]
    [Tooltip("Assign the existing Coming Soon modal root/panel from GameHub.")]
    public GameObject comingSoonRoot;

    [Header("Optional First Selected Button")]
    [Tooltip("Optional button to auto-select when the popup opens (good for controller/keyboard).")]
    public Selectable firstSelected;

    [Header("Pause While Open")]
    [Tooltip("If true, the game pauses while the popup is open.")]
    public bool pauseGame = true;

    [Header("Player Lock While Popup Is Open (Optional)")]
    [Tooltip("Optional player movement script to disable while popup is open.")]
    public PlayerMovement playerMovement;

    [Header("Return To Menu")]
    [Tooltip("Scene name of your main menu.")]
    public string mainMenuSceneName = "01_MainMenu";

    [Tooltip("If true, this script restores timescale before changing scene.")]
    public bool restoreTimeScaleBeforeMenuLoad = true;

    [Header("Debug")]
    public bool verboseLogs = false;

    private bool _opened;

    private void Awake()
    {
        if (comingSoonRoot != null)
            comingSoonRoot.SetActive(false);
    }

    private void Start()
    {
        StartCoroutine(CheckAfterSceneLoad());
    }

    private IEnumerator CheckAfterSceneLoad()
    {
        // Let hub objects/UI settle first
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        if (_opened) yield break;
        if (!HubReturnFlags.showComingSoonAfterCh2Assessment) yield break;

        HubReturnFlags.showComingSoonAfterCh2Assessment = false;
        ShowPopup();
    }

    public void ShowPopup()
    {
        if (_opened) return;
        _opened = true;

        if (comingSoonRoot != null)
            comingSoonRoot.SetActive(true);

        if (pauseGame)
            Time.timeScale = 0f;

        if (playerMovement == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerMovement = player.GetComponent<PlayerMovement>();
        }

        if (playerMovement != null)
            playerMovement.canMove = false;

        if (verboseLogs)
            Debug.Log("[ComingSoonHubPopup] Coming Soon popup opened.");

        if (firstSelected != null)
            StartCoroutine(SelectNextFrame());
    }

    public void ClosePopup()
    {
        if (comingSoonRoot != null)
            comingSoonRoot.SetActive(false);

        if (pauseGame)
            Time.timeScale = 1f;

        if (playerMovement != null)
            playerMovement.canMove = true;

        _opened = false;

        if (verboseLogs)
            Debug.Log("[ComingSoonHubPopup] Coming Soon popup closed.");
    }

    public void ReturnToMenu()
    {
        if (verboseLogs)
            Debug.Log("[ComingSoonHubPopup] ReturnToMenu called.");

        if (comingSoonRoot != null)
            comingSoonRoot.SetActive(false);

        if (playerMovement != null)
            playerMovement.canMove = true;

        _opened = false;

        if (restoreTimeScaleBeforeMenuLoad)
            Time.timeScale = 1f;

        AudioListener.pause = false;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogWarning("[ComingSoonHubPopup] mainMenuSceneName is empty.");
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
    }

    private IEnumerator SelectNextFrame()
    {
        yield return null;

        if (EventSystem.current != null && firstSelected != null)
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }
}