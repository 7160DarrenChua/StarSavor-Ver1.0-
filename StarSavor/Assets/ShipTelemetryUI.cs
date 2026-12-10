using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class ShipTelemetryUI : MonoBehaviour
{
    [SerializeField] private PlayerAircraftController playerShip;
    [SerializeField, Min(1)] private int fontSize = 24;

    private Text speedValue;
    private Text altitudeValue;

    private void Awake()
    {
        RectTransform canvasRect = GetComponent<RectTransform>();
        canvasRect.localScale = Vector3.one;

        if (playerShip == null)
            playerShip = FindFirstObjectByType<PlayerAircraftController>();

        speedValue = CreateReadout("SpeedReadout", new Vector2(0.12f, 0.5f), "速度", "0 km/h");
        altitudeValue = CreateReadout("AltitudeReadout", new Vector2(0.88f, 0.5f), "高度", "0 m");
    }

    private void Update()
    {
        if (playerShip == null)
        {
            playerShip = FindFirstObjectByType<PlayerAircraftController>();
            if (playerShip == null)
                return;
        }

        speedValue.text = $"{playerShip.CurrentSpeed * 3.6f:0} km/h";
        altitudeValue.text = $"{playerShip.CurrentAltitude:0} m";
    }

    private Text CreateReadout(string objectName, Vector2 anchor, string caption, string initialValue)
    {
        GameObject group = new GameObject(objectName, typeof(RectTransform));
        RectTransform groupRect = group.GetComponent<RectTransform>();
        groupRect.SetParent(transform, false);
        groupRect.anchorMin = anchor;
        groupRect.anchorMax = anchor;
        groupRect.pivot = new Vector2(0.5f, 0.5f);
        groupRect.anchoredPosition = Vector2.zero;
        groupRect.sizeDelta = new Vector2(240f, 74f);

        CreateText(groupRect, "Caption", caption, 20, new Vector2(0f, 22f), new Vector2(240f, 28f),
            new Color(0.25f, 1f, 1f, 1f), TextAnchor.MiddleCenter);
        return CreateText(groupRect, "Value", initialValue, fontSize, new Vector2(0f, -10f),
            new Vector2(240f, 42f), Color.white, TextAnchor.MiddleCenter);
    }

    private static Text CreateText(RectTransform parent, string objectName, string content, int size,
        Vector2 position, Vector2 dimensions, Color color, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }
}
