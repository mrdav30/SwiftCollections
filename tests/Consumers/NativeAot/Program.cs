using System;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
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
            CheckLazyPools();
            Console.WriteLine("Lazy initialization and pool reuse passed.");
            return;
        }

        // Separate processes ensure that saving cannot prime the first read.
        ReadOnlySpan<byte> sorted = """{"FormatVersion":1,"Comparers":[{"Role":1,"Id":"lsf.runtime-ordering-default","Version":1,"Config":""}],"State":{"Items":[null,{"Value":1},{"Value":3}]}}"""u8;
        ReadOnlySpan<byte> set = """{"FormatVersion":1,"Comparers":[{"Role":3,"Id":"lsf.string-ordinal-ignore-case","Version":1,"Config":""}],"State":{"Items":["Alpha"]}}"""u8;
        var options = new JsonSerializerOptions();
        options.Converters.Add(SwiftCollectionJsonConverters.ForSortedList<Rank?>(SwiftComparerRegistry.Empty));
        options.Converters.Add(SwiftCollectionJsonConverters.ForSortedList<Unrelated?>(SwiftComparerRegistry.Empty));
        options.Converters.Add(SwiftCollectionJsonConverters.ForHashSet<string>(SwiftComparerRegistry.Empty));
        var json = new HostJson(options);

        switch (args)
        {
            case ["save"]:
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
                var restored = JsonSerializer.Deserialize(sorted, json.Ranks)!;
                restored.Add(new Rank(2));
                if (restored is not [null, { Value: 1 }, { Value: 2 }, { Value: 3 }])
                    throw new InvalidOperationException("Nullable ordering did not survive insertion.");
                var lookup = JsonSerializer.Deserialize(set, json.Names)!;
                if (!lookup.Contains("ALPHA") || lookup.Add("alpha") || !lookup.Add("Beta") || lookup.Count != 2)
                    throw new InvalidOperationException("Set equality did not survive restore.");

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
                throw new ArgumentException("Expected save, load or pools.");
        }

        try
        {
            new SwiftCollectionJsonConverterFactory().CreateConverter(typeof(SwiftHashSet<Guid>), options);
            throw new InvalidOperationException("The reflection factory accepted a NativeAOT request.");
        }
        catch (NotSupportedException error) when (error.Message.Contains("Register a closed converter")) { }
        Console.WriteLine($"Reflection-free {args[0]} passed.");
    }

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
    [JsonSerializable(typeof(SwiftSortedList<Rank?>), TypeInfoPropertyName = "Ranks")]
    [JsonSerializable(typeof(SwiftArrayState<Rank?>))]
    [JsonSerializable(typeof(SwiftSortedList<Unrelated?>), TypeInfoPropertyName = "Unsupported")]
    [JsonSerializable(typeof(SwiftArrayState<Unrelated?>))]
    [JsonSerializable(typeof(SwiftHashSet<string>), TypeInfoPropertyName = "Names")]
    [JsonSerializable(typeof(SwiftArrayState<string>))]
    private partial class HostJson : JsonSerializerContext { }
}
