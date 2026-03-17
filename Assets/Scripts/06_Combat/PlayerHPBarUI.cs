using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHPBarUI : MonoBehaviour
{
    [Header("Refs")]
    public PlayerStats playerStats;   // drag PlayerStatsRoot here
    public Slider slider;             // your HP slider

    [Header("Optional HP Text")]
    public Text hpText;               // for Legacy UI Text
    public TMP_Text hpTMPText;        // for TextMeshPro

    [Header("Slider Mode")]
    public bool useNormalizedValue = true;
    // true  -> slider.value is 0..1 (percentage)
    // false -> slider.value is 0..maxHP (absolute HP)

    [Header("Text Format")]
    public bool showAsCurrentOverMax = true;
    // true  -> shows like "15 / 20"
    // false -> shows like "15"

    private void Awake()
    {
        if (slider == null)
            slider = GetComponent<Slider>();

        if (playerStats == null)
            playerStats = FindObjectOfType<PlayerStats>();
    }

    private void OnEnable()
    {
        if (playerStats != null)
            playerStats.OnHPChanged += Refresh;

        Refresh(); // initialize UI
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.OnHPChanged -= Refresh;
    }

    public void Refresh()
    {
        if (playerStats == null) return;

        if (slider != null)
        {
            if (useNormalizedValue)
            {
                // slider min/max should be 0..1 in the Inspector
                float hpPercent = (float)playerStats.HP / playerStats.maxHP;
                slider.value = hpPercent;
            }
            else
            {
                // slider min should be 0, max = maxHP
                slider.maxValue = playerStats.maxHP;
                slider.value = playerStats.HP;
            }
        }

        string hpDisplay = showAsCurrentOverMax
            ? playerStats.HP + " / " + playerStats.maxHP
            : playerStats.HP.ToString();

        if (hpText != null)
            hpText.text = hpDisplay;

        if (hpTMPText != null)
            hpTMPText.text = hpDisplay;
    }
}