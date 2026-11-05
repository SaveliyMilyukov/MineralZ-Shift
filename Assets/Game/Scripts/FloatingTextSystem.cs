using System.Collections.Generic;
using UnityEngine;

public class FloatingTextSystem : MonoBehaviour
{
    public static FloatingTextSystem Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private float floatSpeed = 0.8f;
    [SerializeField] private float lifetime = 1f;
    [SerializeField] private float mergeRadius = 1f;

    [Header("Visuals")]
    [SerializeField] private Font customFont;
    [SerializeField] private int fontSize = 32;
    [SerializeField] private float characterSize = 0.1f;

    [Header("Zoom Scaling")]
    [SerializeField] private float referenceZoom = 8f; // При каком размере камеры масштаб = 1
    [SerializeField] private float minScale = 0.5f;     // Минимальный масштаб (чтобы не был слишком мелким)
    [SerializeField] private float maxScale = 2.0f;     // Максимальный масштаб (при сильном отдалении)

    private class FloatingTextObj
    {
        public GameObject Obj;
        public TextMesh Text;
        public Vector3 StartPos;
        public float Timer;
        public int CurrentValue;
        public Color Color;
        public float MaxRise;
    }

    private List<FloatingTextObj> _activeTexts = new List<FloatingTextObj>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public static void ShowResourceGain(OreType oreType, int amount, Vector3 position, float maxRiseDistance = 0f)
    {
        if (Instance == null) return;
        Color c = GetColorForOre(oreType);
        string text = $"+{amount}";
        Instance.ShowText(text, amount, position, c, maxRiseDistance);
    }

    private void ShowText(string text, int amount, Vector3 pos, Color color, float maxRiseDistance)
    {
        foreach (var t in _activeTexts)
        {
            if (t.Color == color && Vector2.Distance(t.StartPos, pos) < mergeRadius)
            {
                t.CurrentValue += amount;
                t.Text.text = $"+{t.CurrentValue}";
                t.Timer = lifetime; 
                return;
            }
        }

        GameObject go = new GameObject("FloatText");
        go.transform.position = pos + new Vector3(Random.Range(-0.1f, 0.1f), 0.2f, 0f);
        
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.color = color;
        tm.fontSize = fontSize;
        tm.characterSize = characterSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        
        if (customFont != null) tm.font = customFont;
        else
        {
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (tm.font == null) tm.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;

        mr.sortingOrder = 100; 
        mr.sortingLayerName = "Default";

        _activeTexts.Add(new FloatingTextObj
        {
            Obj = go,
            Text = tm,
            StartPos = pos,
            Timer = lifetime,
            CurrentValue = amount,
            Color = color,
            MaxRise = maxRiseDistance
        });
    }

    void Update()
    {
        float targetScale = 1f;
        if (Camera.main != null && Camera.main.orthographic)
        {
            targetScale = Camera.main.orthographicSize / referenceZoom;
            targetScale = Mathf.Clamp(targetScale, minScale, maxScale);
        }

        for (int i = _activeTexts.Count - 1; i >= 0; i--)
        {
            var t = _activeTexts[i];
            t.Timer -= Time.deltaTime;
            
            t.Obj.transform.localScale = Vector3.one * targetScale;

            bool canMoveUp = t.MaxRise <= 0 || (t.Obj.transform.position.y < t.StartPos.y + t.MaxRise);
            
            if (canMoveUp)
            {
                float speedMod = t.Timer / lifetime;
                t.Obj.transform.position += Vector3.up * floatSpeed * speedMod * Time.deltaTime;
            }
            
            if (t.Timer <= 0f)
            {
                Destroy(t.Obj);
                _activeTexts.RemoveAt(i);
            }
            else if (t.Timer < 0.3f)
            {
                Color c = t.Text.color;
                c.a = t.Timer / 0.3f;
                t.Text.color = c;
            }
        }
    }

    private static Color GetColorForOre(OreType type)
    {
        switch (type)
        {
            case OreType.Lapis:     return new Color(0.2f, 0.4f, 1f);
            case OreType.Amethyst:  return new Color(0.9f, 0.4f, 0.9f);
            case OreType.Malachite: return new Color(0.2f, 1f, 0.3f);
            case OreType.Ruby:      return new Color(1f, 0.2f, 0.2f);
            case OreType.Sulfur:    return new Color(1f, 0.9f, 0.2f);
            case OreType.Calcite:   return new Color(1f, 0.6f, 0.1f);
            default: return Color.white;
        }
    }
}