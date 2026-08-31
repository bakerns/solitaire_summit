using System;

namespace SolitaireSummit.Core
{
    public enum CoinPileRole
    {
        Face = 0,
        ThreeQuarter = 1,
        Rim = 2
    }

    public readonly struct CoinPileCoin
    {
        public CoinPileCoin(float cx, float cy, float rx, float ry, CoinPileRole role)
        {
            Cx = cx;
            Cy = cy;
            Rx = rx;
            Ry = ry;
            Role = role;
        }

        public float Cx { get; }
        public float Cy { get; }
        public float Rx { get; }
        public float Ry { get; }
        public CoinPileRole Role { get; }
    }

    public static class CoinPileLayouts
    {
        public const int Canvas = 1024;

        public static readonly string[] StackOrder =
        {
            "coin_stack_1",
            "coin_stack_2",
            "coin_stack_3",
            "coin_stack_4",
            "coin_stack_5"
        };

        public static CoinPileCoin[] Coins(string stackId)
        {
            switch (stackId)
            {
                case "coin_stack_1":
                    return Mound(3, 0.30f, 0.24f, 104f, 1);
                case "coin_stack_2":
                    return Mound(7, 0.52f, 0.36f, 96f, 2);
                case "coin_stack_3":
                    return Mound(12, 0.68f, 0.44f, 90f, 3);
                case "coin_stack_4":
                    return Mound(17, 0.82f, 0.50f, 86f, 4);
                case "coin_stack_5":
                    return Mound(24, 0.94f, 0.54f, 82f, 5);
                default:
                    return Array.Empty<CoinPileCoin>();
            }
        }

        private static CoinPileCoin[] Mound(int count, float width, float depth, float radius, int seed)
        {
            var coins = new CoinPileCoin[count];
            for (var i = 0; i < count; i++)
            {
                var t = (i + 0.37f) / count;
                var spin = i * 2.399963f + seed * 0.31f;
                var reach = Math.Sqrt(t);
                var jitter = Hash(seed, i);
                var cx = 512f + (float)(Math.Cos(spin) * reach * width * 390.0 + (jitter - 0.5) * 28.0);
                var cy = 655f + (float)(Math.Sin(spin) * reach * depth * 250.0 + (Hash(seed + 3, i) - 0.5) * 22.0);
                var size = radius + (float)(Hash(seed + 7, i) - 0.5) * 8f;
                var outward = reach > 0.62 && i % 3 != 1;
                var front = cy > 670f && i % 4 == 0;
                var role = outward
                    ? CoinPileRole.Rim
                    : front
                        ? CoinPileRole.Face
                        : CoinPileRole.ThreeQuarter;
                if (i == 0)
                {
                    role = CoinPileRole.Face;
                }

                coins[i] = new CoinPileCoin(cx, cy, size, size * 0.84f, role);
            }

            return coins;
        }

        private static double Hash(int seed, int index)
        {
            var n = (uint)(seed * 747796405 + index * 2891336453);
            n = (n ^ (n >> 16)) * 0x85ebca6bu;
            n ^= n >> 13;
            return (n & 0xffff) / 65535.0;
        }
    }
}
