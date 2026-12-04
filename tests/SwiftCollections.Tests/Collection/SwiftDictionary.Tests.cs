using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using SwiftCollections.Observable;
using Xunit;

#if !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
using MemoryPack;
#endif

namespace SwiftCollections.Tests;

public class SwiftDictionaryTests
{
    [Theory]
    [InlineData("public-add", false)]
    [InlineData("public-add", true)]
    [InlineData("interface-insert", false)]
    [InlineData("interface-insert", true)]
    [InlineData("interface-replace", false)]
    [InlineData("interface-replace", true)]
    [InlineData("typed-add", false)]
    [InlineData("typed-add", true)]
    public void ObjectAdapter_ComparerInvalidCastRetainsIdentityAndContents(string operation, bool throwFromHash)
    {
        var failure = new InvalidCastException("Comparer failed.");
        bool fail = false;
        var comparer = EqualityComparer<int>.Create(
            (left, right) => fail && !throwFromHash ? throw failure : left == right,
            _ => fail && throwFromHash ? throw failure : 0);
        var dictionary = new SwiftDictionary<int, int>(8, comparer) { { 1, 10 } };
        var enumerator = dictionary.GetEnumerator();
        Assert.True(enumerator.MoveNext());
        fail = true;

        InvalidCastException actual = Assert.Throws<InvalidCastException>(() =>
        {
            switch (operation)
            {
                case "public-add": dictionary.Add((object)2, (object)20); break;
                case "interface-insert": ((IDictionary)dictionary)[2] = 20; break;
                case "interface-replace": ((IDictionary)dictionary)[1] = 20; break;
                case "typed-add": dictionary.Add(2, 20); break;
                default: throw new ArgumentOutOfRangeException(nameof(operation));
            }
        });

        Assert.Same(failure, actual);
        fail = false;
        Assert.Equal(new KeyValuePair<int, int>(1, 10), Assert.Single(dictionary));
        Assert.False(enumerator.MoveNext());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObjectAdapter_BidirectionalReverseComparerInvalidCastPropagatesBeforeMutation(bool indexer)
    {
        var failure = new InvalidCastException("Reverse comparer failed.");
        bool fail = false;
        var reverseComparer = EqualityComparer<int>.Create(
            (left, right) => fail ? throw failure : left == right,
            static _ => 0);
        var dictionary = new SwiftBiDictionary<int, int>(null, reverseComparer) { { 1, 10 } };
        fail = true;

        Assert.Same(failure, Assert.Throws<InvalidCastException>(() =>
        {
            if (indexer)
                ((IDictionary)dictionary)[1] = 20;
            else
                dictionary.Add((object)2, (object)20);
        }));

        fail = false;
        Assert.Equal(new KeyValuePair<int, int>(1, 10), Assert.Single(dictionary));
        Assert.True(dictionary.TryGetKey(10, out int key));
        Assert.Equal(1, key);
        Assert.False(dictionary.TryGetKey(20, out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObjectAdapter_ValueErrorFormattingInvalidCastIsNotReclassifiedAsKeyError(bool indexer)
    {
        var failure = new InvalidCastException("Value formatting failed.");
        var value = new InvalidCastStringObject(failure);
        var dictionary = new SwiftDictionary<int, int>();

        Assert.Same(failure, Assert.Throws<InvalidCastException>(() =>
        {
            if (indexer)
                ((IDictionary)dictionary)[1] = value;
            else
                dictionary.Add((object)1, value);
        }));

        Assert.Empty(dictionary);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObjectAdapter_ConversionFailuresKeepValidationOrderAndContents(bool indexer)
    {
        var dictionary = new SwiftDictionary<int, int> { { 1, 10 } };
        void Mutate(object key, object value)
        {
            if (indexer)
                ((IDictionary)dictionary)[key] = value;
            else
                dictionary.Add(key, value);
        }

        ArgumentNullException nullValue = Assert.Throws<ArgumentNullException>(() => Mutate("bad-key", null));
        Assert.Equal("value", nullValue.ParamName);
        ArgumentException badKey = Assert.Throws<ArgumentException>(() => Mutate("bad-key", "bad-value"));
        Assert.Equal($"Key bad-key does not match expected {typeof(int)}", badKey.Message);
        Assert.Null(badKey.ParamName);
        ArgumentException badValue = Assert.Throws<ArgumentException>(() => Mutate(1, "bad-value"));
        Assert.Equal($"Value bad-value does not match expected {typeof(int)}", badValue.Message);
        Assert.Null(badValue.ParamName);
        Assert.Throws<NullReferenceException>(() => Mutate(null, 20));
        Assert.Equal(new KeyValuePair<int, int>(1, 10), Assert.Single(dictionary));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObjectAdapter_NullValuesRemainValidForReferenceAndNullableValues(bool indexer)
    {
        var references = new SwiftDictionary<string, string>();
        var nullable = new SwiftDictionary<string, int?>();
        if (indexer)
        {
            ((IDictionary)references)["key"] = null;
            ((IDictionary)nullable)["key"] = null;
            Assert.Throws<ArgumentNullException>(() => ((IDictionary)references)[null] = "value");
        }
        else
        {
            references.Add((object)"key", null);
            nullable.Add((object)"key", null);
            Assert.Throws<ArgumentNullException>(() => references.Add((object)null, "value"));
        }

        Assert.Equal(new KeyValuePair<string, string>("key", null), Assert.Single(references));
        Assert.Equal(new KeyValuePair<string, int?>("key", null), Assert.Single(nullable));
    }

    [Theory]
    [InlineData("ensure-capacity")]
    [InlineData("automatic-growth")]
    [InlineData("remove-after-growth")]
    [InlineData("trim-excess")]
    [InlineData("rehash")]
    [InlineData("clear-reuse")]
    [InlineData("empty-state")]
    public void KeyAndValueViews_ReflectOwnerAfterStorageChanges(string mutation)
    {
        var dictionary = new SwiftDictionary<int, string>(mutation == "trim-excess" ? 64 : 8) { { 1, "One" } };
        var expected = new Dictionary<int, string> { { 1, "One" } };
        ICollection<int> keys = dictionary.Keys;
        ICollection<string> values = dictionary.Values;
        using IEnumerator<int> oldKeys = keys.GetEnumerator();
        using IEnumerator<string> oldValues = values.GetEnumerator();
        Assert.True(oldKeys.MoveNext());
        Assert.True(oldValues.MoveNext());

        switch (mutation)
        {
            case "ensure-capacity":
                dictionary.EnsureCapacity(64);
                dictionary.Add(2, "Two");
                expected.Add(2, "Two");
                break;
            case "automatic-growth":
                for (int key = 2; key <= 12; key++)
                {
                    dictionary.Add(key, $"Value {key}");
                    expected.Add(key, $"Value {key}");
                }
                Assert.True(dictionary.Capacity > 8);
                break;
            case "remove-after-growth":
                dictionary.EnsureCapacity(64);
                dictionary.Add(2, "Two");
                Assert.True(dictionary.Remove(1));
                expected.Clear();
                expected.Add(2, "Two");
                break;
            case "trim-excess":
                dictionary.TrimExcess();
                Assert.Equal(8, dictionary.Capacity);
                dictionary.Add(2, "Two");
                expected.Add(2, "Two");
                break;
            case "rehash":
                dictionary.SetComparer(new SelectiveIntHashComparer((1, 7), (2, 6)));
                dictionary.Add(2, "Two");
                expected.Add(2, "Two");
                break;
            case "clear-reuse":
                dictionary.Clear();
                expected.Clear();
                dictionary.Add(2, "Two");
                expected.Add(2, "Two");
                break;
            case "empty-state":
                dictionary.State = new SwiftDictionaryState<int, string>(Array.Empty<KeyValuePair<int, string>>());
                expected.Clear();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mutation));
        }

        if (mutation != "empty-state")
        {
            Assert.Throws<InvalidOperationException>(() => oldKeys.MoveNext());
            Assert.Throws<InvalidOperationException>(() => oldValues.MoveNext());
        }
        AssertCurrentDictionaryViews(dictionary, keys, values, expected);
    }

    [Fact]
    public void ValueCollection_ContainsAfterGrowth_UsesCurrentStorage()
    {
        var dictionary = new SwiftDictionary<int, string>();
        ICollection<string> values = dictionary.Values;
        dictionary.EnsureCapacity(64);
        dictionary.Add(40, "Forty");

        Assert.True(values.Contains("Forty"));
        Assert.False(values.Contains("Missing"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyAndValueViews_InheritedOwnersReflectStorageChanges(bool observable)
    {
        SwiftDictionary<int, string> dictionary = observable
            ? new SwiftObservableDictionary<int, string>()
            : new SwiftBiDictionary<int, string>(null, StringComparer.OrdinalIgnoreCase);
        dictionary.Add(1, "One");
        ICollection<int> keys = dictionary.Keys;
        ICollection<string> values = dictionary.Values;
        dictionary.EnsureCapacity(64);
        dictionary.Add(2, "Two");

        AssertCurrentDictionaryViews(dictionary, keys, values,
            new Dictionary<int, string> { { 1, "One" }, { 2, "Two" } });
        Assert.False(values.Contains("ONE"));
        if (dictionary is SwiftBiDictionary<int, string> bidictionary)
            Assert.True(bidictionary.ContainsValue("ONE"));
    }

    private static void AssertCurrentDictionaryViews(SwiftDictionary<int, string> dictionary,
        ICollection<int> keys, ICollection<string> values, Dictionary<int, string> expected)
    {
        Assert.Equal(expected.Count, dictionary.Count);
        foreach (KeyValuePair<int, string> pair in expected)
            Assert.Equal(pair.Value, dictionary[pair.Key]);
        int[] expectedKeys = dictionary.Select(static pair => pair.Key).ToArray();
        string[] expectedValues = dictionary.Select(static pair => pair.Value).ToArray();
        Assert.Same(keys, dictionary.Keys);
        Assert.Same(values, dictionary.Values);
        Assert.Same(keys, ((IDictionary)dictionary).Keys);
        Assert.Same(values, ((IDictionary)dictionary).Values);
        Assert.Equal(expected.Count, keys.Count);
        Assert.Equal(expected.Count, values.Count);
        Assert.Equal(expectedKeys, keys.Select(static key => key));
        Assert.Equal(expectedValues, values.Select(static value => value));
        foreach (KeyValuePair<int, string> pair in expected)
        {
            Assert.True(keys.Contains(pair.Key));
            Assert.True(values.Contains(pair.Value));
        }
        Assert.False(keys.Contains(-1));
        Assert.False(values.Contains("Missing"));
        if (!expected.ContainsKey(1))
        {
            Assert.False(keys.Contains(1));
            Assert.False(values.Contains("One"));
        }

        int[] copiedKeys = Enumerable.Repeat(-1, expected.Count + 2).ToArray();
        string[] copiedValues = Enumerable.Repeat("Untouched", expected.Count + 2).ToArray();
        keys.CopyTo(copiedKeys, 1);
        values.CopyTo(copiedValues, 1);
        Assert.Equal(expectedKeys, copiedKeys.Skip(1).Take(expected.Count));
        Assert.Equal(expectedValues, copiedValues.Skip(1).Take(expected.Count));
        Assert.Equal(-1, copiedKeys[0]);
        Assert.Equal(-1, copiedKeys[^1]);
        Assert.Equal("Untouched", copiedValues[0]);
        Assert.Equal("Untouched", copiedValues[^1]);

        Array.Fill(copiedKeys, -1);
        Array.Fill(copiedValues, "Untouched");
        ((ICollection)keys).CopyTo(copiedKeys, 1);
        ((ICollection)values).CopyTo(copiedValues, 1);
        Assert.Equal(expectedKeys, copiedKeys.Skip(1).Take(expected.Count));
        Assert.Equal(expectedValues, copiedValues.Skip(1).Take(expected.Count));
        Assert.Equal(-1, copiedKeys[0]);
        Assert.Equal(-1, copiedKeys[^1]);
        Assert.Equal("Untouched", copiedValues[0]);
        Assert.Equal("Untouched", copiedValues[^1]);
        object[] keyObjects = Enumerable.Repeat<object>("Untouched", expected.Count + 2).ToArray();
        object[] valueObjects = Enumerable.Repeat<object>("Untouched", expected.Count + 2).ToArray();
        ((ICollection)keys).CopyTo(keyObjects, 1);
        ((ICollection)values).CopyTo(valueObjects, 1);
        Assert.Equal(expectedKeys.Cast<object>(), keyObjects.Skip(1).Take(expected.Count));
        Assert.Equal(expectedValues.Cast<object>(), valueObjects.Skip(1).Take(expected.Count));
        Assert.Equal("Untouched", keyObjects[0]);
        Assert.Equal("Untouched", keyObjects[^1]);
        Assert.Equal("Untouched", valueObjects[0]);
        Assert.Equal("Untouched", valueObjects[^1]);
    }

    [Fact]
    public void StateRestore_CustomDistinctKeysNeedComparerBeforeInsertion()
    {
        var comparer = EqualityComparer<string>.Create((x, y) => ReferenceEquals(x, y), _ => 0);
        string first = new('x', 1);
        string second = new('x', 1);
        var source = new SwiftDictionary<string, int>(8, comparer) { { first, 1 }, { second, 2 } };
        SwiftDictionaryState<string, int> state = source.State;

        var defaultRestore = new SwiftDictionary<string, int>(state);
        Assert.Single(defaultRestore);
        Assert.Same(state.Items[0].Key, defaultRestore.State.Items[0].Key);
        Assert.Equal(state.Items[0].Value, defaultRestore[first]);
        defaultRestore.SetComparer(comparer);
        Assert.Single(defaultRestore);

        var restored = new SwiftDictionary<string, int>(state.Items, comparer);
        Assert.Equal(2, restored.Count);
        Assert.Equal(1, restored[first]);
        Assert.Equal(2, restored[second]);
        Assert.Equal(2, source.Count);
        Assert.Equal(2, state.Items.Length);
    }

    [Fact]
    public void WrappedCollisionChain_LookupAndRemovalReachEveryEntry()
    {
        var comparer = new SelectiveIntHashComparer((0, 3), (1, 3), (2, 0), (3, 0), (4, 3));
        var dictionary = new SwiftDictionary<int, int>(8, comparer);
        for (int key = 0; key < 5; key++) dictionary.Add(key, key);

        // The fifth key reaches bucket 2 after five collisions, beyond bucket 4's index.
        Assert.Equal(4, dictionary[4]);
        Assert.True(dictionary.TryGetValue(4, out int value));
        Assert.Equal(4, value);
        Assert.False(dictionary.Add(4, 99));
        Assert.True(dictionary.Remove(4));
        Assert.False(dictionary.ContainsKey(4));
        Assert.Equal(4, dictionary.Count);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void TrimExcess_FullCollisionTable_PreservesEveryEntry(int capacity)
    {
        var dictionary = new SwiftDictionary<int, int>(capacity * 4);
        for (int key = 0; key < capacity; key++) dictionary.Add(key * capacity, key);
        dictionary.TrimExcess();
        Assert.Equal(capacity, dictionary.Capacity);

        for (int key = 0; key < capacity; key++) Assert.Equal(key, dictionary[key * capacity]);
        Assert.False(dictionary.ContainsKey(capacity * capacity));
        Assert.False(dictionary.Remove(capacity * capacity));
        for (int key = 0; key < capacity; key++) Assert.True(dictionary.Remove(key * capacity));
        Assert.Empty(dictionary);
    }

    [Fact]
    public void Constructor_Default_CreatesEmptyDictionary()
    {
        var dictionary = new SwiftDictionary<int, string>();
        Assert.Empty(dictionary);
    }

    [Fact]
    public void MemberNotNullAttribute_ConstructorsStoreMemberNames()
    {
        var single = new MemberNotNullAttribute("field");
        var multiple = new MemberNotNullAttribute("left", "right");

        Assert.Equal(new[] { "field" }, single.Members);
        Assert.Equal(new[] { "left", "right" }, multiple.Members);
    }

    [Fact]
    public void Constructor_DefaultStringComparer_UsesDeterministicHashesAcrossInstances()
    {
        var first = new SwiftDictionary<string, int>();
        var second = new SwiftDictionary<string, int>();

        Assert.NotSame(EqualityComparer<string>.Default, first.Comparer);
        Assert.Equal(first.Comparer.GetHashCode("Hello"), second.Comparer.GetHashCode("Hello"));
    }

    [Fact]
    public void Constructor_DefaultObjectComparer_UsesDeterministicStringHashesAcrossInstances()
    {
        var first = new SwiftDictionary<object, int>();
        var second = new SwiftDictionary<object, int>();

        Assert.NotSame(EqualityComparer<object>.Default, first.Comparer);
        Assert.Equal(first.Comparer.GetHashCode("Hello"), second.Comparer.GetHashCode("Hello"));
    }

    [Fact]
    public void Constructor_WithCapacity_CreatesDictionaryWithCapacity()
    {
        int capacity = 100;
        var dictionary = new SwiftDictionary<int, string>(capacity);
        Assert.Empty(dictionary);
        // Internally, capacity is set. No direct way to test, but ensure no errors occur.
    }

    [Fact]
    public void Constructor_WithIDictionary_CopiesElements()
    {
        var source = new Dictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };
        var dictionary = new SwiftDictionary<int, string>(source);

        Assert.Equal(source.Count, dictionary.Count);
        foreach (var kvp in source)
        {
            Assert.Equal(kvp.Value, dictionary[kvp.Key]);
        }
    }

    [Fact]
    public void Constructor_WithIEnumerable_CopiesElements()
    {
        var source = new List<KeyValuePair<int, string>>
        {
            new(1, "One"),
            new(2, "Two")
        };
        var dictionary = new SwiftDictionary<int, string>(source);

        Assert.Equal(source.Count, dictionary.Count);
        foreach (var kvp in source)
        {
            Assert.Equal(kvp.Value, dictionary[kvp.Key]);
        }
    }

    [Fact]
    public void Constructor_WithNonCollectionEnumerable_CopiesElements()
    {
        var dictionary = new SwiftDictionary<int, string>(GetItems());

        Assert.Equal(32, dictionary.Count);
        for (int key = 0; key < 32; key++) Assert.Equal($"Value {key}", dictionary[key * 32]);

        // Unknown counts must grow when the complete collision table is exhausted.
        static IEnumerable<KeyValuePair<int, string>> GetItems()
        {
            for (int key = 0; key < 32; key++)
                yield return new KeyValuePair<int, string>(key * 32, $"Value {key}");
            yield return new KeyValuePair<int, string>(31 * 32, "Duplicate");
        }
    }

    [Fact]
    public void Constructor_WithNullIDictionary_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SwiftDictionary<int, string>((IDictionary<int, string>)null));
    }

    [Fact]
    public void Constructor_WithNullIEnumerable_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SwiftDictionary<int, string>((IEnumerable<KeyValuePair<int, string>>)null));
    }

    [Fact]
    public void Add_NewKey_AddsElement()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        Assert.Single(dictionary);
        Assert.Equal("One", dictionary[1]);
    }

#if !DEBUG
    [Fact]
    public void Add_WithValueTypeKey_DoesNotAllocateSteadyState()
    {
        var dictionary = new SwiftDictionary<int, string>(4);

        for (int i = 0; i < 16; i++)
        {
            Assert.True(dictionary.Add(1, "One"));
            dictionary.Clear();
        }

        int additions = 0;
        long allocated = MeasureAllocatedBytes(() =>
        {
            for (int i = 0; i < 1_024; i++)
            {
                if (dictionary.Add(1, "One"))
                    additions++;

                dictionary.Clear();
            }
        });

        Assert.Equal(1_024, additions);
        Assert.True(allocated < 128, $"Expected steady-state add/clear reuse to avoid allocation, but allocated {allocated} bytes.");
    }
#endif

    [Fact]
    public void TryAdd_DuplicateKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        Assert.False(dictionary.Add(1, "One"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValueKeyLookup_ShouldAllocateZeroAfterWarmup(bool largeKey)
    {
        if (largeKey)
            AssertValueKeyAllocation(new WideKey(1), new WideKey(2), KeyOperation.Lookup);
        else
            AssertValueKeyAllocation((ushort)1, (ushort)2, KeyOperation.Lookup);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValueKeyRemoval_ShouldAllocateZeroAfterWarmup(bool largeKey)
    {
        if (largeKey)
            AssertValueKeyAllocation(new WideKey(1), new WideKey(2), KeyOperation.Remove);
        else
            AssertValueKeyAllocation((ushort)1, (ushort)2, KeyOperation.Remove);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValueKeyIndexerHit_ShouldAllocateZeroAfterWarmup(bool largeKey)
    {
        if (largeKey)
            AssertValueKeyAllocation(new WideKey(1), new WideKey(2), KeyOperation.Indexer);
        else
            AssertValueKeyAllocation((ushort)1, (ushort)2, KeyOperation.Indexer);
    }

    [Fact]
    public void NullableKeyQueries_ShouldRejectEmptyKeysWithoutChangingEntries()
    {
        AssertNullKeyQueries<int?>(1);
    }

    [Fact]
    public void ReferenceKeyQueries_ShouldRejectNullKeysWithoutChangingEntries()
    {
        AssertNullKeyQueries("present");
    }

    [Fact]
    public void Add_NullKey_ThrowsArgumentNullException()
    {
        var dictionary = new SwiftDictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => dictionary.Add(null, "Value"));
    }

    [Fact]
    public void Indexer_Get_ExistingKey_ReturnsValue()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        string value = dictionary[1];

        Assert.Equal("One", value);
    }

    [Fact]
    public void Indexer_Get_NonExistingKey_ThrowsKeyNotFoundException()
    {
        var dictionary = new SwiftDictionary<int, string>();

        Assert.Throws<KeyNotFoundException>(() => { var value = dictionary[1]; });
    }

    [Fact]
    public void Indexer_Set_NewKey_AddsElement()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        Assert.Equal("One", dictionary[1]);
        Assert.Single(dictionary);
    }

    [Fact]
    public void Indexer_Set_NewKeys_TriggersResizeAndAddsCorrectly()
    {
        // Use small initial capacity to trigger resize quickly
        var dictionary = new SwiftDictionary<int, string>(4);

        int itemCount = 1000;

        for (int i = 0; i < itemCount; i++)
        {
            dictionary[i] = $"Value {i}";
        }

        // Verify all keys are present and correct
        Assert.Equal(itemCount, dictionary.Count);

        for (int i = 0; i < itemCount; i++)
        {
            Assert.True(dictionary.ContainsKey(i));
            Assert.Equal($"Value {i}", dictionary[i]);
        }
    }

    [Fact]
    public void Indexer_Set_ExistingKeys_UpdatesValuesAcrossResizes()
    {
        // Small initial capacity to force resizes
        var dictionary = new SwiftDictionary<int, string>(4);

        int itemCount = 1000;

        // Add initial values
        for (int i = 0; i < itemCount; i++)
        {
            dictionary[i] = $"Initial {i}";
        }

        // Now update all values
        for (int i = 0; i < itemCount; i++)
        {
            dictionary[i] = $"Updated {i}";
        }

        // Verify updated values
        Assert.Equal(itemCount, dictionary.Count);

        for (int i = 0; i < itemCount; i++)
        {
            Assert.True(dictionary.ContainsKey(i));
            Assert.Equal($"Updated {i}", dictionary[i]);
        }
    }

    [Fact]
    public void Indexer_Set_MixedNewAndExistingKeys_BehavesCorrectly()
    {
        var dictionary = new SwiftDictionary<int, string>(4);

        int initialInsertCount = 500;
        int mixedOperationCount = 1000;

        // Step 1: Add some initial keys
        for (int i = 0; i < initialInsertCount; i++)
        {
            dictionary[i] = $"Initial {i}";
        }

        // Step 2: Mix updates to existing keys and insert new keys
        for (int i = 0; i < mixedOperationCount; i++)
        {
            int key = i % (initialInsertCount * 2); // will cause overlap and new keys
            dictionary[key] = $"Updated {key}";
        }

        // Step 3: Verify consistency of all keys present
        int expectedCount = initialInsertCount * 2; // due to modulo range used

        Assert.Equal(expectedCount, dictionary.Count);

        for (int i = 0; i < expectedCount; i++)
        {
            Assert.True(dictionary.ContainsKey(i));
            Assert.Equal($"Updated {i}", dictionary[i]);
        }
    }

    [Fact]
    public void Indexer_Set_ExistingKey_UpdatesValue()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [1] = "Uno"
        };

        Assert.Equal("Uno", dictionary[1]);
        Assert.Single(dictionary);
    }

    [Fact]
    public void Remove_ExistingKey_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        bool removed = dictionary.Remove(1);

        Assert.True(removed);
        Assert.False(dictionary.ContainsKey(1));
        Assert.Empty(dictionary);
    }

    [Fact]
    public void Remove_NonExistingKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<int, string>();

        bool removed = dictionary.Remove(1);

        Assert.False(removed);
    }

    [Fact]
    public void Remove_NullKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<string, string>();

        Assert.False(dictionary.Remove(null));
    }

    [Fact]
    public void ContainsKey_ExistingKey_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        bool contains = dictionary.ContainsKey(1);

        Assert.True(contains);
    }

    [Fact]
    public void ContainsKey_NonExistingKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<int, string>();

        bool contains = dictionary.ContainsKey(1);

        Assert.False(contains);
    }

    [Fact]
    public void ContainsKey_NullStringKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<string, int>();

        Assert.False(dictionary.ContainsKey(null));
    }

    [Fact]
    public void ICollection_Contains_KeyValuePair_Existing_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        var kvp = new KeyValuePair<int, string>(1, "One");
        bool contains = ((ICollection<KeyValuePair<int, string>>)dictionary).Contains(kvp);

        Assert.True(contains);
    }

    [Fact]
    public void ICollection_Contains_KeyValuePair_NonExisting_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, "One" }
        };

        var kvp = new KeyValuePair<int, string>(2, "Two");
        bool contains = ((ICollection<KeyValuePair<int, string>>)dictionary).Contains(kvp);

        Assert.False(contains);
    }

    [Fact]
    public void TryGetValue_ExistingKey_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>(100)
        {
            { 1, "One" },
            { 2, "One" },
            { 3, "One" },
            { 4, "One" },
            { 5, "One" },
            { 6, "One" },
            { 7, "One" },
            { 8, "One" },
            { 9, "One" },
            { 10, "One" },
            { 11, "One" }
        };

        bool found = dictionary.TryGetValue(5, out string value);

        Assert.True(found);
        Assert.Equal("One", value);
    }

    [Fact]
    public void TryGetValue_NonExistingKey_ReturnsFalse()
    {
        var dictionary = new SwiftDictionary<int, string>();

        bool found = dictionary.TryGetValue(1, out string value);

        Assert.False(found);
        Assert.Null(value);
    }

    [Fact]
    public void Keys_ReturnsAllKeys()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two",
            [3] = "Three"
        };

        var keys = dictionary.Keys;

        Assert.Equal(3, keys.Count);
        Assert.Contains(1, keys);
        Assert.Contains(2, keys);
        Assert.Contains(3, keys);
    }

    [Fact]
    public void Values_ReturnsAllValues()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two",
            [3] = "Three"
        };

        var values = dictionary.Values;

        Assert.Equal(3, values.Count);
        Assert.Contains("One", values);
        Assert.Contains("Two", values);
        Assert.Contains("Three", values);
    }

    [Fact]
    public void Keys_IsReadOnly_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>();
        var keys = dictionary.Keys;

        Assert.True(keys.IsReadOnly);
    }

    [Fact]
    public void Values_IsReadOnly_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<int, string>();
        var values = dictionary.Values;

        Assert.True(values.IsReadOnly);
    }

    [Fact]
    public void Enumeration_ReturnsAllElements()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two",
            [3] = "Three"
        };

        var elements = new List<KeyValuePair<int, string>>();

        foreach (var kvp in dictionary)
        {
            elements.Add(kvp);
        }

        Assert.Equal(3, elements.Count);
        Assert.Contains(new KeyValuePair<int, string>(1, "One"), elements);
        Assert.Contains(new KeyValuePair<int, string>(2, "Two"), elements);
        Assert.Contains(new KeyValuePair<int, string>(3, "Three"), elements);
    }

    [Fact]
    public void Add_NullValue_AllowsNull()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            { 1, null }
        };

        Assert.Null(dictionary[1]);
    }

    [Fact]
    public void Indexer_Set_NullValue_AllowsNull()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = null
        };

        Assert.Null(dictionary[1]);
    }

    [Fact]
    public void Clear_RemovesAllElements()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        dictionary.Clear();

        Assert.Empty(dictionary);
        Assert.False(dictionary.ContainsKey(1));
        Assert.False(dictionary.ContainsKey(2));
    }

    [Fact]
    public void Clear_ResetsTombstones_ForReuse()
    {
        var dictionary = new SwiftDictionary<int, string>(64);
        for (int i = 0; i < 32; i++)
            dictionary[i * 17] = i.ToString();

        dictionary.Remove(17);
        dictionary.Clear();

        foreach (var entry in dictionary._entries)
        {
            Assert.False(entry.IsUsed);
            Assert.NotEqual(-1, entry.HashCode);
        }
    }

    [Fact]
    public void EnsureCapacity_IncreasesCapacity()
    {
        var dictionary = new SwiftDictionary<int, string>();

        int capacityBefore = dictionary.Capacity;
        dictionary.EnsureCapacity(100);

        Assert.True(dictionary.Capacity >= 100);
        Assert.True(dictionary.Capacity > capacityBefore);
    }

    [Fact]
    public void EnsureCapacity_WithIntermediateFillRate_PreservesEntries()
    {
        var dictionary = new SwiftDictionary<int, int>(16);
        for (int i = 0; i < 9; i++)
            dictionary.Add(i, i);

        dictionary.EnsureCapacity(32);

        Assert.Equal(9, dictionary.Count);
        for (int i = 0; i < 9; i++)
            Assert.Equal(i, dictionary[i]);
    }

    [Fact]
    public void KeyCollection_CopyTo_CopiesKeys()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        int[] array = new int[2];
        dictionary.Keys.CopyTo(array, 0);

        Assert.Contains(1, array);
        Assert.Contains(2, array);
    }

    [Fact]
    public void ValueCollection_CopyTo_CopiesValues()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        string[] array = new string[2];
        dictionary.Values.CopyTo(array, 0);

        Assert.Contains("One", array);
        Assert.Contains("Two", array);
    }

    [Fact]
    public void IDictionary_Add_NullKey_ThrowsArgumentNullException()
    {
        IDictionary dictionary = new SwiftDictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => dictionary.Add(null, "Value"));
    }

    [Fact]
    public void IDictionary_Add_InvalidKeyType_ThrowsArgumentException()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>();

        Assert.Throws<ArgumentException>(() => dictionary.Add("InvalidKey", "Value"));
    }

    [Fact]
    public void IDictionary_Add_InvalidValueType_ThrowsArgumentException()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>();

        Assert.Throws<ArgumentException>(() => dictionary.Add(1, 42));
    }

    [Fact]
    public void IDictionary_IndexerSet_AddsAndUpdatesEntries()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [1] = "Uno"
        };

        Assert.Equal("Uno", dictionary[1]);
        Assert.True(dictionary.Contains(1));
    }

    [Fact]
    public void IDictionary_IndexerGet_ReturnsExistingValueAndNullForMissingOrWronglyTypedKeys()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        Assert.Equal("One", dictionary[1]);
        Assert.Null(dictionary[2]);
        Assert.Null(dictionary["1"]);
        Assert.Throws<ArgumentNullException>(() => _ = dictionary[null]);
    }

    [Fact]
    public void IDictionary_IndexerSet_ThrowsForInvalidKeyOrValueTypes()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>();

        Assert.Throws<ArgumentException>(() => dictionary["bad"] = "Value");
        Assert.Throws<ArgumentException>(() => dictionary[1] = 42);
    }

    [Fact]
    public void IDictionary_ContainsAndRemove_UseTypedKeys()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        Assert.True(dictionary.Contains(1));
        Assert.False(dictionary.Contains("1"));

        dictionary.Remove(1);
        dictionary.Remove("2");

        Assert.False(dictionary.Contains(1));
        Assert.Single(dictionary);
        Assert.True(dictionary.Contains(2));
    }

    [Fact]
    public void Constructor_WithEmptyState_InitializesDefaultDictionary()
    {
        var dictionary = new SwiftDictionary<int, string>(new SwiftDictionaryState<int, string>(Array.Empty<KeyValuePair<int, string>>()));

        Assert.Empty(dictionary);
        Assert.True(dictionary.Capacity >= SwiftDictionary<int, string>.DefaultCapacity);
    }

    [Fact]
    public void TrimExcess_ShrinksCapacityAndPreservesEntries()
    {
        var dictionary = new SwiftDictionary<int, string>(256);

        for (int i = 0; i < 12; i++)
            dictionary.Add(i, $"Value {i}");

        int originalCapacity = dictionary.Capacity;

        dictionary.TrimExcess();

        Assert.True(dictionary.Capacity < originalCapacity);

        for (int i = 0; i < 12; i++)
            Assert.Equal($"Value {i}", dictionary[i]);
    }

    [Fact]
    public void TrimExcess_RehashesCollidingEntries()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0), (17, 0));
        var dictionary = new SwiftDictionary<int, string>(256, comparer)
        {
            [1] = "One",
            [9] = "Nine",
            [17] = "Seventeen"
        };

        dictionary.TrimExcess();

        Assert.Equal("One", dictionary[1]);
        Assert.Equal("Nine", dictionary[9]);
        Assert.Equal("Seventeen", dictionary[17]);
    }

    [Fact]
    public void TrimExcess_WhenCapacityIsAlreadyMinimal_IsNoOp()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };
        int originalCapacity = dictionary.Capacity;

        dictionary.TrimExcess();

        Assert.Equal(originalCapacity, dictionary.Capacity);
        Assert.Equal("One", dictionary[1]);
    }

    [Fact]
    public void Remove_ProbesPastDeletedEntriesInCollisionChain()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0), (17, 0));
        var dictionary = new SwiftDictionary<int, string>(8, comparer)
        {
            [1] = "One",
            [9] = "Nine"
        };

        Assert.True(dictionary.Remove(1));
        Assert.False(dictionary.Remove(17));
        Assert.True(dictionary.ContainsKey(9));
        Assert.Equal("Nine", dictionary[9]);
    }

    [Fact]
    public void Add_ProbesPastDeletedEntriesBeforeReusingTombstone()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0));
        var dictionary = new SwiftDictionary<int, string>(8, comparer)
        {
            [1] = "One",
            [9] = "Nine"
        };

        Assert.True(dictionary.Remove(1));
        Assert.False(dictionary.Add(9, "Duplicate"));
        Assert.Single(dictionary);
        Assert.Equal("Nine", dictionary[9]);
    }

    [Fact]
    public void Add_WhenQuadraticProbeCycleIsExhausted_ResizesAndRetries()
    {
        var comparer = new SelectiveIntHashComparer(
            (1, 0), (17, 0), (33, 0), (49, 0), (65, 0),
            (81, 0), (97, 0), (113, 0), (129, 0), (145, 0),
            (161, 0), (177, 0));
        var dictionary = new SwiftDictionary<int, string>(16, comparer)
        {
            [1] = "One",
            [17] = "Seventeen",
            [33] = "Thirty-three",
            [49] = "Forty-nine",
            [65] = "Sixty-five",
            [81] = "Eighty-one",
            [97] = "Ninety-seven",
            [113] = "One-thirteen",
            [129] = "One-twenty-nine",
            [145] = "One-forty-five",
            [161] = "One-sixty-one"
        };

        dictionary.Add(177, "One-seventy-seven");

        Assert.Equal(12, dictionary.Count);
        Assert.Equal("One-seventy-seven", dictionary[177]);
    }

    [Fact]
    public void ICollectionOfKeyValuePair_Remove_ReturnsFalseWhenValueDoesNotMatch()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        bool removed = ((ICollection<KeyValuePair<int, string>>)dictionary).Remove(new KeyValuePair<int, string>(1, "Uno"));

        Assert.False(removed);
        Assert.Equal("One", dictionary[1]);
    }

    [Fact]
    public void ICollectionOfKeyValuePair_Remove_ReturnsFalseWhenKeyDoesNotExist()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        bool removed = ((ICollection<KeyValuePair<int, string>>)dictionary).Remove(new KeyValuePair<int, string>(2, "Two"));

        Assert.False(removed);
        Assert.Equal("One", dictionary[1]);
    }

    [Fact]
    public void ICollection_CopyTo_DictionaryEntryArray_CopiesEntries()
    {
        ICollection dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        var destination = new DictionaryEntry[3];

        dictionary.CopyTo(destination, 1);

        Assert.Null(destination[0].Key);
        Assert.Contains(destination, entry => entry.Key is int key && key == 1 && (string)entry.Value == "One");
        Assert.Contains(destination, entry => entry.Key is int key && key == 2 && (string)entry.Value == "Two");
    }

    [Fact]
    public void ICollection_CopyTo_ObjectArray_CopiesKeyValuePairs()
    {
        ICollection dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        var destination = new object[2];

        dictionary.CopyTo(destination, 0);

        Assert.Contains(destination, item => item is KeyValuePair<int, string> pair && pair.Key == 1 && pair.Value == "One");
        Assert.Contains(destination, item => item is KeyValuePair<int, string> pair && pair.Key == 2 && pair.Value == "Two");
    }

    [Fact]
    public void ICollection_CopyTo_ThrowsForInvalidShapeOrType()
    {
        ICollection dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        Array nonZeroLowerBound = Array.CreateInstance(typeof(KeyValuePair<int, string>), new[] { 2 }, new[] { 1 });

        Assert.Throws<ArgumentException>(() => dictionary.CopyTo(new KeyValuePair<int, string>[1, 1], 0));
        Assert.Throws<ArgumentException>(() => dictionary.CopyTo(nonZeroLowerBound, 0));
        Assert.Throws<ArgumentException>(() => dictionary.CopyTo(new int[1], 0));
    }

    [Fact]
    public void IDictionary_Keys_ReusesViewAndEnumeratesLiveKeysToCompletion()
    {
        IDictionary dictionary = new SwiftDictionary<int, string> { [1] = "One", [2] = "Two" };
        dictionary.Remove(1);
        ICollection keys = dictionary.Keys;
        Assert.Same(keys, dictionary.Keys);

        IEnumerator enumerator = keys.GetEnumerator();
        Assert.True(enumerator.MoveNext());
        Assert.Equal(2, enumerator.Current);
        Assert.False(enumerator.MoveNext());
        enumerator.Reset();
        Assert.True(enumerator.MoveNext());
        Assert.Equal(2, enumerator.Current);
        Assert.False(enumerator.MoveNext());
    }

    [Fact]
    public void KeyAndValueCollections_ICollectionCopyTo_CopyProjectedItems()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        var keyObjects = new object[3];
        var valueObjects = new object[3];

        ((ICollection)dictionary.Keys).CopyTo(keyObjects, 1);
        ((ICollection)dictionary.Values).CopyTo(valueObjects, 1);

        Assert.Null(keyObjects[0]);
        Assert.Contains(1, keyObjects);
        Assert.Contains(2, keyObjects);

        Assert.Null(valueObjects[0]);
        Assert.Contains("One", valueObjects);
        Assert.Contains("Two", valueObjects);
    }

    [Fact]
    public void KeyAndValueCollections_ICollectionCopyTo_ThrowForInvalidArrayTypes()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        Assert.Throws<ArgumentException>(() => ((ICollection)dictionary.Keys).CopyTo(new string[2], 0));
        Assert.Throws<ArgumentException>(() => ((ICollection)dictionary.Values).CopyTo(new int[2], 0));
    }

    [Fact]
    public void DictionaryEnumerator_Reset_RestartsAndIEnumeratorCurrentReturnsDictionaryEntry()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        var enumerator = dictionary.GetEnumerator();

        Assert.True(enumerator.MoveNext());
        var current = (DictionaryEntry)((IEnumerator)enumerator).Current;

        Assert.Equal(enumerator.Key, current.Key);
        Assert.Equal(enumerator.Value, current.Value);

        enumerator.Reset();

        Assert.True(enumerator.MoveNext());
        Assert.Contains((int)enumerator.Key, new[] { 1, 2 });
    }

    [Fact]
    public void DictionaryEnumerator_EntryAfterEnumerationEnds_Throws()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        IDictionaryEnumerator enumerator = dictionary.GetEnumerator();

        Assert.True(enumerator.MoveNext());
        Assert.False(enumerator.MoveNext());
        Assert.Throws<InvalidOperationException>(() => _ = enumerator.Entry);
    }

    [Fact]
    public void KeyAndValueEnumerators_Reset_RestartsEnumeration()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        IEnumerator keyEnumerator = ((IEnumerable)dictionary.Keys).GetEnumerator();
        IEnumerator valueEnumerator = ((IEnumerable)dictionary.Values).GetEnumerator();

        Assert.True(keyEnumerator.MoveNext());
        Assert.True(valueEnumerator.MoveNext());

        Assert.Contains((int)keyEnumerator.Current, new[] { 1, 2 });
        Assert.Contains((string)valueEnumerator.Current, new[] { "One", "Two" });

        keyEnumerator.Reset();
        valueEnumerator.Reset();

        Assert.True(keyEnumerator.MoveNext());
        Assert.True(valueEnumerator.MoveNext());
    }

    [Fact]
    public void KeyAndValueEnumerators_MoveNextThrowAfterParentMutation()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One"
        };

        IEnumerator keyEnumerator = ((IEnumerable)dictionary.Keys).GetEnumerator();
        IEnumerator valueEnumerator = ((IEnumerable)dictionary.Values).GetEnumerator();

        dictionary[2] = "Two";

        Assert.Throws<InvalidOperationException>(() => keyEnumerator.MoveNext());
        Assert.Throws<InvalidOperationException>(() => valueEnumerator.MoveNext());
    }

    [Fact]
    public void SwitchToRandomizedComparer_ActivatesAfterHeavyProbeChain()
    {
        var dictionary = new SwiftDictionary<string, int>(256);
        string[] keys = CollisionStringFactory.CreateMaskedCollisions(dictionary.Comparer, dictionary.Capacity - 1, 110);

        Assert.IsNotType<IRandomedEqualityComparer>(dictionary.Comparer, exactMatch: false);

        for (int i = 0; i < keys.Length; i++)
            dictionary.Add(keys[i], i);

        Assert.IsType<IRandomedEqualityComparer>(dictionary.Comparer, exactMatch: false);

        for (int i = 0; i < keys.Length; i++)
            Assert.Equal(i, dictionary[keys[i]]);
    }

    [Fact]
    public void SwitchToRandomizedComparer_WithCustomComparerLeavesComparerUnchanged()
    {
        var comparer = new NonWellKnownStringComparer(StringComparer.Ordinal);
        var dictionary = new SwiftDictionary<string, int>(256, comparer);
        string[] keys = CollisionStringFactory.CreateMaskedCollisions(comparer, dictionary.Capacity - 1, 110);

        for (int i = 0; i < keys.Length; i++)
            dictionary.Add(keys[i], i);

        Assert.Same(comparer, dictionary.Comparer);

        for (int i = 0; i < keys.Length; i++)
            Assert.Equal(i, dictionary[keys[i]]);
    }

    [Fact]
    public void DictionaryAndCollectionAdapterMembers_ExposeExpectedState()
    {
        var dictionary = new SwiftDictionary<int, string>();
        var generic = (ICollection<KeyValuePair<int, string>>)dictionary;
        var keyed = (IDictionary<int, string>)dictionary;
        var nongeneric = (IDictionary)dictionary;

        generic.Add(new KeyValuePair<int, string>(1, "One"));
        keyed.Add(2, "Two");

        Assert.False(generic.IsReadOnly);
        Assert.False(nongeneric.IsReadOnly);
        Assert.False(nongeneric.IsFixedSize);
        Assert.False(((ICollection)dictionary).IsSynchronized);
        Assert.NotNull(((ICollection)dictionary).SyncRoot);
        Assert.NotNull(nongeneric.Values);
        Assert.True(generic.Remove(new KeyValuePair<int, string>(1, "One")));
        Assert.True(((ICollection<int>)dictionary.Keys).Contains(2));
        Assert.True(((ICollection<string>)dictionary.Values).Contains("Two"));

        IDictionaryEnumerator enumerator = nongeneric.GetEnumerator();
        Assert.True(enumerator.MoveNext());
        Assert.Equal(enumerator.Key, enumerator.Entry.Key);
    }

    [Fact]
    public void KeyAndValueCollectionAdapters_ExposeSyncRootAndUnsupportedMembers()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        IDictionary nongeneric = dictionary;
        ICollection<int> keys = dictionary.Keys;
        ICollection<string> values = dictionary.Values;
        ICollection keyCollection = nongeneric.Keys;
        ICollection valueCollection = nongeneric.Values;

        Assert.NotNull(keys);
        Assert.NotNull(values);
        Assert.NotNull(keyCollection);
        Assert.NotNull(valueCollection);
        Assert.Same(keys, dictionary.Keys);
        Assert.Same(values, dictionary.Values);
        Assert.Same(keyCollection, nongeneric.Keys);
        Assert.Same(valueCollection, nongeneric.Values);
        Assert.Same(keys, keyCollection);
        Assert.Same(values, valueCollection);
        Assert.False(keyCollection.IsSynchronized);
        Assert.False(valueCollection.IsSynchronized);
        Assert.NotNull(keyCollection.SyncRoot);
        Assert.NotNull(valueCollection.SyncRoot);
        Assert.True(keys.Contains(1));
        Assert.True(values.Contains("Two"));
        Assert.False(keys.Remove(1));
        Assert.False(values.Remove("One"));
        Assert.Throws<NotSupportedException>(() => keys.Add(3));
        Assert.Throws<NotSupportedException>(() => keys.Clear());
        Assert.Throws<NotSupportedException>(() => values.Add("Three"));
        Assert.Throws<NotSupportedException>(() => values.Clear());
    }

    [Fact]
    public void ICollection_CopyTo_ArrayTooSmall_ThrowsArgumentException()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        var array = new KeyValuePair<int, string>[1];

        Assert.Throws<ArgumentException>(() => ((ICollection)dictionary).CopyTo(array, 0));
    }

    [Fact]
    public void NonGenericDictionaryAdapter_CopyTo_CoversSupportedAndInvalidArrayShapes()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };
        ICollection collection = dictionary;

        var pairs = new KeyValuePair<int, string>[2];
        collection.CopyTo(pairs, 0);

        Assert.Contains(new KeyValuePair<int, string>(1, "One"), pairs);
        Assert.Contains(new KeyValuePair<int, string>(2, "Two"), pairs);

        var entries = new DictionaryEntry[2];
        collection.CopyTo(entries, 0);

        Assert.Contains(entries, entry => (int)entry.Key == 1 && (string)entry.Value == "One");
        Assert.Contains(entries, entry => (int)entry.Key == 2 && (string)entry.Value == "Two");

        var objects = new object[2];
        collection.CopyTo(objects, 0);

        Assert.Contains(objects, item => item is KeyValuePair<int, string> pair && pair.Key == 1 && pair.Value == "One");
        Assert.Contains(objects, item => item is KeyValuePair<int, string> pair && pair.Key == 2 && pair.Value == "Two");

        Assert.Throws<ArgumentException>(() => collection.CopyTo(new string[2], 0));
    }

    [Fact]
    public void NonGenericDictionaryAdapter_AddAndSetItem_ValidateKeyAndValueTypes()
    {
        IDictionary dictionary = new SwiftDictionary<int, string>();

        dictionary.Add(1, "One");
        dictionary[2] = "Two";

        Assert.Equal("One", dictionary[1]);
        Assert.Equal("Two", dictionary[2]);
        Assert.Throws<ArgumentException>(() => dictionary.Add("bad-key", "Three"));
        Assert.Throws<ArgumentException>(() => dictionary.Add(3, 4));
        Assert.Throws<ArgumentException>(() => dictionary["bad-key"] = "Three");
        Assert.Throws<ArgumentException>(() => dictionary[3] = 4);
    }

    [Fact]
    public void KeyAndValueCollectionAdapters_CopyTo_CoverTypedObjectAndInvalidArrays()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        ICollection keyCollection = (ICollection)dictionary.Keys;
        var keyArray = new int[2];
        keyCollection.CopyTo(keyArray, 0);

        Assert.Contains(1, keyArray);
        Assert.Contains(2, keyArray);

        var keyObjects = new object[2];
        keyCollection.CopyTo(keyObjects, 0);

        Assert.Contains(1, keyObjects);
        Assert.Contains(2, keyObjects);
        Assert.Throws<ArgumentException>(() => keyCollection.CopyTo(new double[2], 0));

        ICollection valueCollection = (ICollection)dictionary.Values;
        var valueArray = new string[2];
        valueCollection.CopyTo(valueArray, 0);

        Assert.Contains("One", valueArray);
        Assert.Contains("Two", valueArray);

        var valueObjects = new object[2];
        valueCollection.CopyTo(valueObjects, 0);

        Assert.Contains("One", valueObjects);
        Assert.Contains("Two", valueObjects);
        Assert.Throws<ArgumentException>(() => valueCollection.CopyTo(new Uri[2], 0));
    }

    [Fact]
    public void ValueCollection_ContainsMissingValueAndEnumeratorReachesEnd()
    {
        var dictionary = new SwiftDictionary<int, string>
        {
            [1] = "One",
            [2] = "Two"
        };

        ICollection<string> values = dictionary.Values;

        Assert.False(values.Contains("Missing"));

        using IEnumerator<string> enumerator = values.GetEnumerator();
        Assert.True(enumerator.MoveNext());
        Assert.True(enumerator.MoveNext());
        Assert.False(enumerator.MoveNext());
        Assert.Null(enumerator.Current);
    }

    [Fact]
    public void SwiftDictionary_CanHandle_DeterministicBulkInserts()
    {
        var swiftDictionary = new SwiftDictionary<string, int>();
        const int itemCount = 4096;

        for (int i = 0; i < itemCount; i++)
            swiftDictionary.Add($"key-{i:0000}", i);

        Assert.Equal(itemCount, swiftDictionary.Count);
        Assert.Equal(0, swiftDictionary["key-0000"]);
        Assert.Equal(2048, swiftDictionary["key-2048"]);
        Assert.Equal(4095, swiftDictionary["key-4095"]);
    }

    private const int RandomStringKeyCount = 1000;

    [Fact]
    public void Add_RandomStringKeys_AddsElements()
    {
        var dictionary = new SwiftDictionary<string, string>();
        var keys = new HashSet<string>();

        for (int i = 0; i < RandomStringKeyCount; i++)
        {
            string key = GenerateUniqueRandomKey(keys.Add);

            string value = TestHelper.GenerateRandomString(20);
            dictionary.Add(key, value);

            Assert.Equal(value, dictionary[key]);
        }

        Assert.Equal(RandomStringKeyCount, dictionary.Count);
    }

    [Fact]
    public void ContainsKey_RandomStringKeys_ReturnsTrue()
    {
        var dictionary = new SwiftDictionary<string, string>();
        var keys = new List<string>();

        for (int i = 0; i < RandomStringKeyCount; i++)
        {
            string key = GenerateUniqueRandomKey(key => !dictionary.ContainsKey(key));

            string value = TestHelper.GenerateRandomString(20);
            dictionary.Add(key, value);
            keys.Add(key);
        }

        foreach (var key in keys)
        {
            Assert.True(dictionary.ContainsKey(key));
        }
    }

    [Fact]
    public void Remove_RandomStringKeys_RemovesElements()
    {
        var dictionary = new SwiftDictionary<string, string>();
        var keys = new List<string>();

        for (int i = 0; i < RandomStringKeyCount; i++)
        {
            string key = GenerateUniqueRandomKey(key => !dictionary.ContainsKey(key));

            string value = TestHelper.GenerateRandomString(20);
            dictionary.Add(key, value);
            keys.Add(key);
        }

        foreach (var key in keys)
        {
            bool removed = dictionary.Remove(key);
            Assert.True(removed);
        }

        Assert.Empty(dictionary);
    }

    [Fact]
    public void TryGetValue_RandomStringKeys_ReturnsCorrectValues()
    {
        var dictionary = new SwiftDictionary<string, string>();
        var keyValuePairs = new Dictionary<string, string>();

        for (int i = 0; i < RandomStringKeyCount; i++)
        {
            string key = GenerateUniqueRandomKey(key => !dictionary.ContainsKey(key));

            string value = TestHelper.GenerateRandomString(20);
            dictionary.Add(key, value);
            keyValuePairs.Add(key, value);
        }

        foreach (var kvp in keyValuePairs)
        {
            bool found = dictionary.TryGetValue(kvp.Key, out string value);
            Assert.True(found);
            Assert.Equal(kvp.Value, value);
        }
    }

    private static string GenerateUniqueRandomKey(Func<string, bool> accept)
    {
        // Allow a full fixture's worth of draws for one key before treating the generator as stalled.
        for (int attempt = 0; attempt < RandomStringKeyCount; attempt++)
        {
            string key = TestHelper.GenerateRandomString(10);
            if (accept(key))
                return key;
        }

        throw new InvalidOperationException($"No unique random key after {RandomStringKeyCount} draws.");
    }

    [Fact]
    public void TestSerializationDeserialization_EmptyDictionary()
    {
        // Create an empty SwiftDictionary
        var originalDict = new SwiftDictionary<string, int>();

        var jsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };
        var json = JsonSerializer.SerializeToUtf8Bytes(originalDict, jsonOptions);
        var deserializedDict = JsonSerializer.Deserialize<SwiftDictionary<string, int>>(json, jsonOptions);

        // Verify that the deserialized dictionary is empty
        Assert.Empty(deserializedDict);
        Assert.NotNull(deserializedDict);

        // Verify that we can add entries to the deserialized dictionary
        deserializedDict.Add("test", 1);
        Assert.Single(deserializedDict);
        Assert.Equal(1, deserializedDict["test"]);
    }

#if !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
    [Fact]
    public void SwiftDictionary_MemoryPackSerialization_RoundTripMaintainsData()
    {
        var originalValue = new SwiftDictionary<string, int>
        {
            { "one", 1 },
            { "two", 2 },
            { "three", 3 }
        };

        byte[] bytes = MemoryPackSerializer.Serialize(originalValue);
        SwiftDictionary<string, int> deserializedValue = MemoryPackSerializer.Deserialize<SwiftDictionary<string, int>>(bytes);

        // Check that deserialized values match the original
        Assert.Equal(originalValue.Count, deserializedValue.Count);
        Assert.Equal(originalValue, deserializedValue);
    }
#endif

    [Fact]
    public void Dictionary_CustomComparer_RoundTrip()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;

        var dict = new SwiftDictionary<string, int>(8, comparer)
        {
            { "Hello", 1 }
        };

        byte[] json = JsonSerializer.SerializeToUtf8Bytes(dict);

        var result = JsonSerializer.Deserialize<SwiftDictionary<string, int>>(json);

        Assert.Same(comparer, result.Comparer);
        Assert.Contains("hello", result);
        Assert.Equal(1, result["hello"]);
    }

    [Fact]
    public void Dictionary_SetComparer_RehashesEntriesOutsideInitialProbeSample()
    {
        var comparer = new SelectiveIntHashComparer((15, 14));
        var dictionary = new SwiftDictionary<int, string>(16, comparer);

        for (int i = 0; i < 8; i++)
            dictionary.Add(i, $"Value {i}");

        dictionary.Add(15, "Target");

        byte[] json = JsonSerializer.SerializeToUtf8Bytes(dictionary.State);
        var state = JsonSerializer.Deserialize<SwiftDictionaryState<int, string>>(json);
        var result = new SwiftDictionary<int, string>(state);

        Assert.True(result.ContainsKey(15));

        result.SetComparer(comparer);

        Assert.True(result.ContainsKey(15));
        Assert.Equal("Target", result[15]);
    }

    [Fact]
    public void Dictionary_SetComparer_WithSameComparer_IsNoOp()
    {
        var comparer = new SelectiveIntHashComparer((1, 0), (9, 0));
        var dictionary = new SwiftDictionary<int, string>(8, comparer)
        {
            [1] = "One",
            [9] = "Nine"
        };

        dictionary.SetComparer(comparer);

        Assert.Equal(2, dictionary.Count);
        Assert.Equal("One", dictionary[1]);
        Assert.Equal("Nine", dictionary[9]);
    }

    private enum KeyOperation { Lookup, Remove, Indexer }

    private static void AssertValueKeyAllocation<TKey>(TKey present, TKey missing, KeyOperation operation)
        where TKey : struct
    {
        var dictionary = new SwiftDictionary<TKey, int>(8) { { present, 17 } };
        const int iterations = 256;
        _ = MeasureValueKeyOperations(dictionary, present, missing, operation, iterations, out bool warmed);
        Assert.True(warmed);

        long allocated = MeasureValueKeyOperations(
            dictionary, present, missing, operation, iterations, out bool succeeded);

        Assert.True(succeeded);
        Assert.Single(dictionary);
        Assert.Equal(17, dictionary[present]);
        Assert.Equal(0L, allocated);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static long MeasureValueKeyOperations<TKey>(
        SwiftDictionary<TKey, int> dictionary,
        TKey present,
        TKey missing,
        KeyOperation operation,
        int iterations,
        out bool succeeded)
        where TKey : struct
    {
        succeeded = true;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < iterations; i++)
        {
            switch (operation)
            {
                case KeyOperation.Lookup:
                    succeeded &= dictionary.TryGetValue(present, out int value) && value == 17;
                    succeeded &= !dictionary.TryGetValue(missing, out int absent) && absent == 0;
                    break;
                case KeyOperation.Remove:
                    succeeded &= dictionary.Remove(present);
                    succeeded &= !dictionary.Remove(missing);
                    succeeded &= dictionary.Add(present, 17);
                    break;
                case KeyOperation.Indexer:
                    succeeded &= dictionary[present] == 17;
                    break;
                default:
                    succeeded = false;
                    break;
            }
        }
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static void AssertNullKeyQueries<TKey>(TKey present)
    {
        var dictionary = new SwiftDictionary<TKey, int>(8, new NonNullKeyComparer<TKey>()) { { present, 17 } };
        var enumerator = dictionary.GetEnumerator();

        Assert.False(dictionary.TryGetValue(default(TKey), out int value));
        Assert.Equal(0, value);
        Assert.False(dictionary.ContainsKey(default(TKey)));
        Assert.False(dictionary.Remove(default(TKey)));
        var nullPair = new KeyValuePair<TKey, int>(default, 17);
        bool containsNullPair = dictionary.Contains(nullPair);
        Assert.False(containsNullPair);
        Assert.False(dictionary.Remove(nullPair));
        Assert.Throws<KeyNotFoundException>(() => dictionary[default(TKey)]);
        Assert.Throws<ArgumentNullException>(() => dictionary.Add(default(TKey), 23));
        Assert.Throws<ArgumentNullException>(() => dictionary[default(TKey)] = 23);
        Assert.Single(dictionary);
        Assert.Equal(17, dictionary[present]);
        Assert.True(enumerator.MoveNext());
        Assert.Equal(present, enumerator.Current.Key);
        Assert.False(enumerator.MoveNext());
        Assert.True(dictionary.Remove(present));
        Assert.Empty(dictionary);
    }

    private sealed class InvalidCastStringObject(InvalidCastException failure)
    {
        public override string ToString() => throw failure;
    }

    private sealed class NonNullKeyComparer<TKey> : IEqualityComparer<TKey>
    {
        public bool Equals(TKey left, TKey right)
        {
            Assert.NotNull(left);
            Assert.NotNull(right);
            return EqualityComparer<TKey>.Default.Equals(left, right);
        }

        public int GetHashCode(TKey key)
        {
            Assert.NotNull(key);
            return EqualityComparer<TKey>.Default.GetHashCode(key);
        }
    }

    // Synthetic wide value key exercises boxing cost without taking a GridForge dependency.
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Size = 96)]
    private readonly struct WideKey : IEquatable<WideKey>
    {
        private readonly long _value;

        public WideKey(long value) => _value = value;
        public bool Equals(WideKey other) => _value == other._value;
        public override bool Equals(object obj) => obj is WideKey other && Equals(other);
        public override int GetHashCode() => _value.GetHashCode();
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
}
