using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [System.Serializable]
    public struct SoundData
    {
        public AudioClip Clip;
        [Range(0f, 1f)] public float VolumeMultiplier;
    }

    [Header("Pitch Variation")]
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;

    [Header("Gameplay Sounds")]
    [SerializeField] private SoundData[] digSounds;
    [SerializeField] private SoundData[] blockBreakSounds;
    [SerializeField] private SoundData[] shootSounds;
    [SerializeField] private SoundData[] enemyDeathSounds;
    [SerializeField] private SoundData[] pickupSounds;
    [SerializeField] private SoundData[] footstepSounds; // НОВОЕ

    [Header("UI Sounds")]
    [SerializeField] private SoundData[] uiHoverSounds;
    [SerializeField] private SoundData[] uiClickSounds;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceLoop;
    [Range(0f, 1f)] [SerializeField] private float ambienceVolume = 0.3f;

    [Header("Global Volume Settings")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float uiVolume = 0.8f;

    private AudioSource[] _sourcePool;
    private int _currentSourceIndex = 0;
    private AudioSource _ambienceSource;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _sourcePool = new AudioSource[15]; // Увеличили пул, так как шагов много
        for (int i = 0; i < _sourcePool.Length; i++)
        {
            _sourcePool[i] = gameObject.AddComponent<AudioSource>();
            _sourcePool[i].playOnAwake = false;
            _sourcePool[i].spatialBlend = 0f; 
        }

        if (ambienceLoop != null)
        {
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.clip = ambienceLoop;
            _ambienceSource.loop = true;
            _ambienceSource.volume = ambienceVolume;
            _ambienceSource.Play();
        }
    }

    private AudioSource GetSource()
    {
        AudioSource source = _sourcePool[_currentSourceIndex];
        _currentSourceIndex = (_currentSourceIndex + 1) % _sourcePool.Length;
        return source;
    }

    private void PlayRandom(SoundData[] sounds, float globalVolume, float pitchMult = 1f)
    {
        if (sounds == null || sounds.Length == 0) return;
        
        SoundData data = sounds[Random.Range(0, sounds.Length)];
        if (data.Clip == null) return;

        AudioSource source = GetSource();
        source.pitch = Random.Range(minPitch, maxPitch) * pitchMult;
        
        float finalVolume = globalVolume * data.VolumeMultiplier;
        source.PlayOneShot(data.Clip, finalVolume);
    }

    public void PlayDig() => PlayRandom(digSounds, sfxVolume);
    public void PlayBlockBreak() => PlayRandom(blockBreakSounds, sfxVolume);
    public void PlayShoot() => PlayRandom(shootSounds, sfxVolume);
    public void PlayEnemyDeath() => PlayRandom(enemyDeathSounds, sfxVolume);
    public void PlayPickup() => PlayRandom(pickupSounds, sfxVolume, 1.2f);
    public void PlayFootstep() => PlayRandom(footstepSounds, sfxVolume * 0.6f); // Шаги чуть тише
    public void PlayUIHover() => PlayRandom(uiHoverSounds, uiVolume);
    public void PlayUIClick() => PlayRandom(uiClickSounds, uiVolume);
}