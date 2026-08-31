using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SolitaireSummit.Core;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class SolitaireSummitPrototypeController : MonoBehaviour
    {
        private const int BoardSortingBaseOrder = 20;
        private const int BoardRowSortingStride = 20;
        private const int AnimationSortingBaseOrder = 500;
        private const float DragStartThresholdSqr = 0.0064f;
        private const float MatchContactWidthMultiplier = 1.02f;
        private const float MatchContactHeightMultiplier = 1.02f;
        private const float ResultsOverlayCenterY = 0.9f;
        private const float ResultsOverlayWidthScale = 0.82f;
        private const float ResultsOverlayHeightScale = 0.72f;
        private const float ResultsOverlayPixelWidth = 768f;
        private const float ResultsOverlayPixelHeight = 1376f;
        private const int ModalScrimSortingOrder = 5000;
        private const int ModalPanelSortingOrder = 5010;
        private const int ModalButtonSortingOrder = 5030;
        private const float AreYouSureVisibleWidthFraction = 0.80f;
        private const float AreYouSurePanelCanvasWidthFraction = 690f / 768f;
        private const float AreYouSureCanvasAspect = 1376f / 768f;
        private const float LevelMapDragThreshold = 0.08f;
        private const float LevelMapScrollWheelSpeed = 0.55f;
        private const string CampaignHighestUnlockedKey = "SolitaireSummit.Campaign.HighestUnlocked";
        private const string CampaignBestScoreKeyPrefix = "SolitaireSummit.Campaign.BestScore.";
        private static readonly bool UseUnityVectorShapeAssets = true;

        private sealed class LevelMapButton
        {
            public int LevelId;
            public GameObject Root;
            public SpriteRenderer Background;
            public TextMeshPro Label;
            public BoxCollider2D Collider;
        }

        private readonly Dictionary<int, PrototypeTileView> _viewsByTileId = new Dictionary<int, PrototypeTileView>();
        private readonly Dictionary<string, AudioClip> _audio = new Dictionary<string, AudioClip>();
        private readonly List<int> _dragCandidateTileIds = new List<int>(8);
        private readonly Collider2D[] _pointerHitBuffer = new Collider2D[64];
        private readonly Queue<TextMeshPro> _scorePopupPool = new Queue<TextMeshPro>();
        private readonly List<LevelMapButton> _levelMapButtons = new List<LevelMapButton>();
        private readonly List<SpriteRenderer> _levelMapGroundPlates = new List<SpriteRenderer>();

        private Camera _camera;
        private LevelDefinition _level;
        private GameRound _round;
        private Transform _tilesRoot;
        private Transform _uiRoot;
        private Transform _homeRoot;
        private Transform _levelMapScrollRoot;
        private Transform _levelMapGroundRoot;
        private Transform _levelMapPathRoot;
        private Transform _levelMapNodesRoot;
        private Transform _endConfirmRoot;
        private Transform _resultsRoot;
        private Transform _breakdownRoot;
        private Transform _settingsRoot;
        private Transform _debugZonesRoot;
        private Transform _resultsPanelRoot;
        private Transform _resultsTitleGroup;
        private Transform _resultsTargetGroup;
        private Transform _resultsScoreGroup;
        private Transform _resultsToggleGroup;
        private Transform _resultsButtonsGroup;
        private Transform _resultsFireGroup;
        private SpriteRenderer _dividerRenderer;
        private SpriteRenderer _progressFillRenderer;
        private Coroutine _progressRoutine;
        private bool _progressFillIsRed;
        private bool _suppressProgressRefresh;
        private TextMeshPro _scoreText;
        private TextMeshPro _timerText;
        private TextMeshPro _messageText;
        private TextMeshPro _levelText;
        private TextMeshPro _levelMapTitleText;
        private TextMeshPro _levelMapSelectionText;
        private TextMeshPro _testSummaryText;
        private TextMeshPro _resultsTestSummaryText;
        private TextMeshPro _resultsTargetText;
        private TextMeshPro _resultsFinalScoreText;
        private TextMeshPro _breakdownToggleText;
        private TextMeshPro _breakdownMatchesText;
        private TextMeshPro _breakdownStreakText;
        private TextMeshPro _breakdownRedrawText;
        private TextMeshPro _breakdownStonesText;
        private TextMeshPro _breakdownCompletionText;
        private TextMeshPro _breakdownTimeText;
        private TextMeshPro _resultsTitleText;
        private TextMeshPro _resultsTargetLabelText;
        private TextMeshPro _resultsFinalLabelText;
        private TextMeshPro _musicValueText;
        private TextMeshPro _soundValueText;
        private TextMeshPro _vibrationsValueText;
        private Transform _performanceHudRoot;
        private TextMeshPro _performanceHudText;
        private SpriteRenderer _performanceHudBackdrop;
        private SpriteRenderer _drawWellRenderer;
        private SpriteRenderer _drawStackRenderer;
        private SpriteRenderer _drawRecycleArrowRenderer;
        private SpriteRenderer _holdRenderer;
        private SpriteRenderer _holdGlowRenderer;
        private readonly Dictionary<string, Dictionary<TileState, BakedShapeAsset>> _bakedShapeAssets = new Dictionary<string, Dictionary<TileState, BakedShapeAsset>>();
        private TMP_FontAsset _bowlbyFontAsset;
        private Sprite _matchSparkSprite;
        private readonly Queue<SpriteRenderer> _matchSparkPool = new Queue<SpriteRenderer>();
        private Coroutine _drawStackPulseRoutine;
        private Coroutine _drawRecycleArrowRoutine;
        private Coroutine _holdWellRoutine;
        private Coroutine _resultsRevealRoutine;
        private Coroutine _breakdownRevealRoutine;
        private Coroutine _hudScoreRoutine;
        private Coroutine _progressImpactRoutine;
        private Vector3 _drawRecycleArrowBaseScale;
        private Vector3 _drawStackBaseScale;
        private Vector3 _holdWellBaseScale;
        private Vector3 _holdGlowBaseScale;
        private bool _holdWellWasOccupied;
        private AudioSource _audioSource;
        private PrototypeTileView _selectedTile;
        private PrototypeTileView _pressedTile;
        private PrototypeTileView _dragTile;
        private Vector3 _pressWorld;
        private Vector3 _dragOffset;
        private bool _pointerPressed;
        private bool _inputLocked;
        private bool _ended;
        private bool _homeVisible;
        private bool _endConfirmVisible;
        private bool _resultsVisible;
        private bool _breakdownVisible;
        private bool _settingsVisible;
        private bool _settingsOpenedFromHome;
        private bool _campaignMode;
        private bool _campaignResultRecorded;
        private bool _showDebugLayoutZones;
        private bool _musicEnabled = true;
        private bool _soundEnabled = true;
        private bool _vibrationsEnabled = true;
        private PrototypeScreenState _screenState = PrototypeScreenState.Home;
        private float _remainingSeconds;
        private int _displayedRemainingSecond = -1;
        private float _progressValue;
        private int _progressFillBucket = -1;
        private int _progressFillHeightBucket = -1;
        private bool _progressFillRedCache;
        private int _displayedHudScore;
        private bool _progressGoalCelebrated;
        private bool _timerRunning;
        private int _visualInputLockCount;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private int _activeScorePopupCount;
        private int _activeMatchEffectCount;
        private int _performanceHudTapCount;
        private bool _testMode;
        private bool _performanceHudVisible;
        private int _nextTestSeed = 1;
        private int _selectedCampaignLevelId = 1;
        private int _highestUnlockedCampaignLevel = 1;
        private int _visibleWorldIndex = SummitLevelCatalog.ProductionWorldIndex;
        private int _activeTestSeed;
        private PrototypeClickTarget _pendingHomeClickTarget;
        private float _levelMapScrollY;
        private float _levelMapMinScrollY;
        private float _levelMapMaxScrollY;
        private float _levelMapViewportTopY;
        private float _levelMapViewportBottomY;
        private float _levelMapViewportHalfWidth;
        private float _levelMapWorldWidth;
        private float _levelMapGroundSheetHeight;
        private float[] _levelMapGroundPlateCenters = Array.Empty<float>();
        private bool _levelMapDragging;
        private bool _levelMapSuppressNextClick;
        private Vector3 _levelMapLastPointerWorld;
        private Vector3 _levelMapPointerDownWorld;
        private int? _dragMatchTargetTileId;
        private float _smoothedFrameMs;
        private float _worstFrameMs;
        private float _performanceHudElapsed;
        private float _performanceHudTapWindow;
        private string _lastInputNote = "boot";
        private PuzzleDifficultyReport _activeTestReport;

        private PrototypeLayout _layout;
        private readonly Vector3[] _fanPositions = new Vector3[3];
        private Vector3 _drawPosition;
        private Vector3 _holdPosition;

        private readonly struct BakedShapeAsset
        {
            public BakedShapeAsset(Sprite sprite, Texture2D normalMap)
            {
                Sprite = sprite;
                NormalMap = normalMap;
            }

            public Sprite Sprite { get; }
            public Texture2D NormalMap { get; }
            public bool IsValid => Sprite != null;
        }

        private sealed class RevealBaseAlpha : MonoBehaviour
        {
            public float Alpha = 1f;
        }

        private enum PointerEvent
        {
            Down,
            Held,
            Up
        }

        private enum PrototypeScreenState
        {
            Home,
            Playing,
            Settings,
            EndConfirmation,
            Results
        }

        private readonly struct RecycleVisualInfo
        {
            public RecycleVisualInfo(int tileId, int orderIndex, int count, int previousWasteIndex, int visibleIndex, int visibleCount, Vector3 start)
            {
                TileId = tileId;
                OrderIndex = orderIndex;
                Count = count;
                PreviousWasteIndex = previousWasteIndex;
                VisibleIndex = visibleIndex;
                VisibleCount = visibleCount;
                Start = start;
            }

            public int TileId { get; }
            public int OrderIndex { get; }
            public int Count { get; }
            public int PreviousWasteIndex { get; }
            public int VisibleIndex { get; }
            public int VisibleCount { get; }
            public Vector3 Start { get; }
        }

        private void Start()
        {
            SetupCamera();
            SetupRoots();
            LoadVectorTileAssets();
            LoadAudio();
            ShowHome();
        }

        private void Update()
        {
            UpdatePortraitViewportIfNeeded();
            UpdateLevelMapScrollInput();
            HandlePointerInput();
            UpdatePerformanceHud();

            if (_round == null || _ended)
            {
                return;
            }

            if (_settingsVisible)
            {
                return;
            }

            if (_inputLocked)
            {
                return;
            }

            if (!_timerRunning)
            {
                RefreshTimerText();
                return;
            }

            _remainingSeconds = Mathf.Max(0f, _remainingSeconds - Time.deltaTime);
            RefreshTimerText();

            if (_remainingSeconds <= 0f)
            {
                EndRound("Time");
            }
        }

        private void UpdatePerformanceHud()
        {
            var frameMs = Time.unscaledDeltaTime * 1000f;
            _smoothedFrameMs = _smoothedFrameMs <= 0f ? frameMs : Mathf.Lerp(_smoothedFrameMs, frameMs, 0.08f);
            _worstFrameMs = Mathf.Max(frameMs, Mathf.Lerp(_worstFrameMs, frameMs, 0.015f));

            if (!_performanceHudVisible || _performanceHudText == null)
            {
                return;
            }

            _performanceHudElapsed += Time.unscaledDeltaTime;
            if (_performanceHudElapsed < 0.25f)
            {
                return;
            }

            _performanceHudElapsed = 0f;
            var activeTileAnimations = CountActiveTileAnimations();
            var fps = _smoothedFrameMs <= 0.01f ? 0f : 1000f / _smoothedFrameMs;
            var memoryMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            var builder = new StringBuilder(256);
            builder.Append("FPS ").Append(Mathf.RoundToInt(fps))
                .Append("  ms ").Append(_smoothedFrameMs.ToString("0.0"))
                .Append("  worst ").Append(_worstFrameMs.ToString("0.0")).Append('\n');
            builder.Append("tiles ").Append(activeTileAnimations)
                .Append("  fx ").Append(_activeMatchEffectCount)
                .Append("  pop ").Append(_activeScorePopupCount)
                .Append("  mem ").Append(memoryMb.ToString("0")).Append("mb\n");
            builder.Append("ptr ").Append(_pointerPressed ? "down" : "up")
                .Append("  drag ").Append(_dragTile != null ? _dragTile.TileId.ToString() : "-")
                .Append("  lock ").Append(_visualInputLockCount)
                .Append("  cand ").Append(_dragCandidateTileIds.Count).Append('\n');
            builder.Append("state ").Append(_screenState)
                .Append("  note ").Append(_lastInputNote);
            _performanceHudText.text = builder.ToString();
        }

        private int CountActiveTileAnimations()
        {
            var count = 0;
            foreach (var view in _viewsByTileId.Values)
            {
                if (view != null && view.IsAnimating)
                {
                    count++;
                }
            }

            return count;
        }

        private void NoteInput(string note)
        {
            _lastInputNote = note;
        }

        public bool CanPressTile(int tileId)
        {
            if (_ended || _round == null)
            {
                return false;
            }

            var tile = _round.GetTile(tileId);
            if (tile == null || tile.IsRemoved)
            {
                return false;
            }

            var zone = _round.GetTileZone(tileId);
            if (zone != TileZone.Board && zone != TileZone.WasteVisible && zone != TileZone.Hold)
            {
                return false;
            }

            if (!_round.IsBlocked(tileId))
            {
                return true;
            }

            return _selectedTile != null && _selectedTile.TileId != tileId && _round.IsValidMatchTarget(_selectedTile.TileId, tileId);
        }

        public bool CanDragTile(int tileId)
        {
            if (!CanPressTile(tileId))
            {
                return false;
            }

            var tile = _round.GetTile(tileId);
            return tile != null && tile.Definition.State != TileState.Complete && !_round.IsBlocked(tileId);
        }

        public void SetDebugLayoutZonesVisible(bool visible)
        {
            _showDebugLayoutZones = visible;
            if (_debugZonesRoot != null)
            {
                _debugZonesRoot.gameObject.SetActive(visible);
            }
        }

        public void SetPerformanceHudVisible(bool visible)
        {
            _performanceHudVisible = visible;
            if (_performanceHudRoot != null)
            {
                _performanceHudRoot.gameObject.SetActive(visible);
            }

            if (visible)
            {
                _performanceHudElapsed = 999f;
                _lastInputNote = "perf hud on";
            }
        }

        public void BeginDrag(PrototypeTileView tileView)
        {
            if (tileView == null)
            {
                return;
            }

            ClearSelection();
            StartTimerForPlayerMove();
            tileView.SetScaleMultiplier(1.08f);
            tileView.PutOnTop();
            tileView.SetVisualState(blocked: false, selected: false, dragging: true);
            tileView.ClearDragMagnetEffect(1.08f);
            _dragMatchTargetTileId = null;
            CacheDragMatchCandidates(tileView.TileId);
        }

        public void UpdateDrag(PrototypeTileView tileView)
        {
            if (tileView == null)
            {
                return;
            }

            var target = FindMatchCandidate(tileView.TileId, tileView.transform.position);
            var magnetStrength = 0f;
            Vector3? targetPosition = null;
            if (target.HasValue && _viewsByTileId.TryGetValue(target.Value, out var targetView))
            {
                targetPosition = targetView.transform.position;
                var distance = Vector3.Distance(tileView.transform.position, targetPosition.Value);
                magnetStrength = Mathf.Clamp01(1f - distance / Mathf.Max(0.001f, MatchCandidateFalloffRadius()));
            }

            RefreshDragMatchTarget(tileView, target, magnetStrength);

            if (targetPosition.HasValue)
            {
                tileView.SetDragMagnetEffect(targetPosition.Value, magnetStrength);
            }
            else
            {
                tileView.ClearDragMagnetEffect(1.08f);
            }
        }

        private void RefreshDragMatchTarget(PrototypeTileView dragTile, int? targetTileId, float magnetStrength)
        {
            if (_dragMatchTargetTileId.HasValue && _dragMatchTargetTileId != targetTileId)
            {
                RestoreDragCandidateVisual(_dragMatchTargetTileId.Value, dragTile);
            }

            _dragMatchTargetTileId = targetTileId;
            if (!targetTileId.HasValue ||
                !_viewsByTileId.TryGetValue(targetTileId.Value, out var targetView) ||
                targetView == dragTile ||
                _round.GetTile(targetView.TileId)?.IsRemoved != false)
            {
                return;
            }

            targetView.SetVisualState(
                _round.IsBlocked(targetView.TileId),
                _selectedTile != null && _selectedTile.TileId == targetView.TileId,
                false,
                matchTarget: true);
            targetView.SetMatchTargetIntensity(magnetStrength);
        }

        private void ClearDragMatchTarget(PrototypeTileView dragTile)
        {
            if (_dragMatchTargetTileId.HasValue)
            {
                RestoreDragCandidateVisual(_dragMatchTargetTileId.Value, dragTile);
            }

            _dragMatchTargetTileId = null;
        }

        private void RestoreDragCandidateVisual(int tileId, PrototypeTileView dragTile)
        {
            if (!_viewsByTileId.TryGetValue(tileId, out var view) ||
                view == dragTile ||
                _round.GetTile(view.TileId)?.IsRemoved != false)
            {
                return;
            }

            view.SetVisualState(
                _round.IsBlocked(view.TileId),
                _selectedTile != null && _selectedTile.TileId == view.TileId,
                false);
            view.SetMatchTargetIntensity(0f);
        }

        public void EndDrag(PrototypeTileView tileView)
        {
            if (tileView == null)
            {
                return;
            }

            ClearDragMatchTarget(tileView);
            var target = FindMatchCandidate(tileView.TileId, tileView.transform.position);
            var scoreBefore = _round.Scoring.Score;
            if (target.HasValue && _round.Match(tileView.TileId, target.Value).Success)
            {
                StartTimerForPlayerMove();
                var targetView = _viewsByTileId[target.Value];
                var clearTarget = targetView.transform.position;
                var scoreDelta = _round.Scoring.Score - scoreBefore;
                DeferPositiveProgressUpdate(scoreDelta);
                PlaySound("match_clear");
                SpawnMatchImpact(clearTarget);
                RefreshAllViews("Match +" + _round.Scoring.State.Matches, MatchRemovalTargets(tileView.TileId, clearTarget, target.Value, targetView.transform.position));
                ShowScorePopup(scoreDelta, clearTarget);
                NoteInput("drag match +" + scoreDelta);
                LockVisualInput();
                return;
            }

            var holdStart = tileView.transform.position;
            if (Vector3.Distance(tileView.transform.position, _holdPosition) < 1.75f && _round.StoreHold(tileView.TileId).Success)
            {
                StartTimerForPlayerMove();
                PlaySound("hold_add");
                RefreshAllViews("Held", arrivalStarts: ArrivalStarts(tileView.TileId, holdStart));
                NoteInput("hold " + tileView.TileId);
                LockVisualInput();
                return;
            }

            tileView.AnimateInvalidReturn(0.22f);
            tileView.SetVisualState(_round.IsBlocked(tileView.TileId), selected: false, dragging: false);
            tileView.SetMatchTargetIntensity(0f);
            NoteInput("invalid drag");
            LockVisualInput(0.12f);
        }

        public void TapTile(PrototypeTileView tileView)
        {
            if (tileView == null || _round == null || _ended)
            {
                return;
            }

            var tile = _round.GetTile(tileView.TileId);
            if (tile == null || tile.IsRemoved)
            {
                return;
            }

            if (tile.Definition.State == TileState.Complete)
            {
                var clearTarget = tileView.transform.position + new Vector3(0f, 0.35f, 0f);
                var scoreBefore = _round.Scoring.Score;
                if (_round.ClearComplete(tile.TileId()).Success)
                {
                    StartTimerForPlayerMove();
                    var scoreDelta = _round.Scoring.Score - scoreBefore;
                    DeferPositiveProgressUpdate(scoreDelta);
                    PlaySound("match_clear");
                    SpawnMatchImpact(clearTarget);
                    RefreshAllViews("Clear", RemovalTargets(clearTarget, tile.TileId()));
                    ShowScorePopup(scoreDelta, clearTarget);
                    NoteInput("clear +" + scoreDelta);
                    LockVisualInput();
                }
                return;
            }

            if (_selectedTile != null && _selectedTile != tileView)
            {
                var first = _selectedTile;
                var clearTarget = tileView.transform.position;
                var scoreBefore = _round.Scoring.Score;
                if (_round.Match(_selectedTile.TileId, tileView.TileId).Success)
                {
                    StartTimerForPlayerMove();
                    var scoreDelta = _round.Scoring.Score - scoreBefore;
                    DeferPositiveProgressUpdate(scoreDelta);
                    PlaySound("match_clear");
                    ClearSelection();
                    SpawnMatchImpact(clearTarget);
                    RefreshAllViews("Match", MatchRemovalTargets(first.TileId, clearTarget, tileView.TileId, tileView.transform.position));
                    ShowScorePopup(scoreDelta, clearTarget);
                    NoteInput("tap match +" + scoreDelta);
                    LockVisualInput();
                    return;
                }
            }

            if (_round.IsBlocked(tileView.TileId))
            {
                tileView.AnimateInvalidReturn(0.18f, BlockedTileColor());
                NoteInput("blocked tile " + tileView.TileId);
                LockVisualInput(0.10f);
                return;
            }

            if (_selectedTile == tileView)
            {
                ClearSelection();
                NoteInput("deselect " + tileView.TileId);
            }
            else
            {
                ClearSelection();
                _selectedTile = tileView;
                tileView.SetVisualState(blocked: false, selected: true, dragging: false);
                NoteInput("select " + tileView.TileId);
            }
        }

        private void StartRound()
        {
            StartCampaignLevel(_selectedCampaignLevelId);
        }

        private void StartCampaignLevel(int levelId)
        {
            if (_levelMapSuppressNextClick)
            {
                _levelMapSuppressNextClick = false;
                return;
            }

            LoadCampaignProgress();
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            if (levelId > _highestUnlockedCampaignLevel)
            {
                PlaySound("button_tap");
                return;
            }

            _campaignMode = true;
            _selectedCampaignLevelId = levelId;
            _testMode = false;
            _activeTestReport = null;
            _activeTestSeed = 0;
            _level = SummitLevelCatalog.GetLevel(levelId);
            BeginRound(GameRound.CreateStandard(_level.Seed), _level, playIntroDeal: true);
        }

        private void StartTestRound()
        {
            var seed = _nextTestSeed++;
            _campaignMode = false;
            _testMode = true;
            _activeTestSeed = seed;
            _activeTestReport = PuzzleDifficultyEvaluator.AnalyzeStandard(seed);
            _level = new LevelDefinition(
                id: seed,
                seed: seed,
                timeLimitSeconds: 240,
                oneStarScore: Mathf.Max(50, _activeTestReport.EstimatedTargetScore),
                twoStarScore: Mathf.Max(50, _activeTestReport.ScoreCeilingEstimate),
                threeStarScore: Mathf.Max(50, _activeTestReport.ScoreCeilingEstimate),
                difficultyScore: _activeTestReport.DifficultyScore);
            BeginRound(GameRound.CreateStandard(seed), _level, playIntroDeal: true);
        }

        private void StartRetryRound()
        {
            if (_testMode)
            {
                StartTestRound();
                return;
            }

            StartCampaignLevel(_level.Id > 0 ? _level.Id : _selectedCampaignLevelId);
        }

        public void StartRoundForTests(GameRound round, LevelDefinition level)
        {
            _testMode = false;
            _campaignMode = false;
            _activeTestReport = null;
            _activeTestSeed = 0;
            BeginRound(round, level, playIntroDeal: false);
        }

        private void BeginRound(GameRound round, LevelDefinition level, bool playIntroDeal)
        {
            StopAllCoroutines();
            _campaignResultRecorded = false;
            _progressRoutine = null;
            _hudScoreRoutine = null;
            _progressImpactRoutine = null;
            _activeScorePopupCount = 0;
            _activeMatchEffectCount = 0;
            _lastInputNote = "round begin";
            SetHomeVisible(false);
            SetEndConfirmVisible(false);
            SetResultsVisible(false);
            _level = level;
            _round = round;
            _remainingSeconds = _level.TimeLimitSeconds > 0 ? _level.TimeLimitSeconds : _round.Config.TimerLengthSeconds;
            _displayedRemainingSecond = -1;
            _timerRunning = false;
            _ended = false;
            _selectedTile = null;
            _pressedTile = null;
            _dragTile = null;
            _pointerPressed = false;
            _inputLocked = false;
            _visualInputLockCount = 0;
            _displayedHudScore = 0;
            _progressGoalCelebrated = false;
            SetHudScoreImmediate(0);
            SetProgressBarImmediate(0f);
            SetSettingsVisible(false);
            ApplyHudModeLayout();

            foreach (Transform child in _tilesRoot)
            {
                Destroy(child.gameObject);
            }

            SetResultsVisible(false);
            _viewsByTileId.Clear();
            CreateTiles();
            RefreshAllViews("Level " + _level.Id);
            RefreshTimerText();
            PlaySound("game_setup");
            if (playIntroDeal)
            {
                StartCoroutine(PlayIntroDeal());
            }
        }

        private void HandlePointerInput()
        {
            if (TryHandleHomeMapPointerInput())
            {
                return;
            }

            var gameplayBlocked = IsGameplayInputBlocked();
            if (_inputLocked && !gameplayBlocked)
            {
                NoteInput("global lock");
                return;
            }

            if (_round == null && !gameplayBlocked)
            {
                NoteInput("no round");
                return;
            }

            if (_screenState == PrototypeScreenState.Playing && _visualInputLockCount > 0)
            {
                if (_pointerPressed && TryGetPointerUp(out _))
                {
                    CancelActivePointerGesture();
                }

                NoteInput("visual lock");
                return;
            }

            if (TryGetPointerDown(out var downWorld))
            {
                _pointerPressed = true;
                _pressWorld = downWorld;
                _dragTile = null;
                _pressedTile = gameplayBlocked ? null : FindTopPressableTileAt(downWorld);

                if (_pressedTile != null && CanPressTile(_pressedTile.TileId))
                {
                    _dragOffset = _pressedTile.transform.position - downWorld;
                    NoteInput("press tile " + _pressedTile.TileId);
                    return;
                }

                _pressedTile = null;
                var clickTarget = FindTopClickTargetAt(downWorld);
                if (clickTarget != null)
                {
                    clickTarget.InvokeClick();
                    PlaySound("button_tap");
                    NoteInput("click " + clickTarget.name);
                }
                else
                {
                    NoteInput(gameplayBlocked ? "blocked down" : "empty down");
                }

                return;
            }

            if (gameplayBlocked || !_pointerPressed)
            {
                if (_pointerPressed && TryGetPointerUp(out _))
                {
                    CancelActivePointerGesture();
                }

                if (gameplayBlocked)
                {
                    NoteInput("blocked " + _screenState);
                }

                return;
            }

            if (TryGetPointerHeld(out var heldWorld) && _pressedTile != null)
            {
                if (_dragTile == null && (heldWorld - _pressWorld).sqrMagnitude > DragStartThresholdSqr)
                {
                    if (CanDragTile(_pressedTile.TileId))
                    {
                        _dragTile = _pressedTile;
                        BeginDrag(_dragTile);
                        NoteInput("drag " + _dragTile.TileId);
                    }
                    else
                    {
                        NoteInput("cannot drag " + _pressedTile.TileId);
                    }
                }

                if (_dragTile != null)
                {
                    _dragTile.transform.position = heldWorld + _dragOffset;
                    UpdateDrag(_dragTile);
                }
            }

            if (TryGetPointerUp(out _))
            {
                if (_dragTile != null)
                {
                    EndDrag(_dragTile);
                }
                else if (_pressedTile != null)
                {
                    TapTile(_pressedTile);
                }
                else
                {
                    NoteInput("release empty");
                }

                _pointerPressed = false;
                _pressedTile = null;
                _dragTile = null;
                _dragCandidateTileIds.Clear();
            }
        }

        private void CancelActivePointerGesture()
        {
            if (_dragTile != null)
            {
                ClearDragMatchTarget(_dragTile);
                _dragTile.ClearDragMagnetEffect();
                _dragTile.AnimateToHome(PrototypeVisualMetrics.TileSnapAnimationSeconds);
            }

            _dragCandidateTileIds.Clear();
            _pointerPressed = false;
            _pressedTile = null;
            _dragTile = null;
        }

        private void SetupCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                _camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
            }

            _camera.orthographic = true;
            _camera.orthographicSize = PrototypeVisualMetrics.PortraitWorldHeight * 0.5f;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.11f, 0.52f, 0.95f);
            UpdatePortraitViewport(force: true);
        }

        private void UpdatePortraitViewportIfNeeded()
        {
            if (Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight)
            {
                return;
            }

            UpdatePortraitViewport(force: false);
        }

        private void UpdatePortraitViewport(bool force)
        {
            if (_camera == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            if (!force && Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight)
            {
                return;
            }

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;

            var currentAspect = Screen.width / (float)Screen.height;
            if (currentAspect > PrototypeVisualMetrics.TargetPortraitAspect)
            {
                var viewportWidth = PrototypeVisualMetrics.TargetPortraitAspect / currentAspect;
                _camera.rect = new Rect((1f - viewportWidth) * 0.5f, 0f, viewportWidth, 1f);
            }
            else
            {
                var viewportHeight = currentAspect / PrototypeVisualMetrics.TargetPortraitAspect;
                _camera.rect = new Rect(0f, (1f - viewportHeight) * 0.5f, 1f, viewportHeight);
            }
        }

        private void SetupRoots()
        {
            _layout = PrototypeLayout.Calculate(
                BoardLayout.Pyramid(1, 2, 3, 4, 5, 6, 7),
                PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect,
                PrototypeVisualMetrics.PortraitWorldHeight,
                Mathf.Max(1, _camera.pixelWidth));

            _tilesRoot = new GameObject("Tiles").transform;
            _tilesRoot.SetParent(transform);

            _uiRoot = new GameObject("Prototype UI").transform;
            _uiRoot.SetParent(transform);

            _audioSource = gameObject.AddComponent<AudioSource>();
            CreateBackground();
            CreateStaticControls();
            CreateHud();
            CreateDebugZoneOverlays();
        }

        private void CreateBackground()
        {
            var bg = new GameObject("Background");
            bg.transform.SetParent(_uiRoot);
            bg.transform.position = new Vector3(0f, 0f, 4f);
            var renderer = bg.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.LoadSprite("SolitaireSummit/ui/gameplay_screen/background", 120f);
            renderer.sortingOrder = -100;
            SetSpriteWorldSize(
                renderer,
                PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect,
                PrototypeVisualMetrics.PortraitWorldHeight);

            _dividerRenderer = CreateSprite("Score Progress Track", PrototypeSpriteFactory.CreateProgressTrackSprite(), _layout.DividerPosition, 5, 1f);
            SetSpriteWorldSize(_dividerRenderer, PrototypeVisualMetrics.ProgressBarWidth, PrototypeVisualMetrics.ProgressBarTrackHeight);
            _progressFillRenderer = CreateSprite("Score Progress Fill", CreateProgressFillSprite(0f, false), _layout.DividerPosition + new Vector3(0f, 0f, -0.05f), 6, 1f);
            SetSpriteWorldSize(_progressFillRenderer, PrototypeVisualMetrics.ProgressBarWidth, PrototypeVisualMetrics.ProgressBarTrackHeight);
            SetProgressBarImmediate(0f);
            CreatePerformanceHud();
        }

        private void CreateDebugZoneOverlays()
        {
            _debugZonesRoot = new GameObject("Debug Layout Zones").transform;
            _debugZonesRoot.SetParent(_uiRoot);
            CreateDebugZone("Debug HUD Zone", _layout.HudZone, new Color(1f, 0.9f, 0.1f, 0.10f));
            CreateDebugZone("Debug Pyramid Zone", _layout.PyramidZone, new Color(0.2f, 1f, 0.4f, 0.10f));
            CreateDebugZone("Debug Waste Fan Zone", _layout.WasteFanZone, new Color(1f, 0.4f, 0.2f, 0.10f));
            CreateDebugZone("Debug Controls Zone", _layout.ControlsZone, new Color(0.4f, 0.7f, 1f, 0.10f));
            CreateDebugZone("Debug Undo Zone", _layout.UndoZone, new Color(0.8f, 0.5f, 1f, 0.10f));
            SetDebugLayoutZonesVisible(_showDebugLayoutZones);
        }

        private void CreateDebugZone(string name, Rect zone, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_debugZonesRoot);
            obj.transform.position = new Vector3(zone.center.x, zone.center.y, 3.2f);
            obj.transform.localScale = new Vector3(zone.width, zone.height, 1f);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateSolidSprite(color, 32, 32, 32f);
            renderer.sortingOrder = -40;
        }

        private void CreatePerformanceHud()
        {
            _performanceHudRoot = new GameObject("Performance HUD").transform;
            _performanceHudRoot.SetParent(_uiRoot);
            _performanceHudRoot.position = new Vector3(-3.95f, 9.46f, -1.6f);

            _performanceHudBackdrop = CreateSprite(
                "Performance HUD Backdrop",
                PrototypeSpriteFactory.CreateRoundedSprite(new Color(0.02f, 0.03f, 0.05f, 0.72f), new Color(1f, 0.84f, 0.22f, 0.55f), 4f, 512, 256, 128f),
                _performanceHudRoot.position + new Vector3(1.84f, -0.76f, 0.05f),
                520,
                1f);
            _performanceHudBackdrop.transform.SetParent(_performanceHudRoot, worldPositionStays: true);
            _performanceHudBackdrop.transform.localScale = new Vector3(3.9f, 1.55f, 1f);

            _performanceHudText = CreateText("PERF", _performanceHudRoot.position + new Vector3(0.14f, -0.10f, -0.04f), 0.12f, new Color(0.88f, 1f, 0.92f, 0.96f), 530);
            _performanceHudText.transform.SetParent(_performanceHudRoot, worldPositionStays: true);
            _performanceHudText.alignment = TextAlignmentOptions.TopLeft;
            _performanceHudText.fontSize = 1.18f;
            _performanceHudText.lineSpacing = -12f;
            _performanceHudText.textWrappingMode = TextWrappingModes.NoWrap;

            var toggleHit = CreateButton("Performance HUD Toggle Hit Area", _layout.TimerPosition + new Vector3(0f, 0.78f, -1.2f), new Vector2(1.8f, 0.85f), new Color(1f, 1f, 1f, 0.01f));
            toggleHit.GetComponent<SpriteRenderer>().sortingOrder = 540;
            toggleHit.AddComponent<PrototypeClickTarget>().Initialize(RegisterPerformanceHudTap);

            SetPerformanceHudVisible(false);
        }

        private void RegisterPerformanceHudTap()
        {
            var now = Time.unscaledTime;
            if (now - _performanceHudTapWindow > 1.25f)
            {
                _performanceHudTapCount = 0;
                _performanceHudTapWindow = now;
            }

            _performanceHudTapCount++;
            if (_performanceHudTapCount < 4)
            {
                return;
            }

            _performanceHudTapCount = 0;
            _performanceHudTapWindow = now;
            SetPerformanceHudVisible(!_performanceHudVisible);
        }

        private void CreateStaticControls()
        {
            _drawPosition = _layout.DrawPosition;
            _holdPosition = _layout.HoldPosition;
            _fanPositions[0] = _layout.FanPositions[0];
            _fanPositions[1] = _layout.FanPositions[1];
            _fanPositions[2] = _layout.FanPositions[2];

            _drawWellRenderer = CreateLuxuryWell("Draw Area", _drawPosition, 8);
            _holdRenderer = CreateLuxuryWell("Hold Area", _holdPosition, 8);
            _holdWellBaseScale = _holdRenderer.transform.localScale;
            _holdGlowRenderer = CreateHoldGlow();
            _holdGlowBaseScale = _holdGlowRenderer.transform.localScale;
            SetHoldWellState(occupied: false, animateReceive: false);
            _drawRecycleArrowRenderer = CreateSprite("Draw Redraw Arrow", "SolitaireSummit/ui/undo_button", _drawPosition + new Vector3(0f, 0f, -0.08f), 12, PrototypeVisualMetrics.UndoButtonScale * 0.62f, 135f);
            _drawRecycleArrowBaseScale = _drawRecycleArrowRenderer.transform.localScale;
            _drawRecycleArrowRenderer.color = new Color(1f, 0.88f, 0.22f, 0.82f);
            _drawRecycleArrowRenderer.enabled = false;
            _drawStackRenderer = CreateTileSizedSprite("Draw Stack", "SolitaireSummit/tiles/tile_back", new Vector3(_drawPosition.x, _drawPosition.y - 0.02f, -0.2f), 15, 128f);
            _drawStackBaseScale = _drawStackRenderer.transform.localScale;

            CreateLabelWithShadow("DRAW", _layout.DrawLabelPosition);
            CreateLabelWithShadow("HOLD", _layout.HoldLabelPosition);

            var undoButton = CreateSummitTextButton(
                "Undo Button",
                "UNDO",
                _layout.UndoPosition,
                60,
                new Vector2(2.36f, 0.88f),
                0.34f);
            undoButton.AddComponent<PrototypeClickTarget>().Initialize(Undo);

            var drawHit = CreateButton("Draw Hit Area", _drawPosition, Vector2.one * PrototypeVisualMetrics.DrawHoldHitSize * 1.25f, new Color(1f, 1f, 1f, 0.01f));
            drawHit.AddComponent<PrototypeClickTarget>().Initialize(Draw);

            var holdHit = CreateButton("Hold Hit Area", _holdPosition, Vector2.one * PrototypeVisualMetrics.DrawHoldHitSize * 1.25f, new Color(1f, 1f, 1f, 0.01f));
            holdHit.AddComponent<PrototypeClickTarget>().Initialize(StoreSelectedInHold);
        }

        private void CreateHud()
        {
            _scoreText = CreateText("0", _layout.DividerPosition + new Vector3(0f, 0.005f, -0.14f), 0.4f, Color.white, 90);
            ApplySummitTextStyle(_scoreText, SummitTextPreset.ScoreWhite);
            _timerText = CreateText("4:00", _layout.TimerPosition, 0.64f, Color.white, 80);
            ApplySummitTextStyle(_timerText, SummitTextPreset.ScoreWhite);
            _levelText = CreateText("Level 1", new Vector3(0f, 8.86f, 0f), 0.22f, new Color(0.76f, 0.95f, 1f, 0f), 80);
            ApplySummitTextStyle(_levelText, SummitTextPreset.SmallIce);
            _testSummaryText = CreateText("", new Vector3(0f, _layout.DividerPosition.y + 0.52f, -0.2f), 0.38f, new Color(0.9f, 0.97f, 1f), 85);
            ApplySummitTextStyle(_testSummaryText, SummitTextPreset.SmallIce);
            _testSummaryText.textWrappingMode = TextWrappingModes.Normal;
            _testSummaryText.lineSpacing = -10f;
            _testSummaryText.rectTransform.sizeDelta = new Vector2(8.35f, 1.45f);

            var endButton = CreateSummitTextButton(
                "End Button",
                "END",
                _layout.EndButtonPosition,
                80,
                new Vector2(2.62f, 0.98f),
                0.40f);
            endButton.AddComponent<PrototypeClickTarget>().Initialize(ShowEndConfirmation);

            var settingsButton = CreateSummitTextButton(
                "Settings Button",
                "SETTINGS",
                _layout.SettingsButtonPosition,
                80,
                new Vector2(3.32f, 1.02f),
                0.32f);
            settingsButton.AddComponent<PrototypeClickTarget>().Initialize(ShowSettingsOverlay);

            CreateHomeOverlay();
            CreateEndConfirmationOverlay();
            CreateResultsOverlay();
            CreateSettingsOverlay();
        }

        private void CreateHomeOverlay()
        {
            _homeRoot = new GameObject("Home Overlay").transform;
            _homeRoot.SetParent(_uiRoot);

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            _levelMapWorldWidth = worldWidth;

            var sky = CreateSprite(
                "Home Sky Fill",
                PrototypeSpriteFactory.CreateSolidSprite(new Color(0.55f, 0.78f, 0.92f, 1f), 32, 32, 32f),
                Vector3.forward * 0.6f,
                290,
                1f);
            sky.transform.SetParent(_homeRoot);
            SetSpriteWorldSize(sky, worldWidth, PrototypeVisualMetrics.PortraitWorldHeight);

            var optionsButton = CreateSpriteButton(
                "Home Options Button",
                "SolitaireSummit/ui/home_screen/gear_button",
                new Vector3(worldWidth * 0.5f - 0.78f, 8.42f, -0.92f),
                360,
                1f,
                255f,
                new Vector2(1.2f, 1.2f));
            optionsButton.transform.SetParent(_homeRoot);
            optionsButton.AddComponent<PrototypeClickTarget>().Initialize(ShowSettingsOverlay);

            var testButton = CreateSummitTextButton(
                "Home Test Button",
                "TEST",
                new Vector3(-worldWidth * 0.5f + 1.05f, -8.22f, -0.92f),
                360,
                new Vector2(1.72f, 0.72f),
                0.22f);
            testButton.transform.SetParent(_homeRoot);
            testButton.AddComponent<PrototypeClickTarget>().Initialize(StartTestRound);

            CreateCampaignLevelMap(worldWidth);
            SetHomeVisible(false);
        }

        private void CreateCampaignLevelMap(float worldWidth)
        {
            _levelMapWorldWidth = worldWidth;
            BuildVisibleWorldMap(SummitLevelCatalog.ProductionWorldIndex);
        }

        private void BuildVisibleWorldMap(int worldIndex)
        {
            LoadCampaignProgress();
            _visibleWorldIndex = SummitLevelCatalog.ClampEpisodeIndex(worldIndex);
            var world = SummitLevelCatalog.GetWorld(_visibleWorldIndex);
            var worldWidth = _levelMapWorldWidth > 0.01f
                ? _levelMapWorldWidth
                : PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;

            EnsureLevelMapChrome();
            RebuildLevelMapLayers();

            _levelMapViewportTopY = 7.18f;
            _levelMapViewportBottomY = -7.42f;
            _levelMapViewportHalfWidth = worldWidth * 0.48f;

            var nodeSize = new Vector2(1.12f, 0.98f);
            var pitchY = 1.38f;
            var laneWidth = Mathf.Min(worldWidth * 0.30f, 1.45f);
            var startY = _levelMapViewportBottomY + 1.05f;

            for (var levelId = world.FirstLevelId; levelId <= world.LastLevelId; levelId++)
            {
                var indexInWorld = levelId - world.FirstLevelId;
                var x = Mathf.Sin(indexInWorld * 0.72f) * laneWidth;
                var y = startY + indexInWorld * pitchY;
                CreateCampaignLevelButton(levelId, new Vector3(x, y, -0.9f), nodeSize);
            }

            var lastIndex = world.LevelCount - 1;
            var topNodeY = startY + lastIndex * pitchY;
            CreateRepeatingWorldGround(world, worldWidth);
            var contentTop = topNodeY + 1.15f;
            var contentBottom = startY - 1.15f;
            _levelMapMaxScrollY = Mathf.Max(0f, _levelMapViewportBottomY + 0.85f - contentBottom);
            _levelMapMinScrollY = Mathf.Min(0f, _levelMapViewportTopY - 0.65f - contentTop);
            SetLevelMapScroll(0f);
            RefreshLevelMapState();
            CenterLevelMapOnLevel(GetVisibleSelectedLevelId());
        }

        private void EnsureLevelMapChrome()
        {
            if (_levelMapTitleText == null)
            {
                _levelMapTitleText = CreateText("", new Vector3(0f, 7.55f, -0.9f), 0.22f, new Color(1f, 0.96f, 0.78f, 1f), 370);
                ApplySummitTextStyle(_levelMapTitleText, SummitTextPreset.SmallIce);
                _levelMapTitleText.transform.SetParent(_homeRoot);
            }

            if (_levelMapSelectionText == null)
            {
                _levelMapSelectionText = CreateText("", new Vector3(0f, -7.66f, -0.9f), 0.17f, new Color(1f, 0.96f, 0.78f, 1f), 370);
                ApplySummitTextStyle(_levelMapSelectionText, SummitTextPreset.SmallIce);
                _levelMapSelectionText.transform.SetParent(_homeRoot);
            }
        }

        private void RebuildLevelMapLayers()
        {
            _levelMapButtons.Clear();
            _levelMapGroundPlates.Clear();
            if (_levelMapScrollRoot != null)
            {
                Destroy(_levelMapScrollRoot.gameObject);
            }

            _levelMapScrollRoot = new GameObject("Campaign Level Map Scroll Root").transform;
            _levelMapScrollRoot.SetParent(_homeRoot);
            _levelMapScrollRoot.localPosition = Vector3.zero;

            _levelMapGroundRoot = new GameObject("Campaign Level Map Ground").transform;
            _levelMapGroundRoot.SetParent(_levelMapScrollRoot);
            _levelMapGroundRoot.localPosition = Vector3.zero;

            _levelMapPathRoot = new GameObject("Campaign Level Map Path").transform;
            _levelMapPathRoot.SetParent(_levelMapScrollRoot);
            _levelMapPathRoot.localPosition = Vector3.zero;

            _levelMapNodesRoot = new GameObject("Campaign Level Map Nodes").transform;
            _levelMapNodesRoot.SetParent(_levelMapScrollRoot);
            _levelMapNodesRoot.localPosition = Vector3.zero;
        }

        private void CreateRepeatingWorldGround(CampaignWorld world, float worldWidth)
        {
            var sprite = PrototypeSpriteFactory.LoadSprite(world.GroundSheetResource, 120f);
            _levelMapGroundSheetHeight = LevelMapGroundRepeat.SheetWorldHeight(
                worldWidth,
                sprite.bounds.size.x,
                sprite.bounds.size.y);
            var viewportHeight = Mathf.Max(0.01f, _levelMapViewportTopY - _levelMapViewportBottomY);
            var plateCount = LevelMapGroundRepeat.RepeatingPlateCount(viewportHeight, _levelMapGroundSheetHeight);
            _levelMapGroundPlateCenters = new float[plateCount];

            for (var i = 0; i < plateCount; i++)
            {
                var plate = CreateSprite(
                    "World " + (world.WorldIndex + 1) + " Ground Sheet " + (i + 1),
                    world.GroundSheetResource,
                    Vector3.zero,
                    305,
                    1f,
                    120f);
                plate.transform.SetParent(_levelMapGroundRoot, false);
                SetSpriteWorldSize(plate, worldWidth, _levelMapGroundSheetHeight);
                _levelMapGroundPlates.Add(plate);
            }

            RefreshLevelMapGroundRepeat();
        }

        private void RefreshLevelMapGroundRepeat()
        {
            if (_levelMapGroundPlates.Count == 0 || _levelMapGroundPlateCenters.Length == 0)
            {
                return;
            }

            var visibleBottom = _levelMapViewportBottomY - _levelMapScrollY;
            LevelMapGroundRepeat.FillPlateCenters(
                visibleBottom,
                _levelMapGroundSheetHeight,
                _levelMapGroundPlateCenters);
            for (var i = 0; i < _levelMapGroundPlates.Count && i < _levelMapGroundPlateCenters.Length; i++)
            {
                var plate = _levelMapGroundPlates[i];
                if (plate == null)
                {
                    continue;
                }

                plate.transform.localPosition = new Vector3(0f, _levelMapGroundPlateCenters[i], 0.35f + i * 0.001f);
            }
        }

        private void CreateCampaignLevelButton(int levelId, Vector3 position, Vector2 size)
        {
            var labelSize = levelId >= 100 ? 0.24f : (levelId >= 10 ? 0.30f : 0.38f);
            var button = CreateSummitTextButton("Campaign Level " + levelId, levelId.ToString(), position, 345, size, labelSize);
            button.transform.SetParent(_levelMapNodesRoot != null ? _levelMapNodesRoot : _homeRoot);
            var capturedLevelId = levelId;
            button.AddComponent<PrototypeClickTarget>().Initialize(() => StartCampaignLevel(capturedLevelId));

            _levelMapButtons.Add(new LevelMapButton
            {
                LevelId = levelId,
                Root = button,
                Background = button.GetComponentInChildren<SpriteRenderer>(),
                Label = button.GetComponentInChildren<TextMeshPro>(),
                Collider = button.GetComponent<BoxCollider2D>()
            });
        }

        private void LoadCampaignProgress()
        {
            _highestUnlockedCampaignLevel = Mathf.Clamp(
                PlayerPrefs.GetInt(CampaignHighestUnlockedKey, 1),
                1,
                SummitLevelCatalog.LevelCount);
            _selectedCampaignLevelId = Mathf.Clamp(_selectedCampaignLevelId, 1, _highestUnlockedCampaignLevel);
        }

        private CampaignWorld GetVisibleWorld()
        {
            return SummitLevelCatalog.GetWorld(_visibleWorldIndex);
        }

        private int GetVisibleSelectedLevelId()
        {
            LoadCampaignProgress();
            return GetVisibleWorld().ClampLevelId(_selectedCampaignLevelId);
        }

        private void RefreshLevelMapState()
        {
            if (_homeRoot == null || _levelMapButtons.Count == 0)
            {
                return;
            }

            LoadCampaignProgress();
            var world = GetVisibleWorld();
            var visibleSelectedLevelId = world.ClampLevelId(_selectedCampaignLevelId);
            if (_levelMapTitleText != null)
            {
                _levelMapTitleText.text = string.Format(
                    "WORLD {0} - {1}",
                    world.WorldIndex + 1,
                    world.Name.ToUpperInvariant());
            }

            if (_levelMapSelectionText != null)
            {
                _levelMapSelectionText.text = string.Format(
                    "{0}/{1} LEVELS UNLOCKED",
                    world.GetUnlockedCount(_highestUnlockedCampaignLevel),
                    world.LevelCount);
            }

            foreach (var node in _levelMapButtons)
            {
                var unlocked = node.LevelId <= _highestUnlockedCampaignLevel;
                var selected = node.LevelId == visibleSelectedLevelId;
                var visible = IsLevelMapNodeVisible(node);
                if (node.Root != null)
                {
                    node.Root.SetActive(visible);
                }

                if (node.Collider != null)
                {
                    node.Collider.enabled = visible && unlocked;
                }

                if (node.Root != null)
                {
                    var labels = node.Root.GetComponentsInChildren<TextMeshPro>(true);
                    for (var i = 0; i < labels.Length; i++)
                    {
                        labels[i].text = unlocked ? node.LevelId.ToString() : "-";
                        labels[i].color = unlocked
                            ? new Color(1f, 0.96f, 0.82f, labels[i].color.a)
                            : new Color(0.58f, 0.66f, 0.78f, labels[i].color.a);
                    }
                }

                if (node.Label != null)
                {
                    node.Label.text = unlocked ? node.LevelId.ToString() : "-";
                }

                if (node.Background != null)
                {
                    node.Background.color = selected
                        ? new Color(1f, 0.95f, 0.62f, 1f)
                        : (unlocked ? Color.white : new Color(0.42f, 0.48f, 0.58f, 0.82f));
                }
            }
        }

        private void SetLevelMapScroll(float scrollY)
        {
            _levelMapScrollY = Mathf.Clamp(scrollY, _levelMapMinScrollY, _levelMapMaxScrollY);
            if (_levelMapScrollRoot != null)
            {
                _levelMapScrollRoot.localPosition = new Vector3(0f, _levelMapScrollY, 0f);
                RefreshLevelMapGroundRepeat();
                RefreshLevelMapNodeVisibility();
            }
        }

        private void CenterLevelMapOnLevel(int levelId)
        {
            if (_levelMapScrollRoot == null || _levelMapButtons.Count == 0)
            {
                return;
            }

            var visibleLevelId = GetVisibleWorld().ClampLevelId(levelId);
            LevelMapButton selected = null;
            foreach (var node in _levelMapButtons)
            {
                if (node.LevelId == visibleLevelId)
                {
                    selected = node;
                    break;
                }
            }

            if (selected == null || selected.Root == null)
            {
                return;
            }

            var viewportCenterY = (_levelMapViewportTopY + _levelMapViewportBottomY) * 0.5f;
            SetLevelMapScroll(viewportCenterY - selected.Root.transform.localPosition.y);
        }

        private bool IsLevelMapNodeVisible(LevelMapButton node)
        {
            if (node == null || node.Root == null || _levelMapScrollRoot == null)
            {
                return true;
            }

            var y = node.Root.transform.position.y;
            return y <= _levelMapViewportTopY + 0.75f && y >= _levelMapViewportBottomY - 0.75f;
        }

        private void RefreshLevelMapNodeVisibility()
        {
            foreach (var node in _levelMapButtons)
            {
                if (node.Root == null)
                {
                    continue;
                }

                var visible = IsLevelMapNodeVisible(node);
                var unlocked = node.LevelId <= _highestUnlockedCampaignLevel;
                node.Root.SetActive(visible);
                if (node.Collider != null)
                {
                    node.Collider.enabled = visible && unlocked;
                }
            }
        }

        private bool TryHandleHomeMapPointerInput()
        {
            if (!_homeVisible || _settingsVisible || _endConfirmVisible || _resultsVisible || _levelMapScrollRoot == null)
            {
                return false;
            }

            if (TryGetPointerDown(out var downWorld))
            {
                _pointerPressed = true;
                _pressWorld = downWorld;
                var clickTarget = FindTopClickTargetAt(downWorld);
                if (IsHomeChromeClickTarget(clickTarget))
                {
                    clickTarget.InvokeClick();
                    PlaySound("button_tap");
                    NoteInput("click " + clickTarget.name);
                    return true;
                }

                BeginLevelMapDrag(downWorld);
                _pendingHomeClickTarget = IsCampaignLevelClickTarget(clickTarget) ? clickTarget : null;
                NoteInput("map press");
                return true;
            }

            if (_levelMapDragging)
            {
                if (TryGetPointerHeld(out var heldWorld))
                {
                    ContinueLevelMapDrag(heldWorld);
                }

                if (TryGetPointerUp(out _))
                {
                    EndLevelMapDrag();
                    if (!_levelMapSuppressNextClick && _pendingHomeClickTarget != null)
                    {
                        _pendingHomeClickTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + _pendingHomeClickTarget.name);
                    }

                    _pendingHomeClickTarget = null;
                    _pointerPressed = false;
                }

                return true;
            }

            return false;
        }

        private static bool IsHomeChromeClickTarget(PrototypeClickTarget target)
        {
            return target != null &&
                (target.name == "Home Options Button" || target.name == "Home Test Button");
        }

        private static bool IsCampaignLevelClickTarget(PrototypeClickTarget target)
        {
            return target != null && target.name.StartsWith("Campaign Level ", StringComparison.Ordinal);
        }

        private void UpdateLevelMapScrollInput()
        {
            if (!_homeVisible || _settingsVisible || _homeRoot == null || _levelMapScrollRoot == null)
            {
                return;
            }

            if (Mathf.Abs(_levelMapMaxScrollY - _levelMapMinScrollY) <= 0.01f)
            {
                return;
            }

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                var wheel = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f)
                {
                    SetLevelMapScroll(_levelMapScrollY - wheel * 0.01f * LevelMapScrollWheelSpeed);
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            var legacyWheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(legacyWheel) > 0.01f)
            {
                SetLevelMapScroll(_levelMapScrollY - legacyWheel * LevelMapScrollWheelSpeed);
            }
#endif
        }

        private void BeginLevelMapDrag(Vector3 world)
        {
            _levelMapDragging = true;
            _levelMapSuppressNextClick = false;
            _levelMapLastPointerWorld = world;
            _levelMapPointerDownWorld = world;
        }

        private void ContinueLevelMapDrag(Vector3 world)
        {
            var delta = world.y - _levelMapLastPointerWorld.y;
            _levelMapLastPointerWorld = world;
            if ((world - _levelMapPointerDownWorld).sqrMagnitude > LevelMapDragThreshold * LevelMapDragThreshold)
            {
                _levelMapSuppressNextClick = true;
            }

            SetLevelMapScroll(_levelMapScrollY + delta);
        }

        private void EndLevelMapDrag()
        {
            _levelMapDragging = false;
        }

        private void CreateEndConfirmationOverlay()
        {
            _endConfirmRoot = new GameObject("End Confirmation Overlay").transform;
            _endConfirmRoot.SetParent(_uiRoot);

            CreateDimScrim(_endConfirmRoot, "End Confirmation Dim Scrim", ModalScrimSortingOrder);

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var overlayCanvasWidth = worldWidth * AreYouSureVisibleWidthFraction / AreYouSurePanelCanvasWidthFraction;
            var overlayCanvasHeight = overlayCanvasWidth * AreYouSureCanvasAspect;
            var overlay = CreateSprite("Are You Sure Overlay Art", "SolitaireSummit/ui/scene_generator/are_you_sure_01", new Vector3(0f, 0f, -0.84f), ModalPanelSortingOrder, 1f, 120f);
            overlay.transform.SetParent(_endConfirmRoot, worldPositionStays: true);
            SetSpriteWorldSize(overlay, overlayCanvasWidth, overlayCanvasHeight);

            var yesButton = CreateSummitTextButton("End Yes Button", "YES", new Vector3(0f, -1.38f, -0.9f), ModalButtonSortingOrder, new Vector2(2.34f, 0.86f), 0.42f);
            yesButton.transform.SetParent(_endConfirmRoot);
            yesButton.AddComponent<PrototypeClickTarget>().Initialize(ConfirmEndRound);

            var noButton = CreateSummitTextButton("End No Button", "NO", new Vector3(0f, -2.45f, -0.9f), ModalButtonSortingOrder, new Vector2(2.34f, 0.86f), 0.42f);
            noButton.transform.SetParent(_endConfirmRoot);
            noButton.AddComponent<PrototypeClickTarget>().Initialize(HideEndConfirmation);

            SetEndConfirmVisible(false);
        }

        private void CreateResultsOverlay()
        {
            _resultsRoot = new GameObject("Results Overlay").transform;
            _resultsRoot.SetParent(_uiRoot);
            _resultsPanelRoot = CreateUiGroup(_resultsRoot, "Results Panel Group");
            _resultsTitleGroup = CreateUiGroup(_resultsRoot, "Results Title Group");
            _resultsTargetGroup = CreateUiGroup(_resultsRoot, "Results Target Group");
            _resultsScoreGroup = CreateUiGroup(_resultsRoot, "Results Score Group");
            _resultsToggleGroup = CreateUiGroup(_resultsRoot, "Results Toggle Group");
            _resultsButtonsGroup = CreateUiGroup(_resultsRoot, "Results Buttons Group");
            _resultsFireGroup = CreateUiGroup(_resultsRoot, "Results Fire Group");

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var background = CreateSprite("Round Over Background", "SolitaireSummit/ui/round_over/background", new Vector3(0f, 0f, -0.84f), 300, 1f, 120f);
            background.transform.SetParent(_resultsPanelRoot);
            SetSpriteWorldSize(background, worldWidth, PrototypeVisualMetrics.PortraitWorldHeight);
            var backgroundCollider = background.gameObject.AddComponent<BoxCollider2D>();
            backgroundCollider.isTrigger = true;
            backgroundCollider.size = background.sprite.bounds.size;
            background.gameObject.AddComponent<PrototypeClickTarget>().Initialize(() => { });

            var fire = CreateSprite("Round Over Fireplace Fire", "SolitaireSummit/ui/round_over/fire_sprite", new Vector3(0f, -5.72f, -0.88f), 312, 1f, 120f);
            fire.transform.SetParent(_resultsFireGroup);
            SetSpriteWorldSize(fire, 2.24f, 2.43f);
            fire.gameObject.AddComponent<FireplaceFireAnimator>();

            var overlay = CreateSprite("Round Over Overlay Art", "SolitaireSummit/ui/round_over/overlay", new Vector3(0f, ResultsOverlayCenterY, -0.92f), 320, 1f, 120f);
            overlay.transform.SetParent(_resultsPanelRoot);
            SetSpriteWorldSize(overlay, worldWidth * ResultsOverlayWidthScale, PrototypeVisualMetrics.PortraitWorldHeight * ResultsOverlayHeightScale);

            _resultsTitleText = CreateText("", new Vector3(0f, 4.35f, -1f), 0.52f, Color.white, 350);
            _resultsTitleText.transform.SetParent(_resultsTitleGroup);
            ApplySummitTextStyle(_resultsTitleText, SummitTextPreset.LogoWhite);

            _resultsTargetLabelText = CreateText("", new Vector3(0f, 3.18f, -1f), 0.24f, new Color(0.96f, 0.98f, 1f), 350);
            _resultsTargetLabelText.transform.SetParent(_resultsTargetGroup);
            ApplySummitTextStyle(_resultsTargetLabelText, SummitTextPreset.SmallIce);
            _resultsTargetText = CreateText("0", ResultsOverlayPoint(384f, 407.5f), 0.34f, Color.white, 350);
            _resultsTargetText.transform.SetParent(_resultsTargetGroup);
            ApplyRoundOverNumberStyle(_resultsTargetText, RoundOverNumberTone.Ice);

            _resultsFinalLabelText = CreateText("", new Vector3(0f, 1.84f, -1f), 0.34f, Color.white, 350);
            _resultsFinalLabelText.transform.SetParent(_resultsScoreGroup);
            ApplySummitTextStyle(_resultsFinalLabelText, SummitTextPreset.LogoWhite);
            _resultsFinalScoreText = CreateText("0", ResultsOverlayPoint(384f, 558.5f), 0.50f, new Color(1f, 0.86f, 0.23f), 350);
            _resultsFinalScoreText.transform.SetParent(_resultsScoreGroup);
            ApplyRoundOverNumberStyle(_resultsFinalScoreText, RoundOverNumberTone.Gold);
            _resultsTestSummaryText = CreateText("", new Vector3(0f, 0.23f, -1f), 0.16f, new Color(0.82f, 0.92f, 1f), 350);
            _resultsTestSummaryText.transform.SetParent(_resultsScoreGroup);
            ApplySummitTextStyle(_resultsTestSummaryText, SummitTextPreset.SmallIce);
            _resultsTestSummaryText.textWrappingMode = TextWrappingModes.Normal;
            _resultsTestSummaryText.rectTransform.sizeDelta = new Vector2(7.0f, 0.8f);

            _breakdownRoot = new GameObject("Score Breakdown").transform;
            _breakdownRoot.SetParent(_resultsRoot);
            _breakdownMatchesText = CreateBreakdownRow("MATCHES", 582f, 660.5f);
            _breakdownStreakText = CreateBreakdownRow("STREAK BONUS", 582f, 745.5f);
            _breakdownRedrawText = CreateBreakdownRow("REDRAW COST", 582f, 829.5f);
            _breakdownStonesText = CreateBreakdownRow("TILES REMAINING", 582f, 913.5f);
            _breakdownCompletionText = CreateBreakdownRow("COMPLETION BONUS", 582f, 998.5f);
            _breakdownTimeText = CreateBreakdownRow("TIME BONUS", 582f, 1083.5f);

            var tryAgainButton = CreateSummitTextButton("Try Again Button", "TRY AGAIN", new Vector3(-1.85f, -7.32f, -0.9f), 360, new Vector2(2.55f, 0.96f), 0.25f);
            tryAgainButton.transform.SetParent(_resultsButtonsGroup);
            tryAgainButton.AddComponent<PrototypeClickTarget>().Initialize(StartRetryRound);

            var homeButton = CreateSummitTextButton("Results Home Button", "HOME", new Vector3(1.85f, -7.32f, -0.9f), 360, new Vector2(2.18f, 0.96f), 0.32f);
            homeButton.transform.SetParent(_resultsButtonsGroup);
            homeButton.AddComponent<PrototypeClickTarget>().Initialize(ReturnHome);

            SetResultsVisible(false);
        }

        private TextMeshPro CreateBreakdownRow(string label, float pixelX, float pixelY)
        {
            var valueText = CreateText("0", ResultsOverlayPoint(pixelX, pixelY), 0.24f, new Color(1f, 0.86f, 0.23f), 350);
            valueText.transform.SetParent(_breakdownRoot);
            valueText.alignment = TextAlignmentOptions.Center;
            valueText.rectTransform.sizeDelta = new Vector2(0.9f, 0.42f);
            ApplyRoundOverNumberStyle(valueText, RoundOverNumberTone.Gold);
            return valueText;
        }

        private enum RoundOverNumberTone
        {
            Ice,
            Gold
        }

        private enum SummitTextPreset
        {
            LogoWhite,
            ScoreWhite,
            Gold,
            SmallIce,
            PositiveGreen,
            WarningRed
        }

        private void ApplyRoundOverNumberStyle(TextMeshPro text, RoundOverNumberTone tone)
        {
            ApplySummitTextStyle(text, tone == RoundOverNumberTone.Gold ? SummitTextPreset.Gold : SummitTextPreset.LogoWhite);
        }

        private void ApplySummitTextStyle(TextMeshPro text, SummitTextPreset preset)
        {
            if (text == null)
            {
                return;
            }

            var style = SummitTextStyle.ForPreset(preset);
            var alpha = text.color.a;
            var face = style.Face;
            face.a *= alpha;
            var outline = style.Outline;
            outline.a *= alpha;
            var shadow = style.Shadow;
            shadow.a *= alpha;
            var glow = style.Glow;
            glow.a *= alpha;
            ShaderUtilities.GetShaderPropertyIDs();

            text.font = BowlbyFontAsset();
            text.alignment = TextAlignmentOptions.Center;
            text.horizontalAlignment = HorizontalAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.fontStyle = FontStyles.Normal;
            text.characterSpacing = style.CharacterSpacing;
            text.color = face;

            var material = new Material(text.fontSharedMaterial);
            material.name = text.name + " " + preset + " TMP Material";
            if (material.HasProperty(ShaderUtilities.ID_FaceColor))
            {
                material.SetColor(ShaderUtilities.ID_FaceColor, face);
            }

            if (material.HasProperty(ShaderUtilities.ID_OutlineColor))
            {
                material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            }

            if (material.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, style.OutlineWidth);
            }

            if (material.HasProperty(ShaderUtilities.ID_OutlineSoftness))
            {
                material.SetFloat(ShaderUtilities.ID_OutlineSoftness, style.OutlineSoftness);
            }

            if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, shadow);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, style.ShadowOffset.x);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, style.ShadowOffset.y);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, style.ShadowDilate);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, style.ShadowSoftness);
            }

            if (material.HasProperty(ShaderUtilities.ID_GlowColor))
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Glow);
                material.SetColor(ShaderUtilities.ID_GlowColor, glow);
                material.SetFloat(ShaderUtilities.ID_GlowOuter, style.GlowOuter);
                material.SetFloat(ShaderUtilities.ID_GlowPower, style.GlowPower);
            }

            text.fontSharedMaterial = material;
            text.ForceMeshUpdate();
        }

        private readonly struct SummitTextStyle
        {
            public readonly Color Face;
            public readonly Color Outline;
            public readonly Color Shadow;
            public readonly Color Glow;
            public readonly Vector2 ShadowOffset;
            public readonly float OutlineWidth;
            public readonly float OutlineSoftness;
            public readonly float ShadowDilate;
            public readonly float ShadowSoftness;
            public readonly float GlowOuter;
            public readonly float GlowPower;
            public readonly float CharacterSpacing;

            private SummitTextStyle(
                Color face,
                Color outline,
                Color shadow,
                Color glow,
                Vector2 shadowOffset,
                float outlineWidth,
                float outlineSoftness,
                float shadowDilate,
                float shadowSoftness,
                float glowOuter,
                float glowPower,
                float characterSpacing)
            {
                Face = face;
                Outline = outline;
                Shadow = shadow;
                Glow = glow;
                ShadowOffset = shadowOffset;
                OutlineWidth = outlineWidth;
                OutlineSoftness = outlineSoftness;
                ShadowDilate = shadowDilate;
                ShadowSoftness = shadowSoftness;
                GlowOuter = glowOuter;
                GlowPower = glowPower;
                CharacterSpacing = characterSpacing;
            }

            public static SummitTextStyle ForPreset(SummitTextPreset preset)
            {
                return preset switch
                {
                    SummitTextPreset.Gold => new SummitTextStyle(
                        new Color(1f, 0.84f, 0.16f, 1f),
                        new Color(0.24f, 0.27f, 0.30f, 1f),
                        new Color(0.48f, 0.27f, 0.02f, 0.82f),
                        new Color(1f, 0.96f, 0.42f, 0.28f),
                        new Vector2(0.30f, -0.38f),
                        0.17f,
                        0.04f,
                        0.08f,
                        0.10f,
                        0.12f,
                        0.45f,
                        0f),
                    SummitTextPreset.ScoreWhite => new SummitTextStyle(
                        new Color(1f, 0.98f, 0.92f, 1f),
                        new Color(0.30f, 0.37f, 0.43f, 1f),
                        new Color(0.52f, 0.28f, 0.02f, 0.72f),
                        new Color(1f, 0.93f, 0.52f, 0.18f),
                        new Vector2(0.24f, -0.32f),
                        0.14f,
                        0.035f,
                        0.06f,
                        0.10f,
                        0.08f,
                        0.35f,
                        0f),
                    SummitTextPreset.SmallIce => new SummitTextStyle(
                        new Color(0.90f, 0.98f, 1f, 1f),
                        new Color(0.20f, 0.36f, 0.47f, 1f),
                        new Color(0.08f, 0.16f, 0.22f, 0.68f),
                        new Color(0.62f, 0.92f, 1f, 0.16f),
                        new Vector2(0.20f, -0.28f),
                        0.12f,
                        0.035f,
                        0.04f,
                        0.11f,
                        0.08f,
                        0.35f,
                        0f),
                    SummitTextPreset.PositiveGreen => new SummitTextStyle(
                        new Color(0.36f, 1f, 0.52f, 1f),
                        new Color(0.08f, 0.30f, 0.16f, 1f),
                        new Color(0.02f, 0.22f, 0.08f, 0.70f),
                        new Color(0.70f, 1f, 0.72f, 0.20f),
                        new Vector2(0.24f, -0.30f),
                        0.13f,
                        0.035f,
                        0.05f,
                        0.10f,
                        0.08f,
                        0.35f,
                        0f),
                    SummitTextPreset.WarningRed => new SummitTextStyle(
                        new Color(1f, 0.38f, 0.32f, 1f),
                        new Color(0.38f, 0.06f, 0.05f, 1f),
                        new Color(0.24f, 0.03f, 0.02f, 0.76f),
                        new Color(1f, 0.58f, 0.42f, 0.18f),
                        new Vector2(0.24f, -0.30f),
                        0.14f,
                        0.035f,
                        0.05f,
                        0.10f,
                        0.08f,
                        0.35f,
                        0f),
                    _ => new SummitTextStyle(
                        new Color(1f, 0.98f, 0.92f, 1f),
                        new Color(0.25f, 0.34f, 0.40f, 1f),
                        new Color(0.46f, 0.25f, 0.03f, 0.74f),
                        new Color(1f, 0.94f, 0.58f, 0.18f),
                        new Vector2(0.26f, -0.34f),
                        0.15f,
                        0.035f,
                        0.06f,
                        0.10f,
                        0.10f,
                        0.40f,
                        0f)
                };
            }
        }

        private static Vector3 ResultsOverlayPoint(float pixelX, float pixelY, float z = -1f)
        {
            var screenWorldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var overlayWorldWidth = screenWorldWidth * ResultsOverlayWidthScale;
            var overlayWorldHeight = PrototypeVisualMetrics.PortraitWorldHeight * ResultsOverlayHeightScale;
            var worldX = ((pixelX / ResultsOverlayPixelWidth) - 0.5f) * overlayWorldWidth;
            var worldY = ResultsOverlayCenterY + ((0.5f - (pixelY / ResultsOverlayPixelHeight)) * overlayWorldHeight);
            return new Vector3(worldX, worldY, z);
        }

        private static Transform CreateUiGroup(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent);
            group.localPosition = Vector3.zero;
            group.localRotation = Quaternion.identity;
            group.localScale = Vector3.one;
            return group;
        }

        private void CreateOverlayScrim(Transform parent, string name, int sortingOrder)
        {
            var scrim = new GameObject(name);
            scrim.transform.SetParent(parent);
            scrim.transform.position = new Vector3(0f, 0f, -0.7f);
            scrim.transform.localScale = new Vector3(9f, 20f, 1f);
            var renderer = scrim.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(new Color(0.04f, 0.20f, 0.58f, 0.58f), new Color(0.04f, 0.20f, 0.58f, 0.58f), 0f, 256, 512, 64f);
            renderer.sortingOrder = sortingOrder;
            var collider = scrim.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = Vector2.one;
            scrim.AddComponent<PrototypeClickTarget>().Initialize(() => { });
        }

        private void CreateDimScrim(Transform parent, string name, int sortingOrder)
        {
            var scrim = new GameObject(name);
            scrim.transform.SetParent(parent);
            scrim.transform.position = new Vector3(0f, 0f, -0.7f);
            scrim.transform.localScale = new Vector3(9f, 20f, 1f);
            var renderer = scrim.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(new Color(0f, 0f, 0f, 0.48f), new Color(0f, 0f, 0f, 0.48f), 0f, 256, 512, 64f);
            renderer.sortingOrder = sortingOrder;
            var collider = scrim.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = Vector2.one;
            scrim.AddComponent<PrototypeClickTarget>().Initialize(() => { });
        }

        private GameObject CreateOverlayPanel(Transform parent, string name, Vector3 position, Vector3 scale, int sortingOrder)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent);
            panel.transform.position = position;
            panel.transform.localScale = scale;
            var renderer = panel.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(new Color(0.02f, 0.39f, 1f, 1f), new Color(1f, 0.85f, 0.24f, 1f), 18f, 512, 768, 96f);
            renderer.sortingOrder = sortingOrder;
            return panel;
        }

        private void CreateSettingsOverlay()
        {
            LoadSettings();

            _settingsRoot = new GameObject("Settings Overlay").transform;
            _settingsRoot.SetParent(_uiRoot);

            var scrim = new GameObject("Settings Scrim");
            scrim.transform.SetParent(_settingsRoot);
            scrim.transform.position = new Vector3(0f, 0f, -0.7f);
            scrim.transform.localScale = new Vector3(9f, 20f, 1f);
            var scrimRenderer = scrim.AddComponent<SpriteRenderer>();
            scrimRenderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(new Color(0.04f, 0.20f, 0.58f, 0.58f), new Color(0.04f, 0.20f, 0.58f, 0.58f), 0f, 256, 512, 64f);
            scrimRenderer.sortingOrder = ModalScrimSortingOrder;
            var scrimCollider = scrim.AddComponent<BoxCollider2D>();
            scrimCollider.isTrigger = true;
            scrimCollider.size = Vector2.one;
            scrim.AddComponent<PrototypeClickTarget>().Initialize(() => { });

            var panel = new GameObject("Settings Panel");
            panel.transform.SetParent(_settingsRoot);
            panel.transform.position = new Vector3(0f, -0.35f, -0.8f);
            panel.transform.localScale = new Vector3(7.25f, 10.6f, 1f);
            var panelRenderer = panel.AddComponent<SpriteRenderer>();
            panelRenderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(new Color(0.02f, 0.39f, 1f, 1f), new Color(1f, 0.85f, 0.24f, 1f), 18f, 512, 768, 96f);
            panelRenderer.sortingOrder = ModalPanelSortingOrder;

            var title = CreateText("SETTINGS", new Vector3(0f, 3.95f, -0.9f), 0.5f, Color.white, ModalButtonSortingOrder);
            title.transform.SetParent(_settingsRoot);
            ApplySummitTextStyle(title, SummitTextPreset.LogoWhite);

            _musicValueText = CreateSettingsRow("Music Setting", "MUSIC", new Vector3(0f, 1.9f, -0.9f), ToggleMusic);
            _soundValueText = CreateSettingsRow("Sound Setting", "SOUND", new Vector3(0f, -0.1f, -0.9f), ToggleSound);
            _vibrationsValueText = CreateSettingsRow("Vibrations Setting", "VIBRATIONS", new Vector3(0f, -2.1f, -0.9f), ToggleVibrations);

            var closeButton = CreateSummitTextButton("Settings Close Button", "CLOSE", new Vector3(0f, -3.42f, -0.9f), ModalButtonSortingOrder, new Vector2(2.0f, 0.86f), 0.32f);
            closeButton.transform.SetParent(_settingsRoot);
            closeButton.AddComponent<PrototypeClickTarget>().Initialize(HideSettingsOverlay);

            RefreshSettingsLabels();
            SetSettingsVisible(false);
        }

        private TextMeshPro CreateSettingsRow(string name, string label, Vector3 position, System.Action onClick)
        {
            var button = CreateSummitTextButton(name, "", position, ModalButtonSortingOrder, new Vector2(4.2f, 0.92f), 0.28f);
            button.transform.SetParent(_settingsRoot);
            button.AddComponent<PrototypeClickTarget>().Initialize(onClick);

            var labelText = CreateSummitButtonLabelLayer(label, button.transform, new Vector3(-1.15f, 0f, -0.12f), 0.27f, ModalButtonSortingOrder + 10);

            var valueText = CreateSummitButtonLabelLayer("ON", button.transform, new Vector3(1.42f, 0f, -0.12f), 0.27f, ModalButtonSortingOrder + 10);
            return valueText;
        }

        private void ShowSettingsOverlay()
        {
            ClearSelection();
            _pressedTile = null;
            _dragTile = null;
            _pointerPressed = false;
            _settingsOpenedFromHome = _screenState == PrototypeScreenState.Home;
            SetSettingsVisible(true);
        }

        private void ShowHome()
        {
            ReturnHome();
        }

        private void ReturnHome()
        {
            StopAllCoroutines();
            _progressRoutine = null;
            _hudScoreRoutine = null;
            _progressImpactRoutine = null;
            _resultsRevealRoutine = null;
            _breakdownRevealRoutine = null;
            ClearSelection();
            _round = null;
            _ended = true;
            _inputLocked = false;
            _visualInputLockCount = 0;
            _pointerPressed = false;
            _pressedTile = null;
            _dragTile = null;
            _testMode = false;
            _campaignMode = false;
            _settingsOpenedFromHome = false;
            _activeTestReport = null;
            _activeTestSeed = 0;
            ApplyHudModeLayout();

            foreach (Transform child in _tilesRoot)
            {
                Destroy(child.gameObject);
            }

            _viewsByTileId.Clear();
            SetEndConfirmVisible(false);
            SetResultsVisible(false);
            SetSettingsVisible(false);
            SetHomeVisible(true);

            if (_scoreText != null)
            {
                _scoreText.text = "0";
            }

            if (_timerText != null)
            {
                _timerText.text = "4:00";
            }

            if (_messageText != null)
            {
                _messageText.text = "";
            }

            RefreshTestSummaryText();
            RefreshResultsTestSummaryText();
            _displayedHudScore = 0;
            _progressGoalCelebrated = false;
            SetProgressBarImmediate(0f);
            SetHudScoreImmediate(0);
        }

        private void SetHomeVisible(bool visible)
        {
            SetScreenState(visible ? PrototypeScreenState.Home : PrototypeScreenState.Playing);
            if (visible)
            {
                RefreshLevelMapState();
                CenterLevelMapOnLevel(GetVisibleSelectedLevelId());
            }
        }

        private void SetScreenState(PrototypeScreenState state)
        {
            _screenState = state;
            _homeVisible = state == PrototypeScreenState.Home;
            _settingsVisible = state == PrototypeScreenState.Settings;
            _endConfirmVisible = state == PrototypeScreenState.EndConfirmation;
            _resultsVisible = state == PrototypeScreenState.Results;

            if (_homeRoot != null)
            {
                _homeRoot.gameObject.SetActive(_homeVisible || (_settingsVisible && _settingsOpenedFromHome));
            }

            if (_settingsRoot != null)
            {
                _settingsRoot.gameObject.SetActive(_settingsVisible);
            }

            if (_endConfirmRoot != null)
            {
                _endConfirmRoot.gameObject.SetActive(_endConfirmVisible);
            }

            if (_resultsRoot != null)
            {
                _resultsRoot.gameObject.SetActive(_resultsVisible);
            }

            if (!_resultsVisible)
            {
                SetBreakdownVisible(false);
            }
        }

        private void ShowEndConfirmation()
        {
            if (_round == null || _ended)
            {
                return;
            }

            ClearSelection();
            _pressedTile = null;
            _dragTile = null;
            _pointerPressed = false;
            SetEndConfirmVisible(true);
        }

        private void HideEndConfirmation()
        {
            SetEndConfirmVisible(false);
        }

        private void ConfirmEndRound()
        {
            SetEndConfirmVisible(false);
            EndRound("Ended");
        }

        private void SetEndConfirmVisible(bool visible)
        {
            SetScreenState(visible ? PrototypeScreenState.EndConfirmation : PrototypeScreenState.Playing);
        }

        private bool IsGameplayInputBlocked()
        {
            return _screenState != PrototypeScreenState.Playing || _visualInputLockCount > 0;
        }

        private void HideSettingsOverlay()
        {
            if (_settingsOpenedFromHome)
            {
                _settingsOpenedFromHome = false;
                SetScreenState(PrototypeScreenState.Home);
                return;
            }

            SetSettingsVisible(false);
        }

        private void SetSettingsVisible(bool visible)
        {
            SetScreenState(visible ? PrototypeScreenState.Settings : PrototypeScreenState.Playing);
        }

        private void LockVisualInput(float seconds = PrototypeVisualMetrics.VisualInputLockSeconds)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (seconds <= 0.001f)
            {
                return;
            }

            StartCoroutine(VisualInputLock(seconds));
        }

        private System.Collections.IEnumerator VisualInputLock(float seconds)
        {
            _visualInputLockCount++;
            yield return new WaitForSeconds(seconds);
            _visualInputLockCount = Mathf.Max(0, _visualInputLockCount - 1);
        }

        private void ToggleMusic()
        {
            _musicEnabled = !_musicEnabled;
            SaveSettings();
            RefreshSettingsLabels();
        }

        private void ToggleSound()
        {
            _soundEnabled = !_soundEnabled;
            SaveSettings();
            RefreshSettingsLabels();
        }

        private void ToggleVibrations()
        {
            _vibrationsEnabled = !_vibrationsEnabled;
            SaveSettings();
            RefreshSettingsLabels();
            if (_vibrationsEnabled)
            {
                Handheld.Vibrate();
            }
        }

        private void LoadSettings()
        {
            _musicEnabled = PlayerPrefs.GetInt("SolitaireSummit.Settings.Music", 1) != 0;
            _soundEnabled = PlayerPrefs.GetInt("SolitaireSummit.Settings.Sound", 1) != 0;
            _vibrationsEnabled = PlayerPrefs.GetInt("SolitaireSummit.Settings.Vibrations", 1) != 0;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetInt("SolitaireSummit.Settings.Music", _musicEnabled ? 1 : 0);
            PlayerPrefs.SetInt("SolitaireSummit.Settings.Sound", _soundEnabled ? 1 : 0);
            PlayerPrefs.SetInt("SolitaireSummit.Settings.Vibrations", _vibrationsEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void RefreshSettingsLabels()
        {
            if (_musicValueText != null)
            {
                SetLayeredText(_musicValueText, _musicEnabled ? "ON" : "OFF");
            }

            if (_soundValueText != null)
            {
                SetLayeredText(_soundValueText, _soundEnabled ? "ON" : "OFF");
            }

            if (_vibrationsValueText != null)
            {
                SetLayeredText(_vibrationsValueText, _vibrationsEnabled ? "ON" : "OFF");
            }
        }

        private void CreateTiles()
        {
            foreach (var tile in _round.Tiles)
            {
                var viewObject = new GameObject("Tile " + tile.Id + " " + tile.Definition);
                viewObject.transform.SetParent(_tilesRoot);
                viewObject.transform.position = GetPositionForTile(tile);
                var view = viewObject.AddComponent<PrototypeTileView>();
                view.Initialize(this, tile.Id, SpriteFor(tile), _camera, _layout.TileWidth, _layout.TileVisualWidth);
                ApplyVectorTileVisual(view, tile);
                _viewsByTileId[tile.Id] = view;
            }
        }

        private void Draw()
        {
            if (_ended || _round == null)
            {
                return;
            }

            ClearSelection();
            var hadStock = _round.StockPile.Count > 0;
            var previousDraw = _round.CurrentDraw().ToList();
            var previousWaste = _round.WastePile.ToList();
            var scoreBefore = _round.Scoring.Score;
            if (_round.Draw().Success)
            {
                StartTimerForPlayerMove();
                var scoreDelta = _round.Scoring.Score - scoreBefore;
                DeferPositiveProgressUpdate(scoreDelta);
                PlaySound(hadStock ? "draw_deal" : "draw_recycle");
                if (hadStock)
                {
                    PulseDrawStack(0.08f);
                }
                RefreshAllViews(
                    hadStock ? "Draw" : "Redraw -50",
                    arrivalStarts: hadStock ? DrawArrivalStarts(_round.CurrentDraw()) : null,
                    hiddenTargets: hadStock ? WasteBuryTargets(previousDraw, _round.CurrentDraw()) : null,
                    recycleStarts: hadStock ? null : WasteRecycleStarts(previousWaste, previousDraw),
                    useDrawSlide: hadStock);
                ShowScorePopup(scoreDelta, _drawPosition + new Vector3(0f, 1.05f, 0f));
                if (!hadStock)
                {
                    SpinDrawRecycleArrow();
                }

                NoteInput(hadStock ? "draw" : "redraw " + scoreDelta);
            }
        }

        private void Undo()
        {
            if (_round == null || _ended)
            {
                return;
            }

            ClearSelection();
            if (_round.Undo())
            {
                RefreshAllViews("Undo");
            }
        }

        private void StoreSelectedInHold()
        {
            if (_selectedTile == null || _round == null || _ended)
            {
                return;
            }

            var selected = _selectedTile;
            var start = selected.transform.position;
            ClearSelection();
            if (_round.StoreHold(selected.TileId).Success)
            {
                StartTimerForPlayerMove();
                PlaySound("hold_add");
                RefreshAllViews("Held", arrivalStarts: ArrivalStarts(selected.TileId, start));
                LockVisualInput();
            }
            else
            {
                RefreshAllViews();
            }
        }

        private void EndRound(string reason)
        {
            if (_round == null || _ended)
            {
                return;
            }

            _round.FinalizeScore(_remainingSeconds);
            _ended = true;
            _inputLocked = false;
            _visualInputLockCount = 0;
            PlaySound("game_complete");
            RefreshAllViews(reason + " - Final");
            ShowResults(reason);
        }

        private void RefreshAllViews(
            string message = null,
            IReadOnlyDictionary<int, Vector3> removalTargets = null,
            IReadOnlyDictionary<int, Vector3> arrivalStarts = null,
            IReadOnlyDictionary<int, Vector3> hiddenTargets = null,
            IReadOnlyDictionary<int, RecycleVisualInfo> recycleStarts = null,
            bool useDrawSlide = false)
        {
            if (_round == null)
            {
                return;
            }

            foreach (var tile in _round.Tiles)
            {
                var view = _viewsByTileId[tile.Id];
                if (tile.IsRemoved)
                {
                    if (view.gameObject.activeSelf)
                    {
                        if (removalTargets != null && removalTargets.TryGetValue(tile.Id, out var removalTarget))
                        {
                            view.AnimateRemove(PrototypeVisualMetrics.TileRemoveAnimationSeconds);
                        }
                        else
                        {
                            view.AnimateRemove(PrototypeVisualMetrics.TileRemoveAnimationSeconds);
                        }
                    }

                    continue;
                }

                if (!ShouldRenderTile(tile))
                {
                    if (recycleStarts != null && recycleStarts.TryGetValue(tile.Id, out var recycle))
                    {
                        var recycleTarget = RecycleTargetPosition(recycle);
                        view.gameObject.SetActive(true);
                        view.SetSprite(PrototypeSpriteFactory.LoadSprite("SolitaireSummit/tiles/tile_back", 128f));
                        view.SetHome(recycleTarget, RecycleEndRotation(recycle.OrderIndex));
                        view.SetSortingOrder(GetRecycleStackSortingOrder(recycle));
                        view.SetTemporarySortingOrder(GetRecycleSortingOrder(recycle));
                        view.SetVisualState(blocked: false, selected: false, dragging: false);
                        view.AnimateRecycleVacuumFrom(
                            recycle.Start,
                            RecycleSpreadPoint(recycle),
                            recycleTarget,
                            RecycleProfile(recycle));
                        continue;
                    }

                    if (hiddenTargets != null && hiddenTargets.TryGetValue(tile.Id, out var hiddenTarget) && view.gameObject.activeSelf)
                    {
                        view.SetHome(HiddenTilePosition());
                        view.SetTemporarySortingOrder(GetAnimationSortingOrder(tile));
                        view.SetVisualState(blocked: false, selected: false, dragging: false);
                        view.AnimateMotionTo(hiddenTarget, WasteBuryProfile(tile.Id));
                        continue;
                    }

                    view.gameObject.SetActive(false);
                    continue;
                }

                view.gameObject.SetActive(true);
                view.SetSprite(SpriteFor(tile));
                view.SetHome(GetPositionForTile(tile), GetHomeRotationForTile(tile));
                view.SetSortingOrder(GetSortingOrder(tile));
                ApplyVectorTileVisual(view, tile);
                view.SetVisualState(_round.IsBlocked(tile.Id), _selectedTile != null && _selectedTile.TileId == tile.Id, false);
                if (view != _dragTile)
                {
                    if (arrivalStarts != null && arrivalStarts.TryGetValue(tile.Id, out var start))
                    {
                        view.SetTemporarySortingOrder(GetAnimationSortingOrder(tile));
                        if (useDrawSlide)
                        {
                            view.AnimateMotionFrom(
                                start,
                                view.HomePosition,
                                DrawPeelProfile(tile.Id, start, view.HomePosition));
                        }
                        else
                        {
                            view.AnimateFrom(start, view.HomePosition, PrototypeVisualMetrics.TileArrivalAnimationSeconds, 0.18f, 0.92f, 1f);
                        }
                    }
                    else if (Vector3.Distance(view.transform.position, view.HomePosition) > 0.02f)
                    {
                        view.AnimateToHome(PrototypeVisualMetrics.TileSnapAnimationSeconds);
                    }
                }
            }

            UpdateDrawStackVisibility(recycleStarts);
            var holdOccupied = _round.HoldTileId.HasValue;
            SetHoldWellState(holdOccupied, !_holdWellWasOccupied && holdOccupied);
            _holdWellWasOccupied = holdOccupied;
            if (!_suppressProgressRefresh)
            {
                SetHudScoreImmediate(_round.Scoring.Score);
            }

            RefreshTimerText();
            RefreshProgressBar();
            _levelText.text = "Level " + _level.Id;
            RefreshTestSummaryText();
            if (_messageText != null)
            {
                _messageText.text = message ?? "";
            }

            if (_round.GameFinalized && !_ended)
            {
                _ended = true;
                PlaySound("game_complete");
                RefreshAllViews("Complete");
                ShowResults("Complete");
            }
        }

        private void ShowResults(string reason)
        {
            if (_resultsRoot == null)
            {
                return;
            }

            _resultsTitleText.text = "";
            _resultsTargetText.text = _level.OneStarScore.ToString();
            _resultsFinalScoreText.text = _round.Scoring.Score.ToString();
            RecordCampaignResult();
            RefreshResultsTestSummaryText();
            AppendTestRunResult(reason);
            _breakdownVisible = true;
            if (_breakdownRoot != null)
            {
                _breakdownRoot.gameObject.SetActive(true);
            }

            SetResultsVisible(true);
            StartResultsReveal(_round.Scoring.Score);
        }

        private void RecordCampaignResult()
        {
            if (!_campaignMode || _campaignResultRecorded || _round == null)
            {
                return;
            }

            _campaignResultRecorded = true;
            var levelId = SummitLevelCatalog.ClampLevelId(_level.Id);
            var score = _round.Scoring.Score;
            var bestKey = CampaignBestScoreKeyPrefix + levelId;
            var previousBest = PlayerPrefs.GetInt(bestKey, 0);
            if (score > previousBest)
            {
                PlayerPrefs.SetInt(bestKey, score);
            }

            if (score >= _level.OneStarScore && levelId >= _highestUnlockedCampaignLevel && levelId < SummitLevelCatalog.LevelCount)
            {
                _highestUnlockedCampaignLevel = levelId + 1;
                PlayerPrefs.SetInt(CampaignHighestUnlockedKey, _highestUnlockedCampaignLevel);
                _selectedCampaignLevelId = _highestUnlockedCampaignLevel;
            }
            else
            {
                _selectedCampaignLevelId = levelId;
            }

            PlayerPrefs.Save();
        }

        private void SetResultsVisible(bool visible)
        {
            if (!visible && _resultsRevealRoutine != null)
            {
                StopCoroutine(_resultsRevealRoutine);
                _resultsRevealRoutine = null;
            }

            SetScreenState(visible ? PrototypeScreenState.Results : PrototypeScreenState.Playing);
        }

        private void StartResultsReveal(int finalScore)
        {
            if (_resultsRevealRoutine != null)
            {
                StopCoroutine(_resultsRevealRoutine);
            }

            _resultsRevealRoutine = StartCoroutine(AnimateResultsReveal(finalScore));
        }

        private System.Collections.IEnumerator AnimateResultsReveal(int finalScore)
        {
            PrepareResultsGroup(_resultsPanelRoot, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsFireGroup, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsTitleGroup, 0f, new Vector3(0f, 0.24f, 0f), 0.92f);
            PrepareResultsGroup(_resultsTargetGroup, 0f, new Vector3(0f, 0.18f, 0f), 0.96f);
            PrepareResultsGroup(_resultsScoreGroup, 0f, new Vector3(0f, 0.18f, 0f), 0.96f);
            PrepareResultsGroup(_breakdownRoot, 0f, new Vector3(0f, -0.10f, 0f), 0.98f);
            PrepareResultsGroup(_resultsButtonsGroup, 0f, new Vector3(0f, -0.22f, 0f), 0.96f);

            ResetResultsCounters();

            yield return AnimateResultsGroup(_resultsTitleGroup, 0.16f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateResultsGroup(_resultsTargetGroup, 0.12f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateTextCounter(_resultsTargetText, _level.OneStarScore, 0.34f);
            yield return AnimateResultsGroup(_resultsScoreGroup, 0.18f, Vector3.zero, 1f, EaseOutBack);
            yield return AnimateTextCounter(_resultsFinalScoreText, finalScore, 0.58f);
            yield return AnimateResultsScorePulse();
            yield return AnimateResultsGroup(_breakdownRoot, 0.16f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateBreakdownCounters();
            yield return AnimateResultsGroup(_resultsButtonsGroup, 0.14f, Vector3.zero, 1f, EaseOutBack);

            _resultsRevealRoutine = null;
        }

        private void ResetResultsCounters()
        {
            SetText(_resultsTargetText, 0);
            SetText(_resultsFinalScoreText, 0);
            SetText(_breakdownMatchesText, 0);
            SetText(_breakdownStreakText, 0);
            SetText(_breakdownRedrawText, 0);
            SetText(_breakdownStonesText, 0);
            SetText(_breakdownCompletionText, 0);
            SetText(_breakdownTimeText, 0);
        }

        private void PrepareResultsGroup(Transform group, float alpha, Vector3 localOffset, float scale)
        {
            if (group == null)
            {
                return;
            }

            group.localPosition = localOffset;
            group.localScale = Vector3.one * scale;
            SetGroupAlpha(group, alpha);
        }

        private System.Collections.IEnumerator AnimateResultsGroup(Transform group, float duration, Vector3 targetLocalPosition, float targetScale, Func<float, float> easing)
        {
            if (group == null)
            {
                yield break;
            }

            var startPosition = group.localPosition;
            var startScale = group.localScale.x;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.001f));
                var eased = easing(t);
                group.localPosition = Vector3.LerpUnclamped(startPosition, targetLocalPosition, eased);
                group.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, targetScale, eased);
                SetGroupAlpha(group, eased);
                yield return null;
            }

            group.localPosition = targetLocalPosition;
            group.localScale = Vector3.one * targetScale;
            SetGroupAlpha(group, 1f);
        }

        private System.Collections.IEnumerator AnimateTextCounter(TextMeshPro text, int targetValue, float duration)
        {
            if (text == null)
            {
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.001f));
                var eased = EaseOutCubic(t);
                text.text = Mathf.RoundToInt(targetValue * eased).ToString();
                yield return null;
            }

            text.text = targetValue.ToString();
        }

        private System.Collections.IEnumerator AnimateBreakdownCounters()
        {
            if (_round == null)
            {
                yield break;
            }

            var state = _round.Scoring.State;
            var elapsed = 0f;
            const float duration = 0.46f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOutCubic(t);
                SetText(_breakdownMatchesText, Mathf.RoundToInt(state.Matches * eased));
                SetText(_breakdownStreakText, Mathf.RoundToInt(state.StreakBonus * eased));
                SetText(_breakdownRedrawText, Mathf.RoundToInt(-state.RedrawPenalty * eased));
                SetText(_breakdownStonesText, Mathf.RoundToInt(state.StonesRemaining * eased));
                SetText(_breakdownCompletionText, Mathf.RoundToInt(state.CompletionBonus * eased));
                SetText(_breakdownTimeText, Mathf.RoundToInt(state.TimeBonus * eased));
                yield return null;
            }

            RefreshBreakdownLabels();
        }

        private System.Collections.IEnumerator AnimateResultsScorePulse()
        {
            if (_resultsScoreGroup == null)
            {
                yield break;
            }

            var elapsed = 0f;
            const float duration = 0.20f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.045f;
                _resultsScoreGroup.localScale = Vector3.one * scale;
                yield return null;
            }

            _resultsScoreGroup.localScale = Vector3.one;
        }

        private void ToggleBreakdown()
        {
            SetBreakdownVisible(!_breakdownVisible);
        }

        private void SetBreakdownVisible(bool visible)
        {
            if (_breakdownRevealRoutine != null)
            {
                StopCoroutine(_breakdownRevealRoutine);
                _breakdownRevealRoutine = null;
            }

            _breakdownVisible = visible;
            if (_breakdownRoot != null)
            {
                _breakdownRoot.gameObject.SetActive(visible);
                if (visible)
                {
                    _breakdownRevealRoutine = StartCoroutine(AnimateBreakdownReveal());
                }
            }

            if (_breakdownToggleText != null)
            {
                SetLayeredText(_breakdownToggleText, visible ? "HIDE BREAKDOWN" : "SHOW BREAKDOWN");
            }
        }

        private System.Collections.IEnumerator AnimateBreakdownReveal()
        {
            if (_breakdownRoot == null)
            {
                yield break;
            }

            PrepareResultsGroup(_breakdownRoot, 0f, new Vector3(0f, -0.15f, 0f), 0.98f);
            yield return AnimateResultsGroup(_breakdownRoot, 0.16f, Vector3.zero, 1f, EaseOutCubic);
            _breakdownRevealRoutine = null;
        }

        private void RefreshBreakdownLabels()
        {
            if (_round == null)
            {
                return;
            }

            var state = _round.Scoring.State;
            SetText(_breakdownMatchesText, state.Matches);
            SetText(_breakdownStreakText, state.StreakBonus);
            SetText(_breakdownRedrawText, state.RedrawPenalty > 0 ? "-" + state.RedrawPenalty : "0");
            SetText(_breakdownStonesText, state.StonesRemaining);
            SetText(_breakdownCompletionText, state.CompletionBonus);
            SetText(_breakdownTimeText, state.TimeBonus);
        }

        private void RefreshTestSummaryText()
        {
            if (_testSummaryText == null)
            {
                return;
            }

            _testSummaryText.text = _testMode && _activeTestReport != null
                ? FormatTestSummary(_activeTestReport, compact: true)
                : "";
        }

        private void ApplyHudModeLayout()
        {
            if (_timerText != null)
            {
                _timerText.transform.position = _layout.TimerPosition + (_testMode ? new Vector3(0f, 0.46f, 0f) : Vector3.zero);
            }

            if (_scoreText != null)
            {
                _scoreText.transform.position = _layout.DividerPosition + new Vector3(0f, 0.005f, -0.14f);
            }

            if (_messageText != null)
            {
                _messageText.transform.position = _layout.MessagePosition + (_testMode ? new Vector3(0f, 0.35f, 0f) : Vector3.zero);
            }

            if (_testSummaryText != null)
            {
                _testSummaryText.transform.position = _testMode
                    ? new Vector3(0f, _layout.DividerPosition.y + 0.76f, -0.2f)
                    : new Vector3(0f, _layout.DividerPosition.y + 0.52f, -0.2f);
            }
        }

        private void RefreshResultsTestSummaryText()
        {
            if (_resultsTestSummaryText == null)
            {
                return;
            }

            _resultsTestSummaryText.text = _testMode && _activeTestReport != null
                ? FormatTestSummary(_activeTestReport, compact: false)
                : "";
        }

        private static string FormatTestSummary(PuzzleDifficultyReport report, bool compact)
        {
            if (compact)
            {
                return "SEED " + report.Seed +
                       "   " + report.Tier +
                       " " + report.DifficultyScore.ToString("0") +
                       "\nTARGET " + report.EstimatedTargetScore +
                       "   CEILING " + report.ScoreCeilingEstimate;
            }

            return "Seed " + report.Seed +
                   " | " + report.Tier + " " + report.DifficultyScore.ToString("0.##") +
                   " | Target " + report.EstimatedTargetScore +
                   " | Pred " + report.EstimatedFinalScore +
                   " | Ceiling " + report.ScoreCeilingEstimate +
                   " | Skill gap " + report.SkillScoreGap;
        }

        private void AppendTestRunResult(string reason)
        {
            if (!_testMode || _activeTestReport == null || _round == null || !_round.GameFinalized)
            {
                return;
            }

            var path = Path.Combine(Application.persistentDataPath, "solitaire_summit-test-runs.csv");
            var hasFile = File.Exists(path);
            var builder = new StringBuilder();
            if (!hasFile)
            {
                builder.AppendLine("timestamp,seed,reason,difficulty_score,tier,target_score,predicted_score,score_ceiling,score_opportunity,stop_decision_pressure,move_scarcity,dead_end_risk,redraw_sensitivity,streak_potential,skill_gap,actual_score,score_delta,remaining_seconds,matches,streak_bonus,redraw_penalty,stones_remaining,completion_bonus,time_bonus,pyramid_removed,total_pyramid");
            }

            var state = _round.Scoring.State;
            builder.Append(DateTime.UtcNow.ToString("o")).Append(',');
            builder.Append(_activeTestSeed).Append(',');
            builder.Append(EscapeCsv(reason)).Append(',');
            builder.Append(_activeTestReport.DifficultyScore.ToString("0.##")).Append(',');
            builder.Append(_activeTestReport.Tier).Append(',');
            builder.Append(_activeTestReport.EstimatedTargetScore).Append(',');
            builder.Append(_activeTestReport.EstimatedFinalScore).Append(',');
            builder.Append(_activeTestReport.ScoreCeilingEstimate).Append(',');
            builder.Append(_activeTestReport.ScoreOpportunity.ToString("0.###")).Append(',');
            builder.Append(_activeTestReport.StopDecisionPressure.ToString("0.###")).Append(',');
            builder.Append(_activeTestReport.MoveScarcity.ToString("0.###")).Append(',');
            builder.Append(_activeTestReport.DeadEndRisk.ToString("0.###")).Append(',');
            builder.Append(_activeTestReport.RedrawSensitivity.ToString("0.###")).Append(',');
            builder.Append(_activeTestReport.StreakPotential).Append(',');
            builder.Append(_activeTestReport.SkillScoreGap).Append(',');
            builder.Append(_round.Scoring.Score).Append(',');
            builder.Append(_round.Scoring.Score - _activeTestReport.EstimatedFinalScore).Append(',');
            builder.Append(Mathf.CeilToInt(_remainingSeconds)).Append(',');
            builder.Append(state.Matches).Append(',');
            builder.Append(state.StreakBonus).Append(',');
            builder.Append(state.RedrawPenalty).Append(',');
            builder.Append(state.StonesRemaining).Append(',');
            builder.Append(state.CompletionBonus).Append(',');
            builder.Append(state.TimeBonus).Append(',');
            builder.Append(_round.PyramidRemovedCount).Append(',');
            builder.Append(_round.Board.TotalTiles).AppendLine();
            File.AppendAllText(path, builder.ToString());
            Debug.Log("Appended SolitaireSummit test run: " + path);
        }

        private void StartTimerForPlayerMove()
        {
            if (_timerRunning || _round == null || _ended)
            {
                return;
            }

            StartTimer();
        }

        private void StartTimer()
        {
            _timerRunning = true;
            if (_messageText != null)
            {
                _messageText.text = "";
            }

            RefreshTimerText();
        }

        private void RefreshTimerText()
        {
            if (_timerText != null)
            {
                var visibleSecond = Mathf.CeilToInt(_remainingSeconds);
                if (visibleSecond != _displayedRemainingSecond)
                {
                    _displayedRemainingSecond = visibleSecond;
                    _timerText.text = FormatTime(_remainingSeconds);
                }
            }

            if (_messageText != null && !_timerRunning && _round != null && !_ended && !_inputLocked)
            {
                _messageText.text = "";
            }
        }

        private void RefreshProgressBar()
        {
            if (_suppressProgressRefresh)
            {
                _suppressProgressRefresh = false;
                return;
            }

            if (_round == null)
            {
                AnimateProgressBar(0f);
                return;
            }

            var progressTarget = GetProgressTargetScore();
            if (progressTarget <= 0)
            {
                AnimateProgressBar(0f);
                return;
            }

            AnimateProgressBar(GetProgressScore() / (float)progressTarget);
        }

        private void DeferPositiveProgressUpdate(int delta)
        {
            if (delta > 0)
            {
                _suppressProgressRefresh = true;
            }
        }

        private int GetProgressScore()
        {
            if (_round == null)
            {
                return 0;
            }

            return Mathf.Max(0, _round.Scoring.Score - _round.Scoring.State.TimeBonus);
        }

        private int GetProgressTargetScore()
        {
            var target = Mathf.Max(0, _level.OneStarScore);
            if (_round == null || _activeTestReport == null)
            {
                return target;
            }

            var estimatedTimeBonus = Mathf.Max(0, _activeTestReport.EstimatedFinalScore - _activeTestReport.GreedyScoreBeforeFinal);
            return Mathf.Max(_round.Config.Scoring.MatchPoints, target - estimatedTimeBonus);
        }

        private void SetHudScoreImmediate(int score)
        {
            _displayedHudScore = Mathf.Max(0, score);
            if (_scoreText != null)
            {
                _scoreText.text = _displayedHudScore.ToString();
                _scoreText.color = Color.white;
                _scoreText.transform.localScale = Vector3.one;
            }
        }

        private void AnimateHudScoreTo(int score)
        {
            if (_scoreText == null)
            {
                _displayedHudScore = Mathf.Max(0, score);
                return;
            }

            if (_hudScoreRoutine != null)
            {
                StopCoroutine(_hudScoreRoutine);
            }

            _hudScoreRoutine = StartCoroutine(AnimateHudScoreCount(Mathf.Max(0, score)));
        }

        private System.Collections.IEnumerator AnimateHudScoreCount(int targetScore)
        {
            var startScore = _displayedHudScore;
            var delta = targetScore - startScore;
            var elapsed = 0f;
            var duration = Mathf.Clamp(0.22f + Mathf.Abs(delta) / 6000f, 0.24f, 0.48f);
            var baseScale = Vector3.one;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOutCubic(t);
                _displayedHudScore = Mathf.RoundToInt(Mathf.Lerp(startScore, targetScore, eased));
                _scoreText.text = _displayedHudScore.ToString();
                _scoreText.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.30f), Mathf.Sin(t * Mathf.PI) * 0.45f);
                _scoreText.transform.localScale = baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.13f);
                yield return null;
            }

            _displayedHudScore = targetScore;
            _scoreText.text = targetScore.ToString();
            _scoreText.color = Color.white;
            _scoreText.transform.localScale = baseScale;
            _hudScoreRoutine = null;
        }

        private void AnimateProgressBar(float value)
        {
            var target = Mathf.Clamp01(value);
            if (_progressFillRenderer == null || Mathf.Approximately(target, _progressValue))
            {
                return;
            }

            if (_progressRoutine != null)
            {
                StopCoroutine(_progressRoutine);
            }

            var shouldCelebrateGoal = !_progressGoalCelebrated && _progressValue < 1f && target >= 1f;
            if (shouldCelebrateGoal)
            {
                _progressGoalCelebrated = true;
            }

            _progressRoutine = StartCoroutine(AnimateProgressTo(target, shouldCelebrateGoal));
        }

        private void PlayProgressAcceptImpact(int delta)
        {
            if (delta <= 0)
            {
                return;
            }

            if (_progressImpactRoutine != null)
            {
                StopCoroutine(_progressImpactRoutine);
            }

            _progressImpactRoutine = StartCoroutine(AnimateProgressAcceptImpact());
        }

        private System.Collections.IEnumerator AnimateProgressAcceptImpact()
        {
            var elapsed = 0f;
            const float duration = 0.22f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                ApplyProgressFillGeometry(_progressValue > 0.001f, _progressValue, 1f + pulse * 0.22f);
                if (_dividerRenderer != null)
                {
                    _dividerRenderer.transform.localScale *= 1f + pulse * 0.006f;
                }

                yield return null;
                if (_dividerRenderer != null)
                {
                    SetSpriteWorldSize(_dividerRenderer, PrototypeVisualMetrics.ProgressBarWidth, PrototypeVisualMetrics.ProgressBarTrackHeight);
                }
            }

            SetProgressBarImmediate(_progressValue);
            _progressImpactRoutine = null;
        }

        private System.Collections.IEnumerator AnimateProgressTo(float target, bool pulseAtEnd)
        {
            var start = _progressValue;
            var elapsed = 0f;
            const float duration = 0.28f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                SetProgressBarImmediate(Mathf.Lerp(start, target, EaseOutCubic(t)));
                yield return null;
            }

            SetProgressBarImmediate(target);

            if (pulseAtEnd)
            {
                var pulseElapsed = 0f;
                const float pulseDuration = 0.46f;
                while (pulseElapsed < pulseDuration)
                {
                    pulseElapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(pulseElapsed / pulseDuration);
                    var pulse = Mathf.Sin(t * Mathf.PI);
                    var fillHeightScale = Mathf.Lerp(1f, 1.16f, pulse);
                    ApplyProgressFillGeometry(_progressValue > 0.001f, _progressValue, fillHeightScale);
                    if (_scoreText != null)
                    {
                        _scoreText.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.24f), pulse);
                        _scoreText.transform.localScale = Vector3.one * (1f + pulse * 0.18f);
                    }

                    yield return null;
                }

                SetProgressBarImmediate(target);
                if (_scoreText != null)
                {
                    _scoreText.color = Color.white;
                    _scoreText.transform.localScale = Vector3.one;
                }
            }

            _progressRoutine = null;
        }

        private void SetProgressBarImmediate(float value)
        {
            if (_progressFillRenderer == null)
            {
                return;
            }

            var progress = Mathf.Clamp01(value);
            _progressValue = progress;
            ApplyProgressFillGeometry(progress > 0.001f, progress, 1f);
        }

        private void ApplyProgressFillGeometry(bool visible, float progress, float heightScale)
        {
            if (_progressFillRenderer == null)
            {
                return;
            }

            _progressFillRenderer.enabled = visible;
            if (!visible)
            {
                return;
            }

            var fillBucket = Mathf.RoundToInt(Mathf.Clamp01(progress) * 80f);
            var heightBucket = Mathf.RoundToInt(Mathf.Clamp(heightScale, 0.7f, 1.25f) * 32f);
            if (_progressFillRenderer.sprite == null ||
                fillBucket != _progressFillBucket ||
                heightBucket != _progressFillHeightBucket ||
                _progressFillIsRed != _progressFillRedCache)
            {
                _progressFillRenderer.sprite = CreateProgressFillSprite(progress, _progressFillIsRed, heightScale);
                SetSpriteWorldSize(_progressFillRenderer, PrototypeVisualMetrics.ProgressBarWidth, PrototypeVisualMetrics.ProgressBarTrackHeight);
                _progressFillBucket = fillBucket;
                _progressFillHeightBucket = heightBucket;
                _progressFillRedCache = _progressFillIsRed;
            }

            _progressFillRenderer.transform.position = _layout.DividerPosition + new Vector3(0f, 0f, -0.05f);
        }

        private static Sprite CreateProgressFillSprite(float progress, bool red, float heightScale = 1f)
        {
            return red
                ? PrototypeSpriteFactory.CreateProgressFillSprite(
                    "red",
                    new Color(0.93f, 0.16f, 0.12f, 1f),
                    new Color(1f, 0.36f, 0.24f, 1f),
                    new Color(1f, 0.74f, 0.48f, 1f),
                    progress,
                    heightScale)
                : PrototypeSpriteFactory.CreateProgressFillSprite(
                    "green",
                    new Color(0.12f, 0.72f, 0.16f, 1f),
                    new Color(0.42f, 0.96f, 0.24f, 1f),
                    new Color(0.78f, 1f, 0.38f, 1f),
                    progress,
                    heightScale);
        }

        private static void SetSpriteWorldSize(SpriteRenderer renderer, float width, float height)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            renderer.drawMode = SpriteDrawMode.Simple;
            var bounds = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                width / Mathf.Max(bounds.x, 0.001f),
                height / Mathf.Max(bounds.y, 0.001f),
                1f);
        }

        private void PulseDrawStack(float intensity)
        {
            if (_drawStackRenderer == null || !_drawStackRenderer.gameObject.activeInHierarchy)
            {
                return;
            }

            if (_drawStackPulseRoutine != null)
            {
                StopCoroutine(_drawStackPulseRoutine);
            }

            _drawStackPulseRoutine = StartCoroutine(AnimateDrawStackPulse(Mathf.Clamp(intensity, 0.03f, 0.18f)));
        }

        private System.Collections.IEnumerator AnimateDrawStackPulse(float intensity)
        {
            var transformRef = _drawStackRenderer.transform;
            var baseScale = transformRef.localScale;
            var peakScale = new Vector3(baseScale.x * (1f + intensity), baseScale.y * (1f - intensity * 0.25f), baseScale.z);
            var elapsed = 0f;
            const float duration = 0.18f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                transformRef.localScale = Vector3.LerpUnclamped(baseScale, peakScale, pulse);
                yield return null;
            }

            transformRef.localScale = baseScale;
            _drawStackPulseRoutine = null;
        }

        private void ShowScorePopup(int delta, Vector3 position)
        {
            if (delta == 0)
            {
                return;
            }

            var text = delta > 0 ? "+" + delta : delta.ToString();
            var color = delta > 0 ? new Color(1f, 0.86f, 0.18f, 1f) : new Color(1f, 0.45f, 0.36f, 1f);
            var popup = RentScorePopup(text, position + new Vector3(0f, 0.35f, -1.2f), 0.34f, color, 260);
            popup.name = "Score Popup " + text;
            if (delta < 0)
            {
                FlashProgressDeduction();
            }

            StartCoroutine(AnimateScorePopup(popup, delta));
        }

        private TextMeshPro RentScorePopup(string text, Vector3 position, float size, Color color, int sortingOrder)
        {
            var popup = _scorePopupPool.Count > 0
                ? _scorePopupPool.Dequeue()
                : CreateText(text, position, size, color, sortingOrder);
            popup.gameObject.SetActive(true);
            popup.transform.position = position;
            popup.transform.localScale = Vector3.one;
            popup.text = text;
            popup.fontSize = size * 10f;
            popup.color = color;
            popup.font = BowlbyFontAsset();
            ApplySummitTextStyle(popup, text.StartsWith("-", StringComparison.Ordinal) ? SummitTextPreset.WarningRed : SummitTextPreset.Gold);
            popup.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            _activeScorePopupCount++;
            return popup;
        }

        private void ReturnScorePopup(TextMeshPro popup)
        {
            if (popup == null)
            {
                return;
            }

            popup.color = Color.white;
            popup.transform.localScale = Vector3.one;
            popup.gameObject.SetActive(false);
            _activeScorePopupCount = Mathf.Max(0, _activeScorePopupCount - 1);
            _scorePopupPool.Enqueue(popup);
        }

        private System.Collections.IEnumerator AnimateScorePopup(TextMeshPro popup, int delta)
        {
            var start = popup.transform.position;
            var lift = start + new Vector3(0f, 0.48f, 0f);
            var end = _layout.DividerPosition + new Vector3(0f, 0.06f, -1.2f);
            var startColor = popup.color;
            var elapsed = 0f;
            const float duration = 0.64f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var curved = Vector3.LerpUnclamped(
                    Vector3.LerpUnclamped(start, lift, t),
                    Vector3.LerpUnclamped(lift, end, t),
                    EaseInOutCubic(t));
                popup.transform.position = curved;
                popup.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.18f, 0.82f, EaseOutCubic(t));
                popup.color = Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0.25f), t * t);
                yield return null;
            }

            if (delta > 0)
            {
                RefreshProgressBar();
                AnimateHudScoreTo(_round != null ? _round.Scoring.Score : _displayedHudScore);
                PlayProgressAcceptImpact(delta);
            }

            ReturnScorePopup(popup);
        }

        private void FlashProgressDeduction()
        {
            if (_progressFillRenderer == null)
            {
                return;
            }

            if (_progressRoutine != null)
            {
                StopCoroutine(_progressRoutine);
            }

            _progressRoutine = StartCoroutine(AnimateProgressDeductionFlash());
        }

        private System.Collections.IEnumerator AnimateProgressDeductionFlash()
        {
            _progressFillIsRed = true;

            var elapsed = 0f;
            const float duration = 0.34f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                ApplyProgressFillGeometry(_progressValue > 0.001f, _progressValue, 1f + pulse * 0.32f);
                yield return null;
            }

            _progressFillIsRed = false;

            SetProgressBarImmediate(_progressValue);
            _progressRoutine = null;
        }

        private void SpawnMatchImpact(Vector3 position)
        {
            if (_uiRoot == null)
            {
                return;
            }

            if (_matchSparkSprite == null)
            {
                _matchSparkSprite = PrototypeSpriteFactory.CreateCircleSprite(new Color(1f, 0.96f, 0.46f, 0.95f), Color.clear, 0f, 48, 128f);
            }

            const int sparkCount = 8;
            for (var i = 0; i < sparkCount; i++)
            {
                var angle = (Mathf.PI * 2f / sparkCount) * i + Mathf.PI * 0.08f;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var spark = RentMatchEffect(_matchSparkPool, "Match Impact Spark", _matchSparkSprite, position + new Vector3(0f, 0f, -1.4f), 421 + i, 0.055f);
                StartCoroutine(AnimateMatchSpark(spark, direction, i * 0.006f));
            }
        }

        private SpriteRenderer RentMatchEffect(Queue<SpriteRenderer> pool, string name, Sprite sprite, Vector3 position, int sortingOrder, float scale)
        {
            var renderer = pool.Count > 0 ? pool.Dequeue() : CreateSprite(name, sprite, position, sortingOrder, scale);
            renderer.gameObject.name = name;
            renderer.sprite = sprite;
            renderer.transform.position = position;
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one * scale;
            renderer.sortingOrder = sortingOrder;
            renderer.color = Color.white;
            renderer.gameObject.SetActive(true);
            _activeMatchEffectCount++;
            return renderer;
        }

        private void ReturnMatchEffect(Queue<SpriteRenderer> pool, SpriteRenderer renderer)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.color = Color.white;
            renderer.gameObject.SetActive(false);
            _activeMatchEffectCount = Mathf.Max(0, _activeMatchEffectCount - 1);
            pool.Enqueue(renderer);
        }

        private System.Collections.IEnumerator AnimateMatchSpark(SpriteRenderer spark, Vector3 direction, float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var start = spark.transform.position;
            var end = start + direction * 0.54f + new Vector3(0f, 0.1f, 0f);
            var startScale = spark.transform.localScale;
            var startColor = spark.color;
            var elapsed = 0f;
            const float duration = 0.3f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOutCubic(t);
                spark.transform.position = Vector3.LerpUnclamped(start, end, eased);
                spark.transform.localScale = Vector3.LerpUnclamped(startScale * 1.35f, startScale * 0.18f, EaseInCubic(t));
                spark.color = Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0f), t * t);
                yield return null;
            }

            ReturnMatchEffect(_matchSparkPool, spark);
        }

        private static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            var inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        private static float EaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        private static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static void SetGroupAlpha(Transform root, float alpha)
        {
            if (root == null)
            {
                return;
            }

            alpha = Mathf.Clamp01(alpha);
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                var baseAlpha = renderer.GetComponent<RevealBaseAlpha>();
                if (baseAlpha == null)
                {
                    baseAlpha = renderer.gameObject.AddComponent<RevealBaseAlpha>();
                    baseAlpha.Alpha = renderer.color.a;
                }

                var color = renderer.color;
                color.a = baseAlpha.Alpha * alpha;
                renderer.color = color;
            }

            foreach (var text in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                var baseAlpha = text.GetComponent<RevealBaseAlpha>();
                if (baseAlpha == null)
                {
                    baseAlpha = text.gameObject.AddComponent<RevealBaseAlpha>();
                    baseAlpha.Alpha = text.color.a;
                }

                var color = text.color;
                color.a = baseAlpha.Alpha * alpha;
                text.color = color;
            }
        }

        private static void SetText(TextMeshPro text, int value)
        {
            SetText(text, value.ToString());
        }

        private static void SetText(TextMeshPro text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if (!value.Contains(",") && !value.Contains("\"") && !value.Contains("\n"))
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private System.Collections.IEnumerator PlayIntroDeal()
        {
            _inputLocked = true;
            var tiles = _round.Tiles.Where(tile => tile.BoardSlot.HasValue).OrderBy(tile => tile.BoardSlot.Value).ToList();
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                var view = _viewsByTileId[tile.Id];
                view.gameObject.SetActive(true);
                view.SetHome(GetPositionForTile(tile));
                view.SetSortingOrder(GetSortingOrder(tile));
                view.SetTemporarySortingOrder(GetAnimationSortingOrder(tile));
                view.AnimateFrom(_drawPosition + new Vector3(0f, -0.25f, 0f), view.HomePosition, PrototypeVisualMetrics.TileArrivalAnimationSeconds, 0.22f, 0.82f, 1f, i * 0.014f);
            }

            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + tiles.Count * 0.014f);
            RefreshAllViews();
            _inputLocked = false;
        }

        private static Vector3 Midpoint(Vector3 first, Vector3 second)
        {
            return (first + second) * 0.5f;
        }

        private static IReadOnlyDictionary<int, Vector3> RemovalTargets(Vector3 target, params int[] tileIds)
        {
            var targets = new Dictionary<int, Vector3>(tileIds.Length);
            for (var i = 0; i < tileIds.Length; i++)
            {
                targets[tileIds[i]] = target;
            }

            return targets;
        }

        private static IReadOnlyDictionary<int, Vector3> MatchRemovalTargets(int activeTileId, Vector3 activeTarget, int passiveTileId, Vector3 passiveTarget)
        {
            return new Dictionary<int, Vector3>
            {
                { activeTileId, activeTarget },
                { passiveTileId, passiveTarget }
            };
        }

        private bool ShouldRenderTile(TileInstance tile)
        {
            switch (_round.GetTileZone(tile.Id))
            {
                case TileZone.Board:
                case TileZone.WasteVisible:
                case TileZone.Hold:
                    return true;
                default:
                    return false;
            }
        }

        private static IReadOnlyDictionary<int, Vector3> ArrivalStarts(int tileId, Vector3 start)
        {
            return new Dictionary<int, Vector3> { { tileId, start } };
        }

        private static Color BlockedTileColor()
        {
            return new Color(0.68f, 0.68f, 0.72f, 1f);
        }

        private IReadOnlyDictionary<int, Vector3> DrawArrivalStarts(IReadOnlyList<int> tileIds)
        {
            var starts = new Dictionary<int, Vector3>(tileIds.Count);
            for (var i = 0; i < tileIds.Count; i++)
            {
                starts[tileIds[i]] = _drawPosition + new Vector3((i - (tileIds.Count - 1) * 0.5f) * 0.08f, 0.03f - i * 0.035f, -0.1f);
            }

            return starts;
        }

        private IReadOnlyDictionary<int, Vector3> WasteBuryTargets(IReadOnlyList<int> previousDraw, IReadOnlyList<int> nextDraw)
        {
            var targets = new Dictionary<int, Vector3>(previousDraw.Count);
            for (var i = 0; i < previousDraw.Count; i++)
            {
                var tileId = previousDraw[i];
                if (nextDraw.Contains(tileId))
                {
                    continue;
                }

                targets[tileId] = WasteBuriedPosition(i, previousDraw.Count);
            }

            return targets;
        }

        private IReadOnlyDictionary<int, RecycleVisualInfo> WasteRecycleStarts(IReadOnlyList<int> previousWaste, IReadOnlyList<int> previousDraw)
        {
            var starts = new Dictionary<int, RecycleVisualInfo>(previousWaste.Count);
            for (var i = 0; i < previousWaste.Count; i++)
            {
                var tileId = previousWaste[i];
                var visibleIndex = IndexOf(previousDraw, tileId);
                var orderIndex = previousWaste.Count - i - 1;
                starts[tileId] = new RecycleVisualInfo(
                    tileId,
                    orderIndex,
                    previousWaste.Count,
                    i,
                    visibleIndex,
                    previousDraw.Count,
                    RecycleStartPosition(i, orderIndex, previousWaste.Count, visibleIndex, previousDraw.Count));
            }

            return starts;
        }

        private Vector3 RecycleStartPosition(int previousWasteIndex, int orderIndex, int count, int visibleIndex, int visibleCount)
        {
            var middle = _fanPositions.Length == 0 ? _drawPosition : _fanPositions[_fanPositions.Length / 2];
            if (count <= 6)
            {
                var centeredIndex = orderIndex - (count - 1) * 0.5f;
                return middle + new Vector3(centeredIndex * _layout.TileWidth * 0.42f, -_layout.TileHeight * 0.14f, -0.1f);
            }

            if (visibleIndex >= 0)
            {
                return FanPositionForIndex(visibleIndex, visibleCount) + new Vector3(0f, -_layout.TileHeight * 0.05f, -0.1f);
            }

            var depth = orderIndex / Mathf.Max(1f, count - 1f);
            var rightStaging = Mathf.Lerp(_layout.TileWidth * 0.38f, _layout.TileWidth * 1.08f, depth);
            var vertical = -_layout.TileHeight * Mathf.Lerp(0.12f, 0.28f, depth);
            return middle + new Vector3(rightStaging, vertical, -0.12f);
        }

        private Vector3 WasteBuriedPosition(int index, int count)
        {
            var middle = _fanPositions.Length == 0 ? _drawPosition : _fanPositions[_fanPositions.Length / 2];
            var centeredIndex = index - (count - 1) * 0.5f;
            return middle + new Vector3(centeredIndex * 0.035f, -_layout.TileHeight * 0.18f, -0.12f);
        }

        private Vector3 FanPositionForIndex(int index, int count)
        {
            var firstSlot = 3 - count;
            return _fanPositions[Mathf.Clamp(firstSlot + index, 0, _fanPositions.Length - 1)];
        }

        private float DrawSlideDelay(int tileId)
        {
            var currentDraw = _round.CurrentDraw();
            var index = IndexOf(currentDraw, tileId);
            return Mathf.Max(0f, index) * PrototypeVisualMetrics.DrawSlideStaggerSeconds;
        }

        private TileMotionProfile DrawPeelProfile(int tileId, Vector3 start, Vector3 target)
        {
            var currentDraw = _round.CurrentDraw();
            var index = Mathf.Max(0, IndexOf(currentDraw, tileId));
            var direction = Mathf.Sign(target.x - start.x);
            if (Mathf.Approximately(direction, 0f))
            {
                direction = index % 2 == 0 ? 1f : -1f;
            }

            return new TileMotionProfile(
                PrototypeVisualMetrics.DrawSlideAnimationSeconds,
                DrawSlideDelay(tileId),
                0.94f,
                1f,
                0.12f * direction,
                -5f + index * 2.5f,
                0f,
                hideAtEnd: false);
        }

        private TileMotionProfile WasteBuryProfile(int tileId)
        {
            return new TileMotionProfile(
                PrototypeVisualMetrics.WasteFanBuryAnimationSeconds,
                0f,
                1f,
                0.94f,
                -0.05f,
                GetWasteFanRotation(IndexOf(_round.WastePile, tileId), _round.WastePile.Count),
                0f,
                hideAtEnd: true);
        }

        private Vector3 RecycleTargetPosition(RecycleVisualInfo recycle)
        {
            var spread = recycle.Count <= 6 ? 0.036f : recycle.Count <= 14 ? 0.024f : 0.014f;
            var lift = recycle.Count <= 6 ? 0.02f : recycle.Count <= 14 ? 0.014f : 0.008f;
            var centered = (recycle.OrderIndex % 5 - 2) * spread;
            var vertical = (recycle.OrderIndex % 6) * lift;
            return _drawPosition + new Vector3(centered, vertical, -0.12f);
        }

        private Vector3 RecycleSpreadPoint(RecycleVisualInfo recycle)
        {
            var middle = _fanPositions.Length == 0 ? _drawPosition : _fanPositions[_fanPositions.Length / 2];
            var depth = recycle.OrderIndex / Mathf.Max(1f, recycle.Count - 1f);
            var lane = RedrawTravelLane();
            var screenRight = _layout.SafeBounds.xMax - _layout.TileWidth * 0.55f;
            var rightArc = Mathf.Lerp(middle.x + _layout.TileWidth * 0.35f, screenRight, Mathf.Lerp(0.2f, 1f, depth));
            var wave = Mathf.Sin(recycle.OrderIndex * 1.37f) * _layout.TileWidth * 0.08f;
            var x = recycle.OrderIndex <= 1
                ? Mathf.Lerp(recycle.Start.x, _drawPosition.x, 0.36f)
                : rightArc + wave;
            var laneDepth = Mathf.Lerp(0.28f, 0.88f, depth);
            var y = Mathf.Lerp(lane.x, lane.y, laneDepth);
            return new Vector3(x, y, -0.14f);
        }

        private Vector2 RedrawTravelLane()
        {
            var controlsTop = _layout.ControlsZone.yMax + _layout.TileHeight * 0.16f;
            var holdTop = _layout.HoldBounds().yMax + _layout.TileHeight * 0.16f;
            var laneBottom = Mathf.Max(controlsTop, holdTop);
            var laneTop = _layout.WasteFanZone.yMax + _layout.TileHeight * 0.36f;

            if (_round != null)
            {
                laneTop = Mathf.Min(laneTop, _layout.PyramidBounds(_round.Board).yMin - _layout.TileHeight * 0.58f);
            }

            if (laneTop <= laneBottom + _layout.TileHeight * 0.18f)
            {
                laneTop = laneBottom + _layout.TileHeight * 0.18f;
            }

            return new Vector2(laneBottom, laneTop);
        }

        private float RecycleSlideDelay(RecycleVisualInfo recycle)
        {
            if (recycle.Count <= 1)
            {
                return 0f;
            }

            var maxDelay = (recycle.Count - 1) * RecycleStaggerSeconds(recycle.Count);
            var depth = recycle.OrderIndex / (float)(recycle.Count - 1);
            return maxDelay * (1f - Mathf.Pow(1f - depth, 1.65f));
        }

        private void UpdateDrawStackVisibility(IReadOnlyDictionary<int, RecycleVisualInfo> recycleStarts)
        {
            if (recycleStarts != null && recycleStarts.Count > 0)
            {
                StopDrawStackPulse();
                _drawStackRenderer.enabled = false;
                if (_drawRecycleArrowRenderer != null)
                {
                    _drawRecycleArrowRenderer.enabled = true;
                }

                return;
            }

            ResetDrawStackScale();
            _drawStackRenderer.enabled = _round.StockPile.Count > 0;
            if (_drawRecycleArrowRenderer != null)
            {
                _drawRecycleArrowRenderer.enabled = _round.StockPile.Count == 0 && _round.WastePile.Count > 0;
                if (!_drawRecycleArrowRenderer.enabled && _drawRecycleArrowRoutine == null)
                {
                    _drawRecycleArrowRenderer.transform.localRotation = Quaternion.identity;
                    _drawRecycleArrowRenderer.transform.localScale = _drawRecycleArrowBaseScale;
                }
            }
        }

        private void StopDrawStackPulse()
        {
            if (_drawStackPulseRoutine != null)
            {
                StopCoroutine(_drawStackPulseRoutine);
                _drawStackPulseRoutine = null;
            }

            ResetDrawStackScale();
        }

        private void ResetDrawStackScale()
        {
            if (_drawStackRenderer != null)
            {
                _drawStackRenderer.transform.localScale = _drawStackBaseScale;
            }
        }

        private TileMotionProfile RecycleProfile(RecycleVisualInfo recycle)
        {
            var depth = recycle.OrderIndex / Mathf.Max(1f, recycle.Count - 1f);
            var profileArc = Mathf.Lerp(0.08f, 0.22f, depth);
            var duration = RecycleAnimationSeconds(recycle.Count) * Mathf.Lerp(1f, 0.78f, depth);

            return new TileMotionProfile(
                duration,
                RecycleSlideDelay(recycle),
                1f,
                0.93f,
                profileArc,
                RecycleStartRotation(recycle),
                RecycleEndRotation(recycle.OrderIndex),
                hideAtEnd: false);
        }

        private static float RecycleAnimationSeconds(int count)
        {
            if (count <= 6)
            {
                return PrototypeVisualMetrics.WasteRecycleSmallAnimationSeconds;
            }

            if (count <= 14)
            {
                return PrototypeVisualMetrics.WasteRecycleMediumAnimationSeconds;
            }

            return PrototypeVisualMetrics.WasteRecycleLargeAnimationSeconds;
        }

        private static float RecycleStaggerSeconds(int count)
        {
            if (count <= 6)
            {
                return PrototypeVisualMetrics.WasteRecycleSmallStaggerSeconds;
            }

            if (count <= 14)
            {
                return PrototypeVisualMetrics.WasteRecycleMediumStaggerSeconds;
            }

            return PrototypeVisualMetrics.WasteRecycleLargeStaggerSeconds;
        }

        private int GetRecycleSortingOrder(RecycleVisualInfo recycle)
        {
            return 360 - recycle.OrderIndex;
        }

        private int GetRecycleStackSortingOrder(RecycleVisualInfo recycle)
        {
            return 15 + recycle.OrderIndex;
        }

        private float GetHomeRotationForTile(TileInstance tile)
        {
            return 0f;
        }

        private static float GetWasteFanRotation(int index, int count)
        {
            if (count <= 1 || index < 0)
            {
                return 0f;
            }

            return Mathf.Lerp(-4.5f, 4.5f, index / (float)(count - 1));
        }

        private static float RecycleStartRotation(RecycleVisualInfo recycle)
        {
            if (recycle.Count <= 6)
            {
                return Mathf.Lerp(6f, -6f, recycle.Count <= 1 ? 0.5f : recycle.OrderIndex / (float)(recycle.Count - 1));
            }

            var depth = recycle.OrderIndex / Mathf.Max(1f, recycle.Count - 1f);
            return Mathf.Lerp(4f, -10f, depth);
        }

        private static float RecycleEndRotation(int index)
        {
            return (index % 5 - 2) * 0.55f;
        }

        private Vector3 GetPositionForTile(TileInstance tile)
        {
            switch (_round.GetTileZone(tile.Id))
            {
                case TileZone.Board:
                    var (row, col) = _round.Board.RowCol(tile.BoardSlot.Value);
                    return _layout.BoardPosition(_round.Board, row, col);

                case TileZone.Hold:
                    return new Vector3(_holdPosition.x, _holdPosition.y, -0.2f);

                case TileZone.Stock:
                    return new Vector3(_drawPosition.x, _drawPosition.y, 0.2f);

                case TileZone.WasteVisible:
                    var currentDraw = _round.CurrentDraw();
                    var index = IndexOf(currentDraw, tile.Id);
                    var firstSlot = 3 - currentDraw.Count;
                    return _fanPositions[firstSlot + index];

                default:
                    return HiddenTilePosition();
            }
        }

        private Vector3 HiddenTilePosition()
        {
            return new Vector3(_layout.SafeBounds.xMin - _layout.TileWidth * 2f, _layout.SafeBounds.yMin - _layout.TileHeight * 2f, 0f);
        }

        private int GetSortingOrder(TileInstance tile)
        {
            switch (_round.GetTileZone(tile.Id))
            {
                case TileZone.Hold:
                    return 200;

                case TileZone.WasteVisible:
                    var currentDraw = _round.CurrentDraw();
                    return 100 + IndexOf(currentDraw, tile.Id) * BoardRowSortingStride;

                case TileZone.Board:
                    var (row, col) = _round.Board.RowCol(tile.BoardSlot.Value);
                    return BoardSortingBaseOrder + row * BoardRowSortingStride + col;

                default:
                    return 0;
            }
        }

        private int GetAnimationSortingOrder(TileInstance tile)
        {
            return AnimationSortingBaseOrder + GetSortingOrder(tile);
        }

        private int? FindMatchCandidate(int dragTileId, Vector3 position)
        {
            var bestDistance = float.MaxValue;
            int? best = null;
            if (_dragTile != null && _dragTile.TileId == dragTileId && _dragCandidateTileIds.Count > 0)
            {
                for (var i = 0; i < _dragCandidateTileIds.Count; i++)
                {
                    var candidateId = _dragCandidateTileIds[i];
                    if (!_viewsByTileId.TryGetValue(candidateId, out var candidateView) ||
                        candidateView == null ||
                        !candidateView.gameObject.activeSelf)
                    {
                        continue;
                    }

                    var distance = MatchCandidateDistance(position, candidateView.transform.position);
                    if (distance.HasValue && distance.Value < bestDistance)
                    {
                        bestDistance = distance.Value;
                        best = candidateId;
                    }
                }

                return best;
            }

            foreach (var pair in _viewsByTileId)
            {
                if (pair.Key == dragTileId ||
                    pair.Value == null ||
                    !pair.Value.gameObject.activeSelf ||
                    !_round.IsValidMatchTarget(dragTileId, pair.Key))
                {
                    continue;
                }

                var distance = MatchCandidateDistance(position, pair.Value.transform.position);
                if (!distance.HasValue || distance.Value >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance.Value;
                best = pair.Key;
            }

            return best;
        }

        private float? MatchCandidateDistance(Vector3 first, Vector3 second)
        {
            var delta = first - second;
            var halfContactWidth = _layout.TileWidth * MatchContactWidthMultiplier;
            var halfContactHeight = _layout.TileHeight * MatchContactHeightMultiplier;
            if (Mathf.Abs(delta.x) > halfContactWidth || Mathf.Abs(delta.y) > halfContactHeight)
            {
                return null;
            }

            var normalizedX = delta.x / Mathf.Max(0.001f, halfContactWidth);
            var normalizedY = delta.y / Mathf.Max(0.001f, halfContactHeight);
            return normalizedX * normalizedX + normalizedY * normalizedY;
        }

        private float MatchCandidateFalloffRadius()
        {
            return Mathf.Sqrt(
                _layout.TileWidth * _layout.TileWidth * MatchContactWidthMultiplier * MatchContactWidthMultiplier +
                _layout.TileHeight * _layout.TileHeight * MatchContactHeightMultiplier * MatchContactHeightMultiplier);
        }

        private void CacheDragMatchCandidates(int dragTileId)
        {
            _dragCandidateTileIds.Clear();
            foreach (var pair in _viewsByTileId)
            {
                if (pair.Key == dragTileId ||
                    pair.Value == null ||
                    !pair.Value.gameObject.activeSelf ||
                    !_round.IsValidMatchTarget(dragTileId, pair.Key))
                {
                    continue;
                }

                _dragCandidateTileIds.Add(pair.Key);
            }
        }

        private PrototypeTileView FindTopPressableTileAt(Vector3 world)
        {
            PrototypeTileView best = null;
            var bestOrder = int.MinValue;
            var hitCount = Physics2D.OverlapPointNonAlloc(world, _pointerHitBuffer);
            for (var i = 0; i < hitCount; i++)
            {
                var tile = _pointerHitBuffer[i].GetComponent<PrototypeTileView>();
                if (tile == null || !tile.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!CanPressTile(tile.TileId))
                {
                    continue;
                }

                if (tile.SpriteRenderer.sortingOrder > bestOrder)
                {
                    best = tile;
                    bestOrder = tile.SpriteRenderer.sortingOrder;
                }
            }

            return best;
        }

        private PrototypeClickTarget FindTopClickTargetAt(Vector3 world)
        {
            PrototypeClickTarget best = null;
            var bestOrder = int.MinValue;
            var hitCount = Physics2D.OverlapPointNonAlloc(world, _pointerHitBuffer);
            for (var i = 0; i < hitCount; i++)
            {
                var target = _pointerHitBuffer[i].GetComponentInParent<PrototypeClickTarget>();
                if (target == null || !target.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var order = GetClickTargetSortingOrder(target);
                if (order > bestOrder)
                {
                    best = target;
                    bestOrder = order;
                }
            }

            return best;
        }

        private static int GetClickTargetSortingOrder(PrototypeClickTarget target)
        {
            var bestOrder = int.MinValue;
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                bestOrder = Mathf.Max(bestOrder, renderers[i].sortingOrder);
            }

            return bestOrder == int.MinValue ? 0 : bestOrder;
        }

        private bool TryGetPointerDown(out Vector3 world)
        {
#if ENABLE_INPUT_SYSTEM
            if (TryGetInputSystemPointer(PointerEvent.Down, out world))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                world = ScreenToWorld(touch.position);
                return touch.phase == TouchPhase.Began;
            }

            world = ScreenToWorld(Input.mousePosition);
            return Input.GetMouseButtonDown(0);
#else
            world = Vector3.zero;
            return false;
#endif
        }

        private bool TryGetPointerHeld(out Vector3 world)
        {
#if ENABLE_INPUT_SYSTEM
            if (TryGetInputSystemPointer(PointerEvent.Held, out world))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                world = ScreenToWorld(touch.position);
                return touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
            }

            world = ScreenToWorld(Input.mousePosition);
            return Input.GetMouseButton(0);
#else
            world = Vector3.zero;
            return false;
#endif
        }

        private bool TryGetPointerUp(out Vector3 world)
        {
#if ENABLE_INPUT_SYSTEM
            if (TryGetInputSystemPointer(PointerEvent.Up, out world))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                world = ScreenToWorld(touch.position);
                return touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
            }

            world = ScreenToWorld(Input.mousePosition);
            return Input.GetMouseButtonUp(0);
#else
            world = Vector3.zero;
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private bool TryGetInputSystemPointer(PointerEvent pointerEvent, out Vector3 world)
        {
            if (Touchscreen.current != null)
            {
                var touch = Touchscreen.current.primaryTouch;
                var touchMatches = pointerEvent == PointerEvent.Down && touch.press.wasPressedThisFrame ||
                                   pointerEvent == PointerEvent.Held && touch.press.isPressed ||
                                   pointerEvent == PointerEvent.Up && touch.press.wasReleasedThisFrame;
                if (touchMatches)
                {
                    world = ScreenToWorld(touch.position.ReadValue());
                    return true;
                }
            }

            if (Mouse.current != null)
            {
                var mouse = Mouse.current;
                var mouseMatches = pointerEvent == PointerEvent.Down && mouse.leftButton.wasPressedThisFrame ||
                                   pointerEvent == PointerEvent.Held && mouse.leftButton.isPressed ||
                                   pointerEvent == PointerEvent.Up && mouse.leftButton.wasReleasedThisFrame;
                if (mouseMatches)
                {
                    world = ScreenToWorld(mouse.position.ReadValue());
                    return true;
                }
            }

            world = Vector3.zero;
            return false;
        }
#endif

        private Vector3 ScreenToWorld(Vector2 screen)
        {
            var point = new Vector3(screen.x, screen.y, -_camera.transform.position.z);
            var world = _camera.ScreenToWorldPoint(point);
            world.z = 0f;
            return world;
        }

        private void ClearSelection()
        {
            var previous = _selectedTile;
            _selectedTile = null;
            if (previous == null || _round == null || !previous.gameObject.activeInHierarchy)
            {
                return;
            }

            var tile = _round.GetTile(previous.TileId);
            if (tile == null || tile.IsRemoved)
            {
                return;
            }

            previous.SetVisualState(_round.IsBlocked(previous.TileId), selected: false, dragging: false);
        }

        private Sprite SpriteFor(TileInstance tile)
        {
            return PrototypeSpriteFactory.LoadSprite("SolitaireSummit/tile_body/summit_ivory_tile_base", 120f);
        }

        private void LoadVectorTileAssets()
        {
            _bakedShapeAssets.Clear();
            var shapeTypes = new[] { "spade", "club", "diamond", "heart", "fleur", "star" };
            var missing = new List<string>();
            foreach (var shapeType in shapeTypes)
            {
                var assetsByState = new Dictionary<TileState, BakedShapeAsset>
                {
                    [TileState.Left] = LoadBakedShapeAsset(shapeType, TileState.Left),
                    [TileState.Right] = LoadBakedShapeAsset(shapeType, TileState.Right),
                    [TileState.Complete] = LoadBakedShapeAsset(shapeType, TileState.Complete)
                };

                foreach (var pair in assetsByState)
                {
                    if (!pair.Value.IsValid)
                    {
                        missing.Add(shapeType + ":" + pair.Key);
                    }
                }

                _bakedShapeAssets[shapeType] = assetsByState;
            }

            if (missing.Count > 0)
            {
                Debug.LogWarning("Missing Summit tile shape assets will use the existing PNG tile visual: " + string.Join(", ", missing));
            }
        }

        private static BakedShapeAsset LoadBakedShapeAsset(string shapeType, TileState state)
        {
            var summitResourcePath = "SolitaireSummit/shape_assets_use/" + shapeType + "_" + SummitShapeAssetStateName(state);
            if (Resources.Load<Texture2D>(summitResourcePath) != null)
            {
                var summitSprite = PrototypeSpriteFactory.LoadSprite(summitResourcePath, 256f);
                return new BakedShapeAsset(summitSprite, null);
            }

            var stateName = LegacyStateName(state);
            var vectorSprite = Resources.Load<Sprite>("SolitaireSummit/unity_vector_shapes/" + shapeType + "_" + stateName + "_replica");
            if (vectorSprite != null)
            {
                return new BakedShapeAsset(vectorSprite, null);
            }

            return default;
        }

        private static string SummitShapeAssetStateName(TileState state)
        {
            return state switch
            {
                TileState.Left => "border",
                TileState.Right => "fill",
                _ => "complete"
            };
        }

        private static string LegacyStateName(TileState state)
        {
            return state == TileState.Complete ? "flat" : state.ToString().ToLowerInvariant();
        }

        private void ApplyVectorTileVisual(PrototypeTileView view, TileInstance tile)
        {
            if (!UseUnityVectorShapeAssets)
            {
                view.ClearVectorVisual();
                return;
            }

            var bakedAsset = BakedShapeAssetFor(tile);
            if (!bakedAsset.IsValid)
            {
                view.ClearVectorVisual();
                return;
            }

            view.UseVectorTileVisual(bakedAsset.Sprite, bakedAsset.NormalMap, tile.Definition.ShapeType, tile.Definition.State);
        }

        private BakedShapeAsset BakedShapeAssetFor(TileInstance tile)
        {
            if (!_bakedShapeAssets.TryGetValue(tile.Definition.ShapeType, out var assetsByState))
            {
                return default;
            }

            return assetsByState.TryGetValue(tile.Definition.State, out var asset) ? asset : default;
        }

        private SpriteRenderer CreateSprite(string name, string resourcePath, Vector3 position, int sortingOrder, float scale)
        {
            return CreateSprite(name, resourcePath, position, sortingOrder, scale, 120f);
        }

        private SpriteRenderer CreateSprite(string name, string resourcePath, Vector3 position, int sortingOrder, float scale, float pixelsPerUnit)
        {
            return CreateSprite(name, PrototypeSpriteFactory.LoadSprite(resourcePath, pixelsPerUnit), position, sortingOrder, scale);
        }

        private SpriteRenderer CreateTileSizedSprite(string name, string resourcePath, Vector3 position, int sortingOrder, float pixelsPerUnit)
        {
            var sprite = PrototypeSpriteFactory.LoadSprite(resourcePath, pixelsPerUnit);
            var scale = sprite.bounds.size.x <= 0f ? 1f : _layout.TileWidth / sprite.bounds.size.x;
            return CreateSprite(name, sprite, position, sortingOrder, scale);
        }

        private SpriteRenderer CreateSprite(string name, Sprite sprite, Vector3 position, int sortingOrder, float scale)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_uiRoot);
            obj.transform.position = position;
            obj.transform.localScale = Vector3.one * scale;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private GameObject CreateButton(string name, Vector3 position, Vector2 size, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_uiRoot);
            obj.transform.position = position;
            obj.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = color.a < 0.05f
                ? PrototypeSpriteFactory.CreateRoundedSprite(color, color, 0f, 256, 128, 128f)
                : IsPremiumButtonName(name)
                    ? PrototypeSpriteFactory.CreatePremiumButtonSprite(color)
                    : PrototypeSpriteFactory.CreateRoundedSprite(color, Color.Lerp(color, Color.white, 0.18f), 5f, 256, 128, 128f);
            renderer.sortingOrder = 50;
            var collider = obj.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = IsPremiumButtonName(name) ? new Vector2(2f, 1f) : Vector2.one;
            return obj;
        }

        private static bool IsPremiumButtonName(string name)
        {
            return (name.Contains("Button") || name.Contains("Setting")) &&
                !name.Contains("Backdrop") &&
                !name.Contains("Hit Area") &&
                !name.Contains("Panel") &&
                !name.Contains("Row");
        }

        private GameObject CreateTextButton(string name, string label, Vector3 position, Vector2 size, int sortingOrder, float textSize, Color color)
        {
            var button = CreateButton(name, position, size, color);
            button.GetComponent<SpriteRenderer>().sortingOrder = sortingOrder;

            var textColor = Color.Lerp(color, Color.black, 0.78f);
            var text = CreateText(label, position + new Vector3(0f, -0.012f, -0.1f), textSize, textColor, sortingOrder + 10);
            text.transform.SetParent(button.transform);
            ApplyPremiumButtonLabel(text);
            return button;
        }

        private GameObject CreateSummitTextButton(string name, string label, Vector3 position, int sortingOrder, Vector2 worldSize, float textSize)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_uiRoot);
            root.transform.position = position;
            root.transform.localScale = Vector3.one;

            var background = new GameObject(name + " Background");
            background.transform.SetParent(root.transform, false);
            background.transform.localPosition = Vector3.zero;
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            var bakedButtonPath = SummitButtonResourcePath(label);
            var useBakedButton = !string.IsNullOrEmpty(bakedButtonPath);
            backgroundRenderer.sprite = PrototypeSpriteFactory.LoadSprite(
                useBakedButton ? bakedButtonPath : "SolitaireSummit/ui/home_screen/blank_button",
                useBakedButton ? 512f : 512f);
            backgroundRenderer.sortingOrder = sortingOrder;
            if (useBakedButton)
            {
                SetBakedButtonWorldSize(backgroundRenderer, label, worldSize.y);
            }
            else
            {
                SetSpriteWorldSize(backgroundRenderer, worldSize.x, worldSize.y);
            }

            if (!string.IsNullOrEmpty(label) && !useBakedButton)
            {
                CreateSummitButtonText(root.transform, label, textSize, sortingOrder + 10);
            }

            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = worldSize;
            return root;
        }

        private static string SummitButtonResourcePath(string label)
        {
            return label switch
            {
                "PLAY" => "SolitaireSummit/ui/generated/buttons/play_button",
                "END" => "SolitaireSummit/ui/generated/buttons/end_button",
                "SETTINGS" => "SolitaireSummit/ui/generated/buttons/settings_button",
                "UNDO" => "SolitaireSummit/ui/generated/buttons/undo_button",
                "YES" => "SolitaireSummit/ui/generated/buttons/yes_button",
                "NO" => "SolitaireSummit/ui/generated/buttons/no_button",
                "SHOW BREAKDOWN" => "SolitaireSummit/ui/generated/buttons/show_breakdown_button",
                "TRY AGAIN" => "SolitaireSummit/ui/generated/buttons/try_again_button",
                "HOME" => "SolitaireSummit/ui/generated/buttons/home_button",
                _ => null
            };
        }

        private static void SetBakedButtonWorldSize(SpriteRenderer renderer, string label, float visibleHeight)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            renderer.drawMode = SpriteDrawMode.Simple;
            var bounds = renderer.sprite.bounds.size;
            var visibleHeightFraction = label switch
            {
                "PLAY" => 0.671f,
                "END" => 0.660f,
                "SETTINGS" => 0.651f,
                "UNDO" => 0.626f,
                "YES" => 0.667f,
                "NO" => 0.664f,
                "SHOW BREAKDOWN" => 0.664f,
                "TRY AGAIN" => 0.664f,
                "HOME" => 0.664f,
                _ => 1f
            };
            var scale = visibleHeight / Mathf.Max(bounds.y * visibleHeightFraction, 0.001f);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private TextMeshPro CreateSummitButtonText(Transform parent, string label, float textSize, int sortingOrder)
        {
            var group = new GameObject("Button Text Group " + label).transform;
            group.SetParent(parent, false);
            group.localPosition = Vector3.zero;
            CreateSummitButtonTextLayer(label, group, new Vector3(0.070f, -0.105f, 0.03f), textSize, new Color(0.58f, 0.20f, 0f, 0.92f), sortingOrder);
            CreateSummitButtonTextLayer(label, group, new Vector3(0.032f, -0.052f, 0.02f), textSize, new Color(0.95f, 0.43f, 0f, 0.98f), sortingOrder + 1);
            var face = CreateSummitButtonTextLayer(label, group, new Vector3(0f, 0f, -0.02f), textSize, Color.white, sortingOrder + 2);
            CreateSummitButtonTextLayer(label, group, new Vector3(-0.018f, 0.032f, -0.03f), textSize * 0.985f, new Color(1f, 1f, 1f, 0.36f), sortingOrder + 3);
            return face;
        }

        private TextMeshPro CreateSummitButtonLabelLayer(string label, Transform parent, Vector3 localPosition, float textSize, int sortingOrder)
        {
            var group = new GameObject("Button Text Group " + label).transform;
            group.SetParent(parent, false);
            group.localPosition = localPosition;
            CreateSummitButtonTextLayer(label, group, new Vector3(0.048f, -0.064f, 0.03f), textSize, new Color(0.58f, 0.20f, 0f, 0.92f), sortingOrder);
            CreateSummitButtonTextLayer(label, group, new Vector3(0.022f, -0.032f, 0.02f), textSize, new Color(0.95f, 0.43f, 0f, 0.98f), sortingOrder + 1);
            var face = CreateSummitButtonTextLayer(label, group, Vector3.zero, textSize, Color.white, sortingOrder + 2);
            CreateSummitButtonTextLayer(label, group, new Vector3(-0.012f, 0.022f, -0.03f), textSize * 0.985f, new Color(1f, 1f, 1f, 0.34f), sortingOrder + 3);
            return face;
        }

        private TextMeshPro CreateSummitButtonTextLayer(string label, Transform parent, Vector3 localPosition, float textSize, Color color, int sortingOrder)
        {
            var obj = new GameObject("Button Text " + label);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            var mesh = obj.AddComponent<TextMeshPro>();
            mesh.text = label;
            mesh.alignment = TextAlignmentOptions.Center;
            mesh.horizontalAlignment = HorizontalAlignmentOptions.Center;
            mesh.verticalAlignment = VerticalAlignmentOptions.Middle;
            mesh.fontSize = textSize * 10f;
            mesh.fontStyle = FontStyles.Normal;
            mesh.textWrappingMode = TextWrappingModes.NoWrap;
            mesh.richText = false;
            mesh.color = color;
            mesh.enableWordWrapping = false;
            mesh.characterSpacing = 0f;
            mesh.font = BowlbyFontAsset();
            var rectTransform = obj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.sizeDelta = new Vector2(8f, 2f);
            }
            mesh.ForceMeshUpdate();
            obj.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return mesh;
        }

        private static void SetLayeredText(TextMeshPro anchor, string value)
        {
            if (anchor == null)
            {
                return;
            }

            var parent = anchor.transform.parent;
            if (parent == null)
            {
                anchor.text = value;
                return;
            }

            foreach (var text in parent.GetComponentsInChildren<TextMeshPro>())
            {
                text.text = value;
            }
        }

        private static void ApplyPremiumButtonLabel(TextMeshPro text)
        {
            text.color = new Color(0.23f, 0.12f, 0.01f, 1f);
            text.outlineColor = new Color(1f, 0.70f, 0.02f, 0.45f);
            text.outlineWidth = 0.055f;
            text.characterSpacing = 0f;
            text.fontStyle = FontStyles.Normal;
        }

        private GameObject CreateSpriteButton(string name, string resourcePath, Vector3 position, int sortingOrder, float scale, float pixelsPerUnit, Vector2 hitSize)
        {
            var renderer = CreateSprite(name, resourcePath, position, sortingOrder, scale, pixelsPerUnit);
            var collider = renderer.gameObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = hitSize;
            return renderer.gameObject;
        }

        private SpriteRenderer CreateLuxuryWell(string name, Vector3 position, int sortingOrder)
        {
            const string resourcePath = "SolitaireSummit/ui/generated/draw_hold_shared_alcove";

            return CreateSprite(
                name,
                PrototypeSpriteFactory.LoadSprite(resourcePath, 512f),
                position,
                sortingOrder,
                PrototypeVisualMetrics.DrawHoldAreaScale * 1.25f);
        }

        private SpriteRenderer CreateHoldGlow()
        {
            var renderer = CreateSprite(
                "Hold Open Glow",
                PrototypeSpriteFactory.CreateRoundedSprite(new Color(1f, 0.82f, 0.18f, 0.14f), new Color(1f, 0.95f, 0.42f, 0.28f), 16f, 512, 512, 256f),
                _holdPosition + new Vector3(0f, 0f, -0.06f),
                9,
                PrototypeVisualMetrics.DrawHoldAreaScale * 1.25f * 0.78f);
            renderer.color = new Color(1f, 0.86f, 0.2f, 0.22f);
            return renderer;
        }

        private void SetHoldWellState(bool occupied, bool animateReceive)
        {
            if (_holdRenderer == null || _holdGlowRenderer == null)
            {
                return;
            }

            if (animateReceive)
            {
                if (_holdWellRoutine != null)
                {
                    StopCoroutine(_holdWellRoutine);
                }

                _holdWellRoutine = StartCoroutine(AnimateHoldReceive());
                return;
            }

            if (_holdWellRoutine != null)
            {
                StopCoroutine(_holdWellRoutine);
                _holdWellRoutine = null;
            }

            var open = !occupied;
            _holdRenderer.transform.localScale = _holdWellBaseScale * (open ? 1.08f : 1f);
            _holdRenderer.color = open ? Color.white : new Color(0.94f, 0.96f, 1f, 1f);
            _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * (open ? 1.18f : 0.88f);
            _holdGlowRenderer.color = open ? new Color(1f, 0.86f, 0.24f, 0.24f) : new Color(1f, 0.76f, 0.18f, 0.07f);
        }

        private System.Collections.IEnumerator AnimateHoldReceive()
        {
            const float duration = 0.28f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                var contract = Mathf.Lerp(1.08f, 0.94f, EaseOutCubic(Mathf.Clamp01(t / 0.46f)));
                var settle = Mathf.Lerp(contract, 1f, EaseOutBack(Mathf.Clamp01((t - 0.46f) / 0.54f)));
                _holdRenderer.transform.localScale = _holdWellBaseScale * settle;
                _holdRenderer.color = Color.Lerp(Color.white, new Color(0.94f, 0.96f, 1f, 1f), EaseOutCubic(t));
                _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * Mathf.Lerp(1.24f, 0.88f, EaseOutCubic(t));
                _holdGlowRenderer.color = new Color(1f, 0.78f, 0.18f, Mathf.Lerp(0.48f, 0.07f, t) + pulse * 0.08f);

                yield return null;
            }

            _holdRenderer.transform.localScale = _holdWellBaseScale;
            _holdRenderer.color = new Color(0.94f, 0.96f, 1f, 1f);
            _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * 0.88f;
            _holdGlowRenderer.color = new Color(1f, 0.76f, 0.18f, 0.07f);

            _holdWellRoutine = null;
        }

        private void SpinDrawRecycleArrow()
        {
            if (_drawRecycleArrowRenderer == null)
            {
                return;
            }

            if (_drawRecycleArrowRoutine != null)
            {
                StopCoroutine(_drawRecycleArrowRoutine);
            }

            _drawRecycleArrowRoutine = StartCoroutine(AnimateDrawRecycleArrow());
        }

        private System.Collections.IEnumerator AnimateDrawRecycleArrow()
        {
            const float duration = 0.38f;
            _drawRecycleArrowRenderer.enabled = true;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseInOutCubic(t);
                _drawRecycleArrowRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 360f * eased);
                _drawRecycleArrowRenderer.transform.localScale = _drawRecycleArrowBaseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.14f);
                _drawRecycleArrowRenderer.color = new Color(1f, 0.90f, 0.25f, Mathf.Lerp(1f, 0.68f, t));
                yield return null;
            }

            _drawRecycleArrowRenderer.transform.localRotation = Quaternion.identity;
            _drawRecycleArrowRenderer.transform.localScale = _drawRecycleArrowBaseScale;
            _drawRecycleArrowRenderer.color = new Color(1f, 0.88f, 0.22f, 0.82f);
            _drawRecycleArrowRenderer.enabled = _round != null && _round.StockPile.Count == 0 && _round.WastePile.Count > 0;
            _drawRecycleArrowRoutine = null;
        }

        private static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private void CreateLabelWithShadow(string text, Vector3 position)
        {
            var root = new GameObject(text + " Straight Label");
            root.transform.SetParent(_uiRoot);
            root.transform.position = position;

            CreateLabelTextLayer(text, root.transform, new Vector3(0.055f, -0.070f, 0.03f), 0.52f, new Color(0.18f, 0.10f, 0.00f, 0.48f), 78);
            CreateLabelTextLayer(text, root.transform, new Vector3(0.020f, -0.030f, 0.02f), 0.52f, new Color(0.72f, 0.43f, 0.00f, 0.82f), 79);
            CreateLabelTextLayer(text, root.transform, Vector3.zero, 0.52f, new Color(1f, 0.86f, 0.12f, 1f), 80);
            CreateLabelTextLayer(text, root.transform, new Vector3(-0.010f, 0.018f, -0.01f), 0.515f, new Color(1f, 0.96f, 0.42f, 0.38f), 81);
        }

        private TextMeshPro CreateLabelTextLayer(string text, Transform parent, Vector3 localPosition, float size, Color color, int sortingOrder)
        {
            var obj = new GameObject("Label Text " + text);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            var mesh = obj.AddComponent<TextMeshPro>();
            mesh.text = text;
            mesh.alignment = TextAlignmentOptions.Center;
            mesh.fontSize = size * 10f;
            mesh.fontStyle = FontStyles.Normal;
            mesh.textWrappingMode = TextWrappingModes.NoWrap;
            mesh.richText = false;
            mesh.color = color;
            mesh.enableWordWrapping = false;
            mesh.characterSpacing = 8f;
            mesh.font = BowlbyFontAsset();
            mesh.ForceMeshUpdate();
            obj.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return mesh;
        }

        private TextMeshPro CreateText(string text, Vector3 position, float size, Color color, int sortingOrder)
        {
            var obj = new GameObject("Text " + text);
            obj.transform.SetParent(_uiRoot);
            obj.transform.position = position;
            var mesh = obj.AddComponent<TextMeshPro>();
            mesh.text = text;
            mesh.alignment = TextAlignmentOptions.Center;
            mesh.fontSize = size * 10f;
            mesh.fontStyle = FontStyles.Normal;
            mesh.textWrappingMode = TextWrappingModes.NoWrap;
            mesh.richText = false;
            mesh.color = color;
            mesh.font = BowlbyFontAsset();
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sortingOrder = sortingOrder;
            return mesh;
        }

        private TMP_FontAsset BowlbyFontAsset()
        {
            if (_bowlbyFontAsset != null)
            {
                return _bowlbyFontAsset;
            }

            var font = Resources.Load<Font>("SolitaireSummit/fonts/BowlbyOneSC-Regular");
            if (font == null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            _bowlbyFontAsset = TMP_FontAsset.CreateFontAsset(font, 120, 10, GlyphRenderMode.SDFAA, 2048, 2048);
            _bowlbyFontAsset.name = "BowlbyOneSC Runtime SDF";
            return _bowlbyFontAsset;
        }

        private void LoadAudio()
        {
            foreach (var name in new[]
                     {
                         "button_tap",
                         "draw_deal",
                         "draw_recycle",
                         "game_complete",
                         "game_setup",
                         "hold_add",
                         "match_clear",
                         "timer_rundown"
                     })
            {
                var clip = Resources.Load<AudioClip>("SolitaireSummit/audio/" + name);
                if (clip != null)
                {
                    _audio[name] = clip;
                }
            }
        }

        private void PlaySound(string name)
        {
            if (_soundEnabled && _audioSource != null && _audio.TryGetValue(name, out var clip))
            {
                _audioSource.PlayOneShot(clip);
            }
        }

        private static string FormatTime(float seconds)
        {
            var whole = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }

        private static int IndexOf(IReadOnlyList<int> values, int target)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i] == target)
                {
                    return i;
                }
            }

            return -1;
        }

        private static string StateName(TileState state)
        {
            switch (state)
            {
                case TileState.Left:
                    return "left";
                case TileState.Right:
                    return "right";
                case TileState.Complete:
                    return "complete";
                default:
                    return "right";
            }
        }

    }

    public static class PrototypeTileExtensions
    {
        public static int TileId(this TileInstance tile)
        {
            return tile.Id;
        }
    }
}
