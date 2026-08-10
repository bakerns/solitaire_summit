using System;

namespace SolitaireSummit.Core
{
    public sealed class LcgRng
    {
        private const long Modulus = 2147483647;
        private const long Multiplier = 1103515245;
        private const long Increment = 12345;

        public LcgRng(object seed)
        {
            Seed = NormalizeSeed(seed);
        }

        public long Seed { get; private set; }

        public double NextFloat()
        {
            Seed = (Multiplier * Seed + Increment) % Modulus;
            return Seed / (double)Modulus;
        }

        public int NextInt(int maxValue)
        {
            if (maxValue <= 1)
            {
                return 1;
            }

            return (int)Math.Floor(NextFloat() * maxValue) + 1;
        }

        public static long NormalizeSeed(object seed)
        {
            switch (seed)
            {
                case null:
                    return Math.Max(1, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                case int intSeed:
                    return Math.Floor((double)intSeed) == 0 ? 0 : intSeed;
                case long longSeed:
                    return longSeed;
                case float floatSeed:
                    return (long)Math.Floor(floatSeed);
                case double doubleSeed:
                    return (long)Math.Floor(doubleSeed);
                case decimal decimalSeed:
                    return (long)Math.Floor(decimalSeed);
            }

            var text = seed.ToString() ?? string.Empty;
            long hash = 0;
            for (var i = 0; i < text.Length; i++)
            {
                hash = (hash * 131 + text[i]) % Modulus;
            }

            return hash == 0 ? 1 : hash;
        }
    }
}
