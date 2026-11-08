using System;
using System.Collections.Generic;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class IncomeUI : MonoBehaviour
{
    [Serializable]
    public struct TagMapping
    {
        public OreType Type;
        public string Tag;
    }

    [Header("Settings")]
    [SerializeField] private Text incomeText;
    [SerializeField] private float slideDuration = 2f;
    [SerializeField] private float slideDistance = 100f;

    [Header("Positions (Anchored)")]
    [Tooltip("Откуда выезжает текст (например, 0, -200)")]
    [SerializeField] private Vector2 startPos = new Vector2(0, -200);
    [Tooltip("Где он остается на экране (например, 0, 100)")]
    [SerializeField] private Vector2 targetPos = new Vector2(0, 100);

    [Header("Tag Mappings")]
    [SerializeField] private List<TagMapping> tagMappings = new List<TagMapping>();

    private Dictionary<OreType, int> _startResources = new Dictionary<OreType, int>();
    private RectTransform _textRect;
    private Coroutine _animRoutine;

    void Start()
    {
        if (incomeText != null)
        {
            _textRect = incomeText.GetComponent<RectTransform>();
            incomeText.gameObject.SetActive(false);
        }

        if (GameTime.Instance != null)
        {
            // Записываем ресурсы в НАЧАЛЕ ночи (чтобы учесть постройки днем)
            GameTime.Instance.OnNightStarted += RecordResources;
            // Показываем доход в КОНЦЕ ночи
            GameTime.Instance.OnNightEnded += HandleNightEnded;
        }
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted -= RecordResources;
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
        }
    }

    private void RecordResources()
    {
        _startResources.Clear();
        if (PlayerResources.Instance == null) return;

        foreach (OreType type in Enum.GetValues(typeof(OreType)))
        {
            if (type == OreType.None) continue;
            _startResources[type] = PlayerResources.Instance.Get(type);
        }
    }

    private void HandleNightEnded()
    {
        // Небольшая задержка, чтобы все шахты успели начислить ресурсы
        Invoke(nameof(ShowIncome), 0.1f);
    }

    private void ShowIncome()
    {
        if (PlayerResources.Instance == null || incomeText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.Append("<b>Night Income:</b>\n");
        bool hasIncome = false;

        foreach (OreType type in Enum.GetValues(typeof(OreType)))
        {
            if (type == OreType.None) continue;
            
            int current = PlayerResources.Instance.Get(type);
            int start = _startResources.ContainsKey(type) ? _startResources[type] : 0;
            int diff = current - start;

            if (diff != 0) // Показываем и плюс, и минус (если потратили)
            {
                string tag = type.ToString().ToLower();
                foreach (var mapping in tagMappings)
                    if (mapping.Type == type) { tag = mapping.Tag; break; }

                string sign = diff > 0 ? "+" : "";
                sb.Append($"<{tag}>{sign}{diff} {type}</{tag}>  ");
                if (diff > 0) hasIncome = true;
            }
        }

        if (hasIncome)
        {
            string finalText = sb.ToString();
            if (TooltipSystem.Instance != null) finalText = TooltipSystem.Instance.ParseTags(finalText);

            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(AnimateText(finalText));
        }
    }

    private IEnumerator AnimateText(string text)
    {
        incomeText.text = text;
        incomeText.gameObject.SetActive(true);
        incomeText.color = new Color(incomeText.color.r, incomeText.color.g, incomeText.color.b, 1f); // Сброс альфы
        
        _textRect.anchoredPosition = startPos;
        
        // Выезд
        float t = 0;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            _textRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t / 0.5f);
            yield return null;
        }

        // Ожидание
        yield return new WaitForSecondsRealtime(slideDuration);

        // Затухание
        t = 0;
        Color c = incomeText.color;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            c.a = 1f - (t / 0.5f);
            incomeText.color = c;
            yield return null;
        }

        incomeText.gameObject.SetActive(false);
        _animRoutine = null;
    }
}