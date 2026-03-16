using UnityEngine;
using TMPro;
using System.Collections;

public class PenaltyPopup : MonoBehaviour
{
    public float floatSpeed = 60f;
    public float lifetime = 1.2f;

    private TextMeshProUGUI text;
    private RectTransform rect;
    private Color startColor;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        text = GetComponent<TextMeshProUGUI>();

        if (text != null)
            startColor = text.color;

        StartCoroutine(AnimatePopup());
    }

    public void SetText(string value)
    {
        if (text != null)
            text.text = value;
    }

    IEnumerator AnimatePopup()
    {
        float timer = 0f;

        while (timer < lifetime)
        {
            timer += Time.deltaTime;

            // move upward
            rect.anchoredPosition += Vector2.up * floatSpeed * Time.deltaTime;

            // fade
            if (text != null)
            {
                float alpha = Mathf.Lerp(1f, 0f, timer / lifetime);
                text.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}