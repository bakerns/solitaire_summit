namespace SolitaireSummit.Core
{
    public sealed class TileInstance
    {
        public TileInstance(int id, TileDef definition)
        {
            Id = id;
            Definition = definition;
        }

        public int Id { get; }
        public TileDef Definition { get; }
        public bool IsRemoved { get; internal set; }
        public int? BoardSlot { get; internal set; }
        public bool DealtToBoard { get; internal set; }
        public bool InHold { get; internal set; }
        public bool InDrawPile { get; internal set; }
    }
}
