using UnityEngine;

public class PlayerFootsteps : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float stepInterval = 0.35f;
    [SerializeField] private float minVelocityToStep = 0.1f;

    [Header("Particles")]
    [SerializeField] private GameObject footprintParticlePrefab;
    [SerializeField] private Color dayDustColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
    [SerializeField] private Color nightDustColor = new Color(0.2f, 0.2f, 0.4f, 0.5f);

    private float _stepTimer;
    private Rigidbody2D _rb;
    private ParticleSystem _particle;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        
        if (footprintParticlePrefab != null)
        {
            GameObject go = Instantiate(footprintParticlePrefab, transform);
            _particle = go.GetComponent<ParticleSystem>();
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void Update()
    {
        if (_rb == null) return;

        // Игрок движется?
        if (_rb.velocity.sqrMagnitude > minVelocityToStep)
        {
            _stepTimer -= Time.deltaTime;
            
            if (_stepTimer <= 0f)
            {
                _stepTimer = stepInterval;
                TakeStep();
            }
        }
        else
        {
            // Сбрасываем таймер, чтобы при начале движения шаг произошел быстрее
            _stepTimer = Mathf.Min(_stepTimer, 0.1f); 
        }
    }

    private void TakeStep()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayFootstep();

        if (_particle != null)
        {
            // Красим пыль в цвет дня/ночи
            var main = _particle.main;
            if (GameTime.Instance != null && GameTime.Instance.CurrentPhase == GamePhase.Night)
                main.startColor = nightDustColor;
            else
                main.startColor = dayDustColor;

            _particle.Play();
        }
    }
}