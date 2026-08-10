using System;
using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public sealed class BoardLayout
    {
        private BoardLayout(int[] rowCounts, List<int[]> coveredBySlots)
        {
            RowCounts = rowCounts;
            RowCount = rowCounts.Length;
            CoveredBySlots = coveredBySlots;

            var total = 0;
            var max = 0;
            RowOffsets = new int[rowCounts.Length];
            for (var i = 0; i < rowCounts.Length; i++)
            {
                RowOffsets[i] = total;
                total += rowCounts[i];
                max = Math.Max(max, rowCounts[i]);
            }

            TotalTiles = total;
            MaxRowCount = max;
        }

        public int[] RowCounts { get; }
        public int[] RowOffsets { get; }
        public int RowCount { get; }
        public int MaxRowCount { get; }
        public int TotalTiles { get; }
        public IReadOnlyList<int[]> CoveredBySlots { get; }

        public static BoardLayout Pyramid(params int[] rowCounts)
        {
            if (rowCounts == null || rowCounts.Length == 0)
            {
                rowCounts = new[] { 1, 2, 3, 4, 5, 6, 7 };
            }

            var rows = new int[rowCounts.Length];
            var offsets = new int[rowCounts.Length];
            var total = 0;
            for (var i = 0; i < rowCounts.Length; i++)
            {
                rows[i] = Math.Max(0, rowCounts[i]);
                offsets[i] = total;
                total += rows[i];
            }

            var coveredBy = new List<int[]>(total);
            for (var row = 0; row < rows.Length; row++)
            {
                var nextCount = row + 1 < rows.Length ? rows[row + 1] : 0;
                var nextOffset = row + 1 < rows.Length ? offsets[row + 1] : 0;
                for (var col = 0; col < rows[row]; col++)
                {
                    var slots = new List<int>(2);
                    if (col < nextCount)
                    {
                        slots.Add(nextOffset + col);
                    }

                    if (col + 1 < nextCount)
                    {
                        slots.Add(nextOffset + col + 1);
                    }

                    coveredBy.Add(slots.ToArray());
                }
            }

            return new BoardLayout(rows, coveredBy);
        }

        public int SlotIndex(int row, int col)
        {
            if (row < 0 || row >= RowCounts.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }

            if (col < 0 || col >= RowCounts[row])
            {
                throw new ArgumentOutOfRangeException(nameof(col));
            }

            return RowOffsets[row] + col;
        }

        public (int Row, int Col) RowCol(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalTiles)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            for (var row = RowOffsets.Length - 1; row >= 0; row--)
            {
                if (slotIndex >= RowOffsets[row])
                {
                    return (row, slotIndex - RowOffsets[row]);
                }
            }

            return (0, slotIndex);
        }
    }
}
