using System;

namespace SolitaireSummit.Core
{
    public readonly struct TileDef : IEquatable<TileDef>
    {
        public TileDef(string shapeType, TileState state)
        {
            ShapeType = string.IsNullOrWhiteSpace(shapeType) ? "spade" : shapeType.ToLowerInvariant();
            State = state;
        }

        public string ShapeType { get; }
        public TileState State { get; }

        public bool Equals(TileDef other)
        {
            return ShapeType == other.ShapeType && State == other.State;
        }

        public override bool Equals(object obj)
        {
            return obj is TileDef other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((ShapeType != null ? ShapeType.GetHashCode() : 0) * 397) ^ (int)State;
            }
        }

        public override string ToString()
        {
            return $"{ShapeType}:{State}";
        }
    }
}
