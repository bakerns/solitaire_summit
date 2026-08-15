using System;

namespace SolitaireSummit.Core
{
    public static class LevelMapGroundRepeat
    {
        public const float SeamOverlap = 0.02f;

        public static float SheetWorldHeight(float worldWidth, float sourceWidth, float sourceHeight)
        {
            var width = Math.Max(worldWidth, 0.01f);
            var aspect = sourceHeight / Math.Max(sourceWidth, 0.0001f);
            return width * Math.Max(aspect, 0.5f);
        }

        public static float RepeatStep(float sheetHeight)
        {
            var height = Math.Max(sheetHeight, 0.01f);
            if (height <= SeamOverlap + 0.01f)
            {
                return height;
            }

            return height - SeamOverlap;
        }

        public static int RepeatingPlateCount(float viewportHeight, float sheetHeight)
        {
            var step = RepeatStep(sheetHeight);
            var height = Math.Max(viewportHeight, 0.01f);
            return Math.Max(3, (int)Math.Ceiling(height / step) + 2);
        }

        public static float FirstPlateBottom(float visibleBottom, float sheetHeight)
        {
            var step = RepeatStep(sheetHeight);
            return (float)(Math.Floor(visibleBottom / step) * step);
        }

        public static float PlateCenterY(float plateBottom, float sheetHeight)
        {
            return plateBottom + Math.Max(sheetHeight, 0.01f) * 0.5f;
        }

        public static int FillPlateCenters(float visibleBottom, float sheetHeight, float[] centers)
        {
            if (centers == null || centers.Length == 0)
            {
                return 0;
            }

            var step = RepeatStep(sheetHeight);
            var firstBottom = FirstPlateBottom(visibleBottom, sheetHeight);
            var halfHeight = Math.Max(sheetHeight, 0.01f) * 0.5f;
            for (var i = 0; i < centers.Length; i++)
            {
                centers[i] = firstBottom + i * step + halfHeight;
            }

            return centers.Length;
        }

        public static bool CoversRange(float visibleBottom, float visibleTop, float sheetHeight, float[] centers)
        {
            if (centers == null || centers.Length == 0)
            {
                return false;
            }

            var halfHeight = Math.Max(sheetHeight, 0.01f) * 0.5f;
            var lowest = centers[0] - halfHeight;
            var highest = centers[0] + halfHeight;
            for (var i = 1; i < centers.Length; i++)
            {
                var bottom = centers[i] - halfHeight;
                var top = centers[i] + halfHeight;
                if (bottom < lowest)
                {
                    lowest = bottom;
                }

                if (top > highest)
                {
                    highest = top;
                }
            }

            return lowest <= visibleBottom + 0.001f && highest >= visibleTop - 0.001f;
        }
    }
}
