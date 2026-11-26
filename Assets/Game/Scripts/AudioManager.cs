using UnityEngine;
using System.IO;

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
    [SerializeField] private SoundData[] enemyAttackSounds; // НОВОЕ
    [SerializeField] private SoundData[] enemyDeathSounds;
    [SerializeField] private SoundData[] pickupSounds;
    [SerializeField] private SoundData[] footstepSounds;

    [Header("UI Sounds")]
    [SerializeField] private SoundData[] uiHoverSounds;
    [SerializeField] private SoundData[] uiClickSounds;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceLoop;

    [Header("Volume Settings")]
    public float masterVolume = 1f;
    public float musicVolume = 0.5f;
    public float sfxVolume = 1f;

    private AudioSource[] _sourcePool;
    private int _currentSourceIndex = 0;
    private AudioSource _ambienceSource;

    // --- АВТОСПАВН ---
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
        {
            // Пытаемся загрузить префаб из папки Resources
            GameObject prefab = Resources.Load<GameObject>("AudioManager");
            if (prefab != null)
            {
                Instantiate(prefab);
            }
            else
            {
                Debug.LogWarning("AudioManager prefab not found in Resources folder! Please create one and put it in Assets/Resources/AudioManager.prefab");
            }
        }
    }
    // ------------------

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSettings();

        _sourcePool = new AudioSource[20]; // Увеличили пул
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
            _ambienceSource.volume = musicVolume * masterVolume;
            _ambienceSource.Play();
        }
    }

    private AudioSource GetSource()
    {
        AudioSource source = _sourcePool[_currentSourceIndex];
        _currentSourceIndex = (_currentSourceIndex + 1) % _sourcePool.Length;
        return source;
    }

    private void PlayRandom(SoundData[] sounds, float categoryVolume, float pitchMult = 1f)
    {
        if (sounds == null || sounds.Length == 0) return;
        
        SoundData data = sounds[Random.Range(0, sounds.Length)];
        if (data.Clip == null) return;

        AudioSource source = GetSource();
        source.pitch = Random.Range(minPitch, maxPitch) * pitchMult;
        
        float finalVolume = masterVolume * categoryVolume * data.VolumeMultiplier;
        source.PlayOneShot(data.Clip, finalVolume);
    }

    public void PlayDig() => PlayRandom(digSounds, sfxVolume);
    public void PlayBlockBreak() => PlayRandom(blockBreakSounds, sfxVolume);
    public void PlayShoot() => PlayRandom(shootSounds, sfxVolume);
    public void PlayEnemyAttack() => PlayRandom(enemyAttackSounds, sfxVolume);
    public void PlayEnemyDeath() => PlayRandom(enemyDeathSounds, sfxVolume);
    public void PlayPickup() => PlayRandom(pickupSounds, sfxVolume, 1.2f);
    public void PlayFootstep() => PlayRandom(footstepSounds, sfxVolume * 0.6f); 
    
    public void PlayUIHover() => PlayRandom(uiHoverSounds, sfxVolume);
    public void PlayUIClick() => PlayRandom(uiClickSounds, sfxVolume);

    public void LoadSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.5f);
        sfxVolume = PlayerPrefs.GetFloat("SfxVolume", 1f);
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("SfxVolume", sfxVolume);
        PlayerPrefs.Save();

        if (_ambienceSource != null)
            _ambienceSource.volume = musicVolume * masterVolume;
    }
}