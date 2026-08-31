using System;
using System.Collections.Generic;
using System.Linq;

namespace SolitaireSummit.Core
{
    public sealed class GameRound
    {
        private readonly Dictionary<int, TileInstance> _tilesById = new Dictionary<int, TileInstance>();
        private readonly List<TileInstance> _tiles = new List<TileInstance>();
        private readonly int[] _boardTiles;
        private GameRoundSnapshot _undoSnapshot;

        private GameRound(GameConfig config, object seed)
        {
            Config = config ?? GameConfig.Standard();
            Seed = seed;
            Board = Config.Board;
            _boardTiles = new int[Board.TotalTiles];
            StockPile = new List<int>(Config.DrawPileCount);
            WastePile = new List<int>(Config.DrawPileCount);
            Scoring = new ScoringSystem(Config.Scoring);
            RemainingSeconds = Config.TimerLengthSeconds;

            Deal(seed);
        }

        private GameRound(GameConfig config, IReadOnlyList<TileDef> tileOrder)
        {
            Config = config ?? GameConfig.Standard();
            Seed = "explicit";
            Board = Config.Board;
            _boardTiles = new int[Board.TotalTiles];
            StockPile = new List<int>(Config.DrawPileCount);
            WastePile = new List<int>(Config.DrawPileCount);
            Scoring = new ScoringSystem(Config.Scoring);
            RemainingSeconds = Config.TimerLengthSeconds;

            Deal(tileOrder);
        }

        public GameConfig Config { get; }
        public object Seed { get; }
        public BoardLayout Board { get; }
        public IReadOnlyList<TileInstance> Tiles => _tiles;
        public IReadOnlyList<int> BoardTiles => _boardTiles;
        public List<int> StockPile { get; }
        public List<int> WastePile { get; }
        public int? HoldTileId { get; private set; }
        public ScoringSystem Scoring { get; }
        public int PyramidRemovedCount { get; private set; }
        public bool GameCompleted { get; private set; }
        public bool GameFinalized { get; private set; }
        public double RemainingSeconds { get; private set; }
        public bool AutoFinalizeOnClear { get; set; } = true;
        public bool CanUndo => _undoSnapshot != null && Config.UndoEnabled && !GameFinalized;

        public static GameRound CreateStandard(object seed)
        {
            return new GameRound(GameConfig.Standard(), seed);
        }

        public static GameRound Create(GameConfig config, object seed)
        {
            return new GameRound(config, seed);
        }

        public static GameRound CreateFromTileOrder(GameConfig config, IReadOnlyList<TileDef> tileOrder)
        {
            return new GameRound(config, tileOrder);
        }

        public TileInstance GetTile(int id)
        {
            return _tilesById.TryGetValue(id, out var tile) ? tile : null;
        }

        public int? GetBoardTileAt(int slot)
        {
            ValidateSlot(slot);
            return _boardTiles[slot] == 0 ? (int?)null : _boardTiles[slot];
        }

        public TileZone GetTileZone(int tileId)
        {
            var tile = RequireTile(tileId);
            if (tile.IsRemoved)
            {
                return TileZone.Removed;
            }

            if (tile.BoardSlot.HasValue)
            {
                return TileZone.Board;
            }

            if (tile.InHold || HoldTileId == tileId)
            {
                return TileZone.Hold;
            }

            if (StockPile.Contains(tileId) || tile.InDrawPile)
            {
                return TileZone.Stock;
            }

            if (WastePile.Contains(tileId))
            {
                return CurrentDraw().Contains(tileId) ? TileZone.WasteVisible : TileZone.WasteBuried;
            }

            throw new InvalidOperationException("Tile " + tileId + " has no valid zone.");
        }

        public RoundStateValidation ValidateState()
        {
            var errors = new List<string>();
            if (_boardTiles.Length != Board.TotalTiles)
            {
                errors.Add("Board tile array length does not match board layout.");
            }

            for (var slot = 0; slot < _boardTiles.Length; slot++)
            {
                var tileId = _boardTiles[slot];
                if (tileId == 0)
                {
                    continue;
                }

                if (!_tilesById.TryGetValue(tileId, out var boardTile))
                {
                    errors.Add("Board slot " + slot + " contains unknown tile id " + tileId + ".");
                }
                else if (boardTile.IsRemoved || boardTile.BoardSlot != slot)
                {
                    errors.Add("Board slot " + slot + " does not match tile " + tileId + " state.");
                }
            }

            ValidatePile("stock", StockPile, errors);
            ValidatePile("waste", WastePile, errors);

            if (HoldTileId.HasValue && !_tilesById.ContainsKey(HoldTileId.Value))
            {
                errors.Add("Hold tile id does not exist: " + HoldTileId.Value + ".");
            }

            var locationIds = new HashSet<int>();
            AddLocationIds("board", _boardTiles.Where(tileId => tileId != 0), locationIds, errors);
            AddLocationIds("stock", StockPile, locationIds, errors);
            AddLocationIds("waste", WastePile, locationIds, errors);
            if (HoldTileId.HasValue)
            {
                AddLocationIds("hold", new[] { HoldTileId.Value }, locationIds, errors);
            }

            var removedCount = 0;
            foreach (var tile in _tilesById.Values)
            {
                var stockContains = StockPile.Contains(tile.Id);
                var wasteContains = WastePile.Contains(tile.Id);
                var holdContains = HoldTileId == tile.Id;
                var locationCount =
                    (tile.BoardSlot.HasValue ? 1 : 0) +
                    (stockContains ? 1 : 0) +
                    (wasteContains ? 1 : 0) +
                    (holdContains ? 1 : 0);

                if (tile.IsRemoved)
                {
                    removedCount++;
                    if (locationCount != 0 || tile.InDrawPile || tile.InHold)
                    {
                        errors.Add("Removed tile " + tile.Id + " still has an active location flag.");
                    }

                    continue;
                }

                if (locationCount != 1)
                {
                    errors.Add("Tile " + tile.Id + " belongs to " + locationCount + " active locations.");
                }

                if (tile.InDrawPile != stockContains)
                {
                    errors.Add("Tile " + tile.Id + " draw-pile flag does not match stock membership.");
                }

                if (tile.InHold != holdContains)
                {
                    errors.Add("Tile " + tile.Id + " hold flag does not match hold slot.");
                }

                if (tile.BoardSlot.HasValue)
                {
                    var slot = tile.BoardSlot.Value;
                    if (slot < 0 || slot >= _boardTiles.Length)
                    {
                        errors.Add("Tile " + tile.Id + " has invalid board slot " + slot + ".");
                    }
                    else if (_boardTiles[slot] != tile.Id)
                    {
                        errors.Add("Tile " + tile.Id + " board slot does not match board occupancy.");
                    }
                }
            }

            var accountedFor = locationIds.Count + removedCount;
            if (accountedFor != _tilesById.Count)
            {
                errors.Add("Round accounts for " + accountedFor + " tiles, expected " + _tilesById.Count + ".");
            }

            foreach (var currentDrawId in CurrentDraw())
            {
                if (!WastePile.Contains(currentDrawId))
                {
                    errors.Add("Visible waste tile " + currentDrawId + " is not in waste pile.");
                }
            }

            return new RoundStateValidation(errors);
        }

        public IReadOnlyList<int> CurrentDraw()
        {
            var visibleCount = Math.Max(1, Math.Min(Config.DrawCount, 3));
            var result = new List<int>(visibleCount);
            var start = Math.Max(0, WastePile.Count - visibleCount);
            for (var i = start; i < WastePile.Count; i++)
            {
                result.Add(WastePile[i]);
            }

            return result;
        }

        public int? TopWasteTileId => WastePile.Count == 0 ? (int?)null : WastePile[WastePile.Count - 1];

        public CoverInfo GetCoverInfoForSlot(int slot)
        {
            ValidateSlot(slot);
            var count = 0;
            int? single = null;
            var coveringSlots = Board.CoveredBySlots[slot];
            for (var i = 0; i < coveringSlots.Length; i++)
            {
                var tileId = _boardTiles[coveringSlots[i]];
                if (tileId == 0)
                {
                    continue;
                }

                count++;
                single = tileId;
            }

            if (count != 1)
            {
                single = null;
            }

            return new CoverInfo(count, single);
        }

        public CoverInfo GetCoverInfo(int tileId)
        {
            var tile = RequireTile(tileId);
            if (tile.BoardSlot.HasValue)
            {
                return GetCoverInfoForSlot(tile.BoardSlot.Value);
            }

            return GetWasteCoverInfo(tileId);
        }

        public bool IsBlocked(int tileId)
        {
            var tile = RequireTile(tileId);
            if (tile.IsRemoved)
            {
                return true;
            }

            if (tile.InHold)
            {
                return false;
            }

            if (tile.BoardSlot.HasValue)
            {
                return GetCoverInfoForSlot(tile.BoardSlot.Value).IsCovered;
            }

            if (WastePile.Contains(tileId))
            {
                return TopWasteTileId != tileId;
            }

            return tile.InDrawPile;
        }

        public bool CanMatch(int firstTileId, int secondTileId)
        {
            if (GameCompleted || GameFinalized || firstTileId == secondTileId)
            {
                return false;
            }

            var first = GetTile(firstTileId);
            var second = GetTile(secondTileId);
            if (first == null || second == null || first.IsRemoved || second.IsRemoved)
            {
                return false;
            }

            if (first.Definition.State == TileState.Complete || second.Definition.State == TileState.Complete)
            {
                return false;
            }

            if (first.Definition.ShapeType != second.Definition.ShapeType)
            {
                return false;
            }

            return IsOppositeState(first.Definition.State, second.Definition.State);
        }

        public bool IsPartiallyExposedForMatch(int tileId)
        {
            var tile = RequireTile(tileId);
            if (GameCompleted || GameFinalized || HoldTileId.HasValue || tile.IsRemoved || tile.InHold || tile.Definition.State == TileState.Complete || tile.InDrawPile)
            {
                return false;
            }

            return GetCoverInfo(tileId).Count == 1;
        }

        public bool IsValidMatchTarget(int dragTileId, int targetTileId)
        {
            if (GameCompleted || GameFinalized || !CanMatch(dragTileId, targetTileId))
            {
                return false;
            }

            if (IsBlocked(dragTileId))
            {
                return false;
            }

            var target = RequireTile(targetTileId);
            if (target.InHold || !IsBlocked(targetTileId))
            {
                return true;
            }

            return IsAllowedPartiallyExposedTarget(dragTileId, targetTileId);
        }

        public MoveResult Draw()
        {
            if (GameCompleted || GameFinalized)
            {
                return MoveResult.Failed;
            }

            if (StockPile.Count == 0 && WastePile.Count == 0)
            {
                return MoveResult.Failed;
            }

            CommitUndoSnapshot();

            if (StockPile.Count == 0)
            {
                Scoring.NoteRedraw();
                Scoring.ApplyRedrawPenaltyIfNeeded();
                for (var i = WastePile.Count - 1; i >= 0; i--)
                {
                    var tileId = WastePile[i];
                    StockPile.Add(tileId);
                    var tile = RequireTile(tileId);
                    tile.InDrawPile = true;
                }

                WastePile.Clear();
                EnsureStateValid();
                return MoveResult.Succeeded();
            }

            var moved = 0;
            for (var i = 0; i < Config.DrawCount && StockPile.Count > 0; i++)
            {
                var tileId = StockPile[StockPile.Count - 1];
                StockPile.RemoveAt(StockPile.Count - 1);
                WastePile.Add(tileId);
                RequireTile(tileId).InDrawPile = false;
                moved++;
            }

            if (moved > 0)
            {
                Scoring.ResetStreak();
            }

            EnsureStateValid();
            return MoveResult.Succeeded();
        }

        public MoveResult StoreHold(int tileId)
        {
            if (!Config.HoldEnabled || HoldTileId.HasValue || GameCompleted || GameFinalized)
            {
                return MoveResult.Failed;
            }

            var tile = RequireTile(tileId);
            if (tile.IsRemoved || tile.Definition.State == TileState.Complete || IsBlocked(tileId))
            {
                return MoveResult.Failed;
            }

            CommitUndoSnapshot();
            ExtractTile(tileId, remove: false);
            tile.InHold = true;
            tile.InDrawPile = false;
            HoldTileId = tileId;
            ApplyCompletionBonusesIfNeeded();
            EnsureStateValid();
            return MoveResult.Succeeded();
        }

        public MoveResult Match(int firstTileId, int secondTileId)
        {
            if (GameCompleted || GameFinalized || !IsValidMatchTarget(firstTileId, secondTileId))
            {
                return MoveResult.Failed;
            }

            CommitUndoSnapshot();
            var awarded = Scoring.AwardStreakEvent();
            IncrementPyramidRemovedIfApplicable(firstTileId);
            IncrementPyramidRemovedIfApplicable(secondTileId);
            ExtractTile(firstTileId, remove: true);
            ExtractTile(secondTileId, remove: true);
            ApplyCompletionBonusesIfNeeded();
            EnsureStateValid();
            return MoveResult.Succeeded(awarded);
        }

        public MoveResult ClearComplete(int tileId)
        {
            if (GameCompleted || GameFinalized)
            {
                return MoveResult.Failed;
            }

            var tile = RequireTile(tileId);
            if (tile.IsRemoved || tile.Definition.State != TileState.Complete || IsBlocked(tileId))
            {
                return MoveResult.Failed;
            }

            CommitUndoSnapshot();
            var awarded = Scoring.AwardStreakEvent();
            IncrementPyramidRemovedIfApplicable(tileId);
            ExtractTile(tileId, remove: true);
            ApplyCompletionBonusesIfNeeded();
            EnsureStateValid();
            return MoveResult.Succeeded(awarded);
        }

        public bool Undo()
        {
            if (!CanUndo)
            {
                return false;
            }

            Restore(_undoSnapshot);
            _undoSnapshot = null;
            EnsureStateValid();
            return true;
        }

        public void FinalizeScore(double remainingSeconds)
        {
            if (GameFinalized)
            {
                return;
            }

            RemainingSeconds = Math.Max(0, remainingSeconds);
            GameCompleted = true;
            GameFinalized = true;
            Scoring.ApplyFinalScore(
                IsBoardCleared(),
                CountRemainingNonRemovedTiles(),
                remainingSeconds,
                CountVacatedPyramidSlots(),
                Board.TotalTiles);
        }

        public void SetRemainingSeconds(double remainingSeconds)
        {
            RemainingSeconds = Math.Max(0, remainingSeconds);
        }

        public bool IsBoardCleared()
        {
            for (var i = 0; i < _boardTiles.Length; i++)
            {
                if (_boardTiles[i] != 0)
                {
                    return false;
                }
            }

            return true;
        }

        public int CountVacatedPyramidSlots()
        {
            var vacated = 0;
            for (var i = 0; i < _boardTiles.Length; i++)
            {
                if (_boardTiles[i] == 0)
                {
                    vacated++;
                }
            }

            return vacated;
        }

        public int CountRemainingNonRemovedTiles()
        {
            var count = 0;
            foreach (var tile in _tilesById.Values)
            {
                if (!tile.IsRemoved)
                {
                    count++;
                }
            }

            return count;
        }

        public bool CanDrawNow()
        {
            return !GameCompleted && !GameFinalized && (StockPile.Count > 0 || WastePile.Count > 0);
        }

        public bool HasLegalMatch()
        {
            if (GameCompleted || GameFinalized)
            {
                return false;
            }

            for (var i = 0; i < _tiles.Count; i++)
            {
                var first = _tiles[i];
                if (first.IsRemoved)
                {
                    continue;
                }

                if (first.Definition.State == TileState.Complete && !IsBlocked(first.Id))
                {
                    return true;
                }

                for (var j = i + 1; j < _tiles.Count; j++)
                {
                    var second = _tiles[j];
                    if (second.IsRemoved)
                    {
                        continue;
                    }

                    if (IsValidMatchTarget(first.Id, second.Id) || IsValidMatchTarget(second.Id, first.Id))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsOutOfMoves()
        {
            return !HasLegalMatch() && !CanDrawNow();
        }

        public int? FindAutoCompletePartner(int tileId)
        {
            var source = GetTile(tileId);
            if (source == null || source.IsRemoved || source.Definition.State == TileState.Complete)
            {
                return null;
            }

            int? bestId = null;
            var bestRank = int.MaxValue;
            var bestTie = int.MaxValue;
            for (var i = 0; i < _tiles.Count; i++)
            {
                var candidate = _tiles[i];
                if (candidate.Id == tileId || candidate.IsRemoved || !CanMatch(tileId, candidate.Id))
                {
                    continue;
                }

                var rank = AutoCompleteZoneRank(GetTileZone(candidate.Id));
                var tie = AutoCompleteTie(candidate.Id);
                if (rank < bestRank || (rank == bestRank && tie < bestTie))
                {
                    bestRank = rank;
                    bestTie = tie;
                    bestId = candidate.Id;
                }
            }

            return bestId;
        }

        public MoveResult UseAutoComplete(int tileId)
        {
            if (GameCompleted || GameFinalized)
            {
                return MoveResult.Failed;
            }

            var source = GetTile(tileId);
            if (source == null || source.IsRemoved)
            {
                return MoveResult.Failed;
            }

            if (source.Definition.State == TileState.Complete)
            {
                return ClearComplete(tileId);
            }

            var partnerId = FindAutoCompletePartner(tileId);
            if (!partnerId.HasValue)
            {
                return MoveResult.Failed;
            }

            CommitUndoSnapshot();
            var awarded = Scoring.AwardStreakEvent();
            IncrementPyramidRemovedIfApplicable(tileId);
            IncrementPyramidRemovedIfApplicable(partnerId.Value);
            ExtractTile(tileId, remove: true);
            ExtractTile(partnerId.Value, remove: true);
            ApplyCompletionBonusesIfNeeded();
            EnsureStateValid();
            return MoveResult.Succeeded(awarded);
        }

        public void ActivateStreakBoost(int percent)
        {
            Scoring.StreakBoostPercent = Math.Max(0, percent);
        }

        public void AddRemainingSeconds(double seconds)
        {
            if (seconds <= 0 || GameFinalized)
            {
                return;
            }

            RemainingSeconds = Math.Max(0, RemainingSeconds) + seconds;
        }

        public MoveResult ShuffleRemaining(object seed)
        {
            if (GameCompleted || GameFinalized)
            {
                return MoveResult.Failed;
            }

            var locations = new List<ShuffleLocation>();
            for (var slot = 0; slot < _boardTiles.Length; slot++)
            {
                if (_boardTiles[slot] != 0)
                {
                    locations.Add(new ShuffleLocation(TileZone.Board, slot));
                }
            }

            for (var i = 0; i < StockPile.Count; i++)
            {
                locations.Add(new ShuffleLocation(TileZone.Stock, i));
            }

            for (var i = 0; i < WastePile.Count; i++)
            {
                locations.Add(new ShuffleLocation(TileZone.WasteBuried, i));
            }

            if (HoldTileId.HasValue)
            {
                locations.Add(new ShuffleLocation(TileZone.Hold, 0));
            }

            if (locations.Count < 2)
            {
                return MoveResult.Succeeded();
            }

            var ids = new int[locations.Count];
            for (var i = 0; i < locations.Count; i++)
            {
                ids[i] = TileIdAt(locations[i]);
            }

            CommitUndoSnapshot();
            var rng = new LcgRng(seed);
            for (var i = ids.Length - 1; i > 0; i--)
            {
                var j = (int)Math.Floor(rng.NextFloat() * (i + 1));
                var swap = ids[i];
                ids[i] = ids[j];
                ids[j] = swap;
            }

            for (var i = 0; i < ids.Length; i++)
            {
                ExtractTile(ids[i], remove: false);
            }

            for (var i = 0; i < locations.Count; i++)
            {
                PlaceTile(ids[i], locations[i]);
            }

            EnsureStateValid();
            return MoveResult.Succeeded();
        }

        private int TileIdAt(ShuffleLocation location)
        {
            return location.Zone switch
            {
                TileZone.Board => _boardTiles[location.Index],
                TileZone.Stock => StockPile[location.Index],
                TileZone.Hold => HoldTileId ?? 0,
                _ => WastePile[location.Index]
            };
        }

        private void PlaceTile(int tileId, ShuffleLocation location)
        {
            var tile = RequireTile(tileId);
            tile.IsRemoved = false;
            tile.InHold = location.Zone == TileZone.Hold;
            tile.InDrawPile = location.Zone == TileZone.Stock;
            tile.DealtToBoard = location.Zone == TileZone.Board;
            if (location.Zone == TileZone.Board)
            {
                tile.BoardSlot = location.Index;
                _boardTiles[location.Index] = tileId;
                return;
            }

            tile.BoardSlot = null;
            if (location.Zone == TileZone.Stock)
            {
                InsertOrAdd(StockPile, location.Index, tileId);
                return;
            }

            if (location.Zone == TileZone.Hold)
            {
                HoldTileId = tileId;
                return;
            }

            InsertOrAdd(WastePile, location.Index, tileId);
        }

        private static void InsertOrAdd(List<int> pile, int index, int tileId)
        {
            if (index >= pile.Count)
            {
                pile.Add(tileId);
                return;
            }

            pile.Insert(index, tileId);
        }

        private static int AutoCompleteZoneRank(TileZone zone)
        {
            return zone switch
            {
                TileZone.WasteVisible => 0,
                TileZone.WasteBuried => 1,
                TileZone.Hold => 2,
                TileZone.Stock => 3,
                TileZone.Board => 4,
                _ => 9
            };
        }

        private int AutoCompleteTie(int tileId)
        {
            var zone = GetTileZone(tileId);
            if (zone == TileZone.WasteVisible || zone == TileZone.WasteBuried)
            {
                return -WastePile.IndexOf(tileId);
            }

            if (zone == TileZone.Stock)
            {
                return -StockPile.IndexOf(tileId);
            }

            var tile = RequireTile(tileId);
            return tile.BoardSlot ?? tileId;
        }

        private readonly struct ShuffleLocation
        {
            public ShuffleLocation(TileZone zone, int index)
            {
                Zone = zone;
                Index = index;
            }

            public TileZone Zone { get; }
            public int Index { get; }
        }

        private void Deal(object seed)
        {
            var deck = DeckBuilder.BuildDeck(
                seed,
                Config.Shapes,
                Config.TotalTileCount,
                Config.IncludeCompleteTiles,
                Config.CompleteTileCount);

            var nextId = 1;
            for (var slot = 0; slot < Board.TotalTiles; slot++)
            {
                var tile = new TileInstance(nextId, deck[slot])
                {
                    BoardSlot = slot,
                    DealtToBoard = true,
                    InDrawPile = false
                };
                _tilesById.Add(nextId, tile);
                _tiles.Add(tile);
                _boardTiles[slot] = nextId;
                nextId++;
            }

            for (var i = 0; i < Config.DrawPileCount; i++)
            {
                var tile = new TileInstance(nextId, deck[Board.TotalTiles + i])
                {
                    InDrawPile = true
                };
                _tilesById.Add(nextId, tile);
                _tiles.Add(tile);
                StockPile.Add(nextId);
                nextId++;
            }

            EnsureStateValid();
        }

        private void Deal(IReadOnlyList<TileDef> tileOrder)
        {
            if (tileOrder == null)
            {
                throw new ArgumentNullException(nameof(tileOrder));
            }

            if (tileOrder.Count < Config.TotalTileCount)
            {
                throw new ArgumentException("Tile order does not contain enough tiles for the configured board and draw pile.", nameof(tileOrder));
            }

            var nextId = 1;
            for (var slot = 0; slot < Board.TotalTiles; slot++)
            {
                var tile = new TileInstance(nextId, tileOrder[slot])
                {
                    BoardSlot = slot,
                    DealtToBoard = true,
                    InDrawPile = false
                };
                _tilesById.Add(nextId, tile);
                _tiles.Add(tile);
                _boardTiles[slot] = nextId;
                nextId++;
            }

            for (var i = 0; i < Config.DrawPileCount; i++)
            {
                var tile = new TileInstance(nextId, tileOrder[Board.TotalTiles + i])
                {
                    InDrawPile = true
                };
                _tilesById.Add(nextId, tile);
                _tiles.Add(tile);
                StockPile.Add(nextId);
                nextId++;
            }

            EnsureStateValid();
        }

        private void CommitUndoSnapshot()
        {
            if (!Config.UndoEnabled)
            {
                return;
            }

            _undoSnapshot = Snapshot();
        }

        private GameRoundSnapshot Snapshot()
        {
            return new GameRoundSnapshot
            {
                BoardTiles = (int[])_boardTiles.Clone(),
                StockPile = new List<int>(StockPile),
                WastePile = new List<int>(WastePile),
                HoldTileId = HoldTileId,
                Scoring = Scoring.Snapshot(),
                PyramidRemovedCount = PyramidRemovedCount,
                GameCompleted = GameCompleted,
                GameFinalized = GameFinalized,
                RemainingSeconds = RemainingSeconds,
                Tiles = _tiles
                    .Select(tile => new TileSnapshot(tile.Id, tile.IsRemoved, tile.BoardSlot, tile.InHold, tile.InDrawPile))
                    .ToList()
            };
        }

        private void Restore(GameRoundSnapshot snapshot)
        {
            Array.Copy(snapshot.BoardTiles, _boardTiles, _boardTiles.Length);
            StockPile.Clear();
            StockPile.AddRange(snapshot.StockPile);
            WastePile.Clear();
            WastePile.AddRange(snapshot.WastePile);
            HoldTileId = snapshot.HoldTileId;
            Scoring.Restore(snapshot.Scoring);
            PyramidRemovedCount = snapshot.PyramidRemovedCount;
            GameCompleted = snapshot.GameCompleted;
            GameFinalized = snapshot.GameFinalized;
            RemainingSeconds = snapshot.RemainingSeconds;

            foreach (var tileSnapshot in snapshot.Tiles)
            {
                var tile = RequireTile(tileSnapshot.Id);
                tile.IsRemoved = tileSnapshot.IsRemoved;
                tile.BoardSlot = tileSnapshot.BoardSlot;
                tile.InHold = tileSnapshot.InHold;
                tile.InDrawPile = tileSnapshot.InDrawPile;
            }
        }

        private bool IsAllowedPartiallyExposedTarget(int dragTileId, int targetTileId)
        {
            if (HoldTileId.HasValue)
            {
                return false;
            }

            var coverInfo = GetCoverInfo(targetTileId);
            return coverInfo.Count == 1 && coverInfo.SingleCoveringTileId == dragTileId;
        }

        private CoverInfo GetWasteCoverInfo(int tileId)
        {
            var index = WastePile.IndexOf(tileId);
            if (index < 0)
            {
                return new CoverInfo(0, null);
            }

            var count = WastePile.Count - index - 1;
            return count == 1 ? new CoverInfo(1, WastePile[index + 1]) : new CoverInfo(count, null);
        }

        private void ExtractTile(int tileId, bool remove)
        {
            var tile = RequireTile(tileId);
            if (tile.BoardSlot.HasValue && _boardTiles[tile.BoardSlot.Value] == tileId)
            {
                _boardTiles[tile.BoardSlot.Value] = 0;
            }

            tile.BoardSlot = null;
            StockPile.Remove(tileId);
            WastePile.Remove(tileId);
            if (HoldTileId == tileId)
            {
                HoldTileId = null;
            }

            tile.InHold = false;
            tile.InDrawPile = false;
            if (remove)
            {
                tile.IsRemoved = true;
            }
        }

        private void IncrementPyramidRemovedIfApplicable(int tileId)
        {
            var tile = RequireTile(tileId);
            if (!tile.IsRemoved && tile.DealtToBoard)
            {
                PyramidRemovedCount++;
            }
        }

        private void ApplyCompletionBonusesIfNeeded()
        {
            if (AutoFinalizeOnClear && !GameFinalized && IsBoardCleared())
            {
                FinalizeScore(RemainingSeconds);
            }
        }

        private void EnsureStateValid()
        {
            if (!RuntimeValidationEnabled)
            {
                return;
            }

            var validation = ValidateState();
            if (!validation.IsValid)
            {
                throw new InvalidOperationException("Invalid round state: " + validation);
            }
        }

        public static bool RuntimeValidationEnabled { get; set; }

        private void ValidatePile(string name, IReadOnlyList<int> pile, List<string> errors)
        {
            var seen = new HashSet<int>();
            for (var i = 0; i < pile.Count; i++)
            {
                var tileId = pile[i];
                if (!_tilesById.ContainsKey(tileId))
                {
                    errors.Add(name + " contains unknown tile id " + tileId + ".");
                }

                if (!seen.Add(tileId))
                {
                    errors.Add(name + " contains duplicate tile id " + tileId + ".");
                }
            }
        }

        private static void AddLocationIds(string name, IEnumerable<int> tileIds, HashSet<int> locationIds, List<string> errors)
        {
            foreach (var tileId in tileIds)
            {
                if (!locationIds.Add(tileId))
                {
                    errors.Add("Tile " + tileId + " appears in multiple active locations including " + name + ".");
                }
            }
        }

        private TileInstance RequireTile(int tileId)
        {
            var tile = GetTile(tileId);
            if (tile == null)
            {
                throw new ArgumentOutOfRangeException(nameof(tileId), tileId, "Unknown tile id.");
            }

            return tile;
        }

        private void ValidateSlot(int slot)
        {
            if (slot < 0 || slot >= _boardTiles.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        private static bool IsOppositeState(TileState first, TileState second)
        {
            return (first == TileState.Right && second == TileState.Left)
                || (first == TileState.Left && second == TileState.Right);
        }
    }
}
