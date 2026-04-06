using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seeded deterministic spawning per chunk.
/// Same seed + chunk coord always produces same ships at same positions.
/// No save needed for ship positions.
/// </summary>
public class SpawnManager : MonoBehaviour
{
    public static SpawnManager Instance { get; private set; }

    [Header("Ship Pool")]
    [SerializeField] private ShipData[] shipPool;
    [SerializeField] private int shipsPerChunk = 3;
    [SerializeField] private int worldSeed = 12345;

    [Header("References")]
    [SerializeField] private DiscoverySystem discoverySystem;

    // Active ships keyed by chunk coord
    private readonly Dictionary<ChunkCoord, List<ShipInstance>> chunkShips =
        new Dictionary<ChunkCoord, List<ShipInstance>>();

    private ObjectPool<ShipInstance> shipInstancePool;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // Pre-warm pool with a generic ship if needed
        // Pool is populated on first chunk activation
    }

    /// <summary>
    /// Spawn ships for a chunk using a deterministic seed.
    /// </summary>
    public void ActivateChunk(ChunkCoord coord)
    {
        if (chunkShips.ContainsKey(coord)) return;
        if (shipPool == null || shipPool.Length == 0) return;

        var ships = new List<ShipInstance>();
        var rng = new System.Random(HashChunk(coord));

        for (int i = 0; i < shipsPerChunk; i++)
        {
            // Pick ship data by weight
            ShipData data = PickWeightedShip(rng);
            if (data?.shipPrefab == null) continue;

            // Random position within chunk
            float x = coord.WorldMin.x + (float)(rng.NextDouble() * ChunkCoord.ChunkSize);
            float y = coord.WorldMin.y + (float)(rng.NextDouble() * ChunkCoord.ChunkSize);
            Vector3 pos = new Vector3(x, y, 0f);

            var go = Instantiate(data.shipPrefab, pos, Quaternion.identity, transform);
            var ship = go.GetComponent<ShipInstance>();
            if (ship == null) ship = go.AddComponent<ShipInstance>();
            ship.data = data;

            discoverySystem?.RegisterShip(ship);
            ships.Add(ship);
        }

        chunkShips[coord] = ships;
    }

    /// <summary>
    /// Deactivate ships for a chunk (return to pool / destroy).
    /// </summary>
    public void DeactivateChunk(ChunkCoord coord)
    {
        if (!chunkShips.TryGetValue(coord, out var ships)) return;

        foreach (var ship in ships)
        {
            if (ship == null) continue;
            discoverySystem?.UnregisterShip(ship);
            // Only destroy non-hacked ships; hacked ships are fleet and stay alive
            if (ship.State != ShipState.Hacked)
                Destroy(ship.gameObject);
        }

        chunkShips.Remove(coord);
    }

    private ShipData PickWeightedShip(System.Random rng)
    {
        float total = 0f;
        foreach (var s in shipPool) total += s.spawnWeight;
        float roll = (float)(rng.NextDouble() * total);
        float cumulative = 0f;
        foreach (var s in shipPool)
        {
            cumulative += s.spawnWeight;
            if (roll <= cumulative) return s;
        }
        return shipPool[shipPool.Length - 1];
    }

    private int HashChunk(ChunkCoord coord)
    {
        // Deterministic hash combining world seed + chunk coords
        unchecked
        {
            int h = worldSeed;
            h = h * 31 + coord.x;
            h = h * 31 + coord.y;
            return h;
        }
    }
}
