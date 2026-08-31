using System;

namespace SolitaireSummit.Core
{
    public readonly struct BoosterUseResult
    {
        public BoosterUseResult(bool success, BoosterKind kind, int secondsAdded)
        {
            Success = success;
            Kind = kind;
            SecondsAdded = secondsAdded;
        }

        public bool Success { get; }
        public BoosterKind Kind { get; }
        public int SecondsAdded { get; }

        public static BoosterUseResult Failed(BoosterKind kind)
        {
            return new BoosterUseResult(false, kind, 0);
        }
    }

    public sealed class RoundSession
    {
        private readonly int[] _used = new int[4];
        private readonly EconomyCatalog _catalog;

        public RoundSession(RoundMode mode, EconomyCatalog catalog = null, string dateKey = "")
        {
            Mode = mode;
            _catalog = catalog ?? EconomyCatalog.CreateDefault();
            DateKey = dateKey ?? "";
            IsOpen = true;
        }

        public RoundMode Mode { get; }
        public string DateKey { get; }
        public bool IsOpen { get; private set; }
        public bool SeenStuckOffer { get; private set; }
        public bool SeenTimeoutOffer { get; private set; }
        public bool StreakBoostActive => TimesUsed(BoosterKind.StreakBoost) > 0;

        public void Close()
        {
            IsOpen = false;
        }

        public int TimesUsed(BoosterKind kind)
        {
            return _used[Index(kind)];
        }

        public bool CanApply(BoosterKind kind, GameRound round)
        {
            if (!IsOpen || round == null || round.GameCompleted)
            {
                return false;
            }

            if (TimesUsed(kind) > 0)
            {
                return false;
            }

            if (round.GameFinalized && kind != BoosterKind.TimeBoost)
            {
                return false;
            }

            return kind switch
            {
                BoosterKind.StreakBoost => true,
                BoosterKind.AutoComplete => round.HasLegalMatch(),
                BoosterKind.PyramidShuffle => round.CountRemainingNonRemovedTiles() > 1,
                BoosterKind.TimeBoost => true,
                _ => false
            };
        }

        public bool CanUse(BoosterKind kind, PlayerEconomy economy, GameRound round)
        {
            return economy != null && economy.HasBooster(kind) && CanApply(kind, round);
        }

        public bool ShouldOfferStuckHelp(PlayerEconomy economy, GameRound round)
        {
            if (!IsOpen || SeenStuckOffer || round == null || !round.IsOutOfMoves())
            {
                return false;
            }

            return economy != null && economy.CanAssistWhenStuck();
        }

        public bool ShouldOfferTimeoutContinue(PlayerEconomy economy, GameRound round)
        {
            if (!IsOpen || SeenTimeoutOffer || round == null || round.GameCompleted || round.RemainingSeconds > 0)
            {
                return false;
            }

            return economy != null && economy.CanContinueAfterTimeout();
        }

        public void MarkStuckOfferShown()
        {
            SeenStuckOffer = true;
        }

        public void MarkTimeoutOfferShown()
        {
            SeenTimeoutOffer = true;
        }

        public BoosterUseResult TryUse(BoosterKind kind, PlayerEconomy economy, GameRound round, int? autoCompleteTileId = null)
        {
            if (!CanUse(kind, economy, round) || !economy.TryConsumeBooster(kind))
            {
                return BoosterUseResult.Failed(kind);
            }

            var secondsAdded = 0;
            switch (kind)
            {
                case BoosterKind.AutoComplete:
                    if (!TryApplyAutoComplete(round, autoCompleteTileId))
                    {
                        economy.GrantBooster(kind);
                        return BoosterUseResult.Failed(kind);
                    }

                    break;
                case BoosterKind.StreakBoost:
                    round.ActivateStreakBoost(_catalog.EffectValueOf(kind));
                    break;
                case BoosterKind.PyramidShuffle:
                    if (!round.ShuffleRemaining(TimesUsed(kind) + 1).Success)
                    {
                        economy.GrantBooster(kind);
                        return BoosterUseResult.Failed(kind);
                    }

                    break;
                case BoosterKind.TimeBoost:
                    secondsAdded = Math.Max(1, _catalog.EffectValueOf(kind));
                    round.AddRemainingSeconds(secondsAdded);
                    break;
            }

            _used[Index(kind)]++;
            return new BoosterUseResult(true, kind, secondsAdded);
        }

        private static bool TryApplyAutoComplete(GameRound round, int? tileId)
        {
            if (tileId.HasValue)
            {
                return round.UseAutoComplete(tileId.Value).Success;
            }

            for (var i = 0; i < round.Tiles.Count; i++)
            {
                var tile = round.Tiles[i];
                if (tile.IsRemoved)
                {
                    continue;
                }

                if (round.UseAutoComplete(tile.Id).Success)
                {
                    return true;
                }
            }

            return false;
        }

        private static int Index(BoosterKind kind)
        {
            var index = (int)kind;
            if (index < 0 || index >= 4)
            {
                return 0;
            }

            return index;
        }
    }
}
