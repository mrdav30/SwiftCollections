using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

#if !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
using MemoryPack;
#endif

namespace SwiftCollections.Tests;

public class SwiftHashSetTests
{
    [Fact]
    public void StateRestore_CustomDistinctItemsNeedComparerBeforeInsertion()
    {
        var comparer = EqualityComparer<string>.Create((x, y) => ReferenceEquals(x, y), _ => 0);
        string first = new('x', 1);
        string second = new('x', 1);
        var source = new SwiftHashSet<string>(comparer) { first, second };
        SwiftArrayState<string> state = source.State;

        var defaultRestore = new SwiftHashSet<string>(state);
        Assert.Single(defaultRestore);
        Assert.Same(state.Items[0], defaultRestore.State.Items[0]);
        defaultRestore.SetComparer(comparer);
        Assert.Single(defaultRestore);

        var restored = new SwiftHashSet<string>(state.Items, comparer);
        Assert.Equal(2, restored.Count);
        bool containsFirst = restored.Contains(first);
        bool containsSecond = restored.Contains(second);
        Assert.True(containsFirst);
        Assert.True(containsSecond);
        Assert.Equal(2, source.Count);
        Assert.Equal(2, state.Items.Length);
    }

    [Fact]
    public void EnumerationSlotCount_IncludesHolesBeforeLiveEntries()
    {
        var set = new SwiftHashSet<int>();
        set.Add(0);
        set.Add(1);
        set.Add(2);
        set.Remove(1);

        Assert.Equal(2, set.Count);
        Assert.Equal(3, set.EnumerationSlotCount);
        Assert.Equal(new[] { 0, 2 }, set);
    }

    [Fact]
    public void WrappedCollisionChain_LookupAndRemovalReachEveryEntry()
    {
        var comparer = new SelectiveIntHashComparer((0, 3), (1, 3), (2, 0), (3, 0), (4, 3));
        var set = new SwiftHashSet<int>(8, comparer);
        for (int key = 0; key < 5; key++) Assert.True(set.Add(key));

        // The fifth key reaches bucket 2 after five collisions, beyond bucket 4's index.
        Assert.Contains(4, set);
        Assert.False(set.Add(4));
        Assert.True(set.Remove(4));
        Assert.DoesNotContain(4, set);
        Assert.Equal(4, set.Count);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void TrimExcess_FullCollisionTable_PreservesEveryEntry(int capacity)
    {
        var set = new SwiftHashSet<int>(capacity * 4);
        for (int key = 0; key < capacity; key++) Assert.True(set.Add(key * capacity));
        set.TrimExcess();

        for (int key = 0; key < capacity; key++) Assert.Contains(key * capacity, set);
        Assert.DoesNotContain(capacity * capacity, set);
        Assert.False(set.Remove(capacity * capacity));
        for (int key = 0; key < capacity; key++) Assert.True(set.Remove(key * capacity));
        Assert.Empty(set);
    }

    [Fact]
    public void Add_NewItem_ReturnsTrue()
    {
        var set = new SwiftHashSet<int>();
        bool added = set.Add(1);

        Assert.True(added);
        Assert.Single(set);
        Assert.Contains(1, set);
    }

    [Fact]
    public void Constructor_DefaultStringComparer_UsesDeterministicHashesAcrossInstances()
    {
        var first = new SwiftHashSet<string>();
        var second = new SwiftHashSet<string>();

        Assert.NotSame(EqualityComparer<string>.Default, first.Comparer);
        Assert.Equal(first.Comparer.GetHashCode("Hello"), second.Comparer.GetHashCode("Hello"));
    }

    [Fact]
    public void Constructor_DefaultObjectComparer_UsesDeterministicStringHashesAcrossInstances()
    {
        var first = new SwiftHashSet<object>();
        var second = new SwiftHashSet<object>();

        Assert.NotSame(EqualityComparer<object>.Default, first.Comparer);
        Assert.Equal(first.Comparer.GetHashCode("Hello"), second.Comparer.GetHashCode("Hello"));
    }

    [Fact]
    public void Add_DuplicateItem_ReturnsFalse()
    {
        var set = new SwiftHashSet<int>
        {
            1
        };
        bool added = set.Add(1);

        Assert.False(added);
        Assert.Single(set);
    }

#if !DEBUG
    [Fact]
    public void Add_WithValueTypeItem_DoesNotAllocateSteadyState()
    {
        var set = new SwiftHashSet<ushort>(4);

        for (ushort i = 0; i < 16; i++)
        {
            Assert.True(set.Add(i));
            set.Clear();
        }

        int additions = 0;
        long allocated = MeasureAllocatedBytes(() =>
        {
            for (int i = 0; i < 1_024; i++)
            {
                if (set.Add(7))
                    additions++;

                set.Clear();
            }
        });

        Assert.Equal(1_024, additions);
        Assert.True(allocated < 128, $"Expected steady-state add/clear reuse to avoid allocation, but allocated {allocated} bytes.");
    }
#endif

    [Fact]
    public void Add_WithCustomValueTypeItem_DoesNotAllocateSteadyState()
    {
        var set = new SwiftHashSet<AllocationKey>(4);

        for (int i = 0; i < 16; i++)
        {
            Assert.True(set.Add(new AllocationKey(i)));
            set.Clear();
        }

        int additions = 0;
        long allocated = MeasureAllocatedBytes(() =>
        {
            for (int i = 0; i < 1_024; i++)
            {
                if (set.Add(new AllocationKey(7)))
                    additions++;

                set.Clear();
            }
        });

        Assert.Equal(1_024, additions);
        Assert.True(allocated < 128, $"Expected custom value-type add/clear reuse to avoid allocation, but allocated {allocated} bytes.");
    }

    [Fact]
    public void Remove_ExistingItem_ReturnsTrue()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        bool removed = set.Remove(2);

        Assert.True(removed);
        Assert.Equal(2, set.Count);
        Assert.DoesNotContain(2, set);
    }

    [Fact]
    public void Remove_OnlyItem_ResetsProbeWindowForReuse()
    {
        var set = new SwiftHashSet<int> { 1 };

        Assert.True(set.Remove(1));
        Assert.Empty(set);
        Assert.True(set.Add(9));
        Assert.Contains(9, set);
    }

    [Fact]
    public void Remove_NonExistingItem_ReturnsFalse()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        bool removed = set.Remove(4);

        Assert.False(removed);
        Assert.Equal(3, set.Count);
    }

    [Fact]
    public void Contains_ExistingItem_ReturnsTrue()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        bool contains = set.Contains(2);

        Assert.True(contains);
    }

    [Fact]
    public void Contains_NonExistingItem_ReturnsFalse()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        bool contains = set.Contains(4);

        Assert.False(contains);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Lookup_WithInt32Keys_DoesNotAllocateSteadyState(int operation)
    {
        var set = new SwiftHashSet<int> { 7 };
        int found = 0;
        Action lookup = () =>
        {
            for (int i = 0; i < 128; i++)
            {
                bool matched = operation switch
                {
                    0 => set.Contains(7) && !set.Contains(15),
                    1 => set.TryGetValue(7, out int actual) && actual == 7 && !set.TryGetValue(15, out _),
                    _ => set[7] == 7
                };
                if (matched) found++;
            }
        };
        lookup();
        lookup();
        found = 0;

        long allocated = MeasureAllocatedBytes(lookup);

        Assert.Equal(128, found);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Lookup_WithNullableInt32Keys_PreservesNullAndValueBehavior()
    {
        var set = new SwiftHashSet<int?> { 7 };

        bool containsValue = set.Contains(7);
        bool containsNull = set.Contains(null);
        Assert.True(containsValue);
        Assert.False(containsNull);
        Assert.True(set.TryGetValue(7, out int? actual));
        Assert.Equal(7, actual);
        Assert.False(set.TryGetValue(null, out int? missing));
        Assert.Null(missing);
        Assert.Equal(7, set[7]);
        Assert.Throws<KeyNotFoundException>(() => set[null]);
    }

    [Fact]
    public void Exists_MatchingItem_ReturnsTrue()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.True(set.Exists(i => i == 2));
    }

    [Fact]
    public void Find_MatchingItem_ReturnsValue()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.Equal(2, set.Find(i => i == 2));
    }

    [Fact]
    public void Find_MissingItem_ReturnsDefault()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.Equal(default, set.Find(i => i == 4));
    }

    [Fact]
    public void Clear_RemovesAllItems()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        set.Clear();

        Assert.Empty(set);
        Assert.DoesNotContain(1, set);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Clear_AfterRemovalToEmpty_ResetsAllProbes(bool full, bool reuse)
    {
        var set = new SwiftHashSet<int>(8192);
        Assert.True(set.Add(8191));
        Assert.True(set.Add(16383)); // Wrap the collision chain through slot zero.
        Assert.True(set.Remove(8191));
        Assert.True(set.Remove(16383));
        if (reuse)
            Assert.True(set.Add(2));
        set.Clear(full);

        foreach (var entry in set._entries)
        {
            Assert.False(entry.IsUsed);
            Assert.Equal(0, entry.HashCode);
        }
        Assert.True(set.Add(8191));
        Assert.True(set.Add(16383));
        Assert.False(set.Add(8191));
    }

    [Fact]
    public void HashSignAndReservedValues_PreserveDistinctCollidingKeys()
    {
        int[] keys = { 0, int.MinValue, 1, int.MinValue + 1, -1, int.MaxValue };
        var set = new SwiftHashSet<int>(8192);
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (int key in keys)
                Assert.True(set.Add(key));
            Assert.True(set.Remove(0));
            Assert.True(set.Remove(1));
            Assert.True(set.Remove(-1));
            Assert.False(set.Add(int.MaxValue));
            Assert.Equal(int.MinValue, set[int.MinValue]);
            Assert.Equal(int.MinValue + 1, set[int.MinValue + 1]);
            Assert.Equal(3, set.Count);
            set.Clear();
        }
    }

    [Fact]
    public void Clear_ReusedCollisionSlotsAndRebuiltTables_ReleaseReferences()
    {
        var comparer = EqualityComparer<string>.Create((x, y) => x == y, _ => 8191);
        var set = new SwiftHashSet<string>(8192, comparer);
        for (int pass = 0; pass < 3; pass++)
        {
            set.Add("left");
            set.Add("middle");
            set.Add("right");
            Assert.True(set.Remove("middle"));
            Assert.True(set.Add("replacement"));
            Assert.True(set.Remove("left"));
            Assert.False(set.Add("right"));
            if (pass == 1)
                set.EnsureCapacity(16384);
            if (pass == 2)
                set.SetComparer(StringComparer.Ordinal);

            set.Clear();
            foreach (var entry in set._entries)
                Assert.Null(entry.Value);
            Assert.Empty(set);
        }
    }

    [Fact]
    public void Clear_AfterRestoreTrimAndGrowth_ReusesOnlyCurrentTable()
    {
        var original = new SwiftHashSet<int>();
        for (int i = 0; i < 16; i++)
            original.Add(i);
        var set = JsonSerializer.Deserialize<SwiftHashSet<int>>(JsonSerializer.Serialize(original));
        for (int i = 0; i < 15; i++)
            Assert.True(set.Remove(i));
        set.Clear();
        Assert.True(set.Add(15));
        set.EnsureCapacity(8192);
        set.TrimExcess();
        set.EnsureCapacity(8192);
        set.Clear();
        Assert.True(set.Add(15));
        Assert.Single(set);
    }

    [Fact]
    public void Clear_ResetsTombstones_ForReuse()
    {
        var set = new SwiftHashSet<int>(64);
        for (int i = 0; i < 32; i++)
            set.Add(i * 17);

        set.Remove(17);
        set.Clear();

        foreach (var entry in set._entries)
        {
            Assert.False(entry.IsUsed);
            Assert.Equal(0, entry.HashCode);
        }
    }

    [Fact]
    public void Constructor_WithEmptyState_InitializesEmptySet()
    {
        var set = new SwiftHashSet<int>(new SwiftArrayState<int>(Array.Empty<int>()));

        Assert.Empty(set);
    }

    [Fact]
    public void Constructor_WithState_SkipsNullItems()
    {
        var set = new SwiftHashSet<string>(new SwiftArrayState<string>(new[] { null, "value" }));

        Assert.Equal(new[] { "value" }, set);
    }

    [Fact]
    public void StateGetter_WhenEmpty_ReturnsEmptyState()
    {
        var set = new SwiftHashSet<int>();

        Assert.Empty(set.State.Items);
    }

    [Fact]
    public void Enumerate_ItemsAreIteratedCorrectly()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var items = new List<int>();

        foreach (var item in set)
        {
            items.Add(item);
        }

        Assert.Equal(3, items.Count);
        Assert.Contains(1, items);
        Assert.Contains(2, items);
        Assert.Contains(3, items);
    }

    [Fact]
    public void AddRange_ItemsAreAddedCorrectly()
    {
        var initialItems = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12 };
        var set = new SwiftHashSet<int>(initialItems);

        Assert.Equal(11, set.Count);
        Assert.Contains(1, set);
        Assert.Contains(2, set);
        Assert.Contains(3, set);
    }

    [Fact(Timeout = 2000)]
    public void AddRange_FromPopulatedHashSet_AddsAllItems()
    {
        var destination = new SwiftHashSet<int> { 0, 1, 2, 3, 4, 5 };
        var source = new SwiftHashSet<int> { 6, 7, 8 };

        destination.AddRange(source);

        Assert.Equal(9, destination.Count);

        for (int i = 0; i < 9; i++)
            Assert.Contains(i, destination);
    }

    [Fact]
    public void AddRange_NonCollection_EnumeratesSourceOnce()
    {
        var set = new SwiftHashSet<int>();
        var source = new SingleUseEnumerable<int>(new[] { 1, 2, 3 });

        set.AddRange(source);

        Assert.Equal(3, set.Count);
        Assert.Contains(1, set);
        Assert.Contains(2, set);
        Assert.Contains(3, set);
    }

    [Fact]
    public void Constructor_WithNonCollectionEnumerable_AddsItems()
    {
        var set = new SwiftHashSet<int>(GetItems());

        Assert.Equal(32, set.Count);
        for (int key = 0; key < 32; key++) Assert.Contains(key * 32, set);

        // Unknown counts must grow when the complete collision table is exhausted.
        static IEnumerable<int> GetItems()
        {
            for (int key = 0; key < 32; key++) yield return key * 32;
            yield return 31 * 32;
        }
    }

    [Fact]
    public void AddRange_ReadOnlyCollection_AddsItemsWithoutReenumeration()
    {
        var set = new SwiftHashSet<int> { 0 };
        var source = new ReadOnlyCollectionEnumerable<int>(1, 2, 2, 3);

        set.AddRange(source);

        Assert.True(set.SetEquals(new[] { 0, 1, 2, 3 }));
    }

    [Fact]
    public void AddRange_WithSelfOrEmptyCollection_DoesNotChangeSet()
    {
        var set = new SwiftHashSet<int> { 1, 2 };

        set.AddRange(set);
        set.AddRange(Array.Empty<int>());
        ((ICollection<int>)set).Add(3);

        Assert.True(set.SetEquals(new[] { 1, 2, 3 }));
    }

    [Fact]
    public void EnsureCapacity_CapacityIsIncreased()
    {
        var set = new SwiftHashSet<int>();
        set.EnsureCapacity(1000);

        for (int i = 0; i < 1000; i++)
        {
            set.Add(i);
        }

        Assert.Equal(1000, set.Count);
    }

    [Fact]
    public void EnsureCapacity_WithIntermediateFillRate_PreservesItems()
    {
        var set = new SwiftHashSet<int>(16);
        for (int i = 0; i < 9; i++)
            set.Add(i);

        set.EnsureCapacity(32);

        Assert.Equal(9, set.Count);
        for (int i = 0; i < 9; i++)
            Assert.Contains(i, set);
    }

    [Fact]
    public void RemoveAfterResizing_ItemIsRemovedCorrectly()
    {
        var set = new SwiftHashSet<int>();

        // Add items to trigger resize
        for (int i = 0; i < 100; i++)
        {
            set.Add(i);
        }

        bool removed = set.Remove(50);

        Assert.True(removed);
        Assert.Equal(99, set.Count);
        Assert.DoesNotContain(50, set);
    }

    [Fact]
    public void Add_AfterRemoving_ItemIsAddedCorrectly()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        set.Remove(2);
        bool added = set.Add(2);

        Assert.True(added);
        Assert.Equal(3, set.Count);
        Assert.Contains(2, set);
    }

    [Fact]
    public void CopyTo_ArrayIsFilledCorrectly()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var array = new int[3];
        set.CopyTo(array, 0);

        Assert.Contains(1, array);
        Assert.Contains(2, array);
        Assert.Contains(3, array);
    }

    [Fact]
    public void CopyTo_WithIndex_ArrayIsFilledCorrectly()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var array = new int[5];
        set.CopyTo(array, 2);

        Assert.Equal(0, array[0]);
        Assert.Equal(0, array[1]);
        Assert.Contains(1, array);
        Assert.Contains(2, array);
        Assert.Contains(3, array);
    }

    [Fact]
    public void Add_NullValue_NotAllowed()
    {
        var set = new SwiftHashSet<string>();
        Assert.Throws<ArgumentNullException>(() => set.Add(null));
    }

    [Fact]
    public void Remove_NullValue_RemovesSuccessfully()
    {
        var set = new SwiftHashSet<string>();
        Assert.Throws<ArgumentNullException>(() => set.Remove(null));
    }

    [Fact]
    public void Contains_NullValue_ReturnsFalse()
    {
        var set = new SwiftHashSet<string>();
        Assert.DoesNotContain(null, set);
    }

    [Fact]
    public void Enumerator_ModifyDuringEnumeration_ThrowsException()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var enumerator = set.GetEnumerator();

        enumerator.MoveNext();
        set.Add(4);

        Assert.Throws<InvalidOperationException>(() => enumerator.MoveNext());
    }

    [Fact]
    public void Add_MultipleItems_NoCollisions()
    {
        var set = new SwiftHashSet<int>();

        for (int i = 0; i < 10000; i++)
        {
            set.Add(i);
        }

        Assert.Equal(10000, set.Count);
        Assert.Contains(5000, set);
    }

    [Fact]
    public void Remove_MultipleItems_AfterResizing()
    {
        var set = new SwiftHashSet<int>();

        for (int i = 0; i < 1000; i++)
        {
            set.Add(i);
        }

        for (int i = 0; i < 1000; i += 2)
        {
            set.Remove(i);
        }

        Assert.Equal(500, set.Count);

        for (int i = 0; i < 1000; i++)
        {
            if (i % 2 == 0)
            {
                Assert.DoesNotContain(i, set);
            }
            else
            {
                Assert.Contains(i, set);
            }
        }
    }

    [Fact]
    public void EnsureCapacity_SmallerThanCurrentCapacity_NoEffect()
    {
        var set = new SwiftHashSet<int>();

        for (int i = 0; i < 50; i++)
        {
            set.Add(i);
        }

        int capacityBefore = set.Count;
        set.EnsureCapacity(10);
        int capacityAfter = set.Count;

        Assert.Equal(capacityBefore, capacityAfter);
    }

    [Fact]
    public void Add_DifferentTypesWithCustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var set = new SwiftHashSet<string>(comparer)
        {
            "hello"
        };
        bool added = set.Add("HELLO");

        Assert.False(added);
        Assert.Single(set);

        // Set should only contain one item due to case-insensitive comparer, but still should recognize both as present
        Assert.Contains("hello", set);
        Assert.Contains("HELLO", set);
    }

    [Fact]
    public void Indexer_ReturnsStoredValueMatchingComparer()
    {
        var set = new SwiftHashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Hello"
        };

        Assert.Equal("Hello", set["hello"]);
    }

    [Fact]
    public void Indexer_MissingKey_Throws()
    {
        var set = new SwiftHashSet<int>();

        Assert.Throws<KeyNotFoundException>(() => _ = set[42]);
    }

    [Fact]
    public void Remove_ItemNotPresentAfterResizing()
    {
        var set = new SwiftHashSet<int>();

        for (int i = 0; i < 1000; i++)
        {
            set.Add(i);
        }

        set.Remove(5000); // Item not present

        Assert.Equal(1000, set.Count);
        Assert.DoesNotContain(5000, set);
    }

    [Fact]
    public void Clear_AfterAddingAndRemovingItems()
    {
        var set = new SwiftHashSet<int>();

        for (int i = 0; i < 100; i++)
        {
            set.Add(i);
        }

        for (int i = 0; i < 50; i++)
        {
            set.Remove(i);
        }

        set.Clear();

        Assert.Empty(set);
        Assert.DoesNotContain(0, set);
        Assert.DoesNotContain(99, set);
    }

    [Fact]
    public void Add_AfterClearingSet()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        set.Clear();
        bool added = set.Add(1);

        Assert.True(added);
        Assert.Single(set);
        Assert.Contains(1, set);
    }

    [Fact]
    public void Enumerator_Reset_WorksCorrectly()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var enumerator = set.GetEnumerator();

        while (enumerator.MoveNext())
        {
            // Do nothing
        }

        enumerator.Reset();
        bool moved = enumerator.MoveNext();

        Assert.True(moved);
        Assert.Contains(enumerator.Current, set);
    }

    [Fact]
    public void Constructor_WithNullComparer_UsesDefault()
    {
        var set = new SwiftHashSet<int>(null)
        {
            1
        };

        Assert.Contains(1, set);
    }

    [Fact]
    public void CopyTo_NullArray_ThrowsException()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.Throws<ArgumentNullException>(() => set.CopyTo(null, 0));
    }

    [Fact]
    public void CopyTo_NegativeIndex_ThrowsException()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var array = new int[3];

        Assert.Throws<ArgumentOutOfRangeException>(() => set.CopyTo(array, -1));
    }

    [Fact]
    public void CopyTo_IndexGreaterThanArrayLength_ThrowsException()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var array = new int[3];

        Assert.Throws<ArgumentOutOfRangeException>(() => set.CopyTo(array, 4));
    }

    [Fact]
    public void CopyTo_ArrayNotLargeEnough_ThrowsException()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };
        var array = new int[2];

        Assert.Throws<ArgumentException>(() => set.CopyTo(array, 0));
    }

    [Fact]
    public void TrimExcess_ShrinksCapacityAndPreservesElements()
    {
        var set = new SwiftHashSet<int>(256);

        for (int i = 0; i < 12; i++)
            set.Add(i);

        int originalCapacity = set._entries.Length;

        set.TrimExcess();

        Assert.True(set._entries.Length < originalCapacity);

        for (int i = 0; i < 12; i++)
            Assert.Contains(i, set);
    }

    [Fact]
    public void TrimExcess_RehashesCollidingEntries()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0), (17, 0));
        var set = new SwiftHashSet<int>(256, comparer) { 1, 9, 17 };

        set.TrimExcess();

        Assert.Contains(1, set);
        Assert.Contains(9, set);
        Assert.Contains(17, set);
    }

    [Fact]
    public void TrimExcess_WhenCapacityIsAlreadyMinimal_IsNoOp()
    {
        var set = new SwiftHashSet<int> { 1 };
        int originalCapacity = set._entries.Length;

        set.TrimExcess();

        Assert.Equal(originalCapacity, set._entries.Length);
        Assert.Contains(1, set);
    }

    [Fact]
    public void TryGetValue_ReturnsStoredEquivalentValue()
    {
        var set = new SwiftHashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Hello"
        };

        Assert.True(set.TryGetValue("hello", out string actual));
        Assert.Equal("Hello", actual);
        Assert.False(set.TryGetValue("missing", out string missing));
        Assert.Null(missing);
    }

    [Fact]
    public void Remove_ProbesPastDeletedEntriesInCollisionChain()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0), (17, 0));
        var set = new SwiftHashSet<int>(8, comparer) { 1, 9 };

        Assert.True(set.Remove(1));
        Assert.False(set.Remove(17));
        Assert.Contains(9, set);
    }

    [Fact]
    public void Add_ProbesPastDeletedEntriesBeforeReusingFirstTombstone()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0), (17, 0));
        var set = new SwiftHashSet<int>(8, comparer) { 1, 9, 17 };

        Assert.True(set.Remove(1));
        Assert.True(set.Remove(9));
        Assert.False(set.Add(17));
        Assert.Single(set);
        Assert.Contains(17, set);
    }

    [Fact]
    public void Add_WhenQuadraticProbeCycleIsExhausted_ResizesAndRetries()
    {
        var comparer = new SelectiveIntHashComparer(
            (1, 0), (17, 0), (33, 0), (49, 0), (65, 0),
            (81, 0), (97, 0), (113, 0), (129, 0), (145, 0),
            (161, 0), (177, 0));
        var set = new SwiftHashSet<int>(16, comparer)
        {
            1,
            17,
            33,
            49,
            65,
            81,
            97,
            113,
            129,
            145,
            161
        };

        Assert.True(set.Add(177));

        Assert.Equal(12, set.Count);
        Assert.Contains(177, set);
    }

    [Fact]
    public void Contains_WhenQuadraticProbeWindowIsExhausted_ReturnsFalse()
    {
        var comparer = new SelectiveIntHashComparer(
            (1, 0), (17, 0), (33, 0), (49, 0), (65, 0),
            (81, 0), (97, 0), (113, 0), (129, 0), (145, 0),
            (177, 0));
        var set = new SwiftHashSet<int>(16, comparer)
        {
            1,
            17,
            33,
            49,
            65,
            81,
            97,
            113,
            129,
            145
        };

        bool contains = set.Contains(177);

        Assert.False(contains);
    }

    [Fact]
    public void ExceptWith_RemovesIntersectingItems()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3, 4 };

        set.ExceptWith(new[] { 2, 4, 8 });

        Assert.Equal(2, set.Count);
        Assert.Contains(1, set);
        Assert.Contains(3, set);
        Assert.DoesNotContain(2, set);
        Assert.DoesNotContain(4, set);
    }

    [Fact]
    public void IntersectWith_RetainsOnlySharedItems()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3, 4 };

        set.IntersectWith(new[] { 2, 4, 8 });

        Assert.Equal(2, set.Count);
        Assert.Contains(2, set);
        Assert.Contains(4, set);
        Assert.DoesNotContain(1, set);
        Assert.DoesNotContain(3, set);
    }

    [Fact]
    public void IsSupersetOf_AndOverlaps_ReportExpectedRelationships()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3, 4 };

        Assert.True(set.IsSupersetOf(new[] { 1, 1, 2 }));
        Assert.False(set.IsSupersetOf(new[] { 1, 5 }));
        Assert.True(set.Overlaps(new[] { 4, 10 }));
        Assert.False(set.Overlaps(new[] { 8, 9 }));
    }

    [Fact]
    public void Exists_ReturnsFalseWhenMatchIsMissing_AndThrowsForNullPredicate()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.False(set.Exists(i => i == 4));
        Assert.Throws<ArgumentNullException>(() => set.Exists(null));
    }

    [Fact]
    public void SwitchToRandomizedComparer_ActivatesAfterHeavyProbeChain()
    {
        var set = new SwiftHashSet<string>(256);
        string[] values = CollisionStringFactory.CreateMaskedCollisions(set.Comparer, 255, 110);

        Assert.IsNotAssignableFrom<IRandomedEqualityComparer>(set.Comparer);

        for (int i = 0; i < values.Length; i++)
            set.Add(values[i]);

        Assert.IsAssignableFrom<IRandomedEqualityComparer>(set.Comparer);

        foreach (string value in values)
            Assert.Contains(value, set);
    }

    [Fact]
    public void SwitchToRandomizedComparer_WithCustomComparerLeavesComparerUnchanged()
    {
        var comparer = new NonWellKnownStringComparer(StringComparer.Ordinal);
        var set = new SwiftHashSet<string>(256, comparer);
        string[] values = CollisionStringFactory.CreateMaskedCollisions(comparer, 255, 110);

        for (int i = 0; i < values.Length; i++)
            set.Add(values[i]);

        Assert.Same(comparer, set.Comparer);

        foreach (string value in values)
            Assert.Contains(value, set);
    }

    [Fact]
    public void UnionWith_ICollectionMembersAndEnumeratorCurrent_Work()
    {
        ICollection<int> set = new SwiftHashSet<int>
        {
            1,
            2
        };
        ((SwiftHashSet<int>)set).UnionWith(new[] { 3, 4 });

        Assert.False(set.IsReadOnly);
        Assert.True(((SwiftHashSet<int>)set).SetEquals(new[] { 1, 2, 3, 4 }));

        IEnumerator enumerator = ((IEnumerable)set).GetEnumerator();
        Assert.True(enumerator.MoveNext());
        Assert.NotNull(enumerator.Current);
    }

    [Fact]
    public void Add_Remove_LargeNumberOfItems()
    {
        var set = new SwiftHashSet<int>();

        // Add items
        for (int i = 0; i < 100000; i++)
        {
            set.Add(i);
        }

        Assert.Equal(100000, set.Count);

        // Remove items
        for (int i = 0; i < 100000; i += 2)
        {
            set.Remove(i);
        }

        Assert.Equal(50000, set.Count);
    }

    [Fact]
    public void Add_Remove_LargeNumberOfItems_String()
    {
        string[] randomStringArray = new string[100000];
        for (int i = 0; i < 100000; i++)
            randomStringArray[i] = Guid.NewGuid().ToString();

        var set = new SwiftHashSet<string>();

        // Add items
        for (int i = 0; i < randomStringArray.Length; i++)
            set.Add(randomStringArray[i]);

        Assert.Equal(100000, set.Count);

        // Remove items
        for (int i = 0; i < randomStringArray.Length; i += 2)
            set.Remove(randomStringArray[i]);

        Assert.Equal(50000, set.Count);

        for (int i = 0; i < 10; i++)
            set.Add(Guid.NewGuid().ToString());
    }

    [Fact]
    public void SerializationAndDeserialization_MaintainsState()
    {
        var originalSet = new SwiftHashSet<int> { 1, 2, 3, 4, 5 };

        var jsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };
        var json = JsonSerializer.SerializeToUtf8Bytes(originalSet, jsonOptions);
        var deserializedSet = JsonSerializer.Deserialize<SwiftHashSet<int>>(json, jsonOptions);

        // Validate the deserialized set
        Assert.Equal(originalSet.Count, deserializedSet.Count);
        foreach (var item in originalSet)
            Assert.Contains(item, deserializedSet);
    }

#if !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
    [Fact]
    public void SwiftHashSet_MemoryPackSerialization_RoundTripMaintainsData()
    {
        var originalValue = new SwiftHashSet<int> { 1, 2, 3, 4, 5 };

        byte[] bytes = MemoryPackSerializer.Serialize(originalValue);
        SwiftHashSet<int> deserializedValue = MemoryPackSerializer.Deserialize<SwiftHashSet<int>>(bytes);

        // Check that deserialized values match the original
        Assert.Equal(originalValue.Count, deserializedValue.Count);
        Assert.Equal(originalValue, deserializedValue);
    }
#endif

    [Fact]
    public void HashSet_CustomComparer_RoundTrip()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;

        var set = new SwiftHashSet<string>(comparer)
        {
            "Hello",
            "World"
        };

        byte[] json = JsonSerializer.SerializeToUtf8Bytes(set);

        var result = JsonSerializer.Deserialize<SwiftHashSet<string>>(json);

        Assert.Same(comparer, result.Comparer);
        Assert.Contains("hello", result);
        Assert.Contains("world", result);
        Assert.Equal(2, result.Count);
    }

#if !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
    [Fact]
    public void HashSet_CustomComparer_MemoryPackRoundTrip()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;

        var set = new SwiftHashSet<string>(comparer)
        {
            "Hello"
        };

        byte[] bytes = MemoryPackSerializer.Serialize(set);

        var result = MemoryPackSerializer.Deserialize<SwiftHashSet<string>>(bytes);

        Assert.Same(comparer, result.Comparer);
        Assert.Contains("hello", result);
        Assert.Single(result);
    }
#endif

    [Fact]
    public void HashSet_SetComparer_RehashesEntriesOutsideInitialProbeSample()
    {
        var comparer = new SelectiveIntHashComparer((15, 14));
        var set = new SwiftHashSet<int>(16, comparer);

        for (int i = 0; i < 8; i++)
            set.Add(i);

        set.Add(15);

        byte[] json = JsonSerializer.SerializeToUtf8Bytes(set.State);
        var state = JsonSerializer.Deserialize<SwiftArrayState<int>>(json);
        var result = new SwiftHashSet<int>(state);

        Assert.Contains(15, result);

        result.SetComparer(comparer);

        Assert.Contains(15, result);
    }

    [Fact]
    public void HashSet_SetComparer_WithSameComparer_IsNoOp()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0));
        var set = new SwiftHashSet<int>(8, comparer) { 1, 9 };

        set.SetComparer(comparer);

        Assert.Equal(2, set.Count);
        Assert.Contains(1, set);
        Assert.Contains(9, set);
    }

    [Fact]
    public void HashSet_SetComparer_ThrowsForNullComparer()
    {
        var set = new SwiftHashSet<int>();

        Assert.Throws<ArgumentNullException>(() => set.SetComparer(null));
    }

    [Fact]
    public void HashSet_IsSubsetOf_IgnoresDuplicatesInOther()
    {
        var set = new SwiftHashSet<int> { 1, 2 };

        Assert.True(set.IsSubsetOf(new[] { 1, 1, 2 }));
        Assert.True(set.IsProperSubsetOf(new[] { 1, 1, 2, 2, 3 }));
    }

    [Fact]
    public void HashSet_SetRelationshipMethods_ReportFalseForCountAndMembershipMismatches()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        Assert.False(set.IsProperSubsetOf(new[] { 1, 2, 3 }));
        Assert.False(set.IsProperSupersetOf(new[] { 1, 2, 3 }));
        Assert.False(set.IsSubsetOf(new[] { 1, 2 }));
        Assert.False(set.SetEquals(new[] { 1, 2 }));
        Assert.False(set.SetEquals(new[] { 1, 2, 4 }));
    }

    [Fact]
    public void HashSet_SetRelationshipMethods_ReportFalseForMembershipMismatches()
    {
        var set = new SwiftHashSet<int> { 1, 2 };

        Assert.False(set.IsProperSubsetOf(new[] { 1, 3, 4 }));
        Assert.False(new SwiftHashSet<int> { 1, 2, 3 }.IsProperSupersetOf(new[] { 1, 4 }));
        Assert.False(set.IsSubsetOf(new[] { 1, 3, 4 }));
        Assert.False(new SwiftHashSet<int> { 1, 2, 3 }.SetEquals(new[] { 1, 2, 4 }));
    }

    [Fact]
    public void HashSet_IsProperSupersetOf_IgnoresDuplicatesInOther()
    {
        var set = new SwiftHashSet<int> { 1, 2 };

        Assert.True(set.IsProperSupersetOf(new[] { 1, 1 }));
    }

    [Fact]
    public void HashSet_ExceptWith_Self_ClearsSet()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        set.ExceptWith(set);

        Assert.Empty(set);
    }

    [Fact]
    public void HashSet_IntersectWith_Self_IsNoOp()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        set.IntersectWith(set);

        Assert.True(set.SetEquals(new[] { 1, 2, 3 }));
    }

    [Fact]
    public void HashSet_SymmetricExceptWith_Self_ClearsSet()
    {
        var set = new SwiftHashSet<int> { 1, 2, 3 };

        set.SymmetricExceptWith(set);

        Assert.Empty(set);
    }

    [Fact]
    public void HashSet_SymmetricExceptWith_MixedOverlap_RemovesSharedAndAddsMissingItems()
    {
        var set = new SwiftHashSet<int> { 1, 2 };

        set.SymmetricExceptWith(new[] { 2, 3, 3 });

        Assert.True(set.SetEquals(new[] { 1, 3 }));
    }

    private sealed class SingleUseEnumerable<T> : IEnumerable<T>
    {
        private readonly IEnumerable<T> _items;
        private bool _enumerated;

        public SingleUseEnumerable(IEnumerable<T> items)
        {
            _items = items;
        }

        public IEnumerator<T> GetEnumerator()
        {
            if (_enumerated)
                throw new InvalidOperationException("The source was enumerated more than once.");

            _enumerated = true;
            return _items.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class ReadOnlyCollectionEnumerable<T> : IReadOnlyCollection<T>
    {
        private readonly T[] _items;

        public ReadOnlyCollectionEnumerable(params T[] items)
        {
            _items = items;
        }

        public int Count => _items.Length;

        public IEnumerator<T> GetEnumerator()
        {
            return ((IEnumerable<T>)_items).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }

    private static long MeasureAllocatedBytes(Action action)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private readonly record struct AllocationKey(int Value);
}
