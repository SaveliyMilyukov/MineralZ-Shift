using UnityEngine;

public class Gate : Building
{
    [Header("Gate Setup")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Collider2D gateCollider;
    
    [Header("Sprites")]
    [Tooltip("Спрайт, который отображается, когда ворота закрыты.")]
    [SerializeField] private Sprite closedSprite;
    [Tooltip("Спрайт, который отображается, когда ворота открыты.")]
    [SerializeField] private Sprite openedSprite;

    private bool _isOpen;
    public bool IsOpen => _isOpen;
    
    public override bool IsBlockingPath => !_isOpen;

    protected override void Awake()
    {
        base.Awake();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (gateCollider == null) gateCollider = GetComponent<Collider2D>();
    }

    public override void OnPlaced()
    {
        base.OnPlaced();
        UpdateVisuals();
    }

    public void Toggle()
    {
        _isOpen = !_isOpen;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        // Меняем спрайт
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = _isOpen ? openedSprite : closedSprite;
        }
        
        // Включаем/выключаем коллайдер (чтобы враги проходили сквозь открытые ворота)
        if (gateCollider != null)
        {
            gateCollider.enabled = !_isOpen;
        }
    }
}