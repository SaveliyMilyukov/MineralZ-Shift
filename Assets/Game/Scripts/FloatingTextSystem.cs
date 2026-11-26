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

    [Header("Outline Settings")]
    [Tooltip("Количество слоев обводки (1-8). 4 слоя - оптимальный баланс красоты и производительности.")]
    [Range(1, 8)] [SerializeField] private int outlineLayers = 4;
    [Tooltip("Толщина обводки относительно размера символа.")]
    [SerializeField] private float outlineThicknessMultiplier = 0.15f;

    [System.Serializable]
    public struct OreColorData
    {
        public OreType Type;
        public Color MainColor;
        public Color OutlineColor;
    }

    [Header("Ore Colors & Outlines")]
    [SerializeField] private List<OreColorData> oreColors = new List<OreColorData>();

    [Header("Zoom Scaling")]
    [SerializeField] private float referenceZoom = 8f;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 2.0f;

    private GameObject _textPrefab;
    private List<FloatingTextObj> _activeTexts = new List<FloatingTextObj>();

    public class FloatingTextObj : MonoBehaviour, IPoolable
    {
        public TextMesh MainText;
        public TextMesh[] Outlines;
        public Vector3 StartPos;
        public float Timer;
        public int CurrentValue;
        public Color Color;
        public Color OutlineColor;
        public float MaxRise;

        public void OnSpawn() 
        { 
            Timer = 1f; 
            // Принудительно включаем рендерер на случай, если пул его отключал
            MainText.GetComponent<MeshRenderer>().enabled = true;
            foreach(var o in Outlines) o.GetComponent<MeshRenderer>().enabled = true;
        }
        
        public void OnDespawn() 
        { 
            MainText.text = ""; 
            foreach(var o in Outlines) o.text = "";
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        CreateTextPrefab();
    }

    private void CreateTextPrefab()
    {
        _textPrefab = new GameObject("FloatingTextPrefab");
        _textPrefab.SetActive(false);

        // Основной текст
        GameObject mainObj = new GameObject("MainText");
        mainObj.transform.SetParent(_textPrefab.transform);
        TextMesh tm = mainObj.AddComponent<TextMesh>();
        ConfigureTextMesh(tm);
        
        // Принудительно запрашиваем символы в атласе шрифта, чтобы не было задержек при первых спавнах
        if (tm.font != null)
            tm.font.RequestCharactersInTexture("0123456789+-", fontSize, FontStyle.Normal);

        // Обводка
        List<TextMesh> outlines = new List<TextMesh>();
        
        // Массив всех возможных направлений (8 штук)
        Vector3[] allDirs = new Vector3[] {
            new Vector3(1, 0, 0),   // Right
            new Vector3(-1, 0, 0),  // Left
            new Vector3(0, 1, 0),   // Up
            new Vector3(0, -1, 0),  // Down
            new Vector3(1, 1, 0),   // Up-Right
            new Vector3(-1, 1, 0),  // Up-Left
            new Vector3(1, -1, 0),  // Down-Right
            new Vector3(-1, -1, 0)  // Down-Left
        };

        float actualOffset = characterSize * outlineThicknessMultiplier;

        for (int i = 0; i < outlineLayers; i++)
        {
            GameObject outObj = new GameObject("Outline_" + i);
            outObj.transform.SetParent(_textPrefab.transform);
            outObj.transform.localPosition = allDirs[i] * actualOffset;
            
            TextMesh outTm = outObj.AddComponent<TextMesh>();
            ConfigureTextMesh(outTm);
            
            MeshRenderer mr = outObj.GetComponent<MeshRenderer>();
            mr.sortingOrder = 99;
            outlines.Add(outTm);
        }
        
        MeshRenderer mainMr = mainObj.GetComponent<MeshRenderer>();
        mainMr.sortingOrder = 100;

        FloatingTextObj obj = _textPrefab.AddComponent<FloatingTextObj>();
        obj.MainText = tm;
        obj.Outlines = outlines.ToArray();
    }

    private void ConfigureTextMesh(TextMesh tm)
    {
        tm.fontSize = fontSize;
        tm.characterSize = characterSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.font = customFont != null ? customFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        MeshRenderer mr = tm.GetComponent<MeshRenderer>();
        if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;
        mr.sortingLayerName = "Default";
    }

    public static void ShowResourceGain(OreType oreType, int amount, Vector3 position, float maxRiseDistance = 0f)
    {
        if (Instance == null) return;
        
        Color mainColor = Color.white;
        Color outColor = Color.black;

        foreach (var c in Instance.oreColors)
        {
            if (c.Type == oreType) { mainColor = c.MainColor; outColor = c.OutlineColor; break; }
        }

        string text = amount >= 0 ? $"+{amount}" : amount.ToString();
        Instance.ShowText(text, amount, position, mainColor, outColor, maxRiseDistance);
    }

    private void ShowText(string text, int amount, Vector3 pos, Color color, Color outlineColor, float maxRiseDistance)
    {
        _activeTexts.RemoveAll(item => item == null);

        foreach (var t in _activeTexts)
        {
            if (t.Color == color && Vector2.Distance(t.StartPos, pos) < mergeRadius)
            {
                t.CurrentValue += amount;
                t.MainText.text = t.CurrentValue >= 0 ? $"+{t.CurrentValue}" : t.CurrentValue.ToString();
                foreach(var o in t.Outlines) o.text = t.MainText.text;
                t.Timer = lifetime; 
                return;
            }
        }

        GameObject go = PoolManager.Instance.Spawn(_textPrefab, pos + new Vector3(Random.Range(-0.1f, 0.1f), 0.2f, 0f), Quaternion.identity);
        FloatingTextObj obj = go.GetComponent<FloatingTextObj>();
        
        obj.MainText.text = text;
        obj.MainText.color = color;
        
        foreach(var o in obj.Outlines)
        {
            o.text = text;
            o.color = outlineColor;
        }

        obj.StartPos = pos;
        obj.Timer = lifetime;
        obj.CurrentValue = amount;
        obj.Color = color;
        obj.OutlineColor = outlineColor;
        obj.MaxRise = maxRiseDistance;

        _activeTexts.Add(obj);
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
            if (t == null) { _activeTexts.RemoveAt(i); continue; }

            t.Timer -= Time.deltaTime;
            t.transform.localScale = Vector3.one * targetScale;

            bool canMoveUp = t.MaxRise <= 0 || (t.transform.position.y < t.StartPos.y + t.MaxRise);
            if (canMoveUp)
            {
                float speedMod = t.Timer / lifetime;
                t.transform.position += Vector3.up * floatSpeed * speedMod * Time.deltaTime;
            }
            
            if (t.Timer <= 0f)
            {
                if (PoolManager.Instance != null) PoolManager.Instance.Despawn(t.gameObject);
                _activeTexts.RemoveAt(i);
            }
            else if (t.Timer < 0.3f)
            {
                float alpha = t.Timer / 0.3f;
                
                Color c = t.Color; c.a = alpha; t.MainText.color = c;
                Color oc = t.OutlineColor; oc.a = alpha;
                foreach(var o in t.Outlines) o.color = oc;
            }
        }
    }
}