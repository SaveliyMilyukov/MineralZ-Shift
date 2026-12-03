using System;
using System.Collections;
using System.Collections.Generic;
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

    [Header("Positions")]
    [SerializeField] private Vector2 startPos = new Vector2(0, -200);
    [SerializeField] private Vector2 targetPos = new Vector2(0, 100);

    [Header("Tag Mappings")]
    [SerializeField] private List<TagMapping> tagMappings = new List<TagMapping>();

    [Header("Labels (fallback if the translation key is missing)")]
    [SerializeField] private string _titleString = "Mines Income:";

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
            GameTime.Instance.OnNightEnded += HandleNightEnded;
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
    }

    private void HandleNightEnded()
    {
        Invoke(nameof(ShowIncome), 0.1f);
    }

    private void ShowIncome()
    {
        if (PlayerResources.Instance == null || incomeText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.Append("<b>").Append(Loc.T("income_title", _titleString)).Append("</b>\n");
        bool hasIncome = false;

        foreach (OreType type in Enum.GetValues(typeof(OreType)))
        {
            if (type == OreType.None) continue;

            // Mine income only
            int diff = PlayerResources.Instance.GetMineIncome(type);

            if (diff > 0)
            {
                string tag = type.ToString().ToLower();
                foreach (var mapping in tagMappings)
                    if (mapping.Type == type) { tag = mapping.Tag; break; }

                sb.Append($"<{tag}>+{diff} {Loc.Ore(type)}</{tag}>  ");
                hasIncome = true;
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
        incomeText.color = new Color(incomeText.color.r, incomeText.color.g, incomeText.color.b, 1f);

        _textRect.anchoredPosition = startPos;

        float t = 0;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            _textRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t / 0.5f);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(slideDuration);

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
