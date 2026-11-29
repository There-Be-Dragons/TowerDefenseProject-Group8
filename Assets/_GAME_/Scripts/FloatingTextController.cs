using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FloatingTextController : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private TextMeshProUGUI textPrefab;
    [SerializeField] private Color scrapColor;
    [SerializeField] private Color damageColor;
    [SerializeField] private Color towerColor;
    [SerializeField] private float gateDamageScale = 2f;
    [SerializeField] private bool showGateDamageMinusSign = true;
    [SerializeField] private float damageTickLength = 1.5f;
    [SerializeField] private float lifetime;
    [SerializeField] private float rise;

    private static FloatingTextController instance;
    private RectTransform canvasRect;
    private Camera worldCamera;
    private float nextDamageTick;
    private readonly Dictionary<Zombie, float> damageTotals = new Dictionary<Zombie, float>();
    private readonly List<Popup> active = new List<Popup>();
    private readonly Stack<TextMeshProUGUI> unusedLabels = new Stack<TextMeshProUGUI>();

    internal static FloatingTextController Instance
    {
        get
        {
            if (instance == null || !instance.isActiveAndEnabled) return null;
            return instance;
        }
    }

    private void Awake()
    {
        canvasRect = canvas.GetComponent<RectTransform>();
        worldCamera = Camera.main;
        instance = this;
    }

    internal void AddDamage(Zombie zombie, float damage)
    {
        float now = Time.time;
        ShowDamageTick(now);
        if (damageTotals.Count == 0) nextDamageTick = now + damageTickLength;

        damageTotals.TryGetValue(zombie, out float total);
        damageTotals[zombie] = total + damage;
    }

    internal void ShowDeathDamage(Zombie zombie, Vector3 position, float damage)
    {
        damageTotals.TryGetValue(zombie, out float total);
        damageTotals.Remove(zombie);
        ShowDamage(position, total + damage);
    }

    private void ShowDamageTick(float now)
    {
        if (damageTotals.Count == 0 || now < nextDamageTick) return;

        foreach (KeyValuePair<Zombie, float> entry in damageTotals)
        {
            if (entry.Key == null || !entry.Key.IsAlive) continue;
            ShowDamage(entry.Key.transform.position, entry.Value);
        }

        damageTotals.Clear();
    }

    private void ShowDamage(Vector3 position, float damage)
    {
        Show(position, $"{damage:0}", damageColor, 0.75f);
    }

    internal void ShowGateDamage(Vector3 position, float damage)
    {
        string prefix = showGateDamageMinusSign ? "-" : "";
        Show(position, $"{prefix}{damage:0}", damageColor, 0.75f, gateDamageScale);
    }

    internal void ShowScrap(Vector3 position, float scrap)
    {
        Show(position, $"+{scrap:0.##}", scrapColor, 2f);
    }

    internal void ShowTower(Vector3 position, string message)
    {
        Show(position, message, towerColor, 1f);
    }

    private void Show(Vector3 position, string message, Color color, float offsetScale, float scale = 1f)
    {
        Vector3 screenPoint = worldCamera.WorldToScreenPoint(position);
        if (screenPoint.z <= 0f || !worldCamera.pixelRect.Contains((Vector2)screenPoint)) return;

        TextMeshProUGUI label = unusedLabels.Count > 0 ? unusedLabels.Pop() : CreateLabel();
        RectTransform rect = label.rectTransform;
        rect.localScale = textPrefab.rectTransform.localScale * scale;
        label.text = message;
        label.color = color;
        label.transform.SetAsLastSibling();
        label.gameObject.SetActive(true);

        var popup = new Popup();
        popup.label = label;
        popup.position = position;
        popup.offset = label.fontSize * offsetScale * scale;
        popup.startedAt = Time.time;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 point);
        rect.anchoredPosition = point + Vector2.up * popup.offset;
        label.canvasRenderer.SetAlpha(1f);
        active.Add(popup);
    }

    private TextMeshProUGUI CreateLabel()
    {
        TextMeshProUGUI label = Instantiate(textPrefab, canvasRect, false);
        label.raycastTarget = false;
        label.rectTransform.anchorMin = canvasRect.pivot;
        label.rectTransform.anchorMax = canvasRect.pivot;
        return label;
    }

    private void LateUpdate()
    {
        float now = Time.time;
        ShowDamageTick(now);

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Popup popup = active[i];
            float progress = (now - popup.startedAt) / lifetime;
            if (progress >= 1f)
            {
                popup.label.gameObject.SetActive(false);
                unusedLabels.Push(popup.label);
                int last = active.Count - 1;
                active[i] = active[last];
                active.RemoveAt(last);
                continue;
            }

            Vector3 screenPoint = worldCamera.WorldToScreenPoint(popup.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 point);
            popup.label.rectTransform.anchoredPosition = point + Vector2.up * (popup.offset + rise * progress);
            popup.label.canvasRenderer.SetAlpha(screenPoint.z > 0f ? 1f - progress : 0f);
        }
    }

    private struct Popup
    {
        public TextMeshProUGUI label;
        public Vector3 position;
        public float offset;
        public float startedAt;
    }
}
