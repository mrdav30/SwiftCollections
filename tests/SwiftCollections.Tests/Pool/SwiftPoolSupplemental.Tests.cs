using System;
using System.Collections.Generic;
using Xunit;

namespace SwiftCollections.Pool.Tests;

public class SwiftPoolSupplementalTests
{
    [Fact]
    public void SharedProperties_ReturnSingletonInstances()
    {
        Assert.Same(SwiftArrayPool<int>.Shared, SwiftArrayPool<int>.Shared);
        Assert.Same(SwiftDictionaryPool<int, int>.Shared, SwiftDictionaryPool<int, int>.Shared);
        Assert.Same(SwiftHashSetPool<int>.Shared, SwiftHashSetPool<int>.Shared);
        Assert.Same(SwiftListPool<int>.Shared, SwiftListPool<int>.Shared);
        Assert.Same(SwiftPackedSetPool<int>.Shared, SwiftPackedSetPool<int>.Shared);
        Assert.Same(SwiftQueuePool<int>.Shared, SwiftQueuePool<int>.Shared);
        Assert.Same(SwiftSparseMapPool<int>.Shared, SwiftSparseMapPool<int>.Shared);
        Assert.Same(SwiftStackPool<int>.Shared, SwiftStackPool<int>.Shared);
    }

    [Fact]
    public void SwiftArrayPool_ReleaseWithoutMatchingSizePool_ClearsTheArray()
    {
        var pool = new SwiftArrayPool<int>();
        int[] values = { 1, 2, 3 };

        pool.Release(values);

        Assert.Equal(new[] { 0, 0, 0 }, values);
    }

    [Fact]
    public void SwiftObjectPool_TracksCountsAndSupportsBulkRelease()
    {
        int destroyed = 0;
        var pool = new SwiftObjectPool<SwiftCollections.Tests.DisposableSpy>(
            createFunc: () => new SwiftCollections.Tests.DisposableSpy(),
            actionOnDestroy: _ => destroyed++,
            maxSize: 1);

        {
            using SwiftPooledObject<SwiftCollections.Tests.DisposableSpy> lease =
                pool.Rent(out SwiftCollections.Tests.DisposableSpy leased);

            Assert.NotNull(leased);
            Assert.Equal(1, pool.CountAll);
            Assert.Equal(1, pool.CountActive);
            Assert.Equal(0, pool.CountInactive);
        }

        Assert.Equal(1, pool.CountAll);
        Assert.Equal(0, pool.CountActive);
        Assert.Equal(1, pool.CountInactive);

        SwiftCollections.Tests.DisposableSpy first = pool.Rent();
        SwiftCollections.Tests.DisposableSpy second = pool.Rent();

        Assert.Equal(2, pool.CountAll);
        Assert.Equal(2, pool.CountActive);

        pool.Release(new[] { first, second });

        Assert.Equal(1, pool.CountAll);
        Assert.Equal(0, pool.CountActive);
        Assert.Equal(1, pool.CountInactive);
        Assert.Equal(1, destroyed);
    }

    [Fact]
    public void SwiftObjectPool_RejectsNullReleaseAndStaysClosedAfterRepeatedDisposeAndClear()
    {
        var pool = new SwiftObjectPool<SwiftCollections.Tests.DisposableSpy>(() => new SwiftCollections.Tests.DisposableSpy());
        SwiftCollections.Tests.DisposableSpy item = pool.Rent();

        Assert.Throws<ArgumentNullException>(() => pool.Release((SwiftCollections.Tests.DisposableSpy)null));

        pool.Release(item);
        pool.Dispose();
        pool.Dispose();
        pool.Clear();

        Assert.Equal(0, pool.CountInactive);
        Assert.Equal(1, pool.CountAll);
        Assert.Throws<ObjectDisposedException>(() => pool.Rent());
    }

    [Fact]
    public void BaseCollectionPool_FlushAfterRentRecreatesPool()
    {
        var pool = new TestCollectionPool();
        List<int> list = pool.Rent();
        list.Add(1);
        pool.Release(list);

        pool.Flush();

        List<int> fresh = pool.Rent();

        Assert.Empty(fresh);
        Assert.NotSame(list, fresh);

        fresh.Add(2);
        pool.Release(fresh);

        List<int> reused = pool.Rent();

        Assert.Empty(reused);
    }

    [Fact]
    public void SwiftSparseMapPool_GetReturnsReusableLeaseAndDisposeIsIdempotent()
    {
        var pool = new SwiftSparseMapPool<int>();

        {
            using SwiftPooledObject<SwiftSparseMap<int>> lease = pool.Get(out SwiftSparseMap<int> map);

            map.Add(1, 10);
            Assert.Equal(10, map[1]);
        }

        SwiftSparseMap<int> reusedMap = pool.Rent();

        Assert.Empty(reusedMap);

        pool.Release(reusedMap);
        pool.Dispose();
        pool.Dispose();
        pool.Clear();

        Assert.Throws<ObjectDisposedException>(() => pool.Rent());
    }

    [Fact]
    public void CollectionPoolWrappers_DisposeTwiceAndRejectFurtherRent()
    {
        AssertDisposed(
            pool: new SwiftDictionaryPool<int, int>(),
            prime: pool =>
            {
                SwiftDictionary<int, int> dictionary = pool.Rent();
                dictionary.Add(1, 1);
                pool.Release(dictionary);
            },
            dispose: pool => pool.Dispose(),
            useAfterDispose: pool => pool.Rent());

        AssertDisposed(
            pool: new SwiftHashSetPool<int>(),
            prime: pool =>
            {
                SwiftHashSet<int> set = pool.Rent();
                set.Add(1);
                pool.Release(set);
            },
            dispose: pool => pool.Dispose(),
            useAfterDispose: pool => pool.Rent());

        AssertDisposed(
            pool: new SwiftListPool<int>(),
            prime: pool =>
            {
                SwiftList<int> list = pool.Rent();
                list.Add(1);
                pool.Release(list);
            },
            dispose: pool => pool.Dispose(),
            useAfterDispose: pool => pool.Rent());

        AssertDisposed(
            pool: new SwiftPackedSetPool<int>(),
            prime: pool =>
            {
                SwiftPackedSet<int> set = pool.Rent();
                set.Add(1);
                pool.Release(set);
            },
            dispose: pool => pool.Dispose(),
            useAfterDispose: pool => pool.Rent());

        AssertDisposed(
            pool: new SwiftStackPool<int>(),
            prime: pool =>
            {
                SwiftStack<int> stack = pool.Rent();
                stack.Push(1);
                pool.Release(stack);
            },
            dispose: pool => pool.Dispose(),
            useAfterDispose: pool => pool.Rent());
    }

    [Fact]
    public void CollectionPoolWrappers_NullReleaseAndClearAfterDisposeAreNoOps()
    {
        var dictionaryPool = new SwiftDictionaryPool<int, int>();
        dictionaryPool.Release(null);
        dictionaryPool.Dispose();
        dictionaryPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => dictionaryPool.Release(new SwiftDictionary<int, int>()));

        var hashSetPool = new SwiftHashSetPool<int>();
        hashSetPool.Release(null);
        hashSetPool.Dispose();
        hashSetPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => hashSetPool.Release(new SwiftHashSet<int>()));

        var listPool = new SwiftListPool<int>();
        listPool.Release(null);
        listPool.Dispose();
        listPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => listPool.Release(new SwiftList<int>()));

        var packedSetPool = new SwiftPackedSetPool<int>();
        packedSetPool.Release(null);
        packedSetPool.Dispose();
        packedSetPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => packedSetPool.Release(new SwiftPackedSet<int>()));

        var sparseMapPool = new SwiftSparseMapPool<int>();
        sparseMapPool.Release(null);
        sparseMapPool.Dispose();
        sparseMapPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => sparseMapPool.Release(new SwiftSparseMap<int>()));

        var stackPool = new SwiftStackPool<int>();
        stackPool.Release(null);
        stackPool.Dispose();
        stackPool.Clear();
        Assert.Throws<ObjectDisposedException>(() => stackPool.Release(new SwiftStack<int>()));
    }

    private static void AssertDisposed<TPool, TValue>(TPool pool, Action<TPool> prime, Action<TPool> dispose, Func<TPool, TValue> useAfterDispose)
    {
        prime(pool);

        dispose(pool);
        dispose(pool);

        Assert.Throws<ObjectDisposedException>(() => _ = useAfterDispose(pool));
    }

    private sealed class TestCollectionPool : SwiftCollectionPool<List<int>, int>
    {
    }
}
