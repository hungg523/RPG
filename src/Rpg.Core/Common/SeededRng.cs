namespace Rpg.Core.Common;

/// <summary>
/// Deterministic Xoshiro256++ PRNG (`11` §8.4, `24` §6).
/// Ensures identical seed + input sequence yields bit-identical outcomes.
/// </summary>
public sealed class SeededRng
{
    private ulong _s0;
    private ulong _s1;
    private ulong _s2;
    private ulong _s3;

    public ulong Seed { get; }

    public SeededRng(ulong seed)
    {
        Seed = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        ulong sm = Seed;
        _s0 = SplitMix64(ref sm);
        _s1 = SplitMix64(ref sm);
        _s2 = SplitMix64(ref sm);
        _s3 = SplitMix64(ref sm);
    }

    public SeededRng(ulong seed, ulong s0, ulong s1, ulong s2, ulong s3)
    {
        Seed = seed;
        _s0 = s0;
        _s1 = s1;
        _s2 = s2;
        _s3 = s3;
    }

    public (ulong S0, ulong S1, ulong S2, ulong S3) GetState() => (_s0, _s1, _s2, _s3);

    public ulong NextUInt64()
    {
        ulong result = RotateLeft(_s0 + _s3, 23) + _s0;
        ulong t = _s1 << 17;

        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;

        _s2 ^= t;
        _s3 = RotateLeft(_s3, 45);
        return result;
    }

    /// <summary>Returns uniform float in [0.0f, 1.0f).</summary>
    public float NextFloat()
    {
        ulong bits = NextUInt64() >> 40; // 24 mantissa bits
        return bits / 16777216f;
    }

    public float NextRange(float minInclusive, float maxInclusive)
    {
        if (maxInclusive <= minInclusive) return minInclusive;
        return minInclusive + NextFloat() * (maxInclusive - minInclusive);
    }

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive) return minInclusive;
        ulong span = (ulong)(maxExclusive - minInclusive);
        return minInclusive + (int)(NextUInt64() % span);
    }

    private static ulong RotateLeft(ulong x, int k) => (x << k) | (x >> (64 - k));

    private static ulong SplitMix64(ref ulong state)
    {
        ulong z = (state += 0x9E3779B97F4A7C15UL);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
