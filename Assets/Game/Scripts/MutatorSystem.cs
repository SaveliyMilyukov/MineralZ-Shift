using System;
using System.Collections.Generic;
using UnityEngine;

public enum MutatorKind
{
    Bloodlust, SpeedDemons, ThickHide, Overwhelm, Avenger, VenomFangs,
    ShortSighted, NullFields, PowerFailure, PolarityShift, Regeneration,
    HardenedRock, Sandstorm, Starvation, Greed, Blackout, Blitz,
    Colossus, Swarm, Fortified, Ghost, LifeSteal, ToxicSludge, Erosion, Warlord
}

[Serializable]
public class MutatorDef
{
    // Name first so it is immediately visible in the inspector list
    public string Name;
    public MutatorKind Kind;
    [TextArea(2, 4)] public string Description;
    [Tooltip("Primary mutator parameter (meaning depends on Kind)")]
    public float Value1 = 1f;
    [Tooltip("Secondary parameter (for two-parameter mutators)")]
    public float Value2 = 0f;
}

/// Aggregated modifiers of the active mutators.
/// Systems read these fields at the point of action - mutators never reach into other code.
public class MutatorMods
{
    public float EnemyDamageMult = 1f;
    public float EnemySpeedMult = 1f;
    public float EnemyHpMult = 1f;
    public float EnemyCountMult = 1f;
    public float EnemyScaleMult = 1f;
    public float EnemyHpRegenPctPerSec = 0f;
    public float EnemyDamageTakenMult = 1f;
    public float EnemyLifeStealFrac = 0f;
    public float BossHpMult = 1f;
    public float SpawnIntervalMult = 1f;
    public float MaxConcurrentMult = 1f;
    public float EnemyDeathExplosionRadius = 0f;
    public int EnemyDeathExplosionDamage = 0;
    public float PlayerSpeedMult = 1f;
    public float StaminaDrainMult = 1f;
    public float StaminaRegenMult = 1f;
    public float DigCooldownMult = 1f;
    public float CannonDamageMult = 1f;
    public float CannonEnergyCostMult = 1f;
    public float CannonRangeMult = 1f;
    public bool AurasDisabled = false;
    public float ShieldRegenMult = 1f;
    public float BuildingErosionDamagePerSec = 0f;
    public float GeneratorEnergyMult = 1f;
    public float BuildCostMult = 1f;
    public bool EnemiesIgnoreShields = false;
    public float NightDarknessAdd = 0f;

    public void Reset()
    {
        EnemyDamageMult = 1f;
        EnemySpeedMult = 1f;
        EnemyHpMult = 1f;
        EnemyCountMult = 1f;
        EnemyScaleMult = 1f;
        EnemyHpRegenPctPerSec = 0f;
        EnemyDamageTakenMult = 1f;
        EnemyLifeStealFrac = 0f;
        BossHpMult = 1f;
        SpawnIntervalMult = 1f;
        MaxConcurrentMult = 1f;
        EnemyDeathExplosionRadius = 0f;
        EnemyDeathExplosionDamage = 0;
        PlayerSpeedMult = 1f;
        StaminaDrainMult = 1f;
        StaminaRegenMult = 1f;
        DigCooldownMult = 1f;
        CannonDamageMult = 1f;
        CannonEnergyCostMult = 1f;
        CannonRangeMult = 1f;
        AurasDisabled = false;
        ShieldRegenMult = 1f;
        BuildingErosionDamagePerSec = 0f;
        GeneratorEnergyMult = 1f;
        BuildCostMult = 1f;
        EnemiesIgnoreShields = false;
        NightDarknessAdd = 0f;
    }

    public void Accumulate(MutatorDef def)
    {
        switch (def.Kind)
        {
            case MutatorKind.Bloodlust: EnemyDamageMult *= 1f + def.Value1; break;
            case MutatorKind.SpeedDemons: EnemySpeedMult *= 1f + def.Value1; break;
            case MutatorKind.ThickHide: EnemyHpMult *= 1f + def.Value1; break;
            case MutatorKind.Overwhelm: EnemyCountMult *= 1f + def.Value1; break;
            case MutatorKind.Avenger: break; // dynamic, calculated separately
            case MutatorKind.VenomFangs: EnemiesIgnoreShields = true; break;
            case MutatorKind.ShortSighted: CannonRangeMult *= Mathf.Max(0.1f, 1f - def.Value1); break;
            case MutatorKind.NullFields: AurasDisabled = true; break;
            case MutatorKind.PowerFailure: GeneratorEnergyMult *= def.Value1; break;
            case MutatorKind.PolarityShift: CannonEnergyCostMult *= def.Value1; break;
            case MutatorKind.Regeneration: EnemyHpRegenPctPerSec += def.Value1; break;
            case MutatorKind.HardenedRock: DigCooldownMult *= 1f + def.Value1; break;
            case MutatorKind.Sandstorm: PlayerSpeedMult *= Mathf.Max(0.1f, 1f - def.Value1); break;
            case MutatorKind.Starvation: StaminaDrainMult *= def.Value1; StaminaRegenMult *= def.Value2; break;
            case MutatorKind.Greed: BuildCostMult *= 1f + def.Value1; break;
            case MutatorKind.Blackout: NightDarknessAdd += def.Value1; break;
            case MutatorKind.Blitz: SpawnIntervalMult *= def.Value1; break;
            case MutatorKind.Colossus: EnemyScaleMult *= 1f + def.Value1; EnemyHpMult *= 1f + def.Value1; break;
            case MutatorKind.Swarm: EnemyCountMult *= 1f + def.Value1; EnemyHpMult *= Mathf.Max(0.1f, 1f - def.Value2); break;
            case MutatorKind.Fortified: EnemyDamageTakenMult *= Mathf.Max(0.1f, 1f - def.Value1); break;
            case MutatorKind.Ghost: EnemyDeathExplosionRadius = Mathf.Max(EnemyDeathExplosionRadius, def.Value1); EnemyDeathExplosionDamage = Mathf.Max(EnemyDeathExplosionDamage, Mathf.RoundToInt(def.Value2)); break;
            case MutatorKind.LifeSteal: EnemyLifeStealFrac += def.Value1; break;
            case MutatorKind.ToxicSludge: ShieldRegenMult *= def.Value1; break;
            case MutatorKind.Erosion: BuildingErosionDamagePerSec += def.Value1; break;
            case MutatorKind.Warlord: BossHpMult *= 1f + def.Value1; break;
        }
    }
}

public class MutatorSystem : MonoBehaviour
{
    public static MutatorSystem Instance { get; private set; }

    [Header("Definitions")]
    [Tooltip("All available mutators. Value1/Value2 are the effect parameters.")]
    [SerializeField] private List<MutatorDef> _allMutators = new List<MutatorDef>
    {
        new MutatorDef { Name = "Bloodlust", Kind = MutatorKind.Bloodlust, Description = "Enemy damage +30%", Value1 = 0.3f },
        new MutatorDef { Name = "Speed Demons", Kind = MutatorKind.SpeedDemons, Description = "Enemy speed +40%", Value1 = 0.4f },
        new MutatorDef { Name = "Thick Hide", Kind = MutatorKind.ThickHide, Description = "Enemy HP +50%", Value1 = 0.5f },
        new MutatorDef { Name = "Overwhelm", Kind = MutatorKind.Overwhelm, Description = "Enemies per wave +30%", Value1 = 0.3f },
        new MutatorDef { Name = "Avenger", Kind = MutatorKind.Avenger, Description = "Each killed enemy makes the rest 5% faster (max +100%)", Value1 = 0.05f, Value2 = 1f },
        new MutatorDef { Name = "Venom Fangs", Kind = MutatorKind.VenomFangs, Description = "Enemy attacks ignore building shields", Value1 = 1f },
        new MutatorDef { Name = "Short-Sighted", Kind = MutatorKind.ShortSighted, Description = "Cannon range -25%", Value1 = 0.25f },
        new MutatorDef { Name = "Null Fields", Kind = MutatorKind.NullFields, Description = "Auras are disabled for this night", Value1 = 1f },
        new MutatorDef { Name = "Power Failure", Kind = MutatorKind.PowerFailure, Description = "Generators produce half the energy", Value1 = 0.5f },
        new MutatorDef { Name = "Polarity Shift", Kind = MutatorKind.PolarityShift, Description = "Cannons spend twice the energy", Value1 = 2f },
        new MutatorDef { Name = "Regeneration", Kind = MutatorKind.Regeneration, Description = "Enemies heal 1% of max HP per second", Value1 = 0.01f },
        new MutatorDef { Name = "Hardened Rock", Kind = MutatorKind.HardenedRock, Description = "Digging is 25% slower", Value1 = 0.25f },
        new MutatorDef { Name = "Sandstorm", Kind = MutatorKind.Sandstorm, Description = "Player speed -30%", Value1 = 0.3f },
        new MutatorDef { Name = "Starvation", Kind = MutatorKind.Starvation, Description = "Stamina drains twice as fast and regenerates twice as slow", Value1 = 2f, Value2 = 0.5f },
        new MutatorDef { Name = "Greed", Kind = MutatorKind.Greed, Description = "Build and upgrade costs +25%", Value1 = 0.25f },
        new MutatorDef { Name = "Blackout", Kind = MutatorKind.Blackout, Description = "The night is darker than usual", Value1 = 0.3f },
        new MutatorDef { Name = "Blitz", Kind = MutatorKind.Blitz, Description = "Enemies spawn twice as fast", Value1 = 0.5f },
        new MutatorDef { Name = "Colossus", Kind = MutatorKind.Colossus, Description = "Enemies are 30% larger and 30% tougher", Value1 = 0.3f },
        new MutatorDef { Name = "Swarm", Kind = MutatorKind.Swarm, Description = "Enemies +50%, but each one is 40% weaker", Value1 = 0.5f, Value2 = 0.4f },
        new MutatorDef { Name = "Fortified", Kind = MutatorKind.Fortified, Description = "Enemies take 25% less damage", Value1 = 0.25f },
        new MutatorDef { Name = "Ghost Blast", Kind = MutatorKind.Ghost, Description = "Slain enemies explode, damaging nearby buildings", Value1 = 1.5f, Value2 = 10f },
        new MutatorDef { Name = "Life Steal", Kind = MutatorKind.LifeSteal, Description = "Enemies heal for 50% of damage dealt", Value1 = 0.5f },
        new MutatorDef { Name = "Toxic Sludge", Kind = MutatorKind.ToxicSludge, Description = "Building shield regeneration is 3x slower", Value1 = 0.3f },
        new MutatorDef { Name = "Erosion", Kind = MutatorKind.Erosion, Description = "Buildings lose 3 HP per second at night", Value1 = 3f },
        new MutatorDef { Name = "Warlord", Kind = MutatorKind.Warlord, Description = "Boss HP +100%", Value1 = 1f }
    };

    [Header("Selection")]
    [Tooltip("The night from which mutators start appearing")]
    [SerializeField] private int firstNightWithMutators = 2;
    [Tooltip("One more mutator is added every N nights")]
    [SerializeField] private int additionalMutatorEveryNights = 3;
    [SerializeField] private int maxMutatorsPerNight = 3;

    [Header("Ghost Explosion")]
    [Tooltip("Layer of buildings (or any IDamageable) hit by the explosion")]
    [SerializeField] private LayerMask _explosionMask;

    [Header("Avenger")]
    [SerializeField] private float _avengerStackPerKill = 0.05f;
    [SerializeField] private float _avengerMaxBonus = 1f;

    [Header("Erosion")]
    [SerializeField] private float _erosionTickSeconds = 1f;

    /// Current modifiers. While no mutators are active (or the system is missing) - neutral.
    public static MutatorMods Mods => Instance != null ? Instance._mods : _neutral;
    private static MutatorMods _neutral = new MutatorMods();

    public IReadOnlyList<MutatorDef> ActiveMutators => _active;
    public bool IsMutatedNight => _active.Count > 0;

    public event Action<List<MutatorDef>> OnMutatorsAnnounced; // dawn: announcement for the upcoming night
    public event Action OnMutatorsActivated;                  // night: mutators take effect
    public event Action OnMutatorsCleared;                    // dawn: mutators removed

    private readonly List<MutatorDef> _active = new List<MutatorDef>();
    private readonly List<MutatorDef> _announced = new List<MutatorDef>();
    private MutatorMods _mods = new MutatorMods();
    private float _avengerBonus;
    private float _erosionTimer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _mods.Reset();
    }

    void Start()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnDayStarted += HandleDayStarted;
            GameTime.Instance.OnNightStarted += HandleNightStarted;
            GameTime.Instance.OnNightEnded += HandleNightEnded;
        }
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnDayStarted -= HandleDayStarted;
            GameTime.Instance.OnNightStarted -= HandleNightStarted;
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
        }
        if (Instance == this) Instance = null;
    }

    private void HandleDayStarted()
    {
        _announced.Clear();

        if (GameTime.Instance == null) return;
        int nightToCome = GameTime.Instance.NightNumber + 1;
        if (nightToCome < firstNightWithMutators) return;

        int count = Mathf.Min(maxMutatorsPerNight, 1 + Mathf.Max(0, nightToCome - firstNightWithMutators) / additionalMutatorEveryNights);
        if (_allMutators.Count == 0) return;

        // Shuffled list of indices - take the first 'count' without repeats
        List<int> pool = new List<int>();
        for (int i = 0; i < _allMutators.Count; i++) pool.Add(i);
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
        }

        for (int i = 0; i < Mathf.Min(count, pool.Count); i++)
            _announced.Add(_allMutators[pool[i]]);

        OnMutatorsAnnounced?.Invoke(_announced);
    }

    private void HandleNightStarted()
    {
        _avengerBonus = 0f;
        _active.Clear();
        foreach (var def in _announced) _active.Add(def);
        RecalculateMods();
        OnMutatorsActivated?.Invoke();
    }

    private void HandleNightEnded()
    {
        if (_active.Count == 0) return;
        _active.Clear();
        _announced.Clear();
        RecalculateMods();
        OnMutatorsCleared?.Invoke();
    }

    private void RecalculateMods()
    {
        _mods.Reset();
        foreach (var def in _active)
            _mods.Accumulate(def);
        if (_avengerBonus > 0f)
            _mods.EnemySpeedMult *= 1f + _avengerBonus;
    }

    /// Called when an enemy dies (from EnemyGenerator.HandleEnemyDeath).
    /// Drives the Avenger and Ghost Blast effects.
    public static void NotifyEnemyKilled(GameObject dyingEnemy, Vector3 position)
    {
        if (Instance == null || !Instance.IsMutatedNight) return;

        if (Instance.HasActive(MutatorKind.Avenger))
        {
            Instance._avengerBonus = Mathf.Min(Instance._avengerMaxBonus, Instance._avengerBonus + Instance._avengerStackPerKill);
            Instance.RecalculateMods();
        }

        if (Instance.HasActive(MutatorKind.Ghost))
            ExplodeAt(dyingEnemy, position, Instance._mods.EnemyDeathExplosionRadius, Instance._mods.EnemyDeathExplosionDamage);
    }

    private bool HasActive(MutatorKind kind)
    {
        foreach (var def in _active)
            if (def.Kind == kind) return true;
        return false;
    }

    private static void ExplodeAt(GameObject excluded, Vector3 position, float radius, int damage)
    {
        if (radius <= 0f || damage <= 0) return;
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, radius, Instance._explosionMask);
        foreach (var col in hits)
        {
            if (excluded != null && col.attachedRigidbody != null && col.attachedRigidbody.gameObject == excluded) continue;
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive)
                target.TakeDamage(damage);
        }
    }

    void Update()
    {
        // Erosion: ticks only at night, only with the mutator active
        if (!IsMutatedNight || _mods.BuildingErosionDamagePerSec <= 0f) return;

        _erosionTimer += Time.deltaTime;
        if (_erosionTimer < _erosionTickSeconds) return;
        _erosionTimer -= _erosionTickSeconds;

        int dmg = Mathf.RoundToInt(_mods.BuildingErosionDamagePerSec * _erosionTickSeconds);
        if (dmg <= 0) return;
        if (BuildingManager.Instance == null) return;

        foreach (var b in BuildingManager.Instance.GetAllBuildings())
            if (b != null && b.IsAlive)
                b.TakeDamage(dmg);
    }

    /// Helper: scales a cost list by the Greed mutator.
    /// Use everywhere resources are spent on building/upgrading.
    public static List<ResourceCost> ApplyCostMult(List<ResourceCost> costs)
    {
        float mult = Instance != null ? Instance._mods.BuildCostMult : 1f;
        List<ResourceCost> result = new List<ResourceCost>(costs.Count);
        foreach (var c in costs)
        {
            ResourceCost scaled = new ResourceCost();
            scaled.Type = c.Type;
            scaled.Amount = Mathf.CeilToInt(c.Amount * mult);
            result.Add(scaled);
        }
        return result;
    }

    // === Debug (remove before the release build) ===
    public void DebugToggleRandom()
    {
        _active.Add(_allMutators[UnityEngine.Random.Range(0, _allMutators.Count)]);
        RecalculateMods();
        OnMutatorsActivated?.Invoke();
        Debug.Log($"[Debug] Forced mutator: {_active[_active.Count - 1].Name}. Active: {_active.Count}");
    }

    public void DebugClearAll()
    {
        _active.Clear();
        RecalculateMods();
        Debug.Log("[Debug] Mutators cleared.");
    }
}
