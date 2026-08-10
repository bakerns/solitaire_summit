namespace SolitaireSummit.UnityView.Prototype
{
    public readonly struct TileMotionProfile
    {
        public TileMotionProfile(
            float duration,
            float delay,
            float startScale,
            float endScale,
            float arcHeight,
            float startRotation,
            float endRotation,
            bool hideAtEnd)
        {
            Duration = duration;
            Delay = delay;
            StartScale = startScale;
            EndScale = endScale;
            ArcHeight = arcHeight;
            StartRotation = startRotation;
            EndRotation = endRotation;
            HideAtEnd = hideAtEnd;
        }

        public float Duration { get; }
        public float Delay { get; }
        public float StartScale { get; }
        public float EndScale { get; }
        public float ArcHeight { get; }
        public float StartRotation { get; }
        public float EndRotation { get; }
        public bool HideAtEnd { get; }
    }
}
