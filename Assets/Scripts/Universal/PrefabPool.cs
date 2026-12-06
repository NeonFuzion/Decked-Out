using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reuses spawned prefabs (hit effects, damage numbers, projectiles, spawned skill objects)
/// instead of Instantiate/Destroy on every use. One pool per prefab.
/// Get() returns an active instance; Release() deactivates it and keeps it for reuse.
/// Releasing an object that didn't come from the pool just destroys it.
/// </summary>
public static class PrefabPool
{
    static readonly Dictionary<GameObject, Stack<GameObject>> pools = new ();

    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (!pools.TryGetValue(prefab, out Stack<GameObject> pool))
        {
            pool = new Stack<GameObject>();
            pools.Add(prefab, pool);
        }

        while (pool.Count > 0)
        {
            GameObject pooled = pool.Pop();
            if (!pooled) continue; // destroyed with its scene

            pooled.transform.SetParent(parent, false);
            pooled.transform.SetPositionAndRotation(position, rotation);
            pooled.SetActive(true);
            return pooled;
        }

        GameObject created = Object.Instantiate(prefab, position, rotation, parent);
        created.AddComponent<PooledObject>().Prefab = prefab;
        return created;
    }

    public static void Release(GameObject instance)
    {
        if (!instance) return;

        if (!instance.TryGetComponent(out PooledObject pooled) || !pooled.Prefab)
        {
            Object.Destroy(instance);
            return;
        }

        instance.SetActive(false);
        pools[pooled.Prefab].Push(instance);
    }
}

/// <summary>Marks an instance with the prefab it came from, so it can go back to the right pool.</summary>
public class PooledObject : MonoBehaviour
{
    public GameObject Prefab { get; set; }
}
