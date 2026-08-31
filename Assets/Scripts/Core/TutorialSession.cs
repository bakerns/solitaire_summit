namespace SolitaireSummit.Core
{
    public sealed class TutorialSession
    {
        private readonly TutorialScript _script;

        public TutorialSession(TutorialScript script = null)
        {
            _script = script ?? TutorialScript.CreateDefault();
            StepIndex = 0;
            IsOpen = true;
        }

        public bool IsOpen { get; private set; }
        public int StepIndex { get; private set; }
        public bool IsComplete => _script.steps == null || StepIndex >= _script.steps.Length;
        public TutorialStep Current => !IsOpen || IsComplete ? null : _script.StepAt(StepIndex);
        public string CompletionRewardId => _script.completionRewardId;

        public void Close()
        {
            IsOpen = false;
        }

        public bool Allows(TutorialAction action, int tileId = 0, int otherTileId = 0)
        {
            if (!IsOpen)
            {
                return false;
            }

            if (IsComplete)
            {
                return true;
            }

            var step = Current;
            if (step.requiredAction == TutorialAction.None)
            {
                return action == TutorialAction.None;
            }

            return step.requiredAction == action && TilesAllowed(step, tileId, otherTileId);
        }

        public bool TryAcknowledge()
        {
            if (!Allows(TutorialAction.None))
            {
                return false;
            }

            Advance();
            return true;
        }

        public bool TryRecord(TutorialAction action, int tileId = 0, int otherTileId = 0)
        {
            if (action == TutorialAction.None || !Allows(action, tileId, otherTileId))
            {
                return false;
            }

            Advance();
            return true;
        }

        private void Advance()
        {
            StepIndex++;
        }

        private static bool TilesAllowed(TutorialStep step, int tileId, int otherTileId)
        {
            if (step.requiredTileId <= 0 && step.requiredOtherTileId <= 0)
            {
                return true;
            }

            if (step.requiredOtherTileId <= 0)
            {
                return tileId == step.requiredTileId || otherTileId == step.requiredTileId;
            }

            return (tileId == step.requiredTileId && otherTileId == step.requiredOtherTileId) ||
                (tileId == step.requiredOtherTileId && otherTileId == step.requiredTileId);
        }
    }
}
