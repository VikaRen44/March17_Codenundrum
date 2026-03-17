using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WorldUITrigger : MonoBehaviour
{
    [Header("UI Panel")]
    [Tooltip("UI panel that will appear when player enters the area")]
    public GameObject uiPanel;

    [Header("Player Detection")]
    public string playerTag = "Player";

    [Header("Optional Player Lock")]
    public PlayerMovement playerMovement;
    public bool lockPlayerWhileUIOpen = false;

    [Header("Optional")]
    public bool hideUIOnExit = true;

    [Header("Debug")]
    public bool verboseLogs = true;

    private bool playerInside;
    private Collider col;

    private void Reset()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        if (uiPanel != null)
            uiPanel.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = true;

        if (verboseLogs)
            Debug.Log("[WorldUITrigger] Player entered trigger.");

        ShowUI();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = false;

        if (verboseLogs)
            Debug.Log("[WorldUITrigger] Player exited trigger.");

        if (hideUIOnExit)
            HideUI();
    }

    public void ShowUI()
    {
        if (uiPanel == null)
        {
            Debug.LogWarning("[WorldUITrigger] uiPanel is not assigned.");
            return;
        }

        uiPanel.SetActive(true);

        if (lockPlayerWhileUIOpen && playerMovement != null)
            playerMovement.canMove = false;
    }

    public void HideUI()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);

        if (lockPlayerWhileUIOpen && playerMovement != null)
            playerMovement.canMove = true;
    }
}