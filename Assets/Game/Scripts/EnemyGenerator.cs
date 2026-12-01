using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyGenerator : MonoBehaviour
{
    public static EnemyGenerator Instance { get; private set; }

    [Serializable]
    public class WaveEntry
    {
        public GameObject EnemyPrefab;
        public int Count;
        public bool IsBoss;
    }

    [Serializable]
    public class Wave
    {
        public string Name = "New Wave";
        public List<WaveEntry> Entries = new List<WaveEntry>();
    }

    [Header("Spawn Points Setup")]
    [SerializeField] private GameObject spawnPointPrefab;
    [SerializeField] private int spawnPointsToCreate = 3;
    [SerializeField] private int edgePadding = 2;
    [SerializeField] private float minDistanceFromBase = 8f;

    [Header("Tunnel Settings")]
    [SerializeField] private int minTunnelWidth = 1;
    [SerializeField] private int maxTunnelWidth = 2;

    [Header("Limits")]
    [Tooltip("Base limit of simultaneous enemies. Spawning pauses while the limit is exceeded.")]
    [SerializeField] private int maxConcurrentEnemies = 25;

    [Header("Wave Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float spawnInterval = 0.3f;
    [SerializeField] private List<Wave> waves = new List<Wave>();

    [Header("HP Scaling")]
    [Tooltip("Enemy HP growth per night (0.15 = +15% per night)")]
    [SerializeField] private float hpGrowthPerWavePercent = 0.15f;
    [Tooltip("Additional flat growth per night as a fraction (0.05 = +5% per night)")]
    [SerializeField] private float hpGrowthPerWaveFlat = 0f;

    /// HP multiplier for enemies of the current wave (night scaling x mutators).
    /// Enemies read it in Initialize at spawn time.
    public static float CurrentHpMultiplier { get; private set; } = 1f;

    private readonly List<Enemy> _aliveEnemies = new List<Enemy>();
    private readonly List<EnemySpawnPoint> _activeSpawnPoints = new List<EnemySpawnPoint>();
    private Coroutine _spawnRoutine;

    public Transform Target { get => target; set => target = value; }
    public IReadOnlyList<Enemy> AliveEnemies => _aliveEnemies;
    public int AliveCount => _aliveEnemies.Count;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (MapManager.Instance != null && spawnPointPrefab != null)
        {
            GenerateSpawnPoints();
        }
    }

    private void GenerateSpawnPoints()
    {
        int width = MapManager.Instance.Width;
        int height = MapManager.Instance.Height;
        Vector2Int targetCell = new Vector2Int(width / 2, height / 2);

        int created = 0;
        int attempts = 0;

        while (created < spawnPointsToCreate && attempts < 300)
        {
            attempts++;
            int rx = UnityEngine.Random.Range(edgePadding, width - edgePadding);
            int ry = UnityEngine.Random.Range(edgePadding, height - edgePadding);
            Vector2Int cell = new Vector2Int(rx, ry);

            TileData tile = MapManager.Instance.GetTile(cell);
            if (tile.MaxHealth == int.MaxValue) continue;

            if (Vector2.Distance(cell, targetCell) < minDistanceFromBase) continue;

            Vector3 worldPos = MapManager.Instance.GridToWorld(cell);
            bool tooClose = false;
            foreach (var sp in _activeSpawnPoints)
            {
                if (Vector2.Distance(sp.transform.position, worldPos) < 4f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            int chosenWidth = UnityEngine.Random.Range(minTunnelWidth, maxTunnelWidth + 1);
            MapManager.Instance.CarveTunnel(cell, targetCell, chosenWidth);

            GameObject go = Instantiate(spawnPointPrefab, worldPos, Quaternion.identity, transform);
            EnemySpawnPoint point = go.GetComponent<EnemySpawnPoint>();
            if (point != null)
            {
                _activeSpawnPoints.Add(point);
                created++;
            }
        }

        Debug.Log($"[EnemyGenerator] Created {created} spawn points with tunnels.");
    }

    public void SpawnWave(int waveIndex)
    {
        if (waves == null || waves.Count == 0) return;
        Wave wave = waves[Mathf.Clamp(waveIndex - 1, 0, waves.Count - 1)];

        // HP scaling by night number x mutators
        float waveScale = 1f + Mathf.Max(0, waveIndex - 1) * hpGrowthPerWavePercent + Mathf.Max(0, waveIndex - 1) * hpGrowthPerWaveFlat;
        CurrentHpMultiplier = Mathf.Max(0.1f, waveScale * MutatorSystem.Mods.EnemyHpMult);

        if (target == null) target = FindFirstObjectByType<PlayerCharacter>()?.transform;

        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
        _spawnRoutine = StartCoroutine(SpawnWaveRoutine(wave));
    }

    private IEnumerator SpawnWaveRoutine(Wave wave)
    {
        Debug.Log($"[EnemyGenerator] Spawning Wave: {wave.Name}");

        float interval = spawnInterval * MutatorSystem.Mods.SpawnIntervalMult;
        int concurrentLimit = Mathf.Max(1, Mathf.RoundToInt(maxConcurrentEnemies * MutatorSystem.Mods.MaxConcurrentMult));

        foreach (var entry in wave.Entries)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(entry.Count * MutatorSystem.Mods.EnemyCountMult));
            for (int i = 0; i < count; i++)
            {
                if (!entry.IsBoss)
                {
                    while (_aliveEnemies.Count >= concurrentLimit)
                    {
                        yield return new WaitForSeconds(0.5f);
                    }
                }

                SpawnSingleEnemy(entry.EnemyPrefab, entry.IsBoss);
                yield return new WaitForSeconds(interval);
            }
        }
    }

    private void SpawnSingleEnemy(GameObject prefab, bool isBoss)
    {
        if (prefab == null) return;
        Vector3 spawnPos = Vector3.zero;

        if (_activeSpawnPoints.Count > 0)
            spawnPos = _activeSpawnPoints[UnityEngine.Random.Range(0, _activeSpawnPoints.Count)].transform.position;

        GameObject go = PoolManager.Instance.Spawn(prefab, spawnPos, Quaternion.identity);
        go.transform.SetParent(transform);

        // "Colossus" mutator: scale. Assumes enemy prefab base scale is (1,1,1) -
        // if not, put the prefab's base scale here.
        float scaleMult = MutatorSystem.Mods.EnemyScaleMult;
        go.transform.localScale = Vector3.one * scaleMult;

        Enemy enemy = go.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.Initialize(target);
            enemy.OnDeath += HandleEnemyDeath;
            _aliveEnemies.Add(enemy);

            if (isBoss && BossHealthUI.Instance != null)
                BossHealthUI.Instance.ShowBoss(enemy);
        }
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        enemy.OnDeath -= HandleEnemyDeath;
        _aliveEnemies.Remove(enemy);

        // Mutators: "Avenger" speed stacks and "Ghost" death explosions
        if (enemy != null)
            MutatorSystem.NotifyEnemyKilled(enemy.gameObject, enemy.transform.position);
    }

    public void ClearAll()
    {
        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
        for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
        {
            // Bosses do not vanish at dawn
            if (_aliveEnemies[i] != null && !(_aliveEnemies[i] is Boss))
            {
                PoolManager.Instance.Despawn(_aliveEnemies[i].gameObject);
                _aliveEnemies.RemoveAt(i);
            }
        }
    }
}
