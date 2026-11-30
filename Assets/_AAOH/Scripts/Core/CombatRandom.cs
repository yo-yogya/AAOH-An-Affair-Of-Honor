using System;

namespace AAOH.Core
{
    /// <summary>
    /// Abstraction over random number generation so the combat engine can run
    /// deterministically in unit tests or non-deterministically in live matches.
    /// </summary>
    public interface IRandomProvider
    {
        float NextFloat01();
        int NextInt(int minInclusive, int maxExclusive);
    }

    /// <summary>
    /// Standard System.Random-backed RNG provider with zero UnityEngine dependency.
    /// </summary>
    public sealed class SystemRandomProvider : IRandomProvider
    {
        private readonly Random _random;

        public SystemRandomProvider(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public float NextFloat01()
        {
            return (float)_random.NextDouble();
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
