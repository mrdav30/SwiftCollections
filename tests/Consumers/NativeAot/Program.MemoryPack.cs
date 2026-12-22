#if NATIVEAOT && !SWIFTCOLLECTIONS_DISABLE_MEMORYPACK
using System;
using Chronicler;
using Chronicler.Serialization;
using FixedMathSharp;
using MemoryPack;

namespace SwiftCollections.Tests.NativeAot;

internal static partial class Program
{
    private static void CheckBinary(bool save)
    {
        // Ticket and sorted fixtures predate the MemoryPack 1.22.0 upgrade.
        const string tickets = "AQQBAAAABwAAAAEAAAABAAAAAgAAAAIAAAABAAAAAQAAAAAAAAA=";
        const string sorted = "AwEAAQAAAAQB4////xwAAABsc2YucnVudGltZS1vcmRlcmluZy1kZWZhdWx0AQAAAAAAAQMAAAD8////AQAAAAMAAAA=";
        const string names = "AwEAAQAAAAQD4f///x4AAABsc2Yuc3RyaW5nLW9yZGluYWwtaWdub3JlLWNhc2UBAAAAAAABAQAAAPr///8FAAAAQWxwaGE=";
        MemoryPackFormatterProvider.Register<SwiftDenseTicketMapState<int>>();
        MemoryPackFormatterProvider.Register<SwiftDenseTicketMap<int>>();
        MemoryPackFormatterProvider.Register<SwiftArrayState<int>>();
        SwiftSortedList<int>.RegisterFormatter();
        MemoryPackFormatterProvider.Register<SwiftArrayState<string>>();
        SwiftHashSet<string>.RegisterFormatter();

        if (save)
        {
            CheckBytes(MemoryPackSerializer.Serialize(CreateTickets()), tickets);
            CheckBytes(MemoryPackSerializer.Serialize(new SwiftSortedList<int> { 3, -4, 1 }), sorted);
            CheckBytes(MemoryPackSerializer.Serialize(new SwiftHashSet<string>(StringComparer.OrdinalIgnoreCase) { "Alpha" }), names);
            return;
        }

        CheckTickets(MemoryPackSerializer.Deserialize<SwiftDenseTicketMap<int>>(Convert.FromBase64String(tickets))!);
        CheckNames(MemoryPackSerializer.Deserialize<SwiftHashSet<string>>(Convert.FromBase64String(names))!);
        var ranks = MemoryPackSerializer.Deserialize<SwiftSortedList<int>>(Convert.FromBase64String(sorted))!;
        ranks.Add(2);
        if (ranks is not [-4, 1, 2, 3])
            throw new InvalidOperationException("Binary ordering did not survive insertion.");
    }

    private static void CheckFixedLists(bool save, bool record)
    {
        MemoryPackFormatterProvider.Register<SwiftArrayState<Fixed64>>();
        MemoryPackFormatterProvider.Register<SwiftList<Fixed64>>();
        CheckList(record ? "AQEBAQAAAP7///8BAAAAdhYAAAABAQIAAAAAAAAAAQAAAAAAAAD9////" : "AQECAAAAAAAAAAEAAAAAAAAA/f///w==",
            [Fixed64.One, (Fixed64)(-3)]);
        CheckList(record ? "AQEBAQAAAP7///8BAAAAdgYAAAABAQAAAAA=" : "AQEAAAAA", []);

        void CheckList(string fixture, Fixed64[] expected)
        {
            if (save)
            {
                var list = new SwiftList<Fixed64>(expected);
                CheckBytes(record
                    ? MemoryPackRecordSerializer.Serialize(new ListRecord { Items = list })
                    : MemoryPackSerializer.Serialize(list), fixture);
                return;
            }

            byte[] bytes = Convert.FromBase64String(fixture);
            SwiftList<Fixed64>? restored;
            if (record)
            {
                var target = new ListRecord();
                MemoryPackRecordSerializer.Populate(target, bytes);
                restored = target.Items;
            }
            else
                restored = MemoryPackSerializer.Deserialize<SwiftList<Fixed64>>(bytes);

            if (restored is null || restored.Count != expected.Length)
                throw new InvalidOperationException("Restored fixed-point list is missing or has the wrong length.");
            restored.Add(Fixed64.MaxValue);
            if (restored.Count != expected.Length + 1 || restored[expected.Length] != Fixed64.MaxValue)
                throw new InvalidOperationException("Restored list did not accept an append.");
            for (int i = 0; i < expected.Length; i++)
                if (restored[i] != expected[i])
                    throw new InvalidOperationException("Restored fixed-point value changed.");
        }
    }

    private sealed class ListRecord : IRecordable
    {
        public SwiftList<Fixed64> Items = null!;
        public void RecordData(IChronicler chronicler) => chronicler.LookValue(ref Items, "v");
    }

    private static void CheckBytes(byte[] bytes, string expected)
    {
        string actual = Convert.ToBase64String(bytes);
        if (actual != expected)
            throw new InvalidOperationException($"MemoryPack bytes changed from {expected} to {actual}.");
    }
}
#endif
