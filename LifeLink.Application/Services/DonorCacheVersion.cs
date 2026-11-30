namespace LifeLink.Application.Services;

public sealed class DonorCacheVersion
{
    private long _version;

    public long Current => Interlocked.Read(ref _version);

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
    }
}