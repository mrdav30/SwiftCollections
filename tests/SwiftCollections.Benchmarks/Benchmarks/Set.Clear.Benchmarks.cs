using System.Collections.Generic;
using BenchmarkDotNet.Attributes;

namespace SwiftCollections.Benchmarks;

[MemoryDiagnoser]
public class SetClearBenchmarks
{
    // A small moving sphere traces about 13 voxels even after a much larger floor.
    private readonly int[] _keys = new int[13];
    private HashSet<int> _system;
    private SwiftHashSet<int> _swift;

    [Params(32, 2048, 8192)]
    public int Capacity;

    [GlobalSetup]
    public void Setup()
    {
        _system = new HashSet<int>(Capacity);
        _swift = new SwiftHashSet<int>(Capacity);
        for (int i = 0; i < _keys.Length; i++)
        {
            // An odd stride spreads keys across slots instead of filling a low prefix.
            int key = unchecked((i + 1) * -1640531527);
            _keys[i] = key;
            _system.Add(key);
            _swift.Add(key);
        }
    }

    [Benchmark(Baseline = true)]
    public int HashSet_ClearAndRefill()
    {
        _system.Clear();
        foreach (int key in _keys)
            _system.Add(key);
        return _system.Count;
    }

    [Benchmark]
    public int SwiftHashSet_ClearAndRefill()
    {
        _swift.Clear();
        foreach (int key in _keys)
            _swift.Add(key);
        return _swift.Count;
    }
}
