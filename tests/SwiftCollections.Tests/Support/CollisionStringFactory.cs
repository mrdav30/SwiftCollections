using System;
using System.Collections.Generic;
using System.Numerics;

namespace SwiftCollections.Tests;

internal static class CollisionStringFactory
{
    public static string[] CreateMaskedCollisions(IEqualityComparer<string> comparer, int mask, int count)
    {
        ArgumentNullException.ThrowIfNull(comparer);

        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        var buckets = new Dictionary<int, List<string>>();

        // One more candidate than all buckets can hold below count guarantees a collision group.
        long bucketCount = 1L << BitOperations.PopCount(unchecked((uint)mask));
        long candidateLimit = Math.Min(bucketCount * (count - 1L) + 1, (long)uint.MaxValue + 1);
        for (long i = 0; i < candidateLimit; i++)
        {
            // Keep the original signed candidate order and stop before it repeats.
            string candidate = $"collision-{unchecked((int)i)}";
            int bucket = comparer.GetHashCode(candidate) & mask;

            if (!buckets.TryGetValue(bucket, out List<string> values))
            {
                values = new List<string>(count);
                buckets.Add(bucket, values);
            }

            values.Add(candidate);
            if (values.Count == count)
                return values.ToArray();
        }

        throw new InvalidOperationException($"Could not find {count} distinct strings in one bucket for mask {mask}.");
    }
}
