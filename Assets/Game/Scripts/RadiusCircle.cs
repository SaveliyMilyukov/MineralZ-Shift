using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class RadiusCircle : MonoBehaviour
{
    [Header("Circle Line")]
    [SerializeField] private Color circleColor = new Color(1f, 1f, 1f, 0.3f);
    [SerializeField] private int segments = 50;
    [SerializeField] private float lineWidth = 0.05f;

    [Header("Filled Area (Optional)")]
    [Tooltip("Если задан спрайт круга, он будет масштабироваться вместо линий")]
    [SerializeField] private Sprite filledAreaSprite;
    [SerializeField] private Color fillColor = new Color(1f, 1f, 1f, 0.15f);

    private LineRenderer _lr;
    private SpriteRenderer _fillSr;

    void Awake()
    {
        _lr = GetComponent<LineRenderer>();
        _lr.material = new Material(Shader.Find("Sprites/Default"));
        _lr.startColor = circleColor;
        _lr.endColor = circleColor;
        _lr.widthMultiplier = lineWidth;
        _lr.useWorldSpace = true;
        _lr.positionCount = segments + 1;
        _lr.sortingOrder = 5; 

        if (filledAreaSprite != null)
        {
            GameObject fillObj = new GameObject("FillArea");
            fillObj.transform.SetParent(transform);
            fillObj.transform.localPosition = Vector3.zero;
            _fillSr = fillObj.AddComponent<SpriteRenderer>();
            _fillSr.sprite = filledAreaSprite;
            _fillSr.color = fillColor;
            _fillSr.sortingOrder = 4;
            _lr.enabled = false; // Отключаем линии, если есть заливка
        }

        Hide();
    }

    public void Show(float radius)
    {
        if (_fillSr != null)
        {
            _fillSr.gameObject.SetActive(true);
            _fillSr.transform.position = transform.position;
            _fillSr.transform.localScale = Vector3.one * (radius * 2f);
            return;
        }

        if (_lr == null) _lr = GetComponent<LineRenderer>();
        
        _lr.enabled = true;
        Vector3 center = transform.position;
        
        float angle = 0f;
        float angleStep = 360f / segments;

        for (int i = 0; i <= segments; i++)
        {
            float x = Mathf.Sin(Mathf.Deg2Rad * angle) * radius;
            float y = Mathf.Cos(Mathf.Deg2Rad * angle) * radius;
            _lr.SetPosition(i, center + new Vector3(x, y, 0f));
            angle += angleStep;
        }
    }

    public void Hide()
    {
        if (_fillSr != null) _fillSr.gameObject.SetActive(false);
        if (_lr != null) _lr.enabled = false;
    }

    public void SetAlpha(float alpha)
    {
        if (_fillSr != null)
        {
            Color c = _fillSr.color;
            c.a = alpha;
            _fillSr.color = c;
        }
        
        if (_lr != null)
        {
            Color c = _lr.startColor;
            c.a = alpha;
            _lr.startColor = c;
            _lr.endColor = c;
        }
    }
}