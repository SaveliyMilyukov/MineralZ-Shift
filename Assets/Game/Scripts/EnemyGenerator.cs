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
    [Tooltip("Максимальное количество врагов на карте одновременно. Спавн приостановится, если лимит превышен.")]
    [SerializeField] private int maxConcurrentEnemies = 25;

    [Header("Wave Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float spawnInterval = 0.3f;
    [SerializeField] private List<Wave> waves = new List<Wave>();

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
        
        if (target == null) target = FindFirstObjectByType<PlayerCharacter>()?.transform;

        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
        _spawnRoutine = StartCoroutine(SpawnWaveRoutine(wave));
    }

    private IEnumerator SpawnWaveRoutine(Wave wave)
    {
        Debug.Log($"[EnemyGenerator] Spawning Wave: {wave.Name}");
        
        foreach (var entry in wave.Entries)
        {
            for (int i = 0; i < entry.Count; i++)
            {
                // Ожидание, если превышен лимит врагов на карте (кроме боссов)
                if (!entry.IsBoss)
                {
                    while (_aliveEnemies.Count >= maxConcurrentEnemies)
                    {
                        // Ждем полсекунды и проверяем снова
                        yield return new WaitForSeconds(0.5f); 
                    }
                }

                SpawnSingleEnemy(entry.EnemyPrefab, entry.IsBoss);
                yield return new WaitForSeconds(spawnInterval);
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
    }

    public void ClearAll()
    {
        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
        for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
        {
            if (_aliveEnemies[i] != null) 
                PoolManager.Instance.Despawn(_aliveEnemies[i].gameObject);
        }
        _aliveEnemies.Clear();
    }
}