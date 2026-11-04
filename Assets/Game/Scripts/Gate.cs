using UnityEngine;

public class Gate : Building
{
    [Header("Gate Setup")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Collider2D gateCollider;
    [SerializeField] private Color closedColor = Color.white;
    [SerializeField] private Color openColor = new Color(1f, 1f, 1f, 0.4f);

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
        if (spriteRenderer != null)
            spriteRenderer.color = _isOpen ? openColor : closedColor;
        
        if (gateCollider != null)
            gateCollider.enabled = !_isOpen;
    }
}