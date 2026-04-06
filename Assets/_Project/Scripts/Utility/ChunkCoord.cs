using System;
using UnityEngine;

/// <summary>
/// Integer 2D chunk coordinate. Implicit conversion to/from world position.
/// </summary>
[Serializable]
public struct ChunkCoord : IEquatable<ChunkCoord>
{
    public int x;
    public int y;

    public const int ChunkSize = 64;  // world units per chunk

    public ChunkCoord(int x, int y) { this.x = x; this.y = y; }

    public static ChunkCoord FromWorld(Vector2 worldPos)
    {
        return new ChunkCoord(
            Mathf.FloorToInt(worldPos.x / ChunkSize),
            Mathf.FloorToInt(worldPos.y / ChunkSize)
        );
    }

    public Vector2 WorldCenter => new Vector2(
        (x + 0.5f) * ChunkSize,
        (y + 0.5f) * ChunkSize
    );

    public Vector2 WorldMin => new Vector2(x * ChunkSize, y * ChunkSize);

    // All chunk coords within radius (in chunk units)
    public static System.Collections.Generic.List<ChunkCoord> ChunksInRadius(ChunkCoord center, int radiusChunks)
    {
        var result = new System.Collections.Generic.List<ChunkCoord>();
        for (int dx = -radiusChunks; dx <= radiusChunks; dx++)
            for (int dy = -radiusChunks; dy <= radiusChunks; dy++)
                result.Add(new ChunkCoord(center.x + dx, center.y + dy));
        return result;
    }

    public bool Equals(ChunkCoord other) => x == other.x && y == other.y;
    public override bool Equals(object obj) => obj is ChunkCoord c && Equals(c);
    public override int GetHashCode() => HashCode.Combine(x, y);
    public static bool operator ==(ChunkCoord a, ChunkCoord b) => a.Equals(b);
    public static bool operator !=(ChunkCoord a, ChunkCoord b) => !a.Equals(b);
    public override string ToString() => $"Chunk({x},{y})";
}
