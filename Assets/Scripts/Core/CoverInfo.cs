namespace SolitaireSummit.Core
{
    public readonly struct CoverInfo
    {
        public CoverInfo(int count, int? singleCoveringTileId)
        {
            Count = count;
            SingleCoveringTileId = singleCoveringTileId;
        }

        public int Count { get; }
        public int? SingleCoveringTileId { get; }
        public bool IsCovered => Count > 0;
    }
}
