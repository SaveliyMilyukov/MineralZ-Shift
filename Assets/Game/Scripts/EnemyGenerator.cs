using System.Collections.Generic;
using UnityEngine;

public class EnemyGenerator : MonoBehaviour
{
    [Header("Enemy Prefab")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform target;

    [Header("Spawn Area")]
    [SerializeField] private Vector2Int spawnCenter = new Vector2Int(12, 12);
    [SerializeField] private int spawnRadius = 2;

    [Header("Auto Spawn (testing)")]
    [SerializeField] private bool autoSpawn = false;
    [SerializeField] private float autoSpawnInterval = 3f;
    [SerializeField] private int autoSpawnCount = 1;

    private float _autoSpawnTimer;
    private readonly List<Enemy> _aliveEnemies = new List<Enemy>();

    public IReadOnlyList<Enemy> AliveEnemies => _aliveEnemies;
    public int AliveCount => _aliveEnemies.Count;

    public bool AutoSpawn
    {
        get => autoSpawn;
        set => autoSpawn = value;
    }

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    void Update()
    {
        if (!autoSpawn) return;

        _autoSpawnTimer -= Time.deltaTime;
        if (_autoSpawnTimer <= 0f)
        {
            _autoSpawnTimer = autoSpawnInterval;
            SpawnWave(autoSpawnCount);
        }
    }

    public void SpawnWave(int count)
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("EnemyGenerator: enemyPrefab is not assigned.");
            return;
        }
        if (MapManager.Instance == null)
        {
            Debug.LogWarning("EnemyGenerator: MapManager.Instance is null.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            Vector2Int spawnPos = PickSpawnPoint();
            Vector3 world = MapManager.Instance.GridToWorld(spawnPos);

            GameObject go = Instantiate(enemyPrefab, world, Quaternion.identity, transform);
            Enemy enemy = go.GetComponent<Enemy>();
            if (enemy == null)
            {
                Debug.LogWarning("EnemyGenerator: enemyPrefab has no Enemy component.");
                Destroy(go);
                continue;
            }

            Transform targetTransform = target != null ? target : FindFirstObjectByType<PlayerCharacter>()?.transform;
            enemy.Initialize(targetTransform);
            enemy.OnDeath += HandleEnemyDeath;
            _aliveEnemies.Add(enemy);
        }
    }

    private Vector2Int PickSpawnPoint()
    {
        for (int i = 0; i < 16; i++)
        {
            int dx = Random.Range(-spawnRadius, spawnRadius + 1);
            int dy = Random.Range(-spawnRadius, spawnRadius + 1);
            Vector2Int p = spawnCenter + new Vector2Int(dx, dy);
            if (MapManager.Instance.IsWalkable(p)) return p;
        }
        return MapManager.Instance.FindNearestWalkable(spawnCenter);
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