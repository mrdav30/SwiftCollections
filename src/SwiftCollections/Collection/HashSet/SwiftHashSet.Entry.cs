//=======================================================================
// SwiftHashSet.Entry.cs
//=======================================================================
// MIT License, Copyright (c) 2024-present David Oravsky (mrdav30)
// See LICENSE file in the project root for full license information.
//=======================================================================

namespace SwiftCollections;

public sealed partial class SwiftHashSet<T>
    where T : notnull
{
    /// <summary>
    /// Represents a single value in the set, including its hash code for quick access.
    /// </summary>
    internal struct Entry
    {
        public T Value;
        // The low 31 bits still select the bucket. A set sign bit marks a live entry,
        // so a matching stored hash always denotes a value, even for a zero input hash.
        public const int Deleted = 1;
        public int HashCode;
        public int NextTouched;
        public readonly bool IsUsed => HashCode < 0;
    }
}
