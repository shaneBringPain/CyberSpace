using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic object pool for MonoBehaviours.
/// </summary>
public class ObjectPool<T> where T : MonoBehaviour
{
    private readonly T prefab;
    private readonly Transform parent;
    private readonly Queue<T> available = new Queue<T>();

    public int ActiveCount { get; private set; }
    public int TotalCount { get; private set; }

    public ObjectPool(T prefab, Transform parent = null, int preWarm = 0)
    {
        this.prefab = prefab;
        this.parent = parent;
        for (int i = 0; i < preWarm; i++)
            Return(Create());
    }

    private T Create()
    {
        var obj = UnityEngine.Object.Instantiate(prefab, parent);
        TotalCount++;
        return obj;
    }

    public T Get()
    {
        T obj = available.Count > 0 ? available.Dequeue() : Create();
        obj.gameObject.SetActive(true);
        ActiveCount++;
        return obj;
    }

    public void Return(T obj)
    {
        obj.gameObject.SetActive(false);
        if (parent != null) obj.transform.SetParent(parent);
        available.Enqueue(obj);
        ActiveCount--;
    }

    public void ReturnAll(IEnumerable<T> items)
    {
        foreach (var item in items) Return(item);
    }
}
