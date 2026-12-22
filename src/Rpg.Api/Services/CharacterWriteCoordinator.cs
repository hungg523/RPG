namespace Rpg.Api.Services;

/// <summary>
/// Fixed-stripe async lock coordinator eliminating unbounded ConcurrentDictionary SemaphoreSlim leaks
/// and unifying per-character persistence, eviction, and economy mutation ordering.
/// </summary>
public sealed class CharacterWriteCoordinator
{
    private const int StripeCount = 256;
    private readonly SemaphoreSlim[] _characterStripes;
    private readonly SemaphoreSlim[] _resourceStripes;

    public CharacterWriteCoordinator()
    {
        _characterStripes = new SemaphoreSlim[StripeCount];
        _resourceStripes = new SemaphoreSlim[StripeCount];
        for (int i = 0; i < StripeCount; i++)
        {
            _characterStripes[i] = new SemaphoreSlim(1, 1);
            _resourceStripes[i] = new SemaphoreSlim(1, 1);
        }
    }

    public async ValueTask<Releaser> AcquireCharacterAsync(Guid characterId, CancellationToken ct = default)
    {
        var sem = _characterStripes[GetIndex(characterId)];
        await sem.WaitAsync(ct).ConfigureAwait(false);
        return new Releaser(sem);
    }

    public async ValueTask<Releaser> AcquireResourceAsync(Guid resourceId, CancellationToken ct = default)
    {
        var sem = _resourceStripes[GetIndex(resourceId)];
        await sem.WaitAsync(ct).ConfigureAwait(false);
        return new Releaser(sem);
    }

    private static int GetIndex(Guid id) => (id.GetHashCode() & 0x7FFFFFFF) % StripeCount;

    public readonly struct Releaser : IAsyncDisposable
    {
        private readonly SemaphoreSlim _semaphore;
        public Releaser(SemaphoreSlim semaphore) => _semaphore = semaphore;
        public ValueTask DisposeAsync()
        {
            _semaphore.Release();
            return ValueTask.CompletedTask;
        }
    }
}
