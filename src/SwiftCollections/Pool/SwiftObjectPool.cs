//=======================================================================
// SwiftObjectPool.cs
//=======================================================================
// MIT License, Copyright (c) 2024-present David Oravsky (mrdav30)
// See LICENSE file in the project root for full license information.
//=======================================================================

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Chronicler.Diagnostics;

namespace SwiftCollections.Pool;

/// <summary>
/// Caches reusable objects in concurrent storage with caller-managed ownership and lifecycle.
/// </summary>
/// <typeparam name="T">The type of object to pool. Must be a reference type.</typeparam>
/// <remarks>
/// Rented objects have exclusive caller ownership until returned exactly once. Foreign objects and double returns
/// are not detected and can break ownership/counts. Callback exceptions propagate; operations are not
/// transactional. Concurrent rents and returns share a bounded stack that grows on demand and reuses its
/// storage. Callbacks may run concurrently. Synchronize lifecycle operations and multi-counter reads externally.
/// </remarks>
public sealed class SwiftObjectPool<T> : IDisposable, ISwiftObjectPool<T> where T : class
{
    #region Fields

    private readonly SwiftStack<T> _pool = new();
    // A readonly field would acquire a copy of the lock.
    private SpinLock _gate = new(enableThreadOwnerTracking: false);
    private int _countAll;
    private readonly Func<T> _createFunc;
    private readonly Action<T>? _actionOnGet;
    private readonly Action<T>? _actionOnRelease;
    private readonly Action<T>? _actionOnDestroy;
    private readonly int _maxSize;

    private volatile bool _disposed;

    #endregion

    // Serialize only the inactive stack and its capacity check. Factories and callbacks
    // can re-enter the pool and must always run outside this scope.
    private readonly ref struct CacheScope
    {
        private readonly SwiftObjectPool<T> _owner;

        public CacheScope(SwiftObjectPool<T> owner)
        {
            _owner = owner;
            bool taken = false;
            owner._gate.Enter(ref taken);
        }

        // All stack access uses the same gate. Release ordering is sufficient here.
        public void Dispose() => _owner._gate.Exit(useMemoryBarrier: false);
    }

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the <see cref="T:SwiftCollections.Pool.SwiftObjectPool`1" /> class.
    /// </summary>
    /// <param name="createFunc">The retained factory, invoked only when a bucket is empty. Must be non-null and
    /// return a non-null object.</param>
    /// <param name="actionOnGet">Optional retained callback invoked after renting, before the object is returned
    /// to the caller.</param>
    /// <param name="actionOnRelease">Optional retained callback invoked before an object is cached or destroyed.
    /// Null performs no reset.</param>
    /// <param name="actionOnDestroy">Optional retained callback invoked for overflow and Clear, not Dispose. Null
    /// performs no destruction.</param>
    /// <param name="maxSize">The positive maximum number of inactive objects retained; active rentals are not
    /// limited. Concurrent returns respect this bound.</param>
    /// <exception cref="T:System.ArgumentOutOfRangeException">The configured inactive capacity is zero or
    /// negative.</exception>
    /// <exception cref="T:System.ArgumentNullException">createFunc is null.</exception>
    public SwiftObjectPool(
        Func<T> createFunc,
        Action<T>? actionOnGet = null,
        Action<T>? actionOnRelease = null,
        Action<T>? actionOnDestroy = null,
        int maxSize = 100)
    {
        ChronicleGuard.ThrowIfNull(createFunc, nameof(createFunc));
        ChronicleGuard.ThrowIfNegativeOrZero(maxSize, nameof(maxSize));

        _createFunc = createFunc;
        _actionOnGet = actionOnGet;
        _actionOnRelease = actionOnRelease;
        _actionOnDestroy = actionOnDestroy;
        _maxSize = maxSize;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the number of objects tracked by the pool, including active and inactive objects.
    /// </summary>
    /// <value>The total created, minus completed overflow returns and inactive objects removed by Clear.
    /// Dispose leaves this counter unchanged.</value>
    /// <remarks>
    /// With valid returns and successful rent/release callbacks, an undisposed pool tracks active rentals plus
    /// cached objects. Access requires external synchronization for consistent counts; foreign or duplicate
    /// returns can invalidate the arithmetic.
    /// </remarks>
    public int CountAll => Volatile.Read(ref _countAll);

    /// <summary>
    /// Gets the number of objects currently in use (rented from the pool).
    /// </summary>
    /// <value>CountAll minus CountInactive at the time of reading; not an atomic snapshot.</value>
    /// <remarks>
    /// A live-rental count requires an undisposed pool, valid returns, successful rent/release callbacks and
    /// externally synchronized access. After disposal, cached storage is empty but CountAll is retained, so this
    /// value no longer represents live rentals. Treat counts as diagnostics, not ownership validation.
    /// </remarks>
    public int CountActive => CountAll - CountInactive;

    /// <summary>
    /// Gets the number of objects currently available in the pool for rent.
    /// </summary>
    /// <value>The current number of cached objects available to rent; checked-out objects are excluded.</value>
    public int CountInactive
    {
        get
        {
            using (new CacheScope(this))
                return _pool.Count;
        }
    }

    #endregion

    #region Collection Manipulation

    /// <summary>
    /// Rents an object from the pool. If the pool is empty, a new object is created using the factory function.
    /// </summary>
    /// <returns>A cached or newly created object for exclusive caller use; return it once to this pool.</returns>
    /// <exception cref="T:System.ObjectDisposedException">This pool has been disposed.</exception>
    /// <exception cref="T:System.InvalidOperationException">The factory returns null.</exception>
    /// <remarks>
    /// Renting can invoke the factory and get callback. A callback exception can remove an object from the cache
    /// without returning it to the caller.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T Rent()
    {
        ChronicleGuard.ThrowIfDisposed(_disposed, nameof(SwiftObjectPool<T>));

        var obj = TakeInactive();
        if (obj is null)
        {
            obj = _createFunc();
            ChronicleGuard.ThrowIfTrue(obj is null, message: "Failed to create a new object.");
            Interlocked.Increment(ref _countAll);
        }

        _actionOnGet?.Invoke(obj);
        return obj;
    }

    private T? TakeInactive()
    {
        using (new CacheScope(this))
            return _pool.Count == 0 ? null : _pool.Pop();
    }

    /// <summary>
    /// Rents an object from the pool and wraps it in a <see cref="T:SwiftCollections.Pool.SwiftPooledObject`1" />
    /// for automatic release.
    /// </summary>
    /// <param name="value">Receives the rented object; use it only until the returned lease is disposed.</param>
    /// <returns>An owning lease whose disposal returns the out object at most once.</returns>
    /// <exception cref="T:System.ObjectDisposedException">This pool has been disposed.</exception>
    /// <exception cref="T:System.InvalidOperationException">The factory returns null.</exception>
    /// <remarks>
    /// Renting can invoke the factory and get callback. A callback exception can remove an object from the cache
    /// without returning it to the caller.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SwiftPooledObject<T> Rent(out T value) => Rent(out value, null);

    internal SwiftPooledObject<T> Rent(out T value, object? owner) => new(value = Rent(), this, owner);

    /// <summary>
    /// Releases an object back to the pool for reuse. If the pool has reached its maximum size, the object is
    /// destroyed using the configured destroy action.
    /// </summary>
    /// <param name="element">The object to return exactly once; do not use it afterward. Must be
    /// non-null.</param>
    /// <exception cref="T:System.ObjectDisposedException">The pool is disposed; wrapper null handling occurs
    /// after this check.</exception>
    /// <exception cref="T:System.ArgumentNullException">element is null.</exception>
    /// <remarks>
    /// Ownership returns to the pool. The release callback runs before caching; overflow invokes the destroy
    /// callback. Collection wrappers clear logical contents and preserve capacity; this does not promise full
    /// retained-reference cleanup of unused storage.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(T element)
    {
        ChronicleGuard.ThrowIfDisposed(_disposed, nameof(SwiftObjectPool<T>));
        ChronicleGuard.ThrowIfNull(element, nameof(element));

        _actionOnRelease?.Invoke(element);

        using (new CacheScope(this))
        {
            if (_pool.Count < _maxSize)
            {
                _pool.Push(element);
                return;
            }
        }

        _actionOnDestroy?.Invoke(element);
        Interlocked.Decrement(ref _countAll);
    }

    /// <summary>
    /// Releases all objects back to the pool for reuse. If the pool has reached its maximum size, objects are
    /// destroyed using the configured destroy action.
    /// </summary>
    /// <param name="elements">The sequence of objects to return one at a time; source storage is not retained.
    /// Null is not accepted.</param>
    /// <exception cref="T:System.ArgumentNullException">Thrown if any object in <paramref name="elements" /> is
    /// null.</exception>
    /// <exception cref="T:System.ObjectDisposedException">The pool is disposed; wrapper null handling occurs
    /// after this check.</exception>
    /// <exception cref="T:System.NullReferenceException">elements is null.</exception>
    /// <remarks>
    /// Ownership returns to the pool. Objects are released sequentially; an exception leaves earlier returns
    /// completed.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(IEnumerable<T> elements)
    {
        ChronicleGuard.ThrowIfDisposed(_disposed, nameof(SwiftObjectPool<T>));

        foreach (T item in elements)
            Release(item);
    }

    /// <summary>
    /// Removes up to the starting inactive count, invoking the destroy action for each removal if configured.
    /// </summary>
    /// <remarks>
    /// Stops when the cache is empty or the starting inactive count has been removed. A destroy callback
    /// can rent or return objects and change which objects remain cached. Active rentals remain counted.
    /// Each removal deducts the object from <see cref="CountAll"/> before invoking the callback. If a
    /// callback throws, completed removals remain in effect. Does nothing after disposal.
    /// </remarks>
    public void Clear()
    {
        if (_disposed) return;

        for (int remaining = CountInactive; remaining > 0 && TakeInactive() is { } obj; remaining--)
        {
            Interlocked.Decrement(ref _countAll);
            _actionOnDestroy?.Invoke(obj);
        }
    }

    #endregion

    #region IDisposable Implementation

    /// <summary>
    /// Drops cached objects and closes the pool.
    /// </summary>
    /// <remarks>
    /// Repeated calls do nothing. Drops cached objects without invoking actionOnDestroy and rejects subsequent
    /// Rent/Release. Checked-out objects are not reclaimed.
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
            return;

        using (new CacheScope(this))
            _pool.Clear();

        _disposed = true;
    }

    #endregion
}
