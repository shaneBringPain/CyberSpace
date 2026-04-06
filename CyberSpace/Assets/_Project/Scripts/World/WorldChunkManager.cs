using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Activates/deactivates world chunks based on player discovery range.
/// Only chunks within range have instantiated ships.
/// </summary>
public class WorldChunkManager : MonoBehaviour
{
    public static WorldChunkManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private ShipStats playerStats;
    [SerializeField] private SpawnManager spawnManager;

    [Header("Settings")]
    [SerializeField] private float updateInterval = 0.5f;
    [Tooltip("Extra chunks loaded beyond discovery range (prevents pop-in)")]
    [SerializeField] private int chunkLoadBuffer = 1;

    private readonly HashSet<ChunkCoord> activeChunks = new HashSet<ChunkCoord>();
    private float timer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        EventBus.OnDiscoveryRangeUpdated += _ => timer = 0f;  // force update
    }

    void OnDestroy()
    {
        EventBus.OnDiscoveryRangeUpdated -= _ => timer = 0f;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = updateInterval;
        UpdateChunks();
    }

    private void UpdateChunks()
    {
        if (playerTransform == null) return;

        float range = playerStats != null ? playerStats.effectiveDiscoveryRange : 10f;
        int radiusChunks = Mathf.CeilToInt(range / ChunkCoord.ChunkSize) + chunkLoadBuffer;

        var playerChunk = ChunkCoord.FromWorld(playerTransform.position);
        var desiredChunks = new HashSet<ChunkCoord>(ChunkCoord.ChunksInRadius(playerChunk, radiusChunks));

        // Activate new chunks
        foreach (var chunk in desiredChunks)
        {
            if (!activeChunks.Contains(chunk))
            {
                activeChunks.Add(chunk);
                spawnManager?.ActivateChunk(chunk);
                EventBus.RaiseChunkActivated(chunk);
            }
        }

        // Deactivate out-of-range chunks
        var toRemove = new List<ChunkCoord>();
        foreach (var chunk in activeChunks)
        {
            if (!desiredChunks.Contains(chunk))
                toRemove.Add(chunk);
        }

        foreach (var chunk in toRemove)
        {
            activeChunks.Remove(chunk);
            spawnManager?.DeactivateChunk(chunk);
            EventBus.RaiseChunkDeactivated(chunk);
        }
    }

    public bool IsChunkActive(ChunkCoord coord) => activeChunks.Contains(coord);
    public int ActiveChunkCount => activeChunks.Count;
}
