using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class OrePickup : MonoBehaviour, IPoolable
{
    [Header("Data")]
    [SerializeField] private OreType oreType = OreType.Lapis;
    [SerializeField] private int amount = 1;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteRenderer glowRenderer; 
    [SerializeField] private ParticleSystem trailParticle;
    [SerializeField, Range(0f, 1f)] private float trailLightenAmount = 0.4f; 
    [SerializeField] private float glowAlpha = 0.5f;

    [Header("Tint")]
    [SerializeField] private bool tintByOre = true;
    [SerializeField] private Color lapisColor = new Color(0.20f, 0.40f, 1.00f);
    [SerializeField] private Color amethystColor = new Color(0.90f, 0.40f, 0.90f);
    [SerializeField] private Color malachiteColor = new Color(0.20f, 1.00f, 0.30f);
    [SerializeField] private Color rubyColor = new Color(1.00f, 0.20f, 0.20f);
    [SerializeField] private Color sulfurColor = new Color(1.00f, 0.90f, 0.20f);
    [SerializeField] private Color calciteColor = new Color(1.00f, 0.60f, 0.10f);

    [Header("Magnet")]
    [SerializeField] private float magnetRange = 2.5f;
    [SerializeField] private float magnetSpeed = 8f;
    [SerializeField] private float pickupRange = 0.4f;

    [Header("Arc Movement")]
    [SerializeField] private float arcStrength = 1.5f;
    [SerializeField] private float spinSpeed = 360f;

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 30f;
    [SerializeField] private float blinkTime = 5f;

    private Rigidbody2D _rb;
    private Collider2D _col;
    private Transform _player;
    private Transform _spriteTransform;
    private Color _baseColor;
    private float _timer;
    private bool _collected;
    private bool _magnetizing;
    private float _spinSign = 1f;
    private float _actualMagnetRange;
    private bool _isInventoryFull;

    public OreType OreType => oreType;
    public int Amount => amount;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.gravityScale = 0f;

        _col = GetComponent<CircleCollider2D>();
        _col.isTrigger = true;
        ((CircleCollider2D)_col).radius = pickupRange;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) _spriteTransform = spriteRenderer.transform;

        if (glowRenderer == null)
        {
            Transform glowChild = transform.Find("Glow");
            if (glowChild != null) glowRenderer = glowChild.GetComponent<SpriteRenderer>();
        }

        if (trailParticle == null) trailParticle = GetComponentInChildren<ParticleSystem>();

        if (spriteRenderer != null) _baseColor = spriteRenderer.color;

        ApplyTint();
    }

    public void Setup(OreType type, int count, float magnetMultiplier = 1f)
    {
        oreType = type;
        amount = Mathf.Max(1, count);
        _actualMagnetRange = magnetRange * magnetMultiplier;
        ApplyTint();
    }

    public void OnSpawn()
    {
        _timer = 0f;
        _collected = false;
        _magnetizing = false;
        _isInventoryFull = false;
        _rb.position = transform.position;
        
        if (_col != null) _col.enabled = true;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        
        ApplyTint(); 

        if (trailParticle != null)
        {
            trailParticle.Clear();
            trailParticle.Play();
        }

        _player = PlayerResources.Instance != null ? PlayerResources.Instance.transform : null;
        if (_player == null)
        {
            PlayerCharacter p = FindFirstObjectByType<PlayerCharacter>();
            if (p != null) _player = p.transform;
        }
    }

    public void OnDespawn()
    {
        if (trailParticle != null)
        {
            trailParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void ApplyTint()
    {
        if (!tintByOre) return;

        Color oreColor = GetColorForOre(oreType);
        
        if (spriteRenderer != null)
        {
            spriteRenderer.color = oreColor;
            _baseColor = oreColor;
        }

        if (glowRenderer != null)
        {
            glowRenderer.enabled = true;
            Color glowColor = oreColor;
            glowColor.a = glowAlpha; 
            glowRenderer.color = glowColor;
        }

        if (trailParticle != null)
        {
            var mainModule = trailParticle.main;
            Color trailColor = Color.Lerp(oreColor, Color.white, trailLightenAmount);
            mainModule.startColor = trailColor;
        }
    }

    private Color GetColorForOre(OreType type)
    {
        switch (type)
        {
            case OreType.Lapis:     return lapisColor;
            case OreType.Amethyst:  return amethystColor;
            case OreType.Malachite: return malachiteColor;
            case OreType.Ruby:      return rubyColor;
            case OreType.Sulfur:    return sulfurColor;
            case OreType.Calcite:   return calciteColor;
            default:                return _baseColor;
        }
    }

    void Update()
    {
        if (_collected) return; 

        _timer += Time.deltaTime;

        // ПРОВЕРКА ЛИМИТА РЕСУРСОВ
        if (PlayerResources.Instance != null)
        {
            _isInventoryFull = PlayerResources.Instance.Get(oreType) >= PlayerResources.Instance.GetMax(oreType);
        }

        // Если есть место, и игрок рядом — магнитим
        if (!_isInventoryFull && _player != null)
        {
            UpdateMagnet();
        }

        if (_timer >= lifetime)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else if (_timer >= lifetime - blinkTime)
        {
            Blink();
        }
    }

    private void UpdateMagnet()
    {
        Vector2 toPlayer = (Vector2)_player.position - _rb.position;
        float dist = toPlayer.magnitude;

        if (dist < pickupRange)
        {
            StartCoroutine(CollectRoutine());
            return;
        }

        if (dist >= _actualMagnetRange) return;

        if (!_magnetizing)
        {
            _magnetizing = true;
            _spinSign = Random.value > 0.5f ? 1f : -1f;
        }

        Vector2 direct = toPlayer / dist;
        Vector2 perpendicular = new Vector2(-direct.y, direct.x) * _spinSign;

        float arcFactor = Mathf.Clamp01(dist / _actualMagnetRange) * arcStrength;
        Vector2 moveDir = (direct + perpendicular * arcFactor).normalized;

        _rb.position += moveDir * magnetSpeed * Time.deltaTime;

        if (_spriteTransform != null && spinSpeed > 0f)
            _spriteTransform.Rotate(0f, 0f, spinSpeed * _spinSign * Time.deltaTime);
    }

    private void Blink()
    {
        if (spriteRenderer == null) return;
        float t = (lifetime - _timer) / blinkTime;
        float alpha = Mathf.PingPong(t * 4f, 1f);
        Color c = _baseColor;
        c.a = Mathf.Lerp(0.2f, 1f, alpha);
        spriteRenderer.color = c;
    }

    private IEnumerator CollectRoutine()
    {
        // Финальная проверка, чтобы не подобрать предмет, если лимит заполнился пока он летел
        if (PlayerResources.Instance == null) yield break;
        if (PlayerResources.Instance.Get(oreType) >= PlayerResources.Instance.GetMax(oreType)) yield break;

        _collected = true;

        PlayerResources.Instance.Add(oreType, amount);
        
        if (FloatingTextSystem.Instance != null)
            FloatingTextSystem.ShowResourceGain(oreType, amount, transform.position);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPickup();

        if (_col != null) _col.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;

        if (trailParticle != null)
            trailParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        float duration = 0.3f;
        float elapsed = 0f;
        Color startGlowColor = glowRenderer != null ? glowRenderer.color : Color.clear;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (glowRenderer != null)
            {
                Color c = startGlowColor;
                c.a = Mathf.Lerp(startGlowColor.a, 0f, elapsed / duration);
                glowRenderer.color = c;
            }
            yield return null;
        }

        if (glowRenderer != null) glowRenderer.enabled = false;

        yield return new WaitForSeconds(0.4f);

        PoolManager.Instance.Despawn(gameObject);
    }
}