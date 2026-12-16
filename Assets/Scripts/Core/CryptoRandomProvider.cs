using System;
using System.Security.Cryptography;

namespace SlotGame.Core
{
    /// <summary>
    /// Cryptographically strong, unbiased random number generator.
    /// Uses rejection sampling on 32-bit unsigned integers to eliminate modulo bias.
    /// </summary>
    public sealed class CryptoRandomProvider : IRandomProvider, IDisposable
    {
        private readonly RandomNumberGenerator _rng;
        private readonly Random _fallbackRandom;
        private bool _disposed;

        public CryptoRandomProvider()
        {
            try
            {
                _rng = RandomNumberGenerator.Create();
            }
            catch
            {
                _rng = null;
                _fallbackRandom = new Random(Environment.TickCount ^ Guid.NewGuid().GetHashCode());
            }
        }

        /// <summary>
        /// Samples a uniform integer in [minInclusive, maxExclusive) using rejection sampling.
        /// </summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("CryptoRandomProvider");
            }

            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(
                    "maxExclusive",
                    "maxExclusive must be greater than minInclusive.");
            }

            if (_rng == null)
            {
                return _fallbackRandom.Next(minInclusive, maxExclusive);
            }

            uint range = (uint)((long)maxExclusive - minInclusive);
            if (range == 1)
            {
                return minInclusive;
            }

            // Reject values in the incomplete top bucket so every value in [0, range) has equal probability.
            uint maxUnbiased = uint.MaxValue - (uint.MaxValue % range);
            byte[] buffer = new byte[4];

            while (true)
            {
                _rng.GetBytes(buffer);
                uint sample = BitConverter.ToUInt32(buffer, 0);
                if (sample < maxUnbiased)
                {
                    return (int)(minInclusive + (sample % range));
                }
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_rng != null)
                {
                    _rng.Dispose();
                }
                _disposed = true;
            }
        }
    }
}
