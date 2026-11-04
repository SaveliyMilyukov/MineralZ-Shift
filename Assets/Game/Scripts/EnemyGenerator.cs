using System;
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
    }

    [Serializable]
    public class Wave
    {
        public string Name = "New Wave";
        public List<WaveEntry> Entries = new List<WaveEntry>();
    }

    [Header("Spawn Points Setup")]
    [Tooltip("Префаб точки спавна. Будет создан автоматически на пустых клетках сверху.")]
    [SerializeField] private GameObject spawnPointPrefab;
    [SerializeField] private int spawnPointsToCreate = 3;
    [SerializeField] private int edgePadding = 2;

    [Header("Wave Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private List<Wave> waves = new List<Wave>();

    private readonly List<Enemy> _aliveEnemies = new List<Enemy>();
    private readonly List<EnemySpawnPoint> _activeSpawnPoints = new List<EnemySpawnPoint>();

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public IReadOnlyList<Enemy> AliveEnemies => _aliveEnemies;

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

        // Центр базы (цель, к которой будут рыть туннели)
        Vector2Int targetCell = new Vector2Int(width / 2, height / 2);

        int minY = Mathf.FloorToInt(height * 0.7f);
        int maxY = height - edgePadding;

        int created = 0;
        int attempts = 0;

        while (created < spawnPointsToCreate && attempts < 200)
        {
            attempts++;
            int rx = UnityEngine.Random.Range(edgePadding, width - edgePadding);
            int ry = UnityEngine.Random.Range(minY, maxY);
            Vector2Int cell = new Vector2Int(rx, ry);

            // 1. Проверяем, что клетка пустая
            if (!MapManager.Instance.IsWalkable(cell)) continue;

            // 2. Проверяем, что точка не слишком близко к другой
            Vector3 worldPos = MapManager.Instance.GridToWorld(cell);
            bool tooClose = false;
            foreach (var sp in _activeSpawnPoints)
            {
                if (Vector2.Distance(sp.transform.position, worldPos) < 3f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            // 3. ПРОРУБАЕМ ТУННЕЛЬ от точки спавна к центру карты
            MapManager.Instance.CarveTunnel(cell, targetCell);

            // 4. Создаем точку спавна
            GameObject go = Instantiate(spawnPointPrefab, worldPos, Quaternion.identity, transform);
            EnemySpawnPoint point = go.GetComponent<EnemySpawnPoint>();
            if (point != null)
            {
                _activeSpawnPoints.Add(point);
                created++;
            }
        }

        Debug.Log($"[EnemyGenerator] Created {created} spawn points with carved tunnels.");
    }

    public void SpawnWave(int waveIndex)
    {
        if (waves == null || waves.Count == 0) return;

        Wave wave = waves[Mathf.Clamp(waveIndex - 1, 0, waves.Count - 1)];

        if (target == null)
        {
            PlayerCharacter p = FindFirstObjectByType<PlayerCharacter>();
            if (p != null) target = p.transform;
        }

        Debug.Log($"[EnemyGenerator] Spawning Wave: {wave.Name}");

        foreach (var entry in wave.Entries)
        {
            for (int i = 0; i < entry.Count; i++)
                SpawnSingleEnemy(entry.EnemyPrefab);
        }
    }

    private void SpawnSingleEnemy(GameObject prefab)
    {
        if (prefab == null) return;

        Vector3 spawnPos = Vector3.zero;
        if (_activeSpawnPoints.Count > 0)
        {
            EnemySpawnPoint sp = _activeSpawnPoints[UnityEngine.Random.Range(0, _activeSpawnPoints.Count)];
            spawnPos = sp.transform.position;
        }
        else if (MapManager.Instance != null)
        {
            spawnPos = MapManager.Instance.GridToWorld(new Vector2Int(MapManager.Instance.Width / 2, MapManager.Instance.Height - 2));
        }

        GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.Initialize(target);
            enemy.OnDeath += HandleEnemyDeath;
            _aliveEnemies.Add(enemy);
        }
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        enemy.OnDeath -= HandleEnemyDeath;
        _aliveEnemies.Remove(enemy);
    }

    public void ClearAll()
    {
        for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
        {
            if (_aliveEnemies[i] != null)
                Destroy(_aliveEnemies[i].gameObject);
        }
        _aliveEnemies.Clear();
    }
}