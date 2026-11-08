using System.Collections.Generic;
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    private Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>();
    private Transform _poolParent;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _poolParent = new GameObject("--- POOL ---").transform;
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!_pools.ContainsKey(prefab))
            _pools[prefab] = new Queue<GameObject>();

        GameObject obj;
        if (_pools[prefab].Count > 0)
        {
            obj = _pools[prefab].Dequeue();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.SetActive(true);
        }
        else
        {
            obj = Instantiate(prefab, position, rotation);
            if (!obj.TryGetComponent(out PoolObject po))
                po = obj.AddComponent<PoolObject>();
            po.PrefabSource = prefab;
        }

        if (obj.TryGetComponent(out IPoolable poolable))
            poolable.OnSpawn();

        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        if (obj.TryGetComponent(out IPoolable poolable))
            poolable.OnDespawn();

        obj.SetActive(false);
        obj.transform.SetParent(_poolParent);

        if (obj.TryGetComponent(out PoolObject po) && po.PrefabSource != null)
        {
            if (!_pools.ContainsKey(po.PrefabSource))
                _pools[po.PrefabSource] = new Queue<GameObject>();
            _pools[po.PrefabSource].Enqueue(obj);
        }
        else
        {
            Destroy(obj);
        }
    }
}