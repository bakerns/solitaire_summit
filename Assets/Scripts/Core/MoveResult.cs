namespace SolitaireSummit.Core
{
    public readonly struct MoveResult
    {
        private MoveResult(bool success, int awardedPoints)
        {
            Success = success;
            AwardedPoints = awardedPoints;
        }

        public bool Success { get; }
        public int AwardedPoints { get; }

        public static MoveResult Failed => new MoveResult(false, 0);

        public static MoveResult Succeeded(int awardedPoints = 0)
        {
            return new MoveResult(true, awardedPoints);
        }
    }
}
