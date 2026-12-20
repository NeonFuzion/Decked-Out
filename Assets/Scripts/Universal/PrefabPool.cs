using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reuses spawned prefabs (hit effects, damage numbers, projectiles, spawned skill objects)
/// instead of Instantiate/Destroy on every use. One pool per prefab, per owner.
/// Get() returns an active instance; Release() deactivates it and keeps it for reuse.
/// Instances with an owner (a skill tome) are only destroyed by <see cref="DestroyOwned"/>, which removes every
/// instance that owner ever spawned, active or pooled. Releasing an object that didn't come from the pool destroys it.
/// </summary>
public static class PrefabPool
{
    static readonly Dictionary<(object owner, GameObject prefab), Stack<GameObject>> pools = new ();
    static readonly Dictionary<object, HashSet<GameObject>> owned = new ();

    /// <param name="owner">Who the instance belongs to (a skill tome), or null for the shared pool.</param>
    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null, object owner = null)
    {
        if (prefab is null) throw new System.ArgumentNullException(nameof(prefab));

        var key = (owner, prefab);
        if (!pools.TryGetValue(key, out Stack<GameObject> pool))
        {
            pool = new Stack<GameObject>();
            pools.Add(key, pool);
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
        PooledObject marker = created.AddComponent<PooledObject>();
        marker.Prefab = prefab;
        marker.Owner = owner;
        if (owner != null)
        {
            if (!owned.TryGetValue(owner, out HashSet<GameObject> instances))
            {
                instances = new HashSet<GameObject>();
                owned.Add(owner, instances);
            }
            instances.RemoveWhere(go => !go);   // drop ones destroyed with an old scene
            instances.Add(created);
        }
        return created;
    }

    /// <summary>Deactivates an instance and keeps it for reuse.</summary>
    public static void Release(GameObject instance)
    {
        if (!instance) return;

        if (!instance.TryGetComponent(out PooledObject pooled) || !pooled.Prefab
            || !pools.TryGetValue((pooled.Owner, pooled.Prefab), out Stack<GameObject> pool))
        {
            Object.Destroy(instance);
            return;
        }

        instance.SetActive(false);
        if (!pool.Contains(instance)) pool.Push(instance);
    }

    /// <summary>Destroys every instance an owner spawned, active or pooled, and forgets its pools.</summary>
    public static void DestroyOwned(object owner)
    {
        if (owner is null) throw new System.ArgumentNullException(nameof(owner));

        if (owned.Remove(owner, out HashSet<GameObject> instances))
            foreach (GameObject instance in instances)
                if (instance) Object.Destroy(instance);

        var keys = new List<(object owner, GameObject prefab)>();
        foreach (var key in pools.Keys)
            if (Equals(key.owner, owner)) keys.Add(key);
        foreach (var key in keys) pools.Remove(key);
    }
}

/// <summary>Marks an instance with the prefab it came from and its owner, so it goes back to the right pool.</summary>
public class PooledObject : MonoBehaviour
{
    public GameObject Prefab { get; set; }
    public object Owner { get; set; }
}
