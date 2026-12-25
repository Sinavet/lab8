using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Pool;

public sealed class BurstPool : MonoBehaviour
{
    private static readonly ProfilerMarker Marker = new ProfilerMarker("SSRIP8.Burst");
    private readonly HashSet<PooledBurst> active = new HashSet<PooledBurst>();
    private ObjectPool<PooledBurst> pool;
    private TrackSettings settings;
    private Material material;
    private AudioClip tone;
    private AudioSource speaker;
    private bool closing;
    private int created;

    public event Action Changed;
    public bool Comparing { get; private set; }
    public bool UsePool { get; private set; } = true;
    public int ActiveCount => active.Count;
    public int CreatedCount => created;
    public string ComparisonResult { get; private set; }
    private string directResult;
    private string poolResult;

    public void Configure(TrackSettings source)
    {
        settings = source;
        material = Resources.Load<Material>("BurstMaterial");
        tone = Resources.Load<AudioClip>("CollectTone");
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        int maxSize = Mathf.Max(4, settings.poolMaxSize);
        pool = new ObjectPool<PooledBurst>(CreateItem, null, item => item.ResetForPool(),
            DestroyItem, true, Mathf.Clamp(settings.poolWarmup, 0, maxSize), maxSize);
        WarmUp();
    }

    public void WarmUp()
    {
        int count = Mathf.Clamp(settings.poolWarmup, 0, Mathf.Max(4, settings.poolMaxSize));
        var items = new List<PooledBurst>(count);
        for (int i = 0; i < count; i++)
            items.Add(pool.Get());
        foreach (PooledBurst item in items)
            pool.Release(item);
    }

    private PooledBurst CreateItem()
    {
        var effect = new GameObject("Collect burst");
        effect.SetActive(false);
        effect.transform.SetParent(transform, false);
        var instance = effect.AddComponent<PooledBurst>();
        instance.Configure(this, settings, material);
        created++;
        return instance;
    }

    private static void DestroyItem(PooledBurst item)
    {
        if (item != null) Destroy(item.gameObject);
    }

    public void PlayAt(Vector3 position)
    {
        if (pool == null || closing || !GameSession.Instance.Effects)
            return;
        using (Marker.Auto())
        {
            PooledBurst item = UsePool ? pool.Get() : CreateItem();
            active.Add(item);
            item.PlayAt(position, UsePool, settings.burstLifetime, settings.particles);
        }
        Changed?.Invoke();
    }

    public void PlayCollectTone()
    {
        if (tone != null && !closing && GameSession.Instance.Volume > 0f)
        {
            speaker.volume = GameSession.Instance.Volume;
            speaker.PlayOneShot(tone);
        }
    }

    public void Complete(PooledBurst item, bool pooled)
    {
        if (closing || item == null || !active.Remove(item))
            return;
        if (pooled)
            pool.Release(item);
        else
            DestroyItem(item);
        Changed?.Invoke();
    }

    public void Compare(bool usePool, Vector3 center)
    {
        if (Comparing || !GameSession.Instance.Effects)
            return;
        Comparing = true;
        ComparisonResult = usePool ? "Измерение пула..." : "Измерение создания и удаления...";
        Changed?.Invoke();
        StartCoroutine(CompareRoutine(usePool, center));
    }

    private IEnumerator CompareRoutine(bool usePool, Vector3 center)
    {
        while (active.Count > 0)
            yield return null;

        pool.Clear();
        created = 0;
        UsePool = usePool;
        if (UsePool) WarmUp();
        for (int group = 0; group < 20; group++)
        {
            for (int i = 0; i < 4; i++)
                PlayAt(center + new Vector3((i - 1.5f) * .85f, .75f, 1.7f));
            while (active.Count > 0)
                yield return null;
        }

        string counts = $"создано {created}, активно {active.Count}.";
        if (usePool) poolResult = "Пул: " + counts;
        else directResult = "Создание и удаление: " + counts;
        ComparisonResult = string.Join("\n", new[] { directResult, poolResult }).Trim();
        UsePool = true;
        Comparing = false;
        Changed?.Invoke();
    }

    private void OnDestroy()
    {
        closing = true;
        pool?.Clear();
        active.Clear();
    }
}
