using System;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using Chronicler.Serialization;
#if NATIVEAOT
using FixedMathSharp;
using SwiftCollections.Query;
#endif
using SwiftCollections.Lazy;
using SwiftCollections.Pool;
using SwiftCollections.Serialization;

namespace SwiftCollections.Tests.NativeAot;

internal static partial class Program
{
    private static void Main(string[] args)
    {
        if (RuntimeFeature.IsDynamicCodeSupported || JsonSerializer.IsReflectionEnabledByDefault)
            throw new InvalidOperationException("Run with dynamic code and JSON reflection disabled.");

        if (args is ["pools"])
        {
            RejectArrayPoolCapacity(0);
            RejectArrayPoolCapacity(-1);
            var abandoned = AbandonLazyValues();
            var (listLease, mapLease) = RentFromTemporaryOwners();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            if (abandoned.DisposeCalled)
                throw new InvalidOperationException("An abandoned lazy wrapper disposed its managed value.");
            listLease.Dispose();
            mapLease.Dispose();
            CheckLazyPools();
            Console.WriteLine("Array pool validation, lazy lifetime and pool reuse passed.");
            return;
        }

#if NATIVEAOT && !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
        if (args is ["binary-save" or "binary-load" or "record-save" or "record-load"])
        {
            bool save = args[0] is "binary-save" or "record-save";
            bool record = args[0] is "record-save" or "record-load";
            CheckFixedLists(save, record);
            if (!record)
                CheckBinary(save);
            Console.WriteLine($"NativeAOT {args[0]} passed.");
            return;
        }
#endif

        // Separate processes ensure that saving cannot prime the first read.
        ReadOnlySpan<byte> keys = """{"State":{"Items":[7,2,17]}}"""u8;
        ReadOnlySpan<byte> tickets = """{"State":{"DenseValues":[7],"DenseSlots":[1],"SlotGenerations":[2,1],"FreeSlots":[0]}}"""u8;
        ReadOnlySpan<byte> sorted = """{"FormatVersion":1,"Comparers":[{"Role":1,"Id":"lsf.runtime-ordering-default","Version":1,"Config":""}],"State":{"Items":[null,{"Value":1},{"Value":3}]}}"""u8;
        ReadOnlySpan<byte> set = """{"FormatVersion":1,"Comparers":[{"Role":3,"Id":"lsf.string-ordinal-ignore-case","Version":1,"Config":""}],"State":{"Items":["Alpha"]}}"""u8;
        var options = new JsonSerializerOptions();
        options.Converters.Add(new StateJsonConverter<SwiftList<int>, SwiftArrayState<int>>(
            static state => new SwiftList<int>(state)));
        options.Converters.Add(new StateJsonConverter<SwiftDenseTicketMap<int>, SwiftDenseTicketMapState<int>>(
            static state => new SwiftDenseTicketMap<int>(state)));
        options.Converters.Add(SwiftCollectionJsonConverters.ForSortedList<Rank?>(SwiftComparerRegistry.Empty));
        options.Converters.Add(SwiftCollectionJsonConverters.ForSortedList<Unrelated?>(SwiftComparerRegistry.Empty));
        options.Converters.Add(SwiftCollectionJsonConverters.ForHashSet<string>(SwiftComparerRegistry.Empty));
        var json = new HostJson(options);

        switch (args)
        {
            case ["save"]:
                if (!keys.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(new SwiftList<int> { 7, 2, 17 }, json.Keys)))
                    throw new InvalidOperationException("Key list JSON changed.");
                if (!tickets.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(CreateTickets(), json.Tickets)))
                    throw new InvalidOperationException("Ticket map JSON changed.");
                var ranks = new SwiftSortedList<Rank?> { new Rank(3), null, new Rank(1) };
                var names = new SwiftHashSet<string>(StringComparer.OrdinalIgnoreCase) { "Alpha" };
                if (!sorted.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(ranks, json.Ranks)) ||
                    !set.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(names, json.Names)))
                    throw new InvalidOperationException("Collection wire format changed.");
                try
                {
                    JsonSerializer.Serialize(new SwiftSortedList<Unrelated?>(), json.Unsupported);
                    throw new InvalidOperationException("An unrelated comparison contract was accepted.");
                }
                catch (NotSupportedException error) when (error.Message.Contains("no supported persistence rule")) { }
                break;

            case ["load"]:
                var restoredKeys = JsonSerializer.Deserialize(keys, json.Keys)!;
                if (restoredKeys is not [7, 2, 17])
                    throw new InvalidOperationException("Key order changed during restore.");
#if NATIVEAOT
                CheckSpatialQueries(restoredKeys);
#endif
                CheckTickets(JsonSerializer.Deserialize(tickets, json.Tickets)!);
                var restored = JsonSerializer.Deserialize(sorted, json.Ranks)!;
                restored.Add(new Rank(2));
                if (restored is not [null, { Value: 1 }, { Value: 2 }, { Value: 3 }])
                    throw new InvalidOperationException("Nullable ordering did not survive insertion.");
                CheckNames(JsonSerializer.Deserialize(set, json.Names)!);

                // Direct reads can also start with mutable options and a caller-supplied resolver.
                var reader = new Utf8JsonReader(set);
                reader.Read();
                var converter = SwiftCollectionJsonConverters.ForHashSet<string>(SwiftComparerRegistry.Empty);
                var direct = converter.Read(ref reader, typeof(SwiftHashSet<string>),
                    new JsonSerializerOptions { TypeInfoResolver = json });
                if (direct is null || !direct.Contains("ALPHA"))
                    throw new InvalidOperationException("Direct state lookup lost the supplied metadata.");
                break;

            default:
                throw new ArgumentException("Unknown operation.");
        }

        try
        {
            new SwiftCollectionJsonConverterFactory().CreateConverter(typeof(SwiftHashSet<Guid>), options);
            throw new InvalidOperationException("The reflection factory accepted a NativeAOT request.");
        }
        catch (NotSupportedException error) when (error.Message.Contains("Register a closed converter")) { }
        Console.WriteLine($"Reflection-free {args[0]} passed.");
    }

    private static void CheckNames(SwiftHashSet<string> names)
    {
        if (!names.TryGetValue("ALPHA", out var original) || original != "Alpha" ||
            names.Add("alpha") || !names.Add("Beta") || names.Count != 2)
            throw new InvalidOperationException("Set equality or stored spelling changed during restore.");
    }

    private static SwiftDenseTicketMap<int> CreateTickets()
    {
        var map = new SwiftDenseTicketMap<int>();
        var removed = map.Add(5);
        map.Add(7);
        map.Remove(removed);
        return map;
    }

    private static void CheckTickets(SwiftDenseTicketMap<int> map)
    {
        var stale = new SwiftTicket(0, 1);
        var live = new SwiftTicket(1, 1);
        if (map.Count != 1 || map.IsValid(stale) || !map.TryGet(live, out int value) || value != 7)
            throw new InvalidOperationException("Ticket identity changed during restore.");

        var next = map.Add(11);
        if (next != new SwiftTicket(0, 2) || map.IsValid(stale) ||
            map.Count != 2 || map.GetTicketAt(0) != live || map.GetTicketAt(1) != next ||
            !map.TryGet(next, out value) || value != 11 || !map.TryGet(live, out value) || value != 7)
            throw new InvalidOperationException("Ticket reuse lost a value or revived a stale handle.");
    }

#if NATIVEAOT
    private static void CheckSpatialQueries(SwiftList<int> keys)
    {
        var xy = new SwiftFixedSpatialHash2D<int>(1, Fixed64.One);
        var xyz = new SwiftFixedSpatialHash<int>(1, Fixed64.One);
        var area = new FixedBoundVolume2D(new Vector2d(-1, -1), new Vector2d(1, 1));
        var volume = new FixedBoundVolume(new Vector3d(-1, -1, -1), new Vector3d(1, 1, 1));
        foreach (int key in keys)
            if (!xy.Insert(key, area) || !xyz.Insert(key, volume))
                throw new InvalidOperationException("Spatial insertion failed.");

        // Every key spans multiple cells. Each query must visit it exactly once, in order.
        var hits = new SwiftList<int>();
        for (int i = 0; i < 2; i++)
        {
            hits.Clear();
            xy.Query(area, hits);
            if (hits is not [7, 2, 17])
                throw new InvalidOperationException("2D query order changed.");
            hits.Clear();
            xyz.Query(volume, hits);
            if (hits is not [7, 2, 17])
                throw new InvalidOperationException("3D query order changed.");
        }
    }
#endif

    // Let the failed construction leave the stack before forcing finalization.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RejectArrayPoolCapacity(int capacity)
    {
        try
        {
            _ = new SwiftArrayPool<int>(poolMaxCapacity: capacity);
        }
        catch (ArgumentOutOfRangeException ex) when (ex.ParamName == "poolMaxCapacity")
        {
            return;
        }

        throw new InvalidOperationException($"Array pool accepted capacity {capacity}.");
    }

    // Drop the failed and initialized wrappers but retain the value to detect even a swallowed exception.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ThrowingResource AbandonLazyValues()
    {
        try
        {
            _ = new SwiftLazyDisposable<ThrowingResource>(null!);
            throw new InvalidOperationException("Lazy construction accepted a null factory.");
        }
        catch (ArgumentNullException ex) when (ex.ParamName == "valueFactory") { }

        try
        {
            _ = new SwiftLazyDisposable<ThrowingResource>((LazyThreadSafetyMode)(-1));
            throw new InvalidOperationException("Lazy construction accepted an invalid mode.");
        }
        catch (ArgumentOutOfRangeException ex) when (ex.ParamName == "mode") { }

        return new SwiftLazyDisposable<ThrowingResource>(() => new ThrowingResource()).Value;
    }

    private sealed class ThrowingResource : IDisposable
    {
        public bool DisposeCalled { get; private set; }

        public void Dispose()
        {
            DisposeCalled = true;
            throw new InvalidOperationException("A finalizer called user disposal code.");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (IDisposable List, IDisposable Map) RentFromTemporaryOwners() =>
        (new SwiftListPool<int>().Get(out _), new SwiftSparseMapPool<int>().Get(out _));

    private static void CheckLazyPools()
    {
        using var lazy = new SwiftLazyDisposable<Resource>();
        if (lazy.IsValueCreated || !ReferenceEquals(lazy.Value, lazy.Value))
            throw new InvalidOperationException("Lazy default construction did not produce a single value.");

        var pool = SwiftListPool<int>.Shared;
        var first = pool.Rent();
        first.Add(42);
        pool.Release(first);
        using var lease = pool.Get(out var next);
        if (!ReferenceEquals(first, next) || next.Count != 0)
            throw new InvalidOperationException("The shared pool did not reuse the cleared list.");
    }

    // Only Lazy<T> constructs this type. A direct new expression would hide a trimmed constructor.
    private sealed class Resource : IDisposable
    {
        public void Dispose() { }
    }

    private readonly record struct Rank(int Value) : IComparable<Rank>
    {
        public int CompareTo(Rank other) => Value.CompareTo(other.Value);
    }

    private readonly struct Unrelated : IComparable<int>
    {
        public int CompareTo(int other) => 0;
    }

    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(SwiftList<int>), TypeInfoPropertyName = "Keys")]
    [JsonSerializable(typeof(SwiftArrayState<int>))]
    [JsonSerializable(typeof(SwiftDenseTicketMap<int>), TypeInfoPropertyName = "Tickets")]
    [JsonSerializable(typeof(SwiftDenseTicketMapState<int>))]
    [JsonSerializable(typeof(SwiftSortedList<Rank?>), TypeInfoPropertyName = "Ranks")]
    [JsonSerializable(typeof(SwiftArrayState<Rank?>))]
    [JsonSerializable(typeof(SwiftSortedList<Unrelated?>), TypeInfoPropertyName = "Unsupported")]
    [JsonSerializable(typeof(SwiftArrayState<Unrelated?>))]
    [JsonSerializable(typeof(SwiftHashSet<string>), TypeInfoPropertyName = "Names")]
    [JsonSerializable(typeof(SwiftArrayState<string>))]
    private partial class HostJson : JsonSerializerContext { }
}
