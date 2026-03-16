using UnityEngine;
using System.Collections.Generic;

public class HeapConnectionRenderer : MonoBehaviour
{
    public RectTransform linePrefab;
    public Transform lineContainer;

    private List<RectTransform> lines = new List<RectTransform>();

    public void DrawConnections(
        List<RectTransform> nodeRects,
        List<int> uiIndexAtHeapIndex,
        int heapSize)
    {
        ClearLines();

        for (int i = 0; i < heapSize; i++)
        {
            int left = 2 * i + 1;
            int right = 2 * i + 2;

            if (left < heapSize)
                CreateLine(nodeRects, uiIndexAtHeapIndex, i, left);

            if (right < heapSize)
                CreateLine(nodeRects, uiIndexAtHeapIndex, i, right);
        }
    }

    void CreateLine(
        List<RectTransform> nodeRects,
        List<int> map,
        int parent,
        int child)
    {
        RectTransform parentRect = nodeRects[map[parent]];
        RectTransform childRect = nodeRects[map[child]];

        RectTransform line =
            Instantiate(linePrefab, lineContainer);

        Vector2 start = parentRect.anchoredPosition + new Vector2(0, -40f);
        Vector2 end = childRect.anchoredPosition + new Vector2(0, 40f);

        Vector2 direction = end - start;
        float distance = direction.magnitude;

        line.sizeDelta = new Vector2(distance, 6f);
        line.anchoredPosition = start + direction * 0.5f;

        float angle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        line.rotation = Quaternion.Euler(0, 0, angle);

        lines.Add(line);
    }

    void ClearLines()
    {
        foreach (var line in lines)
            Destroy(line.gameObject);

        lines.Clear();
    }
}