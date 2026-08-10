using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public sealed class RoundStateValidation
    {
        public RoundStateValidation(IReadOnlyList<string> errors)
        {
            Errors = errors ?? new List<string>();
        }

        public IReadOnlyList<string> Errors { get; }
        public bool IsValid => Errors.Count == 0;

        public override string ToString()
        {
            return IsValid ? "Valid" : string.Join("; ", Errors);
        }
    }
}
