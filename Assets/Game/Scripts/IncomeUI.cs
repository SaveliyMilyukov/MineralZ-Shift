using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class IncomeUI : MonoBehaviour
{
    [SerializeField] private Text incomeText;
    [SerializeField] private float slideDuration = 2f;
    [SerializeField] private float slideDistance = 100f;

    private Dictionary<OreType, int> _startResources = new Dictionary<OreType, int>();
    private RectTransform _textRect;
    private Vector2 _originalPos;
    private float _timer;

    void Start()
    {
        if (incomeText != null)
        {
            _textRect = incomeText.GetComponent<RectTransform>();
            _originalPos = _textRect.anchoredPosition;
            incomeText.gameObject.SetActive(false);
        }

        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnDayEnded += RecordResources;
            GameTime.Instance.OnNightEnded += ShowIncome;
        }
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnDayEnded -= RecordResources;
            GameTime.Instance.OnNightEnded -= ShowIncome;
        }
    }

    private void RecordResources()
    {
        _startResources.Clear();
        if (PlayerResources.Instance == null) return;

        foreach (OreType type in System.Enum.GetValues(typeof(OreType)))
        {
            if (type == OreType.None) continue;
            _startResources[type] = PlayerResources.Instance.Get(type);
        }
    }

    private void ShowIncome()
    {
        if (PlayerResources.Instance == null || incomeText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.Append("Night Income:\n");

        bool hasIncome = false;

        foreach (OreType type in System.Enum.GetValues(typeof(OreType)))
        {
            if (type == OreType.None) continue;
            
            int current = PlayerResources.Instance.Get(type);
            int start = _startResources.ContainsKey(type) ? _startResources[type] : 0;
            int diff = current - start;

            if (diff > 0)
            {
                // Поддержка цветных тегов из TooltipSystem
                string tag = type.ToString().ToLower();
                sb.Append($"+{diff} <{tag}>{type}</{tag}>  ");
                hasIncome = true;
            }
        }

        if (hasIncome)
        {
            // Парсим теги, если есть доступ к парсеру
            string finalText = sb.ToString();
            if (TooltipSystem.Instance != null)
                finalText = TooltipSystem.Instance.ParseTags(finalText); // Сделаем метод публичным в TooltipSystem

            incomeText.text = finalText;
            incomeText.gameObject.SetActive(true);
            _timer = 0f;
            _textRect.anchoredPosition = _originalPos;
        }
    }

    void Update()
    {
        if (incomeText == null || !incomeText.gameObject.activeSelf) return;

        _timer += Time.deltaTime;

        // Анимация выезда и исчезновения
        if (_timer < 0.5f)
        {
            _textRect.anchoredPosition = Vector2.Lerp(_originalPos + Vector2.down * slideDistance, _originalPos, _timer / 0.5f);
        }
        else if (_timer > slideDuration)
        {
            float fade = 1f - ((_timer - slideDuration) / 0.5f);
            Color c = incomeText.color;
            c.a = fade;
            incomeText.color = c;

            if (fade <= 0) incomeText.gameObject.SetActive(false);
        }
    }
}