using System;
using System.Collections.Generic;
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
    public sealed class SoliverePrototypeController : MonoBehaviour
    {
        private const int BoardSortingBaseOrder = 20;
        private const int BoardRowSortingStride = 20;
        private const int AnimationSortingBaseOrder = 500;
        private const float DragStartThresholdSqr = 0.0064f;
        private const float MatchContactWidthMultiplier = 1.02f;
        private const float MatchContactHeightMultiplier = 1.02f;
        private const float ResultsOverlayCenterY = PrototypeVisualMetrics.OverlayResultsCenterY;
        private const int ModalScrimSortingOrder = 5000;
        private const int ModalPanelSortingOrder = 5010;
        private const int ModalButtonSortingOrder = 5030;
        private const int TutorialScrimSortingOrder = 4000;
        private const int TutorialPanelSortingOrder = 4010;
        private const int TutorialButtonSortingOrder = 4030;
        private const float AreYouSureButtonSpacing = 1.24f;
        private static readonly bool UseUnityVectorShapeAssets = true;

        private readonly Dictionary<int, PrototypeTileView> _viewsByTileId = new Dictionary<int, PrototypeTileView>();
        private readonly Dictionary<string, AudioClip> _audio = new Dictionary<string, AudioClip>();
        private readonly List<int> _dragCandidateTileIds = new List<int>(8);
        private readonly Collider2D[] _pointerHitBuffer = new Collider2D[64];
        private readonly Queue<TextMeshPro> _scorePopupPool = new Queue<TextMeshPro>();
        private readonly List<TextMeshPro> _liveScorePopups = new List<TextMeshPro>();
        private readonly List<SpriteRenderer> _liveMatchEffects = new List<SpriteRenderer>();
        private Camera _camera;
        private LevelDefinition _level;
        private GameRound _round;
        private Transform _tilesRoot;
        private Transform _uiRoot;
        private Transform _homeRoot;
        private Transform _endConfirmRoot;
        private Transform _resultsRoot;
        private Transform _breakdownRoot;
        private Transform _settingsRoot;
        private Transform _missionsRoot;
        private Transform _missionsContent;
        private bool _missionsVisible;
        private bool _missionsFocusPinned;
        private int _selectedMissionIndex;
        private TextMeshPro _missionsTimerText;
        private readonly TextMeshPro[] _missionObjectiveTexts = new TextMeshPro[4];
        private readonly TextMeshPro[] _missionProgressTexts = new TextMeshPro[4];
        private readonly TextMeshPro[] _missionStageRewardTexts = new TextMeshPro[4];
        private readonly SpriteRenderer[] _missionWellRenderers = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionRewardIcons = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionStageNodes = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionStageRewardIcons = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionProgressTracks = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionProgressFills = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _missionRowPips = new SpriteRenderer[4];
        private readonly GameObject[] _missionClaimButtons = new GameObject[4];
        private SpriteRenderer _missionsRailFillRenderer;
        private Transform _profileRoot;
        private Transform _profileContent;
        private bool _profileVisible;
        private TextMeshPro _profileNameText;
        private TextMeshPro _profileJoinedText;
        private TextMeshPro _profileAccountText;
        private TextMeshPro _profileMonogramText;
        private TextMeshPro _profileLevelChipText;
        private TextMeshPro _profileStreakChipText;
        private TextMeshPro _profileMusicValue;
        private TextMeshPro _profileSoundValue;
        private TextMeshPro _profileVibrationsValue;
        private GameObject _profileAppleButton;
        private GameObject _profileGoogleButton;
        private GameObject _profileSignOutButton;
        private GameObject _profileDeleteButton;
        private Transform _statsRoot;
        private Transform _statsContent;
        private bool _statsVisible;
        private TextMeshPro _statsGamesText;
        private TextMeshPro _statsClearsText;
        private TextMeshPro _statsWinRateText;
        private TextMeshPro _statsBestText;
        private TextMeshPro _statsAverageText;
        private TextMeshPro _statsFastestText;
        private TextMeshPro _statsCampaignLevelText;
        private TextMeshPro _statsCampaignBestText;
        private TextMeshPro _statsCampaignClearsText;
        private TextMeshPro _statsDailyClearsText;
        private TextMeshPro _statsDailyBestText;
        private TextMeshPro _statsDailyStreakText;
        private Transform _homeMissionsBadge;
        private TextMeshPro _homeMissionsBadgeLabel;
        private long _missionsShownWindowId = -1;
        private Transform _accountDeleteRoot;
        private Transform _debugZonesRoot;
        private Transform _resultsPanelRoot;
        private Transform _resultsTitleGroup;
        private Transform _resultsTargetGroup;
        private Transform _resultsScoreGroup;
        private Transform _resultsButtonsGroup;
        private GameObject _endButton;
        private GameObject _settingsButton;
        private Transform _timerHudRoot;
        private SpriteRenderer _dividerRenderer;
        private SpriteRenderer _progressFillRenderer;
        private Coroutine _progressRoutine;
        private bool _suppressProgressRefresh;
        private TextMeshPro _scoreText;
        private TextMeshPro _timerText;
        private TextMeshPro _messageText;
        private TextMeshPro _levelText;
        private TextMeshPro _homeLevelButtonLabel;
        private GameObject _homeLevelButton;
        private Transform _homeLivesRoot;
        private SpriteRenderer _homeLivesRibbon;
        private SpriteRenderer _homeLivesIcon;
        private TextMeshPro _homeLivesLabel;
        private string _homeLivesHubText;
        private Transform _homeCoinRoot;
        private SpriteRenderer _homeCoinRibbon;
        private SpriteRenderer _homeCoinIcon;
        private TextMeshPro _homeCoinLabel;
        private GameObject _homeOptionsButton;
        private FeltTableMotion _homeFeltMotion;
        private FeltTableMotion _playFeltMotion;
        private GameObject _dailyPuzzleButton;
        private GameObject _homeStoreButton;
        private GameObject _homeLeaderboardButton;
        private GameObject _homeMissionsButton;
        private GameObject _homeDailySpinButton;
        private HomeHubTab _homeHubTab = HomeHubTab.Home;
        private Transform _homeHubStubRoot;
        private TextMeshPro _homeHubStubTitle;
        private TextMeshPro _homeHubStubBody;
        private Transform _storeRoot;
        private Transform _storeContent;
        private StoreHubScroll _storeScroll;
        private readonly List<StoreOfferBinding> _storeOfferBindings = new List<StoreOfferBinding>();
        private bool _storeVisible;
        private bool _storeBuilt;
        private PrototypeClickTarget _storePressTarget;
        private TextMeshPro _dailyPuzzleButtonLabel;
        private Transform _playSheetRoot;
        private TextMeshPro _playSheetTitleText;
        private bool _playSheetVisible;
        private bool _pendingHomeClimbPulse;
        private GameObject _resultsTryAgainButton;
        private GameObject _resultsHomeButton;
        private TextMeshPro _resultsRankText;
        private IDailyLeaderboardClient _dailyLeaderboardClient;
        private int _rankSubmitSerial;
        public static IDailyLeaderboardClient LeaderboardClientOverride;
        private bool _reviewingDailyStatus;
        private Transform _dailyPayoutRoot;
        private TextMeshPro _dailyPayoutTitleText;
        private TextMeshPro _dailyPayoutLineText;
        private bool _dailyPayoutVisible;
        private bool _dailyPayoutClaimInFlight;
        private bool _dailySubmitRetryInFlight;
        private int _dailySubmitRetryCount;
        private TextMeshPro _accountStatusText;
        private TextMeshPro _resultsTargetText;
        private TextMeshPro _resultsFinalScoreText;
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
        private TMP_FontAsset _displayFontAsset;
        private Sprite _matchSparkSprite;
        private readonly Queue<SpriteRenderer> _matchSparkPool = new Queue<SpriteRenderer>();
        private Coroutine _drawStackPulseRoutine;
        private Coroutine _drawRecycleArrowRoutine;
        private Coroutine _holdWellRoutine;
        private Coroutine _resultsRevealRoutine;
        private Coroutine _clearCelebrationRoutine;
        private Coroutine _hudScoreRoutine;
        private Coroutine _progressImpactRoutine;
        private Vector3 _drawRecycleArrowBaseScale;
        private Vector3 _drawStackBaseScale;
        private Vector3 _holdWellBaseScale;
        private Vector3 _holdCabinBasePosition;
        private Vector3 _holdGlowBaseScale;
        private bool _holdWellWasOccupied;
        private bool _clearCelebrationActive;
        private bool _clearCelebrationSkipArmed;
        private float _activeMatchPopSeconds = PrototypeVisualMetrics.MatchSnapAnimationSeconds;
        private Vector3 _clearCelebrationOrigin;
        private string _resultsReason = "Complete";
        private SummitClearCelebration _clearCelebration;
        private AudioSource _audioSource;
        private PrototypeTileView _selectedTile;
        private PrototypeTileView _pressedTile;
        private PrototypeTileView _dragTile;
        private float _dragPickupScale = 1f;
        private Vector3 _pressWorld;
        private Vector3 _dragOffset;
        private bool _pointerPressed;
        private bool _inputLocked;
        private bool _ended;
        private bool _homeVisible;
        private bool _endConfirmVisible;
        private bool _accountDeleteVisible;
        private bool _resultsVisible;
        private bool _settingsVisible;
        private bool _settingsOpenedFromHome;
        private bool _dailyMode;
        private bool _tutorialMode;
        private TutorialSession _tutorialSession;
        private Transform _tutorialRoot;
        private TextMeshPro _tutorialTitleText;
        private TextMeshPro _tutorialBodyText;
        private GameObject _tutorialContinueButton;
        private GameObject _tutorialSkipButton;
        private Collider2D _tutorialScrimCollider;
        private PlayerProfile _profile;
        private PlayerEconomy _economy;
        private RoundSession _roundSession;
        private bool _roundSettled;
        private bool _showDebugLayoutZones;
        private bool _musicEnabled = true;
        private bool _soundEnabled = true;
        private bool _vibrationsEnabled = true;
        private PrototypeScreenState _screenState = PrototypeScreenState.Home;
        private float _remainingSeconds;
        private int _displayedRemainingSecond = -1;
        private float _progressValue;
        private int _displayedHudScore;
        private Color _timerCalmColor = Color.white;
        private Color _scoreCalmColor = Color.white;
        private static readonly Color ScoreEnamelHighlight = new Color(1f, 0.97f, 0.82f, 1f);
        private bool _progressGoalCelebrated;
        private bool _timerRunning;
        private int _visualInputLockCount;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private int _activeScorePopupCount;
        private int _activeMatchEffectCount;
        private int _performanceHudTapCount;
        private bool _performanceHudVisible;
        private int _selectedCampaignLevelId = 1;
        private int _highestUnlockedCampaignLevel = 1;
        private int? _dragMatchTargetTileId;
        private float _smoothedFrameMs;
        private float _worstFrameMs;
        private float _performanceHudElapsed;
        private float _performanceHudTapWindow;
        private string _lastInputNote = "boot";

        private PrototypeLayout _layout;
        private readonly Vector3[] _fanPositions = new Vector3[3];
        private Vector3 _drawPosition;
        private Vector3 _holdPosition;
        private Transform _playBoosterRoot;
        private PlayBoosterSlot[] _playBoosterSlots;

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

        private sealed class StoreOfferBinding
        {
            public string Id;
            public TextMeshPro BuyLabel;
        }

        private enum StoreOfferLayout
        {
            Featured,
            Pack,
            Row,
            KitRow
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
            AccountDelete,
            Results
        }

        private enum HomeHubTab
        {
            Home,
            Tournaments,
            LifetimeStats,
            Profile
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
            LoadProfile();
            WarmUpDailyLeaderboard();
            SetupCamera();
            SetupRoots();
            LoadVectorTileAssets();
            LoadAudio();
            ShowHome();
            if (TutorialFlow.ShouldOffer(_profile))
            {
                StartTutorialRound();
            }
        }

        private void Update()
        {
            UpdatePortraitViewportIfNeeded();
            HandlePointerInput();
            UpdatePerformanceHud();
            if (_homeVisible)
            {
                RefreshHomeLivesLabel();
            }

            if (_missionsVisible)
            {
                RefreshMissionsTimer();
            }

            if (_round == null || _ended)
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
            SyncRoundTimer();
            RefreshTimerText();
            UpdateTimerUrgency();

            if (_remainingSeconds <= 0f)
            {
                EndRound("Time");
            }
        }

        private void LateUpdate()
        {
            EnforceRulesOnViews();
        }

        private void EnforceRulesOnViews()
        {
            if (_round == null || _viewsByTileId.Count == 0)
            {
                return;
            }

            foreach (var pair in _viewsByTileId)
            {
                var view = pair.Value;
                var tile = _round.GetTile(pair.Key);
                if (view == null || tile == null)
                {
                    continue;
                }

                if (tile.IsRemoved)
                {
                    if (view.gameObject.activeSelf && !view.IsAnimating)
                    {
                        view.ForceHideRemoved();
                    }

                    continue;
                }

                // Recycled stock backs are the draw pile; redraw also hides the stack sprite.
                if (!ShouldRenderTile(tile) ||
                    _ended ||
                    _inputLocked ||
                    view == _dragTile ||
                    view == _pressedTile ||
                    view.IsAnimating)
                {
                    continue;
                }

                var home = GetPositionForTile(tile);
                if (Vector3.Distance(view.transform.position, home) > 0.12f)
                {
                    view.SetHome(home, GetHomeRotationForTile(tile), snapToHome: false);
                    view.AnimateToHome(PrototypeVisualMetrics.TileSnapAnimationSeconds);
                }
            }

            RestoreDrawStackIfStockHasNoVisibleTiles();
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

            if (_viewsByTileId.TryGetValue(tileId, out var view) && view != null && view.IsRemoving)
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
            _dragPickupScale = PrototypeVisualMetrics.TilePickupScale;
            tileView.AnimatePickupLift(_dragPickupScale);
            tileView.SetVisualState(blocked: false, selected: false, dragging: true);
            tileView.ClearDragMagnetEffect(_dragPickupScale);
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
            tileView.SetScaleMultiplier(_dragPickupScale);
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
            _dragTile = null;
            var scoreBefore = _round.Scoring.Score;
            var previouslyBlocked = SnapshotBlockedTileIds();
            if (target.HasValue)
            {
                if (RejectTutorialAction(TutorialAction.Match, tileView.TileId, target.Value))
                {
                    ReconcileLiveTileToRules(tileView);
                    LockVisualInput(0.12f);
                    return;
                }

                if (!_round.Match(tileView.TileId, target.Value).Success)
                {
                    target = null;
                }
            }

            if (target.HasValue)
            {
                StartTimerForPlayerMove();
                var targetView = _viewsByTileId[target.Value];
                var clearTarget = targetView.transform.position;
                PresentSuccessfulClear(
                    "Match +" + _round.Scoring.State.Matches,
                    _round.Scoring.Score - scoreBefore,
                    clearTarget,
                    MatchRemovalTargets(tileView.TileId, clearTarget, target.Value, targetView.transform.position),
                    previouslyBlocked);
                NoteInput("drag match +" + (_round.Scoring.Score - scoreBefore));
                RecordTutorialAction(TutorialAction.Match, tileView.TileId, target.Value);
                return;
            }

            var dropPosition = tileView.transform.position;
            if (IsOverHoldWell(dropPosition) &&
                _round.GetTileZone(tileView.TileId) != TileZone.Hold)
            {
                if (RejectTutorialAction(TutorialAction.Hold, tileView.TileId))
                {
                    ReconcileLiveTileToRules(tileView);
                    LockVisualInput(0.12f);
                    return;
                }

                if (!_round.StoreHold(tileView.TileId).Success)
                {
                    PlayHaptic(SummitHapticKind.Warning);
                    NoteInput("invalid drag");
                    ReconcileLiveTileToRules(tileView);
                    LockVisualInput(0.12f);
                    return;
                }

                StartTimerForPlayerMove();
                PlaySound("hold_add");
                PlayHaptic(SummitHapticKind.Light);
                RefreshAllViews("Held", arrivalStarts: ArrivalStarts(tileView.TileId, dropPosition));
                NoteInput("hold " + tileView.TileId);
                RecordTutorialAction(TutorialAction.Hold, tileView.TileId);
                LockVisualInput();
                return;
            }

            PlayHaptic(SummitHapticKind.Warning);
            NoteInput("invalid drag");
            ReconcileLiveTileToRules(tileView);
            LockVisualInput(0.12f);
        }

        private void ReconcileLiveTileToRules(PrototypeTileView tileView)
        {
            if (tileView == null || _round == null)
            {
                return;
            }

            var tile = _round.GetTile(tileView.TileId);
            if (tile == null || tile.IsRemoved)
            {
                tileView.ForceHideRemoved();
                return;
            }

            tileView.ClearRemovedState();
            tileView.gameObject.SetActive(true);
            RefreshAllViews(arrivalStarts: ArrivalStarts(tileView.TileId, tileView.transform.position));
        }

        private bool IsOverHoldWell(Vector3 world)
        {
            return _layout.TileWidth > 0.001f &&
                   _layout.HoldBounds().Contains(new Vector2(world.x, world.y));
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
                var previouslyBlocked = SnapshotBlockedTileIds();
                if (RejectTutorialAction(TutorialAction.ClearComplete, tile.TileId()))
                {
                    return;
                }

                if (_round.ClearComplete(tile.TileId()).Success)
                {
                    StartTimerForPlayerMove();
                    PresentSuccessfulClear(
                        "Clear",
                        _round.Scoring.Score - scoreBefore,
                        clearTarget,
                        RemovalTargets(clearTarget, tile.TileId()),
                        previouslyBlocked);
                    NoteInput("clear +" + (_round.Scoring.Score - scoreBefore));
                    RecordTutorialAction(TutorialAction.ClearComplete, tile.TileId());
                }
                return;
            }

            if (_selectedTile != null && _selectedTile != tileView)
            {
                var first = _selectedTile;
                var clearTarget = tileView.transform.position;
                var scoreBefore = _round.Scoring.Score;
                var previouslyBlocked = SnapshotBlockedTileIds();
                if (RejectTutorialAction(TutorialAction.Match, _selectedTile.TileId, tileView.TileId))
                {
                    return;
                }

                if (_round.Match(_selectedTile.TileId, tileView.TileId).Success)
                {
                    StartTimerForPlayerMove();
                    ClearSelection();
                    PresentSuccessfulClear(
                        "Match",
                        _round.Scoring.Score - scoreBefore,
                        clearTarget,
                        MatchRemovalTargets(first.TileId, clearTarget, tileView.TileId, tileView.transform.position),
                        previouslyBlocked);
                    NoteInput("tap match +" + (_round.Scoring.Score - scoreBefore));
                    RecordTutorialAction(TutorialAction.Match, first.TileId, tileView.TileId);
                    return;
                }
            }

            if (_round.IsBlocked(tileView.TileId))
            {
                tileView.AnimateInvalidReturn(0.18f, BlockedTileColor());
                PlayHaptic(SummitHapticKind.Warning);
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
                PlayHaptic(SummitHapticKind.Light);
                NoteInput("select " + tileView.TileId);
            }
        }

        private void StartRound()
        {
            if (TutorialFlow.ShouldOffer(_profile))
            {
                StartTutorialRound();
                return;
            }

            ShowPlaySheet();
        }

        private void StartTutorialRound()
        {
            LoadProfile();
            TickEconomy();
            var began = TutorialFlow.TryBegin(_profile, _economy, DateTime.UtcNow);
            if (!began.Allowed)
            {
                PlaySound("button_tap");
                return;
            }

            SaveProfile();
            _tutorialMode = true;
            _tutorialSession = began.Session;
            _dailyMode = false;
            HidePlaySheet();
            _level = began.Level;
            BeginRound(began.Round, _level, playIntroDeal: true, began.Start.Session);
            RefreshTutorialCoach();
        }

        private void StartCampaignLevel(int levelId)
        {
            if (TutorialFlow.ShouldOffer(_profile))
            {
                StartTutorialRound();
                return;
            }

            LoadCampaignProgress();
            TickEconomy();
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            var started = TryBeginRoundMode(RoundMode.Campaign, levelId, DateTime.UtcNow);
            if (!started.Allowed)
            {
                PlaySound("button_tap");
                return;
            }

            _dailyMode = false;
            _selectedCampaignLevelId = started.LevelId;
            HidePlaySheet();
            var lastSeed = GetCampaignLastSeed(started.LevelId);
            _level = SummitLevelCatalog.GetLevel(started.LevelId, lastSeed);
            SetCampaignLastSeed(started.LevelId, SeedAsInt(_level.Seed));
            BeginRound(GameRound.CreateStandard(_level.Seed), _level, playIntroDeal: true, started.Session);
        }

        private void OnDailyPuzzlePressed()
        {
            var now = DateTime.UtcNow;
            LoadProfile();
            if (DailyStatus.CanReview(_profile, now))
            {
                PlaySound("button_tap");
                ShowDailyStatusOverlay();
                return;
            }

            StartDailyPuzzle();
        }

        private void StartDailyPuzzle()
        {
            var now = DateTime.UtcNow;
            LoadProfile();
            TickEconomy();
            var started = TryBeginRoundMode(RoundMode.Daily, DailyPuzzleSchedule.LevelId, now);
            if (!started.Allowed)
            {
                PlaySound("button_tap");
                RefreshDailyPuzzleButton(now);
                return;
            }

            _dailyMode = true;
            _reviewingDailyStatus = false;
            HidePlaySheet();
            _level = DailyPuzzleSchedule.CreateLevel(now);
            BeginRound(GameRound.CreateStandard(_level.Seed), _level, playIntroDeal: true, started.Session);
        }

        private RoundStartResult TryBeginRoundMode(RoundMode mode, int levelId, DateTime utcNow)
        {
            LoadProfile();
            var started = RoundStart.TryBegin(_profile, _economy, mode, levelId, utcNow);
            if (started.Allowed)
            {
                SaveProfile();
            }

            return started;
        }

        private void RefreshDailyPuzzleButton(DateTime utcNow)
        {
            if (_dailyPuzzleButtonLabel == null)
            {
                return;
            }

            LoadProfile();
            SetLayeredText(_dailyPuzzleButtonLabel, DailyStatus.ButtonLabel(_profile, utcNow));
            FitHomeTileLabel(_dailyPuzzleButtonLabel);
        }

        private void StartRetryRound()
        {
            if (_dailyMode)
            {
                ReturnHome();
                return;
            }

            StartCampaignLevel(_selectedCampaignLevelId);
        }

        public void StartRoundForTests(GameRound round, LevelDefinition level)
        {
            _dailyMode = false;
            _tutorialMode = false;
            LoadProfile();
            BeginRound(
                round,
                level,
                playIntroDeal: false,
                new RoundSession(RoundMode.Test, _economy != null ? _economy.Config.Catalog : null));
        }

        private void BeginRound(
            GameRound round,
            LevelDefinition level,
            bool playIntroDeal,
            RoundSession session = null)
        {
            StopAllCoroutines();
            ResetTransientPresentation();
            _roundSettled = false;
            _roundSession = session ?? new RoundSession(
                CurrentRoundMode(),
                _economy != null ? _economy.Config.Catalog : null);
            _progressRoutine = null;
            _hudScoreRoutine = null;
            _progressImpactRoutine = null;
            _clearCelebrationRoutine = null;
            TeardownClearCelebration();
            _lastInputNote = "round begin";
            SetHomeVisible(false);
            SetEndConfirmVisible(false);
            SetResultsVisible(false);
            _level = level;
            _round = round;
            _remainingSeconds = _level.TimeLimitSeconds > 0 ? _level.TimeLimitSeconds : _round.Config.TimerLengthSeconds;
            SyncRoundTimer();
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
            RefreshAllViews(_dailyMode ? "DAILY PUZZLE" : PrototypeVisualMetrics.CampaignLevelLabel(_level.Id));
            RefreshTimerText();
            ResetTimerUrgencyVisual();
            PlaySound("game_setup");
            if (playIntroDeal)
            {
                StartCoroutine(PlayIntroDeal());
            }
        }

        private void HandlePointerInput()
        {
            if (TryHandleHomePointerInput())
            {
                return;
            }

            if (_clearCelebrationActive)
            {
                if (_clearCelebrationSkipArmed && TryGetPointerDown(out _))
                {
                    SkipClearCelebrationToResults();
                    NoteInput("skip clear celebration");
                }

                if (_pointerPressed && TryGetPointerUp(out _))
                {
                    CancelActivePointerGesture();
                }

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
                if (TryGetPointerDown(out var lockedDownWorld))
                {
                    _pointerPressed = true;
                    var lockedTarget = FindTopClickTargetAt(lockedDownWorld);
                    if (lockedTarget != null && IsPriorityHudButton(lockedTarget))
                    {
                        lockedTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + lockedTarget.name);
                        return;
                    }

                    NoteInput("visual lock");
                    return;
                }

                if (_pointerPressed && TryGetPointerUp(out _))
                {
                    CancelActivePointerGesture();
                }

                return;
            }

            if (TryGetPointerDown(out var downWorld))
            {
                if (_dragTile != null || _pressedTile != null)
                {
                    CancelActivePointerGesture();
                }

                _pointerPressed = true;
                _pressWorld = downWorld;
                _dragTile = null;
                var clickTarget = FindTopClickTargetAt(downWorld);
                if (gameplayBlocked)
                {
                    _pressedTile = null;
                    if (clickTarget != null)
                    {
                        clickTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + clickTarget.name);
                    }
                    else
                    {
                        NoteInput("blocked down");
                    }

                    return;
                }

                _pressedTile = FindTopPressableTileAt(downWorld);

                if (clickTarget != null && ShouldPreferHudClick(clickTarget, _pressedTile))
                {
                    if (_pressedTile != null)
                    {
                        ReconcileLiveTileToRules(_pressedTile);
                    }

                    _pressedTile = null;
                    clickTarget.InvokeClick();
                    PlaySound("button_tap");
                    NoteInput("click " + clickTarget.name);
                    return;
                }

                if (_pressedTile != null && CanPressTile(_pressedTile.TileId))
                {
                    _dragOffset = _pressedTile.transform.position - downWorld;
                    _pressedTile.AnimatePressDown();
                    NoteInput("press tile " + _pressedTile.TileId);
                    return;
                }

                _pressedTile = null;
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
                        _dragOffset += new Vector3(0f, PrototypeVisualMetrics.TilePickupLift, 0f);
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
                if (_dragTile.IsRemoving || _round?.GetTile(_dragTile.TileId)?.IsRemoved == true)
                {
                    _dragTile.ForceHideRemoved();
                }
                else
                {
                    _dragTile.ClearDragMagnetEffect(1f);
                    ReconcileLiveTileToRules(_dragTile);
                }
            }
            else if (_pressedTile != null)
            {
                if (_pressedTile.IsRemoving || _round?.GetTile(_pressedTile.TileId)?.IsRemoved == true)
                {
                    _pressedTile.ForceHideRemoved();
                }
                else
                {
                    ReconcileLiveTileToRules(_pressedTile);
                }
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
            _camera.allowMSAA = true;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SolivereTheme.FeltDeep;
            _camera.allowHDR = false;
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
            renderer.sprite = PrototypeSpriteFactory.CreateFeltSprite();
            renderer.sortingOrder = -100;
            SetSpriteWorldSize(
                renderer,
                PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect,
                PrototypeVisualMetrics.PortraitWorldHeight);
            _playFeltMotion = AttachFeltTableMotion(renderer, FeltTableMotion.Presence.Play);

            _dividerRenderer = CreateSprite("Score Progress Track", PrototypeSpriteFactory.CreateProgressTrackSprite(), _layout.DividerPosition, 5, 1f);
            SizeScoreProgressTrack();
            _progressFillRenderer = CreateSprite("Score Progress Fill", CreateProgressFillSprite(), _layout.DividerPosition + new Vector3(0f, 0f, -0.05f), 6, 1f);
            SetProgressBarImmediate(0f);
            CreatePerformanceHud();
        }

        private FeltTableMotion AttachFeltTableMotion(
            SpriteRenderer felt,
            FeltTableMotion.Presence presence,
            Sprite lampSprite = null,
            SpriteMaskInteraction maskInteraction = SpriteMaskInteraction.None)
        {
            if (felt == null)
            {
                return null;
            }

            var root = new GameObject(felt.name + " Motion");
            root.transform.SetParent(felt.transform.parent, false);
            root.transform.position = felt.transform.position;
            root.transform.localScale = Vector3.one;
            var motion = root.AddComponent<FeltTableMotion>();
            motion.Initialize(presence, felt.sortingOrder, lampSprite, maskInteraction);
            return motion;
        }

        private void CreateDebugZoneOverlays()
        {
            _debugZonesRoot = new GameObject("Debug Layout Zones").transform;
            _debugZonesRoot.SetParent(_uiRoot);
            CreateDebugZone("Debug HUD Zone", _layout.HudZone, new Color(1f, 0.9f, 0.1f, 0.10f));
            CreateDebugZone("Debug Pyramid Zone", _layout.PyramidZone, new Color(0.2f, 1f, 0.4f, 0.10f));
            CreateDebugZone("Debug Waste Fan Zone", _layout.WasteFanZone, new Color(1f, 0.4f, 0.2f, 0.10f));
            CreateDebugZone("Debug Controls Zone", _layout.ControlsZone, new Color(0.4f, 0.7f, 1f, 0.10f));
            CreateDebugZone("Debug Booster Tray Zone", _layout.BoosterTrayZone, new Color(1f, 0.85f, 0.2f, 0.10f));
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

            CreateInvisibleHitArea(
                "Performance HUD Toggle Hit Area",
                _layout.TimerPosition + new Vector3(0f, 0.78f, -1.2f),
                new Vector2(1.8f, 0.85f),
                RegisterPerformanceHudTap);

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

            _drawWellRenderer = CreateDrawHoldCabin("Draw Area", "Solivere/ui/gameplay/draw_area", _layout.DrawCabinPosition, 8);
            _holdRenderer = CreateDrawHoldCabin("Hold Area", "Solivere/ui/gameplay/hold_area", _layout.HoldCabinPosition, 8);
            _holdWellBaseScale = _holdRenderer.transform.localScale;
            _holdCabinBasePosition = _holdRenderer.transform.position;
            _holdGlowRenderer = CreateHoldGlow();
            _holdGlowBaseScale = _holdGlowRenderer.transform.localScale;
            SetHoldWellState(occupied: false, animateReceive: false);
            CreateDrawHoldLabel("Draw Label", "DRAW", _layout.DrawLabelPosition, 18);
            CreateDrawHoldLabel("Hold Label", "HOLD", _layout.HoldLabelPosition, 18);
            _drawRecycleArrowRenderer = CreateSprite("Draw Redraw Arrow", "Solivere/ui/undo_button", _drawPosition + new Vector3(0f, 0f, -0.08f), 12, PrototypeVisualMetrics.UndoButtonScale * 0.62f, 135f);
            _drawRecycleArrowBaseScale = _drawRecycleArrowRenderer.transform.localScale;
            _drawRecycleArrowRenderer.color = new Color(1f, 0.88f, 0.22f, 0.82f);
            _drawRecycleArrowRenderer.enabled = false;
            var stackWidth = PrototypeVisualMetrics.DrawHoldTileWidth(_layout.TileVisualWidth);
            _drawStackRenderer = CreateSprite(
                "Draw Stack",
                PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBackResource),
                new Vector3(_drawPosition.x, _drawPosition.y - 0.02f, -0.2f),
                15,
                1f);
            SetSpriteWorldSize(_drawStackRenderer, stackWidth, stackWidth * PrototypeVisualMetrics.TileAspect);
            _drawStackBaseScale = _drawStackRenderer.transform.localScale;

            var undoButton = CreateSummitTextButton(
                "Undo Button",
                "UNDO",
                _layout.UndoPosition,
                60,
                PrototypeVisualMetrics.UndoButtonSize);
            undoButton.AddComponent<PrototypeClickTarget>().Initialize(Undo, pressSquash: true);

            CreateInvisibleHitArea(
                "Draw Hit Area",
                _layout.DrawCabinPosition,
                new Vector2(_layout.DrawHoldCabinWidth, _layout.DrawHoldCabinHeight),
                Draw);

            CreateInvisibleHitArea(
                "Hold Hit Area",
                _layout.HoldCabinPosition,
                new Vector2(_layout.DrawHoldCabinWidth, _layout.DrawHoldCabinHeight),
                StoreSelectedInHold);

            CreatePlayBoosterTray();
        }

        private void CreatePlayBoosterTray()
        {
            _playBoosterRoot = new GameObject("Play Boosters").transform;
            _playBoosterRoot.SetParent(_uiRoot);
            var kinds = StoreHub.KitBoosterKinds;
            var positions = _layout.BoosterPositions;
            _playBoosterSlots = new PlayBoosterSlot[kinds.Length];
            var iconSize = PrototypeVisualMetrics.PlayBoosterIconSize;
            var wellCenter = positions != null && positions.Length > 0
                ? new Vector3(0f, positions[0].y, 0.04f)
                : new Vector3(0f, _layout.BoosterTrayZone.center.y, 0.04f);
            var well = new GameObject("Play Booster Well");
            well.transform.SetParent(_playBoosterRoot);
            well.transform.position = wellCenter;
            var wellRenderer = well.AddComponent<SpriteRenderer>();
            var wellSprite = PrototypeSpriteFactory.CreateMissionHeroSprite();
            wellRenderer.sprite = wellSprite;
            wellRenderer.sortingOrder = 46;
            var wellSize = PrototypeVisualMetrics.PlayBoosterWellSize;
            if (wellSprite != null && wellSprite.border.sqrMagnitude > 0f)
            {
                SetSlicedSpriteWorldSize(wellRenderer, wellSize);
            }
            else
            {
                SetSpriteWorldSize(wellRenderer, wellSize.x, wellSize.y);
            }
            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                var name = "Booster " + StoreKitBoosterSlotName(kind);
                var position = positions != null && i < positions.Length
                    ? positions[i]
                    : new Vector3((i - (kinds.Length - 1) * 0.5f) * (iconSize + 0.28f), _layout.BoosterTrayZone.center.y, 0f);
                var root = new GameObject(name);
                root.transform.SetParent(_playBoosterRoot);
                root.transform.position = position;

                var icon = new GameObject(name + " Icon");
                icon.transform.SetParent(root.transform, false);
                icon.transform.localPosition = new Vector3(0f, 0.04f, -0.02f);
                var iconRenderer = icon.AddComponent<SpriteRenderer>();
                iconRenderer.sprite = PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreKitBoosterOfferId(kind));
                iconRenderer.sortingOrder = 49;
                SetSpriteContainWorldSize(iconRenderer, iconSize, iconSize);

                var hit = root.AddComponent<BoxCollider2D>();
                hit.isTrigger = true;
                hit.size = new Vector2(iconSize * 1.08f, iconSize * 1.08f);
                var captured = kind;
                root.AddComponent<PrototypeClickTarget>().Initialize(
                    () => TryUseRoundBooster(captured),
                    pressSquash: true);

                _playBoosterSlots[i] = new PlayBoosterSlot
                {
                    Kind = kind,
                    Root = root,
                    Icon = iconRenderer,
                    Hit = hit
                };
            }

            RefreshPlayBoosterTray();
        }

        private void RefreshPlayBoosterTray()
        {
            if (_playBoosterSlots == null)
            {
                return;
            }

            for (var i = 0; i < _playBoosterSlots.Length; i++)
            {
                var slot = _playBoosterSlots[i];
                if (slot.Root == null)
                {
                    continue;
                }

                var usedThisPuzzle = _roundSession != null && _roundSession.TimesUsed(slot.Kind) > 0;
                var canUse = !_tutorialMode &&
                    _round != null &&
                    _roundSession != null &&
                    _economy != null &&
                    _roundSession.CanUse(slot.Kind, _economy, _round);
                var available = canUse && !usedThisPuzzle;
                var dim = available ? Color.white : new Color(1f, 1f, 1f, 0.38f);
                if (slot.Icon != null)
                {
                    slot.Icon.color = dim;
                }

                if (slot.Hit != null)
                {
                    slot.Hit.enabled = available;
                }
            }
        }

        private void CreateHud()
        {
            _scoreText = CreateLogoLettering(
                _uiRoot,
                "0",
                _layout.DividerPosition + new Vector3(0f, 0.005f, -0.14f),
                0.34f,
                90);
            _scoreText.gameObject.name = "Score Counter";
            _scoreCalmColor = Color.white;

            _timerHudRoot = new GameObject("Timer Hud").transform;
            _timerHudRoot.SetParent(_uiRoot);
            _timerHudRoot.position = _layout.TimerPosition;

            _levelText = CreateLogoLettering(
                _timerHudRoot,
                "Level 1",
                new Vector3(0f, PrototypeVisualMetrics.HudLevelLabelLocalY, -0.1f),
                PrototypeVisualMetrics.HudLevelLabelSize,
                82,
                SummitEnamelTone.Ivory);
            _levelText.gameObject.name = "Level Label";

            _timerText = CreateLogoLettering(
                _timerHudRoot,
                "4:00",
                new Vector3(0f, PrototypeVisualMetrics.HudTimerLabelLocalY, -0.1f),
                PrototypeVisualMetrics.HudTimerLabelSize,
                83,
                SummitEnamelTone.Gold,
                2.2f);
            _timerText.gameObject.name = "Timer";
            _timerCalmColor = Color.white;

            var endButton = CreateSummitTextButton(
                "End Button",
                "END",
                _layout.EndButtonPosition,
                80,
                PrototypeVisualMetrics.EndCabinSize,
                expandToFitLabel: false);
            endButton.AddComponent<PrototypeClickTarget>().Initialize(ShowEndConfirmation, pressSquash: true);
            _endButton = endButton;

            var settingsButton = CreateSummitTextButton(
                "Settings Button",
                "SETTINGS",
                _layout.SettingsButtonPosition,
                80,
                PrototypeVisualMetrics.SettingsButtonSize,
                expandToFitLabel: false);
            settingsButton.AddComponent<PrototypeClickTarget>().Initialize(ShowSettingsOverlay, pressSquash: true);
            _settingsButton = settingsButton;

            CreateHomeOverlay();
            CreatePlaySheetOverlay();
            CreateEndConfirmationOverlay();
            CreateResultsOverlay();
            CreateSettingsOverlay();
            CreateAccountDeleteOverlay();
            CreateDailyPayoutOverlay();
            CreateTutorialOverlay();
        }

        private void CreateHomeOverlay()
        {
            _homeRoot = new GameObject("Home Overlay").transform;
            _homeRoot.SetParent(_uiRoot);

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);

            var background = CreateSprite(
                "Home Background",
                PrototypeSpriteFactory.CreateFeltSprite(),
                Vector3.forward * 0.6f,
                290,
                1f);
            background.transform.SetParent(_homeRoot);
            SetSpriteWorldSize(background, worldWidth, worldHeight);
            _homeFeltMotion = AttachFeltTableMotion(background, FeltTableMotion.Presence.Home);

            _homeLivesRoot = CreateHomeHeaderWell(
                "Home Lives Counter",
                new Vector3(0f, headerY, -0.92f),
                "Home Lives Ribbon",
                "Home Lives Icon",
                PrototypeSpriteFactory.CreateLifeDiscSprite(),
                "Home Lives Label",
                "5",
                out _homeLivesRibbon,
                out _homeLivesIcon,
                out _homeLivesLabel);

            _homeCoinRoot = CreateHomeHeaderWell(
                "Home Coin Counter",
                new Vector3(0f, headerY, -0.92f),
                "Home Coin Ribbon",
                "Home Coin Icon",
                PrototypeSpriteFactory.CreateCoinDiscSprite(),
                "Home Coin Label",
                "1000",
                out _homeCoinRibbon,
                out _homeCoinIcon,
                out _homeCoinLabel);

            _homeOptionsButton = CreateHomeGearButton(new Vector3(0f, headerY, -0.92f), 360);
            PlaceHomeHeader();

            CreateHomePlayGrid(worldWidth, worldHeight, headerY);
            CreateHomeHubStub();
            CreateStoreOverlay();
            CreateMissionsHub();
            CreateProfileHub();
            CreateStatsHub();
            CreateHomeNavBar(worldWidth, worldHeight);
            CreateHomeHeaderDock(worldWidth, worldHeight);
            SelectHomeHubTab(HomeHubTab.Home);
            RefreshHomeLevelButton();
            RefreshDailyPuzzleButton(DateTime.UtcNow);
            SetHomeVisible(false);
        }

        private GameObject CreateHomeGearButton(Vector3 position, int sortingOrder)
        {
            var size = PrototypeVisualMetrics.HomeHeaderGearSize;
            var root = new GameObject("Home Options Button");
            root.transform.SetParent(_homeRoot);
            root.transform.position = position;
            root.transform.localScale = Vector3.one;

            var icon = new GameObject("Home Options Button Icon");
            icon.transform.SetParent(root.transform, false);
            var renderer = icon.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateGearButtonSprite();
            renderer.sortingOrder = sortingOrder;
            SetSpriteContainWorldSize(renderer, size, size);

            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(size, size);
            root.AddComponent<PrototypeClickTarget>().Initialize(ShowSettingsOverlay, pressSquash: true);
            return root;
        }

        private Transform CreateHomeHeaderWell(
            string rootName,
            Vector3 worldPosition,
            string ribbonName,
            string iconName,
            Sprite iconSprite,
            string labelName,
            string sampleText,
            out SpriteRenderer ribbon,
            out SpriteRenderer icon,
            out TextMeshPro label)
        {
            var root = new GameObject(rootName).transform;
            root.SetParent(_homeRoot);
            root.position = worldPosition;

            ribbon = CreateSprite(ribbonName, PrototypeSpriteFactory.CreateTanRibbonSprite(), Vector3.zero, 350, 1f);
            ribbon.drawMode = SpriteDrawMode.Simple;
            ribbon.maskInteraction = SpriteMaskInteraction.None;
            ribbon.transform.SetParent(root, false);

            icon = CreateSprite(iconName, iconSprite, Vector3.zero, 360, 1f);
            icon.transform.SetParent(root, false);

            label = CreateLogoLettering(
                root,
                sampleText,
                Vector3.zero,
                PrototypeVisualMetrics.HomeHeaderLabelSize,
                365,
                SummitEnamelTone.Ink);
            label.gameObject.name = labelName;
            var enamel = label.GetComponent<SummitEnamelText>() ?? label.GetComponentInParent<SummitEnamelText>();
            if (enamel != null)
            {
                enamel.SetUnderlayEnabled(false);
            }

            LayoutHomeHeaderWell(ribbon, icon, label);
            return root;
        }

        private void LayoutHomeHeaderWell(SpriteRenderer ribbon, SpriteRenderer icon, TextMeshPro label)
        {
            if (ribbon == null || icon == null || label == null)
            {
                return;
            }

            var iconSize = PrototypeVisualMetrics.HomeHeaderIconSize;
            var ribbonHeight = PrototypeVisualMetrics.HomeHeaderRibbonHeight;
            SetSpriteContainWorldSize(icon, iconSize, iconSize);
            icon.transform.localPosition = new Vector3(0f, 0f, -0.04f);

            var visualWidth = icon.bounds.size.x;
            var onRibbon = visualWidth * PrototypeVisualMetrics.HomeHeaderIconOnRibbon;
            var ribbonLeft = visualWidth * (0.5f - PrototypeVisualMetrics.HomeHeaderIconOnRibbon);
            var rightPad = PrototypeVisualMetrics.HomeHeaderRibbonRightPad;
            var textPad = PrototypeVisualMetrics.HomeHeaderRibbonTextPad;

            var maxTextWidth = 2.40f;
            FitCaption(label, maxTextWidth, ribbonHeight * 0.72f, PrototypeVisualMetrics.HomeHeaderLabelMinSize, PrototypeVisualMetrics.HomeHeaderLabelSize);
            var textWidth = HeaderLabelWorldWidth(label);
            var ribbonWidth = Mathf.Max(
                PrototypeVisualMetrics.HomeHeaderRibbonMinWidth,
                onRibbon + textPad + textWidth + rightPad);

            SetSpriteWorldSize(ribbon, ribbonWidth, ribbonHeight);
            ribbon.transform.localPosition = new Vector3(ribbonLeft + ribbonWidth * 0.5f, 0f, 0f);

            var wellLeft = Mathf.Max(visualWidth * 0.5f + textPad, ribbonLeft + onRibbon + textPad);
            var wellRight = ribbonLeft + ribbonWidth - rightPad;
            label.transform.localPosition = new Vector3((wellLeft + wellRight) * 0.5f, 0f, -0.06f);
            FitCaption(
                label,
                Mathf.Max(0.12f, wellRight - wellLeft),
                ribbonHeight * 0.72f,
                PrototypeVisualMetrics.HomeHeaderLabelMinSize,
                PrototypeVisualMetrics.HomeHeaderLabelSize);
        }

        private static float HeaderLabelWorldWidth(TextMeshPro face)
        {
            if (face == null)
            {
                return 0f;
            }

            face.ForceMeshUpdate();
            return Mathf.Abs(face.textBounds.size.x);
        }

        private void PlaceHomeHeader()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var headerY = PrototypeVisualMetrics.HomeHeaderCoinCenterY(_camera);
            var left = -worldWidth * 0.5f;
            var right = worldWidth * 0.5f;
            var side = PrototypeVisualMetrics.HomeHeaderSideInset;
            const float z = -0.92f;

            var hasLives = _homeLivesRoot != null && _homeLivesIcon != null && _homeLivesRibbon != null;
            var hasCoin = _homeCoinRoot != null && _homeCoinIcon != null && _homeCoinRibbon != null;
            var hasOptions = _homeOptionsButton != null;
            var optionsRenderer = hasOptions
                ? _homeOptionsButton.GetComponentInChildren<SpriteRenderer>(true)
                : null;

            if (hasLives)
            {
                _homeLivesRoot.position = new Vector3(0f, headerY, z);
            }

            if (hasCoin)
            {
                _homeCoinRoot.position = new Vector3(0f, headerY, z);
            }

            if (hasOptions)
            {
                _homeOptionsButton.transform.position = new Vector3(0f, headerY, z);
            }

            float livesMin = 0f;
            float livesMax = 0f;
            float coinMin = 0f;
            float coinMax = 0f;
            float optionsMin = 0f;
            float optionsMax = 0f;
            if (hasLives)
            {
                HeaderWellWorldXRange(_homeLivesIcon, _homeLivesRibbon, out livesMin, out livesMax);
            }

            if (hasCoin)
            {
                HeaderWellWorldXRange(_homeCoinIcon, _homeCoinRibbon, out coinMin, out coinMax);
            }

            if (optionsRenderer != null)
            {
                optionsMin = optionsRenderer.bounds.min.x;
                optionsMax = optionsRenderer.bounds.max.x;
            }

            var livesWidth = livesMax - livesMin;
            var coinWidth = coinMax - coinMin;
            var optionsWidth = optionsMax - optionsMin;
            var used = (hasLives ? livesWidth : 0f) + (hasCoin ? coinWidth : 0f) + (hasOptions ? optionsWidth : 0f);
            var slots = (hasLives ? 1 : 0) + (hasCoin ? 1 : 0) + (hasOptions ? 1 : 0);
            var gapCount = Mathf.Max(0, slots - 1);
            var remaining = right - side - (left + side) - used;
            var gap = gapCount > 0 ? remaining / gapCount : 0f;

            var cursor = left + side;
            if (hasLives)
            {
                _homeLivesRoot.position = new Vector3(cursor - livesMin, headerY, z);
                cursor += livesWidth + gap;
            }

            if (hasCoin)
            {
                _homeCoinRoot.position = new Vector3(cursor - coinMin, headerY, z);
                cursor += coinWidth + gap;
            }

            if (hasOptions)
            {
                _homeOptionsButton.transform.position = new Vector3(cursor - optionsMin, headerY, z);
            }
        }

        private static void HeaderWellWorldXRange(SpriteRenderer icon, SpriteRenderer ribbon, out float minX, out float maxX)
        {
            minX = Mathf.Min(icon.bounds.min.x, ribbon.bounds.min.x);
            maxX = Mathf.Max(icon.bounds.max.x, ribbon.bounds.max.x);
        }

        private static void HomePlayGridCell(int column, int row, float worldWidth, float worldHeight, float headerY, out Vector3 position, out Vector2 size)
        {
            var headerBottom = PrototypeVisualMetrics.HomeHeaderDockBottom(headerY);
            var navTop = -worldHeight * 0.5f + worldHeight * PrototypeVisualMetrics.HomeNavHeightFraction;
            var outerGap = PrototypeVisualMetrics.HomeGridHeaderGap;
            var innerGap = PrototypeVisualMetrics.HomeGridGap;
            var width = (worldWidth - PrototypeVisualMetrics.HomeGridPadX * 2f - innerGap) / 2f;
            var available = headerBottom - navTop;
            var height = Mathf.Min(
                (available - outerGap * 2f - innerGap * 2f) / 3f,
                width * PrototypeVisualMetrics.HomeGridMaxHeightToWidth);
            var blockHeight = height * 3f + innerGap * 2f;
            var top = headerBottom - (available - blockHeight) * 0.5f;
            var leftX = -worldWidth * 0.5f + PrototypeVisualMetrics.HomeGridPadX + width * 0.5f;
            var rightX = worldWidth * 0.5f - PrototypeVisualMetrics.HomeGridPadX - width * 0.5f;
            var rowY = top - height * 0.5f - row * (height + innerGap);
            position = new Vector3(column == 0 ? leftX : rightX, rowY, -0.92f);
            size = new Vector2(width, height);
        }

        private void CreateHomePlayGrid(float worldWidth, float worldHeight, float headerY)
        {
            HomePlayGridCell(0, 0, worldWidth, worldHeight, headerY, out var levelPos, out var cell);
            _homeLevelButton = CreateHomeGridButton(
                "Home Level Button",
                PrototypeVisualMetrics.CampaignLevelLabel(1),
                levelPos,
                cell,
                StartRound,
                PrototypeSpriteFactory.CreateShapeCompleteSprite("spade"),
                HomePlaqueIconIdle.LevelShape);
            _homeLevelButtonLabel = _homeLevelButton.GetComponentInChildren<TextMeshPro>(true);

            HomePlayGridCell(1, 0, worldWidth, worldHeight, headerY, out var storePos, out _);
            _homeStoreButton = CreateHomeGridButton(
                "Home Store Button",
                "Store",
                storePos,
                cell,
                ShowStoreHub,
                PrototypeSpriteFactory.CreateStoreIconSprite(),
                HomePlaqueIconIdle.Store);

            HomePlayGridCell(0, 1, worldWidth, worldHeight, headerY, out var dailyPos, out _);
            _dailyPuzzleButton = CreateHomeGridButton(
                "Home Daily Puzzle Button",
                DailyStatus.PlayLabel,
                dailyPos,
                cell,
                OnDailyPuzzlePressed,
                PrototypeSpriteFactory.CreateCalendarIconSprite(),
                HomePlaqueIconIdle.Calendar);
            _dailyPuzzleButtonLabel = _dailyPuzzleButton.GetComponentInChildren<TextMeshPro>(true);

            HomePlayGridCell(1, 1, worldWidth, worldHeight, headerY, out var missionsPos, out _);
            _homeMissionsButton = CreateHomeGridButton(
                "Home Missions Button",
                "Missions",
                missionsPos,
                cell,
                ShowMissionsHub,
                PrototypeSpriteFactory.CreateRocketIconSprite(),
                HomePlaqueIconIdle.Rocket);
            CreateHomeMissionsBadge();

            HomePlayGridCell(0, 2, worldWidth, worldHeight, headerY, out var spinPos, out _);
            _homeDailySpinButton = CreateHomeGridButton(
                "Home Daily Spin Button",
                "Daily Spin",
                spinPos,
                cell,
                () => ShowHomeFeatureStub("DAILY SPIN", "COMING LATER"),
                PrototypeSpriteFactory.CreateWheelIconSprite(),
                HomePlaqueIconIdle.Wheel);

            HomePlayGridCell(1, 2, worldWidth, worldHeight, headerY, out var leaderboardPos, out _);
            _homeLeaderboardButton = CreateHomeGridButton(
                "Home Leaderboard Button",
                "Leaderboard",
                leaderboardPos,
                cell,
                () => ShowHomeFeatureStub("LEADERBOARD", "COMING LATER"),
                PrototypeSpriteFactory.CreateTrophyIconSprite(),
                HomePlaqueIconIdle.Trophy);
        }

        private GameObject CreateHomeGridButton(
            string name,
            string label,
            Vector3 position,
            Vector2 size,
            System.Action onClick,
            Sprite icon = null,
            HomePlaqueIconIdle idle = HomePlaqueIconIdle.None)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_homeRoot);
            root.transform.position = position;
            root.transform.localScale = Vector3.one;

            var background = new GameObject(name + " Background");
            background.transform.SetParent(root.transform, false);
            background.transform.localPosition = Vector3.zero;
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = PrototypeSpriteFactory.CreateHomeTileSprite();
            backgroundRenderer.sortingOrder = 360;
            SetSpriteWorldSize(backgroundRenderer, size.x, size.y);

            if (icon != null)
            {
                AttachHomeGridIcon(root.transform, name + " Icon", icon, size, idle);
            }

            PrototypeVisualMetrics.HomePlaqueWellLocal(
                PrototypeVisualMetrics.HomePlaqueShelfMinMax,
                size,
                out var shelfCenter,
                out var shelfSize);
            var labelLocal = new Vector3(shelfCenter.x, shelfCenter.y, -0.02f);
            var face = CreateLogoLettering(
                root.transform,
                label,
                labelLocal,
                PrototypeVisualMetrics.HomeGridLabelSize,
                370,
                SummitEnamelTone.Ink);
            var enamel = face.GetComponent<SummitEnamelText>() ?? face.GetComponentInParent<SummitEnamelText>();
            if (enamel != null)
            {
                enamel.SetDropShadowEnabled(true);
                enamel.FitSingleLine(
                    shelfSize,
                    PrototypeVisualMetrics.HomeGridLabelMinSize * 10f,
                    PrototypeVisualMetrics.HomeGridLabelSize * 10f);
                enamel.PinVisualCenterTo(root.transform, labelLocal);
            }

            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            root.AddComponent<PrototypeClickTarget>().Initialize(
                () =>
                {
                    if (_homeFeltMotion != null)
                    {
                        _homeFeltMotion.PlayRipple(root.transform.position);
                    }

                    onClick();
                },
                pressSquash: true);
            return root;
        }

        private void AttachHomeGridIcon(Transform tile, string name, Sprite icon, Vector2 cell, HomePlaqueIconIdle idle)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(tile, false);
            PrototypeVisualMetrics.HomePlaqueWellLocal(
                PrototypeVisualMetrics.HomePlaquePadMinMax,
                cell,
                out var padCenter,
                out _);
            obj.transform.localPosition = new Vector3(padCenter.x, padCenter.y, -0.02f);

            var art = new GameObject("Art");
            art.transform.SetParent(obj.transform, false);
            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = icon;
            renderer.sortingOrder = 368;
            var contain = PrototypeVisualMetrics.HomeGridIconContainSize(cell, idle);
            SetSpriteContainWorldSize(renderer, contain, contain);
            PrototypeSpriteFactory.PinSpriteVisualCenter(art.transform, icon);

            if (idle != HomePlaqueIconIdle.None)
            {
                var cycle = idle == HomePlaqueIconIdle.LevelShape
                    ? PrototypeSpriteFactory.CreateShapeCompleteCycleSprites()
                    : null;
                obj.AddComponent<HomePlaqueIconMotion>().Initialize(idle, art.transform, cycle, contain);
            }
        }

        private static void FitHomeTileLabel(TextMeshPro face)
        {
            if (face == null)
            {
                return;
            }

            var enamel = face.GetComponent<SummitEnamelText>() ?? face.GetComponentInParent<SummitEnamelText>();
            if (enamel == null)
            {
                return;
            }

            enamel.FitSingleLine(
                face.rectTransform.sizeDelta,
                PrototypeVisualMetrics.HomeGridLabelMinSize * 10f,
                PrototypeVisualMetrics.HomeGridLabelSize * 10f);
        }

        private void FitHomeLevelButtonLabel()
        {
            if (_homeLevelButtonLabel == null || _homeLevelButton == null)
            {
                return;
            }

            var collider = _homeLevelButton.GetComponent<BoxCollider2D>();
            if (collider == null)
            {
                FitHomeTileLabel(_homeLevelButtonLabel);
                return;
            }

            var size = collider.size;
            PrototypeVisualMetrics.HomePlaqueWellLocal(
                PrototypeVisualMetrics.HomePlaqueShelfMinMax,
                size,
                out var shelfCenter,
                out var shelfSize);
            FitCaption(
                _homeLevelButtonLabel,
                shelfSize.x,
                shelfSize.y,
                PrototypeVisualMetrics.HomeGridLevelLabelMinSize,
                PrototypeVisualMetrics.HomeGridLabelSize);
            var enamel = _homeLevelButtonLabel.GetComponent<SummitEnamelText>() ??
                         _homeLevelButtonLabel.GetComponentInParent<SummitEnamelText>();
            enamel?.PinVisualCenterTo(_homeLevelButton.transform, new Vector3(shelfCenter.x, shelfCenter.y, -0.02f));
        }

        private static void FitCaption(TextMeshPro face, float width, float height, float minSize, float maxSize)
        {
            FitCaption(
                face,
                width,
                height,
                minSize,
                maxSize,
                TextWrappingModes.NoWrap,
                TextAlignmentOptions.Center);
        }

        private static void FitCaption(
            TextMeshPro face,
            float width,
            float height,
            float minSize,
            float maxSize,
            TextWrappingModes wrapping,
            TextAlignmentOptions alignment,
            TextOverflowModes overflow = TextOverflowModes.Truncate)
        {
            if (face == null)
            {
                return;
            }

            var enamel = face.GetComponent<SummitEnamelText>() ?? face.GetComponentInParent<SummitEnamelText>();
            if (enamel == null)
            {
                return;
            }

            var size = new Vector2(Mathf.Max(0.01f, width), Mathf.Max(0.01f, height));
            enamel.ApplyLayout(
                size,
                wrapping,
                overflow,
                alignment);
            enamel.FitAutoSize(size, minSize * 10f, maxSize * 10f);
        }

        private void ShowStoreHub()
        {
            HidePlaySheet();
            HideMissionsHub();
            HideProfileHub();
            HideStatsHub();
            SetHomePlayGridVisible(false);
            if (_homeHubStubRoot != null)
            {
                _homeHubStubRoot.gameObject.SetActive(false);
            }

            EnsureStoreOverlay();
            if (!_storeBuilt)
            {
                BuildStoreOffers();
                _storeBuilt = true;
            }
            else
            {
                RefreshStoreOfferButtons();
            }

            if (_storeRoot != null)
            {
                _storeRoot.gameObject.SetActive(true);
            }

            _storeVisible = true;
            if (_storeScroll != null)
            {
                _storeScroll.ResetToTop();
            }

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out _);
            ApplyStoreWellClip(top, bottom);
        }

        private void HideStoreHub()
        {
            _storeVisible = false;
            _storePressTarget = null;
            if (_storeScroll != null)
            {
                _storeScroll.End();
            }

            if (_storeRoot != null)
            {
                _storeRoot.gameObject.SetActive(false);
            }
        }

        private void ShowHomeFeatureStub(string title, string body)
        {
            HidePlaySheet();
            HideMissionsHub();
            HideStoreHub();
            HideProfileHub();
            HideStatsHub();
            SetHomePlayGridVisible(false);
            if (_homeHubStubRoot == null)
            {
                return;
            }

            _homeHubStubRoot.gameObject.SetActive(true);
            SetLayeredText(_homeHubStubTitle, title);
            SetLayeredText(_homeHubStubBody, body);
        }

        private void SetHomePlayGridVisible(bool visible)
        {
            if (_homeLevelButton != null)
            {
                _homeLevelButton.SetActive(visible);
            }

            if (_homeStoreButton != null)
            {
                _homeStoreButton.SetActive(visible);
            }

            if (_homeLeaderboardButton != null)
            {
                _homeLeaderboardButton.SetActive(visible);
            }

            if (_dailyPuzzleButton != null)
            {
                _dailyPuzzleButton.SetActive(visible);
            }

            if (_homeMissionsButton != null)
            {
                _homeMissionsButton.SetActive(visible);
            }

            if (_homeDailySpinButton != null)
            {
                _homeDailySpinButton.SetActive(visible);
            }
        }

        private void CreateHomeHubStub()
        {
            _homeHubStubRoot = new GameObject("Home Hub Stub").transform;
            _homeHubStubRoot.SetParent(_homeRoot);
            _homeHubStubRoot.position = new Vector3(0f, 0.35f, -0.92f);

            _homeHubStubTitle = CreateLogoLettering(
                _homeHubStubRoot,
                "STORE",
                new Vector3(0f, 0.85f, -0.02f),
                0.42f,
                365,
                SummitEnamelTone.Gold);
            _homeHubStubTitle.gameObject.name = "Home Hub Stub Title";

            _homeHubStubBody = CreateLogoLettering(
                _homeHubStubRoot,
                "COMING LATER",
                new Vector3(0f, -0.15f, -0.02f),
                0.20f,
                365,
                SummitEnamelTone.Cream);
            _homeHubStubBody.gameObject.name = "Home Hub Stub Body";
            _homeHubStubBody.textWrappingMode = TextWrappingModes.Normal;
            _homeHubStubBody.overflowMode = TextOverflowModes.Overflow;
            _homeHubStubBody.alignment = TextAlignmentOptions.Center;
            _homeHubStubBody.rectTransform.sizeDelta = new Vector2(7.2f, 1.8f);
            _homeHubStubRoot.gameObject.SetActive(false);
        }

        private void EnsureStoreOverlay()
        {
            if (_storeRoot != null)
            {
                return;
            }

            CreateStoreOverlay();
        }

        private void CreateStoreOverlay()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out _);

            _storeRoot = new GameObject("Store Overlay").transform;
            _storeRoot.SetParent(_homeRoot);
            _storeRoot.position = new Vector3(0f, 0f, -0.92f);

            var hit = new GameObject("Store Scroll Hit");
            hit.transform.SetParent(_storeRoot, false);
            hit.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0.04f);
            var hitRenderer = hit.AddComponent<SpriteRenderer>();
            hitRenderer.sprite = PrototypeSpriteFactory.CreateRoundedSprite(
                new Color(0f, 0f, 0f, 0f),
                new Color(0f, 0f, 0f, 0f),
                0f,
                32,
                64,
                16f);
            hitRenderer.sortingOrder = 310;
            SetSpriteWorldSize(hitRenderer, worldWidth, Mathf.Max(0.5f, top - bottom));
            var hitCollider = hit.AddComponent<BoxCollider2D>();
            hitCollider.isTrigger = true;
            hitCollider.size = new Vector2(worldWidth, Mathf.Max(0.5f, top - bottom));
            hit.AddComponent<PrototypeClickTarget>().Initialize(() => { });

            _storeContent = new GameObject("Store Content").transform;
            _storeContent.SetParent(_storeRoot, false);
            _storeContent.localPosition = Vector3.zero;

            var well = new GameObject("Store Well Mask");
            well.transform.SetParent(_storeRoot, false);
            well.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0.03f);
            var wellMask = well.AddComponent<SpriteMask>();
            wellMask.sprite = PrototypeSpriteFactory.CreateRoundedSprite(
                Color.white,
                Color.white,
                0f,
                32,
                32,
                32f,
                0f);
            wellMask.isCustomRangeActive = true;
            wellMask.backSortingOrder = 300;
            wellMask.frontSortingOrder = PrototypeVisualMetrics.StoreBuySortingOrder;
            var wellBounds = wellMask.sprite.bounds.size;
            var wellHeight = Mathf.Max(0.5f, top - bottom);
            well.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(wellBounds.x, 0.001f),
                wellHeight / Mathf.Max(wellBounds.y, 0.001f),
                1f);

            _storeScroll = _storeRoot.gameObject.AddComponent<StoreHubScroll>();
            _storeRoot.gameObject.SetActive(false);
        }

        private void CreateMissionsHub()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out var width);

            _missionsRoot = new GameObject("Missions Hub").transform;
            _missionsRoot.SetParent(_homeRoot);
            _missionsRoot.position = new Vector3(0f, 0f, -0.92f);

            _missionsContent = new GameObject("Missions Content").transform;
            _missionsContent.SetParent(_missionsRoot, false);
            _missionsContent.localPosition = Vector3.zero;

            var well = new GameObject("Missions Well Mask");
            well.transform.SetParent(_missionsRoot, false);
            well.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0.03f);
            var wellMask = well.AddComponent<SpriteMask>();
            wellMask.sprite = PrototypeSpriteFactory.CreateRoundedSprite(
                Color.white,
                Color.white,
                0f,
                32,
                32,
                32f,
                0f);
            wellMask.isCustomRangeActive = true;
            wellMask.backSortingOrder = 300;
            wellMask.frontSortingOrder = PrototypeVisualMetrics.StoreBuySortingOrder;
            var wellBounds = wellMask.sprite.bounds.size;
            var wellHeight = Mathf.Max(0.5f, top - bottom);
            well.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(wellBounds.x, 0.001f),
                wellHeight / Mathf.Max(wellBounds.y, 0.001f),
                1f);

            var y = top;
            y -= PrototypeVisualMetrics.MissionHeroHeight * 0.5f;
            CreateMissionHero(0f, y, width, PrototypeVisualMetrics.MissionHeroHeight);
            y -= PrototypeVisualMetrics.MissionHeroHeight * 0.5f + PrototypeVisualMetrics.MissionHeroGap;

            y -= PrototypeVisualMetrics.MissionRailHeight * 0.5f;
            CreateMissionRail(0f, y, width, PrototypeVisualMetrics.MissionRailHeight);
            y -= PrototypeVisualMetrics.MissionRailHeight * 0.5f + PrototypeVisualMetrics.MissionRailGap;

            var rowSprite = PrototypeSpriteFactory.CreateMissionRowSprite();
            var rowHeight = PrototypeVisualMetrics.MissionRowHeight;
            for (var i = 0; i < _missionWellRenderers.Length; i++)
            {
                y -= PrototypeVisualMetrics.MissionRowGap + rowHeight * 0.5f;
                CreateMissionRow(i, 0f, y, width, rowHeight, rowSprite);
                y -= rowHeight * 0.5f;
            }

            ApplyMissionsWellClip(top, bottom);
            SetMissionsVisible(false);
        }

        private void CreateMissionHero(float x, float y, float width, float height)
        {
            var root = new GameObject("Missions Hero");
            root.transform.SetParent(_missionsContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);

            var background = new GameObject("Missions Hero Background");
            background.transform.SetParent(root.transform, false);
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            var heroSprite = PrototypeSpriteFactory.CreateMissionHeroSprite();
            backgroundRenderer.sprite = heroSprite;
            backgroundRenderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder;
            if (heroSprite != null && heroSprite.border.sqrMagnitude > 0f)
            {
                SetSlicedSpriteWorldSize(backgroundRenderer, new Vector2(width, height));
            }
            else
            {
                SetSpriteWorldSize(backgroundRenderer, width, height);
            }

            var rocketSize = PrototypeVisualMetrics.MissionHeroRocketSize;
            var rocketX = -width * 0.5f + 0.28f + rocketSize * 0.5f;
            var rocket = new GameObject("Missions Hero Rocket");
            rocket.transform.SetParent(root.transform, false);
            rocket.transform.localPosition = new Vector3(rocketX, 0.04f, -0.03f);
            var rocketRenderer = rocket.AddComponent<SpriteRenderer>();
            rocketRenderer.sprite = PrototypeSpriteFactory.CreateRocketIconSprite();
            rocketRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteContainWorldSize(rocketRenderer, rocketSize, rocketSize);

            var copyX = rocketX + rocketSize * 0.5f + (width * 0.5f - rocketX - rocketSize * 0.5f) * 0.5f;
            var title = CreateLogoLettering(
                root.transform,
                "MISSIONS",
                new Vector3(copyX, 0.32f, -0.03f),
                PrototypeVisualMetrics.MissionTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            title.gameObject.name = "Missions Title";
            FitCaption(
                title,
                width * 0.58f,
                PrototypeVisualMetrics.MissionTitleHeight,
                PrototypeVisualMetrics.MissionTitleMinSize,
                PrototypeVisualMetrics.MissionTitleSize);

            var pillSize = PrototypeVisualMetrics.MissionTimerPillSize;
            var pill = new GameObject("Missions Timer Pill");
            pill.transform.SetParent(root.transform, false);
            pill.transform.localPosition = new Vector3(copyX, -0.42f, -0.03f);
            var pillRenderer = pill.AddComponent<SpriteRenderer>();
            pillRenderer.sprite = PrototypeSpriteFactory.CreateChromePillSprite();
            pillRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSlicedSpriteWorldSize(pillRenderer, pillSize);

            _missionsTimerText = CreateLogoLettering(
                root.transform,
                "ENDS IN 00:00:00",
                new Vector3(copyX, -0.42f, -0.04f),
                PrototypeVisualMetrics.MissionTimerSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            _missionsTimerText.gameObject.name = "Missions Timer";
            FitCaption(
                _missionsTimerText,
                pillSize.x * 0.88f,
                PrototypeVisualMetrics.MissionTimerHeight,
                0.14f,
                PrototypeVisualMetrics.MissionTimerSize);
        }

        private void CreateMissionRail(float x, float y, float width, float height)
        {
            var root = new GameObject("Missions Rail");
            root.transform.SetParent(_missionsContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);

            var background = new GameObject("Missions Rail Background");
            background.transform.SetParent(root.transform, false);
            background.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            var railSprite = PrototypeSpriteFactory.CreateMissionHeroSprite();
            backgroundRenderer.sprite = railSprite;
            backgroundRenderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder;
            var trackWidth = width * 0.92f;
            if (railSprite != null && railSprite.border.sqrMagnitude > 0f)
            {
                SetSlicedSpriteWorldSize(backgroundRenderer, new Vector2(trackWidth, height * 0.42f));
            }
            else
            {
                SetSpriteWorldSize(backgroundRenderer, trackWidth, height * 0.42f);
            }

            var fill = new GameObject("Missions Rail Fill");
            fill.transform.SetParent(root.transform, false);
            var fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = PrototypeSpriteFactory.CreateMissionProgressFillSprite();
            fillRenderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder + 1;
            _missionsRailFillRenderer = fillRenderer;

            var nodeSprite = PrototypeSpriteFactory.CreateMissionNodeSprite();
            var nodeSize = PrototypeVisualMetrics.MissionNodeSize;
            var span = width - nodeSize - 0.36f;
            for (var i = 0; i < _missionStageNodes.Length; i++)
            {
                var nx = -span * 0.5f + span * (i / (float)(_missionStageNodes.Length - 1));
                CreateMissionStage(root.transform, i, nx, 0.22f, nodeSize, nodeSprite);
            }
        }

        private void CreateMissionStage(Transform parent, int index, float x, float y, float nodeSize, Sprite nodeSprite)
        {
            var root = new GameObject("Missions Stage " + index);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, y, -0.03f);
            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(nodeSize + 0.12f, nodeSize + 0.62f);
            var captured = index;
            root.AddComponent<PrototypeClickTarget>().Initialize(() => SelectMission(captured), pressSquash: true);

            var node = new GameObject("Missions Stage " + index + " Node");
            node.transform.SetParent(root.transform, false);
            var nodeRenderer = node.AddComponent<SpriteRenderer>();
            nodeRenderer.sprite = nodeSprite;
            nodeRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteWorldSize(nodeRenderer, nodeSize, nodeSize);
            _missionStageNodes[index] = nodeRenderer;

            var iconBox = PrototypeVisualMetrics.MissionStageIconSize;
            var reward = new GameObject("Missions Stage " + index + " Reward");
            reward.transform.SetParent(root.transform, false);
            reward.transform.localPosition = new Vector3(0f, 0.04f, -0.02f);
            var rewardRenderer = reward.AddComponent<SpriteRenderer>();
            rewardRenderer.sprite = PrototypeSpriteFactory.CreateCoinDiscSprite();
            rewardRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder + 2;
            SetSpriteContainWorldSize(rewardRenderer, iconBox, iconBox);
            _missionStageRewardIcons[index] = rewardRenderer;

            var amount = CreateLogoLettering(
                root.transform,
                "0",
                new Vector3(0f, -nodeSize * 0.5f - 0.18f, -0.03f),
                PrototypeVisualMetrics.MissionStageLabelSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            amount.gameObject.name = "Missions Stage " + index + " Amount";
            FitCaption(
                amount,
                nodeSize + 0.28f,
                PrototypeVisualMetrics.MissionStageLabelHeight,
                0.14f,
                PrototypeVisualMetrics.MissionStageLabelSize);
            _missionStageRewardTexts[index] = amount;
        }

        private void CreateMissionRow(int index, float x, float y, float width, float height, Sprite rowSprite)
        {
            var name = "Missions Row " + index;
            var root = new GameObject(name);
            root.transform.SetParent(_missionsContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);

            var background = new GameObject(name + " Background");
            background.transform.SetParent(root.transform, false);
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = rowSprite;
            backgroundRenderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder;
            if (rowSprite != null && rowSprite.border.sqrMagnitude > 0f)
            {
                SetSlicedSpriteWorldSize(backgroundRenderer, new Vector2(width, height));
            }
            else
            {
                SetSpriteWorldSize(backgroundRenderer, width, height);
            }
            _missionWellRenderers[index] = backgroundRenderer;

            MissionRowLayout(
                width,
                height,
                out var pipX,
                out var pipSize,
                out var textX,
                out var textWidth,
                out var barY,
                out var barWidth,
                out var rewardX,
                out var rewardBox,
                out var buyX);

            var pip = new GameObject("Missions Pip " + index);
            pip.transform.SetParent(root.transform, false);
            pip.transform.localPosition = new Vector3(pipX, 0f, -0.02f);
            var pipRenderer = pip.AddComponent<SpriteRenderer>();
            pipRenderer.sprite = PrototypeSpriteFactory.CreateMissionNodeSprite();
            pipRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteWorldSize(pipRenderer, pipSize, pipSize);
            _missionRowPips[index] = pipRenderer;

            var pipLabel = CreateLogoLettering(
                root.transform,
                (index + 1).ToString(),
                new Vector3(pipX, 0f, -0.03f),
                0.20f,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            pipLabel.gameObject.name = "Missions Pip Label " + index;
            FitCaption(pipLabel, pipSize * 0.72f, pipSize * 0.72f, 0.12f, 0.20f);

            var reward = new GameObject("Missions Reward " + index);
            reward.transform.SetParent(root.transform, false);
            reward.transform.localPosition = new Vector3(rewardX, 0.18f, -0.02f);
            var rewardRenderer = reward.AddComponent<SpriteRenderer>();
            rewardRenderer.sprite = PrototypeSpriteFactory.CreateCoinDiscSprite();
            rewardRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteContainWorldSize(rewardRenderer, rewardBox, rewardBox);
            _missionRewardIcons[index] = rewardRenderer;

            var objective = CreateLogoLettering(
                root.transform,
                "MISSION",
                new Vector3(textX, height * 0.22f, -0.03f),
                PrototypeVisualMetrics.StoreTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            objective.gameObject.name = "Missions Objective " + index;
            FitCaption(
                objective,
                textWidth,
                PrototypeVisualMetrics.StoreTitleLineHeight,
                PrototypeVisualMetrics.StoreTitleSize * 0.72f,
                PrototypeVisualMetrics.StoreTitleSize);
            _missionObjectiveTexts[index] = objective;

            var track = new GameObject("Missions Progress Track " + index);
            track.transform.SetParent(root.transform, false);
            track.transform.localPosition = new Vector3(textX, barY, -0.02f);
            var trackRenderer = track.AddComponent<SpriteRenderer>();
            trackRenderer.sprite = PrototypeSpriteFactory.CreateProgressTrackSprite();
            trackRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSlicedSpriteWorldSize(
                trackRenderer,
                new Vector2(barWidth, PrototypeVisualMetrics.MissionProgressBarHeight));
            _missionProgressTracks[index] = trackRenderer;

            var fill = new GameObject("Missions Progress Fill " + index);
            fill.transform.SetParent(root.transform, false);
            var fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = PrototypeSpriteFactory.CreateMissionProgressFillSprite();
            fillRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder + 1;
            _missionProgressFills[index] = fillRenderer;

            var progress = CreateLogoLettering(
                root.transform,
                "0 / 1",
                new Vector3(textX, barY, -0.04f),
                PrototypeVisualMetrics.StoreSubtitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ivory);
            progress.gameObject.name = "Missions Progress " + index;
            FitCaption(
                progress,
                textWidth,
                PrototypeVisualMetrics.StoreSubtitleLineHeight,
                PrototypeVisualMetrics.StoreSubtitleSize * 0.72f,
                PrototypeVisualMetrics.StoreSubtitleSize);
            _missionProgressTexts[index] = progress;

            var claim = CreateSummitTextButton(
                "Missions Claim " + index,
                "CLAIM",
                root.transform.TransformPoint(new Vector3(buyX, -0.18f, -0.04f)),
                PrototypeVisualMetrics.StoreBuySortingOrder,
                PrototypeVisualMetrics.MissionClaimSize,
                PrototypeVisualMetrics.StoreBuyLabelSize,
                expandToFitLabel: false);
            claim.transform.SetParent(root.transform, true);
            var captured = index;
            claim.AddComponent<PrototypeClickTarget>().Initialize(() => ClaimMissionTier(captured), pressSquash: true);
            _missionClaimButtons[index] = claim;
        }

        private static void MissionRowLayout(
            float width,
            float height,
            out float pipX,
            out float pipSize,
            out float textX,
            out float textWidth,
            out float barY,
            out float barWidth,
            out float rewardX,
            out float rewardBox,
            out float buyX)
        {
            var pad = PrototypeVisualMetrics.StoreCardPad;
            var gap = PrototypeVisualMetrics.StoreCardInnerGap + 0.04f;
            var pill = PrototypeVisualMetrics.MissionClaimSize;
            pipSize = PrototypeVisualMetrics.MissionPipSize;
            pipX = -width * 0.5f + pad + pipSize * 0.5f;
            buyX = width * 0.5f - pad - pill.x * 0.5f;
            rewardBox = PrototypeVisualMetrics.MissionRowRewardSize;
            rewardX = buyX - pill.x * 0.5f - gap - rewardBox * 0.5f;
            var textLeft = pipX + pipSize * 0.5f + gap;
            var textRight = rewardX - rewardBox * 0.5f - gap;
            textWidth = Mathf.Max(0.8f, textRight - textLeft);
            textX = textLeft + textWidth * 0.5f;
            barWidth = textWidth;
            barY = -height * 0.20f;
        }

        private void ApplyMissionsWellClip(float top, float bottom)
        {
            SummitEnamelText.SetWorldYClip(bottom, top);
            if (_missionsContent == null)
            {
                return;
            }

            var sprites = _missionsContent.GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                sprites[i].maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }

            var enamel = _missionsContent.GetComponentsInChildren<SummitEnamelText>(true);
            for (var i = 0; i < enamel.Length; i++)
            {
                enamel[i].EnableWorldYClip();
            }
        }

        private void CreateProfileHub()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out var width);

            _profileRoot = new GameObject("Profile Hub").transform;
            _profileRoot.SetParent(_homeRoot);
            _profileRoot.position = new Vector3(0f, 0f, -0.92f);

            _profileContent = new GameObject("Profile Content").transform;
            _profileContent.SetParent(_profileRoot, false);
            _profileContent.localPosition = Vector3.zero;

            var well = new GameObject("Profile Well Mask");
            well.transform.SetParent(_profileRoot, false);
            well.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0.03f);
            var wellMask = well.AddComponent<SpriteMask>();
            wellMask.sprite = PrototypeSpriteFactory.CreateRoundedSprite(
                Color.white,
                Color.white,
                0f,
                32,
                32,
                32f,
                0f);
            wellMask.isCustomRangeActive = true;
            wellMask.backSortingOrder = 300;
            wellMask.frontSortingOrder = PrototypeVisualMetrics.StoreBuySortingOrder;
            var wellBounds = wellMask.sprite.bounds.size;
            var wellHeight = Mathf.Max(0.5f, top - bottom);
            well.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(wellBounds.x, 0.001f),
                wellHeight / Mathf.Max(wellBounds.y, 0.001f),
                1f);

            var rowSprite = PrototypeSpriteFactory.CreateMissionRowSprite();
            var y = top;
            y -= PrototypeVisualMetrics.ProfileTitleHeight * 0.5f;
            var title = CreateLogoLettering(
                _profileContent,
                "PROFILE",
                new Vector3(0f, y, -0.02f),
                PrototypeVisualMetrics.ProfileTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            title.gameObject.name = "Profile Title";
            FitCaption(
                title,
                width,
                PrototypeVisualMetrics.ProfileTitleHeight,
                0.22f,
                PrototypeVisualMetrics.ProfileTitleSize);
            y -= PrototypeVisualMetrics.ProfileTitleHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileCardHeight * 0.5f;
            CreateProfilePlayerCard(0f, y, width, PrototypeVisualMetrics.ProfileCardHeight, rowSprite);
            y -= PrototypeVisualMetrics.ProfileCardHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileChipHeight * 0.5f;
            var chipWidth = (width - PrototypeVisualMetrics.ProfileRowGap) * 0.5f;
            var chipX = (chipWidth + PrototypeVisualMetrics.ProfileRowGap) * 0.5f;
            _profileLevelChipText = CreateProfileChip(
                "Profile Level Chip",
                -chipX,
                y,
                chipWidth,
                PrototypeVisualMetrics.ProfileChipHeight,
                rowSprite,
                "LEVEL 1");
            _profileStreakChipText = CreateProfileChip(
                "Profile Streak Chip",
                chipX,
                y,
                chipWidth,
                PrototypeVisualMetrics.ProfileChipHeight,
                rowSprite,
                "STREAK 0");
            y -= PrototypeVisualMetrics.ProfileChipHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f;
            _profileMusicValue = CreateProfileSettingRow(
                "Profile Music Setting",
                "MUSIC",
                0f,
                y,
                width,
                PrototypeVisualMetrics.ProfileRowHeight,
                rowSprite,
                ToggleMusic);
            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f;
            _profileSoundValue = CreateProfileSettingRow(
                "Profile Sound Setting",
                "SOUND FX",
                0f,
                y,
                width,
                PrototypeVisualMetrics.ProfileRowHeight,
                rowSprite,
                ToggleSound);
            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f;
            _profileVibrationsValue = CreateProfileSettingRow(
                "Profile Vibrations Setting",
                "VIBRATIONS",
                0f,
                y,
                width,
                PrototypeVisualMetrics.ProfileRowHeight,
                rowSprite,
                ToggleVibrations);
            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f;
            CreateProfileAccountRow(0f, y, width);
            y -= PrototypeVisualMetrics.ProfileRowHeight * 0.5f + PrototypeVisualMetrics.ProfileRowGap;

            y -= 0.22f;
            var footer = CreateLogoLettering(
                _profileContent,
                "HELP  ·  PRIVACY  ·  TERMS",
                new Vector3(0f, y, -0.02f),
                0.16f,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            footer.gameObject.name = "Profile Footer";
            FitCaption(footer, width, 0.32f, 0.12f, 0.16f);

            ApplyProfileWellClip(top, bottom);
            SetProfileVisible(false);
        }

        private void CreateProfilePlayerCard(float x, float y, float width, float height, Sprite rowSprite)
        {
            var root = new GameObject("Profile Card");
            root.transform.SetParent(_profileContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);
            PlaceProfileRowBackground(root.transform, rowSprite, width, height);

            var avatarSize = PrototypeVisualMetrics.ProfileAvatarSize;
            var avatarX = -width * 0.5f + PrototypeVisualMetrics.StoreCardPad + avatarSize * 0.5f;
            var avatar = new GameObject("Profile Avatar");
            avatar.transform.SetParent(root.transform, false);
            avatar.transform.localPosition = new Vector3(avatarX, 0.08f, -0.02f);
            var avatarRenderer = avatar.AddComponent<SpriteRenderer>();
            avatarRenderer.sprite = PrototypeSpriteFactory.CreateMissionNodeSprite();
            avatarRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteWorldSize(avatarRenderer, avatarSize, avatarSize);

            _profileMonogramText = CreateLogoLettering(
                root.transform,
                "P",
                new Vector3(avatarX, 0.08f, -0.03f),
                0.36f,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            _profileMonogramText.gameObject.name = "Profile Monogram";
            FitCaption(_profileMonogramText, avatarSize * 0.62f, avatarSize * 0.62f, 0.18f, 0.36f);

            var textX = avatarX + avatarSize * 0.5f + 0.22f + (width * 0.5f - PrototypeVisualMetrics.StoreCardPad - (avatarX + avatarSize * 0.5f + 0.22f)) * 0.5f;
            var textWidth = Mathf.Max(1.2f, width * 0.5f - avatarX - 0.16f);
            _profileNameText = CreateLogoLettering(
                root.transform,
                "PLAYER",
                new Vector3(textX, 0.42f, -0.03f),
                PrototypeVisualMetrics.StoreTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            _profileNameText.gameObject.name = "Profile Name";
            FitCaption(_profileNameText, textWidth, 0.36f, 0.16f, 0.28f);

            _profileAccountText = CreateLogoLettering(
                root.transform,
                "GUEST",
                new Vector3(textX, 0.02f, -0.03f),
                PrototypeVisualMetrics.StoreSubtitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            _profileAccountText.gameObject.name = "Profile Account";
            FitCaption(_profileAccountText, textWidth, 0.28f, 0.14f, PrototypeVisualMetrics.StoreSubtitleSize);

            _profileJoinedText = CreateLogoLettering(
                root.transform,
                "",
                new Vector3(textX, -0.38f, -0.03f),
                PrototypeVisualMetrics.StoreSubtitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            _profileJoinedText.gameObject.name = "Profile Joined";
            FitCaption(_profileJoinedText, textWidth, 0.28f, 0.12f, PrototypeVisualMetrics.StoreSubtitleSize);

            _accountStatusText = CreateLogoLettering(
                root.transform,
                "",
                new Vector3(0f, -height * 0.5f + 0.18f, -0.03f),
                0.14f,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            _accountStatusText.gameObject.name = "Profile Status";
            FitCaption(_accountStatusText, width * 0.88f, 0.22f, 0.10f, 0.14f);
        }

        private TextMeshPro CreateProfileChip(
            string name,
            float x,
            float y,
            float width,
            float height,
            Sprite rowSprite,
            string label)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_profileContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);
            PlaceProfileRowBackground(root.transform, rowSprite, width, height);
            var text = CreateLogoLettering(
                root.transform,
                label,
                new Vector3(0f, 0f, -0.03f),
                PrototypeVisualMetrics.StoreTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            text.gameObject.name = name + " Label";
            FitCaption(text, width * 0.82f, height * 0.46f, 0.14f, PrototypeVisualMetrics.StoreTitleSize);
            return text;
        }

        private TextMeshPro CreateProfileSettingRow(
            string name,
            string label,
            float x,
            float y,
            float width,
            float height,
            Sprite rowSprite,
            System.Action onClick)
        {
            var root = new GameObject(name + " Row");
            root.transform.SetParent(_profileContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);
            PlaceProfileRowBackground(root.transform, rowSprite, width, height);

            var labelText = CreateLogoLettering(
                root.transform,
                label,
                new Vector3(-width * 0.22f, 0f, -0.03f),
                PrototypeVisualMetrics.StoreTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            labelText.gameObject.name = name + " Label";
            FitCaption(labelText, width * 0.42f, height * 0.48f, 0.14f, PrototypeVisualMetrics.StoreTitleSize);

            var toggle = CreateSummitTextButton(
                name,
                "ON",
                root.transform.TransformPoint(new Vector3(width * 0.5f - PrototypeVisualMetrics.StoreCardPad - PrototypeVisualMetrics.ProfileToggleSize.x * 0.5f, 0f, -0.04f)),
                PrototypeVisualMetrics.StoreBuySortingOrder,
                PrototypeVisualMetrics.ProfileToggleSize,
                PrototypeVisualMetrics.StoreBuyLabelSize,
                expandToFitLabel: false);
            toggle.transform.SetParent(root.transform, true);
            toggle.AddComponent<PrototypeClickTarget>().Initialize(onClick, pressSquash: true);
            return toggle.GetComponentInChildren<TextMeshPro>(true);
        }

        private void CreateProfileAccountRow(float x, float y, float width)
        {
            var root = new GameObject("Profile Account Row");
            root.transform.SetParent(_profileContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);

            var pill = PrototypeVisualMetrics.ProfileToggleSize;
            var leftX = -width * 0.5f + PrototypeVisualMetrics.StoreCardPad + pill.x * 0.5f;
            var rightX = width * 0.5f - PrototypeVisualMetrics.StoreCardPad - pill.x * 0.5f;
            _profileAppleButton = CreateProfileActionButton("Profile Apple Button", "APPLE", root, leftX, pill);
            _profileAppleButton.GetComponent<PrototypeClickTarget>().Initialize(OnAppleSignInPressed, pressSquash: true);
            _profileGoogleButton = CreateProfileActionButton("Profile Google Button", "GOOGLE", root, rightX, pill);
            _profileGoogleButton.GetComponent<PrototypeClickTarget>().Initialize(OnGoogleSignInPressed, pressSquash: true);
            _profileSignOutButton = CreateProfileActionButton("Profile Sign Out Button", "SIGN OUT", root, leftX, pill);
            _profileSignOutButton.GetComponent<PrototypeClickTarget>().Initialize(SignOutLinkedAccount, pressSquash: true);
            _profileDeleteButton = CreateProfileActionButton("Profile Delete Button", "DELETE", root, rightX, pill);
            _profileDeleteButton.GetComponent<PrototypeClickTarget>().Initialize(ShowAccountDeleteOverlay, pressSquash: true);
        }

        private GameObject CreateProfileActionButton(string name, string label, GameObject parent, float localX, Vector2 size)
        {
            var button = CreateSummitTextButton(
                name,
                label,
                parent.transform.TransformPoint(new Vector3(localX, 0f, -0.04f)),
                PrototypeVisualMetrics.StoreBuySortingOrder,
                size,
                PrototypeVisualMetrics.StoreBuyLabelSize,
                expandToFitLabel: false);
            button.transform.SetParent(parent.transform, true);
            button.AddComponent<PrototypeClickTarget>();
            return button;
        }

        private void PlaceProfileRowBackground(Transform parent, Sprite rowSprite, float width, float height)
        {
            var background = new GameObject(parent.name + " Background");
            background.transform.SetParent(parent, false);
            var renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = rowSprite;
            renderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder;
            if (rowSprite != null && rowSprite.border.sqrMagnitude > 0f)
            {
                SetSlicedSpriteWorldSize(renderer, new Vector2(width, height));
            }
            else
            {
                SetSpriteWorldSize(renderer, width, height);
            }
        }

        private void ApplyProfileWellClip(float top, float bottom)
        {
            SummitEnamelText.SetWorldYClip(bottom, top);
            if (_profileContent == null)
            {
                return;
            }

            var sprites = _profileContent.GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                sprites[i].maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }

            var enamel = _profileContent.GetComponentsInChildren<SummitEnamelText>(true);
            for (var i = 0; i < enamel.Length; i++)
            {
                enamel[i].EnableWorldYClip();
            }
        }

        private void ShowProfileHub()
        {
            HidePlaySheet();
            HideStoreHub();
            HideMissionsHub();
            HideStatsHub();
            SetDailyPayoutVisible(false);
            SetHomePlayGridVisible(false);
            if (_homeHubStubRoot != null)
            {
                _homeHubStubRoot.gameObject.SetActive(false);
            }

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out _);
            LoadSettings();
            RefreshProfileHub();
            ApplyProfileWellClip(top, bottom);
            SetProfileVisible(true);
        }

        private void HideProfileHub()
        {
            SetProfileVisible(false);
        }

        private void SetProfileVisible(bool visible)
        {
            _profileVisible = visible;
            if (_profileRoot != null)
            {
                _profileRoot.gameObject.SetActive(visible);
            }
        }

        private void RefreshProfileHub()
        {
            if (_profileRoot == null)
            {
                return;
            }

            LoadProfile();
            var hub = ProfileHub.Snapshot(_profile, DateTime.UtcNow);
            if (_profileNameText != null)
            {
                SetLayeredText(_profileNameText, hub.DisplayName.ToUpperInvariant());
            }

            if (_profileMonogramText != null)
            {
                SetLayeredText(_profileMonogramText, ProfileHub.FormatMonogram(hub.DisplayName));
            }

            if (_profileAccountText != null)
            {
                SetLayeredText(_profileAccountText, hub.AccountLabel);
            }

            if (_profileJoinedText != null)
            {
                var joined = string.IsNullOrEmpty(hub.JoinedMonthLabel) ? "" : "JOINED " + hub.JoinedMonthLabel.ToUpperInvariant();
                SetLayeredText(_profileJoinedText, joined);
            }

            if (_profileLevelChipText != null)
            {
                SetLayeredText(_profileLevelChipText, ProfileHub.FormatLevelChip(hub.CampaignLevel));
            }

            if (_profileStreakChipText != null)
            {
                SetLayeredText(_profileStreakChipText, ProfileHub.FormatStreakChip(hub.DailyStreak));
            }

            if (_profileMusicValue != null)
            {
                SetLayeredText(_profileMusicValue, hub.Music ? "ON" : "OFF");
            }

            if (_profileSoundValue != null)
            {
                SetLayeredText(_profileSoundValue, hub.Sound ? "ON" : "OFF");
            }

            if (_profileVibrationsValue != null)
            {
                SetLayeredText(_profileVibrationsValue, hub.Vibrations ? "ON" : "OFF");
            }

            if (_profileAppleButton != null)
            {
                _profileAppleButton.SetActive(hub.ShowAppleSignIn);
            }

            if (_profileGoogleButton != null)
            {
                _profileGoogleButton.SetActive(hub.ShowGoogleSignIn);
            }

            if (_profileSignOutButton != null)
            {
                _profileSignOutButton.SetActive(hub.CanSignOut);
            }

            if (_profileDeleteButton != null)
            {
                _profileDeleteButton.SetActive(hub.CanDeleteAccount);
            }
        }

        private void CreateStatsHub()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out var width);

            _statsRoot = new GameObject("Stats Hub").transform;
            _statsRoot.SetParent(_homeRoot);
            _statsRoot.position = new Vector3(0f, 0f, -0.92f);

            _statsContent = new GameObject("Stats Content").transform;
            _statsContent.SetParent(_statsRoot, false);
            _statsContent.localPosition = Vector3.zero;

            var well = new GameObject("Stats Well Mask");
            well.transform.SetParent(_statsRoot, false);
            well.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0.03f);
            var wellMask = well.AddComponent<SpriteMask>();
            wellMask.sprite = PrototypeSpriteFactory.CreateRoundedSprite(
                Color.white,
                Color.white,
                0f,
                32,
                32,
                32f,
                0f);
            wellMask.isCustomRangeActive = true;
            wellMask.backSortingOrder = 300;
            wellMask.frontSortingOrder = PrototypeVisualMetrics.StoreBuySortingOrder;
            var wellBounds = wellMask.sprite.bounds.size;
            var wellHeight = Mathf.Max(0.5f, top - bottom);
            well.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(wellBounds.x, 0.001f),
                wellHeight / Mathf.Max(wellBounds.y, 0.001f),
                1f);

            var rowSprite = PrototypeSpriteFactory.CreateMissionRowSprite();
            var y = top;
            y -= PrototypeVisualMetrics.StatsTitleHeight * 0.5f;
            var title = CreateLogoLettering(
                _statsContent,
                "STATS",
                new Vector3(0f, y, -0.02f),
                PrototypeVisualMetrics.StatsTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            title.gameObject.name = "Stats Title";
            FitCaption(
                title,
                width,
                PrototypeVisualMetrics.StatsTitleHeight,
                0.22f,
                PrototypeVisualMetrics.StatsTitleSize);
            y -= PrototypeVisualMetrics.StatsTitleHeight * 0.5f + PrototypeVisualMetrics.StatsRowGap;

            y -= PrototypeVisualMetrics.StatsChipHeight * 0.5f;
            var chipWidth = (width - PrototypeVisualMetrics.StatsRowGap * 2f) / 3f;
            var chipSpan = chipWidth + PrototypeVisualMetrics.StatsRowGap;
            _statsGamesText = CreateStatsChip(
                "Stats Games Chip",
                -chipSpan,
                y,
                chipWidth,
                PrototypeVisualMetrics.StatsChipHeight,
                rowSprite,
                "GAMES 0");
            _statsClearsText = CreateStatsChip(
                "Stats Clears Chip",
                0f,
                y,
                chipWidth,
                PrototypeVisualMetrics.StatsChipHeight,
                rowSprite,
                "CLEARS 0");
            _statsWinRateText = CreateStatsChip(
                "Stats Win Rate Chip",
                chipSpan,
                y,
                chipWidth,
                PrototypeVisualMetrics.StatsChipHeight,
                rowSprite,
                "WIN " + StatsHub.EmptyMark);
            y -= PrototypeVisualMetrics.StatsChipHeight * 0.5f + PrototypeVisualMetrics.StatsRowGap;

            y -= PrototypeVisualMetrics.StatsCardHeight * 0.5f;
            var scores = CreateStatsSectionCard(
                "Stats Scores Card",
                "SCORES",
                0f,
                y,
                width,
                PrototypeVisualMetrics.StatsCardHeight,
                rowSprite,
                new[] { "BEST", "AVERAGE", "FASTEST" },
                new[] { "Stats Best Value", "Stats Average Value", "Stats Fastest Value" });
            _statsBestText = scores[0];
            _statsAverageText = scores[1];
            _statsFastestText = scores[2];
            y -= PrototypeVisualMetrics.StatsCardHeight * 0.5f + PrototypeVisualMetrics.StatsRowGap;

            y -= PrototypeVisualMetrics.StatsCardHeight * 0.5f;
            var campaign = CreateStatsSectionCard(
                "Stats Campaign Card",
                "CAMPAIGN",
                0f,
                y,
                width,
                PrototypeVisualMetrics.StatsCardHeight,
                rowSprite,
                new[] { "LEVEL", "BEST", "CLEARS" },
                new[] { "Stats Campaign Level Value", "Stats Campaign Best Value", "Stats Campaign Clears Value" });
            _statsCampaignLevelText = campaign[0];
            _statsCampaignBestText = campaign[1];
            _statsCampaignClearsText = campaign[2];
            y -= PrototypeVisualMetrics.StatsCardHeight * 0.5f + PrototypeVisualMetrics.StatsRowGap;

            y -= PrototypeVisualMetrics.StatsCardHeight * 0.5f;
            var daily = CreateStatsSectionCard(
                "Stats Daily Card",
                "DAILY",
                0f,
                y,
                width,
                PrototypeVisualMetrics.StatsCardHeight,
                rowSprite,
                new[] { "CLEARS", "BEST", "STREAK" },
                new[] { "Stats Daily Clears Value", "Stats Daily Best Value", "Stats Daily Streak Value" });
            _statsDailyClearsText = daily[0];
            _statsDailyBestText = daily[1];
            _statsDailyStreakText = daily[2];

            ApplyStatsWellClip(top, bottom);
            SetStatsVisible(false);
        }

        private TextMeshPro CreateStatsChip(
            string name,
            float x,
            float y,
            float width,
            float height,
            Sprite rowSprite,
            string label)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_statsContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);
            PlaceProfileRowBackground(root.transform, rowSprite, width, height);
            var text = CreateLogoLettering(
                root.transform,
                label,
                new Vector3(0f, 0f, -0.03f),
                PrototypeVisualMetrics.StoreTitleSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            text.gameObject.name = name + " Label";
            FitCaption(text, width * 0.86f, height * 0.46f, 0.12f, PrototypeVisualMetrics.StoreTitleSize);
            return text;
        }

        private TextMeshPro[] CreateStatsSectionCard(
            string name,
            string title,
            float x,
            float y,
            float width,
            float height,
            Sprite rowSprite,
            string[] captions,
            string[] valueNames)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_statsContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);
            PlaceProfileRowBackground(root.transform, rowSprite, width, height);

            var heading = CreateLogoLettering(
                root.transform,
                title,
                new Vector3(0f, height * 0.32f, -0.03f),
                PrototypeVisualMetrics.StatsSectionLabelSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Ink);
            heading.gameObject.name = name + " Title";
            FitCaption(heading, width * 0.88f, 0.22f, 0.12f, PrototypeVisualMetrics.StatsSectionLabelSize);

            var values = new TextMeshPro[3];
            var column = width / 3f;
            var startX = -column;
            for (var i = 0; i < 3; i++)
            {
                var columnX = startX + column * i;
                var value = CreateLogoLettering(
                    root.transform,
                    StatsHub.EmptyMark,
                    new Vector3(columnX, -0.04f, -0.03f),
                    PrototypeVisualMetrics.StatsValueSize,
                    PrototypeVisualMetrics.StoreLabelSortingOrder,
                    SummitEnamelTone.Ink);
                value.gameObject.name = valueNames[i];
                FitCaption(value, column * 0.88f, 0.34f, 0.14f, PrototypeVisualMetrics.StatsValueSize);
                values[i] = value;

                var caption = CreateLogoLettering(
                    root.transform,
                    captions[i],
                    new Vector3(columnX, -height * 0.32f, -0.03f),
                    PrototypeVisualMetrics.StatsCaptionSize,
                    PrototypeVisualMetrics.StoreLabelSortingOrder,
                    SummitEnamelTone.Ink);
                caption.gameObject.name = name + " " + captions[i];
                FitCaption(caption, column * 0.88f, 0.22f, 0.10f, PrototypeVisualMetrics.StatsCaptionSize);
            }

            return values;
        }

        private void ApplyStatsWellClip(float top, float bottom)
        {
            SummitEnamelText.SetWorldYClip(bottom, top);
            if (_statsContent == null)
            {
                return;
            }

            var sprites = _statsContent.GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                sprites[i].maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }

            var enamel = _statsContent.GetComponentsInChildren<SummitEnamelText>(true);
            for (var i = 0; i < enamel.Length; i++)
            {
                enamel[i].EnableWorldYClip();
            }
        }

        private void ShowStatsHub()
        {
            HidePlaySheet();
            HideStoreHub();
            HideMissionsHub();
            HideProfileHub();
            SetDailyPayoutVisible(false);
            SetHomePlayGridVisible(false);
            if (_homeHubStubRoot != null)
            {
                _homeHubStubRoot.gameObject.SetActive(false);
            }

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out _);
            RefreshStatsHub();
            ApplyStatsWellClip(top, bottom);
            SetStatsVisible(true);
        }

        private void HideStatsHub()
        {
            SetStatsVisible(false);
        }

        private void SetStatsVisible(bool visible)
        {
            _statsVisible = visible;
            if (_statsRoot != null)
            {
                _statsRoot.gameObject.SetActive(visible);
            }
        }

        private void RefreshStatsHub()
        {
            if (_statsRoot == null)
            {
                return;
            }

            LoadProfile();
            var hub = StatsHub.Snapshot(_profile);
            if (_statsGamesText != null)
            {
                SetLayeredText(_statsGamesText, "GAMES " + hub.GamesValue);
            }

            if (_statsClearsText != null)
            {
                SetLayeredText(_statsClearsText, "CLEARS " + hub.ClearsValue);
            }

            if (_statsWinRateText != null)
            {
                SetLayeredText(_statsWinRateText, "WIN " + hub.WinRateValue);
            }

            if (_statsBestText != null)
            {
                SetLayeredText(_statsBestText, hub.BestScoreValue);
            }

            if (_statsAverageText != null)
            {
                SetLayeredText(_statsAverageText, hub.AverageScoreValue);
            }

            if (_statsFastestText != null)
            {
                SetLayeredText(_statsFastestText, hub.FastestValue);
            }

            if (_statsCampaignLevelText != null)
            {
                SetLayeredText(_statsCampaignLevelText, hub.CampaignLevelValue);
            }

            if (_statsCampaignBestText != null)
            {
                SetLayeredText(_statsCampaignBestText, hub.CampaignBestValue);
            }

            if (_statsCampaignClearsText != null)
            {
                SetLayeredText(_statsCampaignClearsText, hub.CampaignClearsValue);
            }

            if (_statsDailyClearsText != null)
            {
                SetLayeredText(_statsDailyClearsText, hub.DailyClearsValue);
            }

            if (_statsDailyBestText != null)
            {
                SetLayeredText(_statsDailyBestText, hub.DailyBestValue);
            }

            if (_statsDailyStreakText != null)
            {
                SetLayeredText(_statsDailyStreakText, hub.DailyStreakValue);
            }
        }

        private void CreateHomeHeaderDock(float worldWidth, float worldHeight)
        {
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out _, out _);
            var worldTop = worldHeight * 0.5f;
            var overflow = 1.5f;
            var maskTop = worldTop + overflow;
            var height = Mathf.Max(0.25f, maskTop - top);
            var y = (maskTop + top) * 0.5f;
            var maskWidth = worldWidth + overflow * 2f;

            var dock = new GameObject("Home Header").transform;
            dock.SetParent(_homeRoot);
            dock.position = new Vector3(0f, 0f, -0.93f);

            var felt = new GameObject("Home Header Felt");
            felt.transform.SetParent(dock, false);
            felt.transform.localPosition = new Vector3(0f, y, 0f);
            var feltRenderer = felt.AddComponent<SpriteRenderer>();
            feltRenderer.sprite = PrototypeSpriteFactory.CreateHeaderFeltSprite();
            feltRenderer.sortingOrder = PrototypeVisualMetrics.HomeHeaderFeltSortingOrder;
            SetSpriteWorldSize(feltRenderer, maskWidth, height);

            var blockerGo = new GameObject("Home Header Blocker");
            blockerGo.transform.SetParent(dock, false);
            blockerGo.transform.localPosition = new Vector3(0f, y, -0.05f);
            var blocker = blockerGo.AddComponent<BoxCollider2D>();
            blocker.isTrigger = true;
            blocker.size = new Vector2(maskWidth, height);
            blockerGo.AddComponent<PrototypeClickTarget>().Initialize(() => { });
        }

        private void BuildStoreOffers()
        {
            EnsureStoreOverlay();
            LoadProfile();
            var snapshot = StoreHub.Snapshot(_profile, _economy);
            _storeOfferBindings.Clear();

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out var width);
            var pad = PrototypeVisualMetrics.HomeGridPadX;
            var cardGap = PrototypeVisualMetrics.StoreCardGap;
            var colWidth = (width - cardGap) / 2f;
            var leftX = -worldWidth * 0.5f + pad + colWidth * 0.5f;
            var rightX = worldWidth * 0.5f - pad - colWidth * 0.5f;
            var y = top;

            float Place(float height, float precedingGap)
            {
                y -= precedingGap;
                var centerY = y - height * 0.5f;
                y -= height;
                return centerY;
            }

            var firstSection = true;
            for (var s = 0; s < StoreHub.Layout.Length; s++)
            {
                var section = StoreHub.Layout[s];
                if (section == StoreHubSection.Footer)
                {
                    continue;
                }

                var offers = OffersInSection(snapshot.Offers, section);
                if (offers.Count == 0)
                {
                    continue;
                }

                var sectionY = Place(
                    PrototypeVisualMetrics.StoreSectionLabelHeight,
                    firstSection
                        ? PrototypeVisualMetrics.StoreWellTopInset
                        : PrototypeVisualMetrics.StoreSectionGap);
                firstSection = false;
                CreateStoreSectionLabel(
                    "Store Section " + StoreSectionTitle(section),
                    StoreSectionTitle(section),
                    sectionY,
                    width);

                var cardLayout = StoreSectionCardLayout(section);
                if (cardLayout == StoreOfferLayout.KitRow)
                {
                    var kitHeight = PrototypeVisualMetrics.StoreKitRowHeight(width);
                    for (var i = 0; i < offers.Count; i++)
                    {
                        var cy = Place(kitHeight, cardGap);
                        CreateStoreOfferCard(
                            offers[i],
                            0f,
                            cy,
                            width,
                            kitHeight,
                            StoreOfferLayout.KitRow);
                    }

                    continue;
                }

                if (cardLayout == StoreOfferLayout.Featured)
                {
                    for (var i = 0; i < offers.Count; i++)
                    {
                        var cy = Place(PrototypeVisualMetrics.StoreFeaturedHeight, cardGap);
                        CreateStoreOfferCard(
                            offers[i],
                            0f,
                            cy,
                            width,
                            PrototypeVisualMetrics.StoreFeaturedHeight,
                            StoreOfferLayout.Featured);
                    }

                    continue;
                }

                if (cardLayout == StoreOfferLayout.Pack)
                {
                    for (var i = 0; i < offers.Count; i += 2)
                    {
                        var cy = Place(PrototypeVisualMetrics.StoreCoinPackHeight, cardGap);
                        CreateStoreOfferCard(
                            offers[i],
                            leftX,
                            cy,
                            colWidth,
                            PrototypeVisualMetrics.StoreCoinPackHeight,
                            StoreOfferLayout.Pack);
                        if (i + 1 < offers.Count)
                        {
                            CreateStoreOfferCard(
                                offers[i + 1],
                                rightX,
                                cy,
                                colWidth,
                                PrototypeVisualMetrics.StoreCoinPackHeight,
                                StoreOfferLayout.Pack);
                        }
                    }

                    continue;
                }

                for (var i = 0; i < offers.Count; i++)
                {
                    var cy = Place(PrototypeVisualMetrics.StoreRowHeight, cardGap);
                    CreateStoreOfferCard(
                        offers[i],
                        0f,
                        cy,
                        width,
                        PrototypeVisualMetrics.StoreRowHeight,
                        StoreOfferLayout.Row);
                }
            }

            if (snapshot.CanRestorePurchases)
            {
                var restoreY = Place(
                    PrototypeVisualMetrics.StoreRestoreHeight,
                    PrototypeVisualMetrics.StoreSectionGap);
                CreateStoreRestoreButton(restoreY);
            }

            var contentHeight = top - y + PrototypeVisualMetrics.StoreSectionGap;
            if (_storeScroll != null)
            {
                _storeScroll.Configure(_storeContent, top - bottom, contentHeight);
            }

            ApplyStoreWellClip(top, bottom);
        }

        private void ApplyStoreWellClip(float top, float bottom)
        {
            SummitEnamelText.SetWorldYClip(bottom, top);
            if (_storeContent == null)
            {
                return;
            }

            var sprites = _storeContent.GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                sprites[i].maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }

            var enamel = _storeContent.GetComponentsInChildren<SummitEnamelText>(true);
            for (var i = 0; i < enamel.Length; i++)
            {
                enamel[i].EnableWorldYClip();
            }
        }

        private static string StoreSectionTitle(StoreHubSection section)
        {
            return section switch
            {
                StoreHubSection.Featured => "FEATURED",
                StoreHubSection.CoinPacks => "COINS",
                StoreHubSection.Bundles => "BUNDLES",
                StoreHubSection.Weekly => "WEEKLY",
                StoreHubSection.Boosters => "BOOSTERS",
                StoreHubSection.Lives => "LIVES",
                _ => ""
            };
        }

        private static StoreOfferLayout StoreSectionCardLayout(StoreHubSection section)
        {
            return section switch
            {
                StoreHubSection.Featured => StoreOfferLayout.KitRow,
                StoreHubSection.Bundles => StoreOfferLayout.KitRow,
                StoreHubSection.Weekly => StoreOfferLayout.KitRow,
                StoreHubSection.Boosters => StoreOfferLayout.Row,
                StoreHubSection.Lives => StoreOfferLayout.Row,
                _ => StoreOfferLayout.Pack
            };
        }

        private static List<StoreOfferSnapshot> OffersInSection(
            StoreOfferSnapshot[] offers,
            StoreHubSection section)
        {
            var list = new List<StoreOfferSnapshot>();
            if (offers == null)
            {
                return list;
            }

            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i].Section == section)
                {
                    list.Add(offers[i]);
                }
            }

            return list;
        }

        private void CreateStoreSectionLabel(string name, string title, float y, float width)
        {
            var face = CreateLogoLettering(
                _storeContent,
                title,
                new Vector3(0f, y, -0.02f),
                PrototypeVisualMetrics.StoreSectionLabelSize,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                SummitEnamelTone.Gold);
            face.gameObject.name = name;
            var enamel = face.GetComponent<SummitEnamelText>() ?? face.GetComponentInParent<SummitEnamelText>();
            enamel?.SetFontStyle(FontStyles.Bold);
            FitCaption(
                face,
                width,
                PrototypeVisualMetrics.StoreSectionLabelHeight,
                PrototypeVisualMetrics.StoreSectionLabelMinSize,
                PrototypeVisualMetrics.StoreSectionLabelSize);
        }

        private void CreateStoreOfferCard(
            StoreOfferSnapshot offer,
            float x,
            float y,
            float width,
            float height,
            StoreOfferLayout layout)
        {
            var name = "Store Offer " + offer.Id;
            var root = new GameObject(name);
            root.transform.SetParent(_storeContent, false);
            root.transform.localPosition = new Vector3(x, y, -0.02f);

            var background = new GameObject(name + " Background");
            background.transform.SetParent(root.transform, false);
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = layout == StoreOfferLayout.KitRow
                ? PrototypeSpriteFactory.CreateStoreBundleRowSprite()
                : PrototypeSpriteFactory.CreateHomeTileSprite();
            backgroundRenderer.sortingOrder = PrototypeVisualMetrics.StoreCardSortingOrder;
            SetSpriteWorldSize(backgroundRenderer, width, height);

            if (layout == StoreOfferLayout.Pack)
            {
                LayoutStorePackCard(root.transform, name, offer, width, height);
            }
            else if (layout == StoreOfferLayout.Featured)
            {
                LayoutStoreFeaturedCard(root.transform, name, offer, width, height);
            }
            else if (layout == StoreOfferLayout.KitRow)
            {
                LayoutStoreKitRowCard(root.transform, name, offer, width, height);
            }
            else
            {
                LayoutStoreRowCard(root.transform, name, offer, width, height);
            }

            if (layout != StoreOfferLayout.KitRow)
            {
                var collider = root.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(width, height);
                var offerId = offer.Id;
                root.AddComponent<PrototypeClickTarget>().Initialize(
                    () => TryBuyStoreOffer(offerId),
                    pressSquash: true);
            }
        }

        private void LayoutStorePackCard(
            Transform root,
            string name,
            StoreOfferSnapshot offer,
            float width,
            float height)
        {
            var pad = PrototypeVisualMetrics.StoreCardPad;
            var gap = PrototypeVisualMetrics.StoreCardInnerGap;
            var pill = StoreBuyPillSize();
            var top = height * 0.5f;
            var bottom = -height * 0.5f;
            var buyY = bottom + pad + pill.y * 0.5f;
            var typeBottom = buyY + pill.y * 0.5f + gap;
            var subtitleText = StorePackSubtitle(offer);
            var hasSubtitle = !string.IsNullOrEmpty(subtitleText);
            var subtitleH = hasSubtitle ? PrototypeVisualMetrics.StoreSubtitleLineHeight : 0f;
            var titleH = PrototypeVisualMetrics.StoreTitleLineHeight;
            var subtitleY = hasSubtitle ? typeBottom + subtitleH * 0.5f : typeBottom;
            var titleY = hasSubtitle
                ? subtitleY + subtitleH * 0.5f + gap + titleH * 0.5f
                : typeBottom + titleH * 0.5f;
            var iconTop = top - pad;
            var iconBottom = titleY + titleH * 0.5f + gap;
            var iconBox = Mathf.Max(0.4f, Mathf.Min(width - pad * 2f, iconTop - iconBottom));

            PlaceStoreIcon(
                root,
                name,
                offer.Id,
                0f,
                (iconTop + iconBottom) * 0.5f,
                iconBox);
            PlaceStoreLabel(
                root,
                name + " Title",
                offer.DisplayName.ToUpperInvariant(),
                new Vector3(0f, titleY, -0.03f),
                width - pad * 2f,
                titleH,
                PrototypeVisualMetrics.StoreTitleSize,
                TextAlignmentOptions.Center);
            if (hasSubtitle)
            {
                PlaceStoreLabel(
                    root,
                    name + " Subtitle",
                    subtitleText.ToUpperInvariant(),
                    new Vector3(0f, subtitleY, -0.03f),
                    width - pad * 2f,
                    subtitleH,
                    PrototypeVisualMetrics.StoreSubtitleSize,
                    TextAlignmentOptions.Center);
            }

            PlaceStoreBuyButton(root, name, offer, 0f, buyY, pill);
        }

        private void LayoutStoreFeaturedCard(
            Transform root,
            string name,
            StoreOfferSnapshot offer,
            float width,
            float height)
        {
            var pad = PrototypeVisualMetrics.StoreCardPad + 0.04f;
            var gap = PrototypeVisualMetrics.StoreCardInnerGap + 0.04f;
            var pill = StoreBuyPillSize();
            var iconBox = height - pad * 2f;
            var iconX = -width * 0.5f + pad + iconBox * 0.5f;
            var textLeft = iconX + iconBox * 0.5f + gap;
            var textRight = width * 0.5f - pad;
            var textWidth = Mathf.Max(0.8f, textRight - textLeft);
            var textX = textLeft + textWidth * 0.5f;
            var top = height * 0.5f - pad;
            var buyY = -height * 0.5f + pad + pill.y * 0.5f;
            var titleY = top - PrototypeVisualMetrics.StoreTitleLineHeight * 0.5f;
            var subtitleText = offer.Subtitle;
            var grantText = StoreFeaturedGrantLine(offer);
            var cursor = titleY - PrototypeVisualMetrics.StoreTitleLineHeight * 0.5f - gap * 0.5f;
            var subtitleY = cursor - PrototypeVisualMetrics.StoreSubtitleLineHeight * 0.5f;
            if (!string.IsNullOrEmpty(subtitleText))
            {
                cursor = subtitleY - PrototypeVisualMetrics.StoreSubtitleLineHeight * 0.5f - gap * 0.4f;
            }

            var grantH = PrototypeVisualMetrics.StoreGrantLineHeight;
            var grantY = cursor - grantH * 0.5f;

            PlaceStoreIcon(root, name, offer.Id, iconX, 0f, iconBox);
            PlaceStoreLabel(
                root,
                name + " Title",
                offer.DisplayName.ToUpperInvariant(),
                new Vector3(textX, titleY, -0.03f),
                textWidth,
                PrototypeVisualMetrics.StoreTitleLineHeight,
                PrototypeVisualMetrics.StoreTitleSize,
                TextAlignmentOptions.Center);
            if (!string.IsNullOrEmpty(subtitleText))
            {
                PlaceStoreLabel(
                    root,
                    name + " Subtitle",
                    subtitleText.ToUpperInvariant(),
                    new Vector3(textX, subtitleY, -0.03f),
                    textWidth,
                    PrototypeVisualMetrics.StoreSubtitleLineHeight,
                    PrototypeVisualMetrics.StoreSubtitleSize,
                    TextAlignmentOptions.Center);
            }

            if (!string.IsNullOrEmpty(grantText))
            {
                PlaceStoreLabel(
                    root,
                    name + " Grants",
                    grantText.ToUpperInvariant(),
                    new Vector3(textX, grantY, -0.03f),
                    textWidth,
                    grantH,
                    PrototypeVisualMetrics.StoreSubtitleSize,
                    TextAlignmentOptions.Center,
                    TextWrappingModes.Normal);
            }

            PlaceStoreBuyButton(root, name, offer, textX, buyY, pill);
        }

        private void LayoutStoreRowCard(
            Transform root,
            string name,
            StoreOfferSnapshot offer,
            float width,
            float height)
        {
            var pad = PrototypeVisualMetrics.StoreCardPad;
            var gap = PrototypeVisualMetrics.StoreCardInnerGap + 0.04f;
            var pill = StoreBuyPillSize();
            var iconBox = height - pad * 2f;
            var iconX = -width * 0.5f + pad + iconBox * 0.5f;
            var buyX = width * 0.5f - pad - pill.x * 0.5f;
            var textLeft = iconX + iconBox * 0.5f + gap;
            var textRight = buyX - pill.x * 0.5f - gap;
            var textWidth = Mathf.Max(0.8f, textRight - textLeft);
            var textX = textLeft + textWidth * 0.5f;
            var subtitleText = offer.Subtitle;
            var hasSubtitle = !string.IsNullOrEmpty(subtitleText);
            var titleY = hasSubtitle ? PrototypeVisualMetrics.StoreTitleLineHeight * 0.28f : 0f;
            var subtitleY = -PrototypeVisualMetrics.StoreSubtitleLineHeight * 0.42f;

            PlaceStoreIcon(root, name, offer.Id, iconX, 0f, iconBox);
            PlaceStoreLabel(
                root,
                name + " Title",
                offer.DisplayName.ToUpperInvariant(),
                new Vector3(textX, titleY, -0.03f),
                textWidth,
                PrototypeVisualMetrics.StoreTitleLineHeight,
                PrototypeVisualMetrics.StoreTitleSize,
                TextAlignmentOptions.Center);
            if (hasSubtitle)
            {
                PlaceStoreLabel(
                    root,
                    name + " Subtitle",
                    subtitleText.ToUpperInvariant(),
                    new Vector3(textX, subtitleY, -0.03f),
                    textWidth,
                    PrototypeVisualMetrics.StoreSubtitleLineHeight,
                    PrototypeVisualMetrics.StoreSubtitleSize,
                    TextAlignmentOptions.Center);
            }

            PlaceStoreBuyButton(root, name, offer, buyX, 0f, pill);
        }

        private void LayoutStoreKitRowCard(
            Transform root,
            string name,
            StoreOfferSnapshot offer,
            float width,
            float height)
        {
            PrototypeVisualMetrics.StoreWellLocal(
                PrototypeVisualMetrics.StoreBundleRowSapphireMinMax,
                width,
                height,
                0.08f,
                out var infoCenter,
                out var infoSize);
            PrototypeVisualMetrics.StoreWellLocal(
                PrototypeVisualMetrics.StoreBundleRowBuyMinMax,
                width,
                height,
                offer.Recurring ? 0.04f : 0.10f,
                out var buyCenter,
                out var buySize);

            var kinds = StoreHub.KitBoosterKinds;
            var slots = 1 + kinds.Length;
            var colW = infoSize.x / slots;
            var infoTop = infoCenter.y + infoSize.y * 0.5f;
            var infoBottom = infoCenter.y - infoSize.y * 0.5f;
            var titleH = Mathf.Min(0.44f, infoSize.y * 0.28f);
            var titlePad = Mathf.Max(0.02f, infoSize.y * 0.025f);
            var titleY = infoTop - titlePad - titleH * 0.5f;
            PlaceStoreLabel(
                root,
                name + " Title",
                offer.DisplayName.ToUpperInvariant(),
                new Vector3(infoCenter.x, titleY, infoCenter.z),
                infoSize.x,
                titleH,
                PrototypeVisualMetrics.StoreKitTitleSize,
                TextAlignmentOptions.Center,
                TextWrappingModes.NoWrap,
                SummitEnamelTone.Ivory);

            var qtyH = Mathf.Min(0.36f, infoSize.y * 0.22f);
            var gap = Mathf.Min(0.04f, infoSize.y * 0.03f);
            var bottomPad = Mathf.Max(0.10f, infoSize.y * 0.10f);
            var iconCeiling = titleY - titleH * 0.5f - gap;
            var qtyTop = infoBottom + bottomPad + qtyH;
            var iconBox = Mathf.Min(
                colW * 0.82f,
                Mathf.Max(0.28f, Mathf.Min(infoSize.y * 0.34f, iconCeiling - qtyTop - gap)));
            var qtyY = infoBottom + bottomPad + qtyH * 0.5f;
            var iconY = qtyY + qtyH * 0.5f + gap + iconBox * 0.5f;
            var left = infoCenter.x - infoSize.x * 0.5f;

            PlaceStoreGrantIcon(
                root,
                name + " Coin",
                PrototypeSpriteFactory.CreateStoreSkuIconSprite(offer.Id),
                left + colW * 0.5f,
                iconY,
                iconBox);
            if (offer.CoinsGranted > 0)
            {
                PlaceStoreLabel(
                    root,
                    name + " Coin Qty",
                    StoreHub.FormatCoinAmount(offer.CoinsGranted),
                    new Vector3(left + colW * 0.5f, qtyY, infoCenter.z),
                    colW,
                    qtyH,
                    PrototypeVisualMetrics.StoreKitQtySize,
                    TextAlignmentOptions.Center,
                    TextWrappingModes.NoWrap,
                    SummitEnamelTone.Ivory,
                    0f,
                    0.14f,
                    TextOverflowModes.Overflow);
            }

            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                var count = StoreKitGrantCount(offer, kind);
                var slotX = left + colW * (i + 1.5f);
                PlaceStoreGrantIcon(
                    root,
                    name + " " + StoreKitBoosterSlotName(kind),
                    PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreKitBoosterOfferId(kind)),
                    slotX,
                    iconY,
                    iconBox);
                if (count > 0)
                {
                    PlaceStoreLabel(
                        root,
                        name + " " + StoreKitBoosterSlotName(kind) + " Qty",
                        "x" + count,
                        new Vector3(slotX, qtyY, infoCenter.z),
                        colW,
                        qtyH,
                        PrototypeVisualMetrics.StoreKitQtySize,
                        TextAlignmentOptions.Center,
                        TextWrappingModes.NoWrap,
                        SummitEnamelTone.Ivory,
                        0f,
                        0.14f,
                        TextOverflowModes.Overflow);
                }
            }

            var buy = new GameObject(name + " Buy Button");
            buy.transform.SetParent(root, false);
            buy.transform.localPosition = new Vector3(buyCenter.x, buyCenter.y, -0.04f);
            var buyHit = buy.AddComponent<BoxCollider2D>();
            buyHit.isTrigger = true;
            buyHit.size = buySize;
            var offerId = offer.Id;
            buy.AddComponent<PrototypeClickTarget>().Initialize(
                () => TryBuyStoreOffer(offerId),
                pressSquash: true);
            var buyLabel = PlaceStoreLabel(
                buy.transform,
                name + " Buy",
                StoreBuyLabel(offer),
                Vector3.zero,
                buySize.x,
                buySize.y,
                offer.Recurring
                    ? PrototypeVisualMetrics.StoreKitWeeklyBuyLabelSize
                    : PrototypeVisualMetrics.StoreKitBuyLabelSize,
                TextAlignmentOptions.Center,
                TextWrappingModes.NoWrap,
                SummitEnamelTone.Ivory,
                offer.Recurring ? 0f : float.NaN,
                offer.Recurring ? 0.20f : 0f);
            _storeOfferBindings.Add(new StoreOfferBinding
            {
                Id = offer.Id,
                BuyLabel = buyLabel
            });
        }

        private void PlaceStoreGrantIcon(
            Transform root,
            string name,
            Sprite sprite,
            float x,
            float y,
            float iconBox)
        {
            var icon = new GameObject(name);
            icon.transform.SetParent(root, false);
            icon.transform.localPosition = new Vector3(x, y, -0.03f);
            var iconRenderer = icon.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = sprite;
            iconRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteContainWorldSize(iconRenderer, iconBox, iconBox);
        }

        private static int StoreKitGrantCount(StoreOfferSnapshot offer, BoosterKind kind)
        {
            var grants = offer.BoostersGranted;
            if (grants == null)
            {
                return 0;
            }

            for (var i = 0; i < grants.Length; i++)
            {
                if (grants[i] != null && grants[i].kind == kind)
                {
                    return grants[i].count;
                }
            }

            return 0;
        }

        private static string StoreKitBoosterSlotName(BoosterKind kind)
        {
            return kind switch
            {
                BoosterKind.AutoComplete => "Auto",
                BoosterKind.StreakBoost => "Streak",
                BoosterKind.PyramidShuffle => "Shuffle",
                BoosterKind.TimeBoost => "Time",
                _ => kind.ToString()
            };
        }

        private static string StoreKitBoosterOfferId(BoosterKind kind)
        {
            return kind switch
            {
                BoosterKind.AutoComplete => "booster.auto_complete",
                BoosterKind.StreakBoost => "booster.streak_boost",
                BoosterKind.PyramidShuffle => "booster.pyramid_shuffle",
                BoosterKind.TimeBoost => "booster.time_boost",
                _ => ""
            };
        }

        private void PlaceStoreIcon(
            Transform root,
            string name,
            string offerId,
            float x,
            float y,
            float iconBox)
        {
            var icon = new GameObject(name + " Icon");
            icon.transform.SetParent(root, false);
            icon.transform.localPosition = new Vector3(x, y, -0.02f);
            var iconRenderer = icon.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = PrototypeSpriteFactory.CreateStoreSkuIconSprite(offerId);
            iconRenderer.sortingOrder = PrototypeVisualMetrics.StoreIconSortingOrder;
            SetSpriteContainWorldSize(iconRenderer, iconBox, iconBox);
        }

        private TextMeshPro PlaceStoreLabel(
            Transform root,
            string name,
            string text,
            Vector3 localPosition,
            float width,
            float height,
            float size,
            TextAlignmentOptions alignment,
            TextWrappingModes wrapping = TextWrappingModes.NoWrap,
            SummitEnamelTone tone = SummitEnamelTone.Ink,
            float characterSpacing = float.NaN,
            float minSize = 0f,
            TextOverflowModes overflow = TextOverflowModes.Truncate)
        {
            var face = CreateLogoLettering(
                root,
                text,
                localPosition,
                size,
                PrototypeVisualMetrics.StoreLabelSortingOrder,
                tone,
                characterSpacing);
            face.gameObject.name = name;
            FitCaption(
                face,
                width,
                height,
                minSize > 0f ? minSize : size * 0.72f,
                size,
                wrapping,
                alignment,
                overflow);
            return face;
        }

        private void PlaceStoreBuyButton(
            Transform root,
            string name,
            StoreOfferSnapshot offer,
            float x,
            float y,
            Vector2 pill)
        {
            var buy = CreateSummitTextButton(
                name + " Buy",
                StoreBuyLabel(offer),
                root.TransformPoint(new Vector3(x, y, -0.04f)),
                PrototypeVisualMetrics.StoreBuySortingOrder,
                pill,
                PrototypeVisualMetrics.StoreBuyLabelSize,
                true,
                PrototypeSpriteFactory.CreateChromePillSprite());
            buy.transform.SetParent(root, true);
            var buyLabel = buy.GetComponentInChildren<TextMeshPro>(true);
            _storeOfferBindings.Add(new StoreOfferBinding
            {
                Id = offer.Id,
                BuyLabel = buyLabel
            });
        }

        private static Vector2 StoreBuyPillSize()
        {
            return new Vector2(
                PrototypeVisualMetrics.StoreBuyPillWidth,
                PrototypeVisualMetrics.StoreBuyPillHeight);
        }

        private void CreateStoreRestoreButton(float y)
        {
            var size = new Vector2(3.4f, PrototypeVisualMetrics.StoreRestoreHeight);
            var button = CreateSummitTextButton(
                "Store Restore Button",
                "RESTORE",
                new Vector3(0f, y, -0.94f),
                PrototypeVisualMetrics.StoreBuySortingOrder,
                size,
                PrototypeVisualMetrics.StoreTitleSize,
                false,
                PrototypeSpriteFactory.CreateChromePillSprite());
            button.transform.SetParent(_storeContent, true);
            button.AddComponent<PrototypeClickTarget>().Initialize(OnStoreRestorePurchases, pressSquash: true);
        }

        private void RefreshStoreOfferButtons()
        {
            LoadProfile();
            var snapshot = StoreHub.Snapshot(_profile, _economy);
            for (var i = 0; i < _storeOfferBindings.Count; i++)
            {
                var binding = _storeOfferBindings[i];
                var offer = FindStoreOffer(snapshot.Offers, binding.Id);
                if (binding.BuyLabel == null || offer.Id != binding.Id)
                {
                    continue;
                }

                SetLayeredText(binding.BuyLabel, StoreBuyLabel(offer));
            }
        }

        private static StoreOfferSnapshot FindStoreOffer(StoreOfferSnapshot[] offers, string id)
        {
            if (offers == null)
            {
                return default;
            }

            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i].Id == id)
                {
                    return offers[i];
                }
            }

            return default;
        }

        private static string StorePackSubtitle(StoreOfferSnapshot offer)
        {
            if (!string.IsNullOrEmpty(offer.Subtitle))
            {
                return offer.Subtitle;
            }

            return offer.CoinsGranted > 0 ? offer.CoinsGranted + " COINS" : "";
        }

        private static string StoreFeaturedGrantLine(StoreOfferSnapshot offer)
        {
            var parts = new List<string>();
            if (offer.CoinsGranted > 0)
            {
                parts.Add(offer.CoinsGranted + " COINS");
            }

            if (offer.LivesGranted > 0)
            {
                parts.Add(offer.LivesGranted + " LIVES");
            }

            if (offer.BoostersGranted != null && offer.BoostersGranted.Length > 0)
            {
                parts.Add("BOOSTERS");
            }

            return string.Join(" · ", parts);
        }

        private static string StoreBuyLabel(StoreOfferSnapshot offer)
        {
            if (offer.Owned)
            {
                return "OWNED";
            }

            if (offer.DisabledReason == StorePurchaseFailure.LivesFull)
            {
                return "FULL";
            }

            return string.IsNullOrEmpty(offer.PriceLabel) ? "BUY" : offer.PriceLabel;
        }

        private void TryBuyStoreOffer(string offerId)
        {
            LoadProfile();
            var result = StoreHub.TryBuy(_profile, _economy, offerId);
            if (result.Success)
            {
                SaveProfile();
                RefreshStoreOfferButtons();
                RefreshHomeCoinLabel();
                RefreshHomeLivesLabel();
                if (result.WalletChanged)
                {
                    StartCoroutine(PulseHomeCoinChrome());
                }

                PlayHaptic(SummitHapticKind.Light);
                if (_homeFeltMotion != null && _storePressTarget != null)
                {
                    _homeFeltMotion.PlayRipple(_storePressTarget.transform.position);
                }

                return;
            }

            PlayHaptic(SummitHapticKind.Warning);
        }

        private void OnStoreRestorePurchases()
        {
            PlayHaptic(SummitHapticKind.Warning);
        }

        private void CreateHomeNavBar(float worldWidth, float worldHeight)
        {
            var navHeight = worldHeight * PrototypeVisualMetrics.HomeNavHeightFraction;
            var navY = -worldHeight * 0.5f + navHeight * 0.5f;
            var tabWidth = worldWidth / 4f;

            var railHeight = navHeight * PrototypeSpriteFactory.NavRailHeightFraction();
            var bodyHeight = navHeight - railHeight;

            var bar = new GameObject("Home Nav Bar").transform;
            bar.SetParent(_homeRoot);
            bar.position = new Vector3(0f, navY, -0.94f);

            var rail = new GameObject("Home Nav Rail");
            rail.transform.SetParent(bar, false);
            rail.transform.localPosition = new Vector3(0f, navHeight * 0.5f - railHeight * 0.5f, -0.04f);
            var railRenderer = rail.AddComponent<SpriteRenderer>();
            railRenderer.sprite = PrototypeSpriteFactory.CreateNavRailSprite();
            railRenderer.sortingOrder = 385;
            SetSpriteWorldSize(railRenderer, worldWidth, railHeight);

            var labels = new[]
            {
                "HOME",
                "COMPETE",
                "STATS",
                "PROFILE"
            };
            var names = new[]
            {
                "Home Nav Home",
                "Home Nav Tournaments",
                "Home Nav Lifetime Stats",
                "Home Nav Profile"
            };

            for (var i = 0; i < labels.Length; i++)
            {
                var tab = (HomeHubTab)i;
                var x = -worldWidth * 0.5f + tabWidth * (i + 0.5f);
                var button = new GameObject(names[i]);
                button.transform.SetParent(bar, false);
                button.transform.localPosition = new Vector3(x, 0f, -0.02f);
                var fill = new GameObject(names[i] + " Fill");
                fill.transform.SetParent(button.transform, false);
                fill.transform.localPosition = new Vector3(0f, navHeight * 0.5f - railHeight, 0.01f);
                var fillRenderer = fill.AddComponent<SpriteRenderer>();
                fillRenderer.sprite = PrototypeSpriteFactory.CreateNavPanelSprite(i);
                fillRenderer.sortingOrder = 380;
                SetSpriteWorldSize(fillRenderer, tabWidth, bodyHeight);

                var collider = button.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(tabWidth, navHeight);
                button.AddComponent<PrototypeClickTarget>().Initialize(
                    () => SelectHomeHubTab(tab),
                    pressSquash: true,
                    squashMask: Vector3.up,
                    squashRoot: fill.transform);

                var labelLocal = new Vector3(0f, -railHeight * 0.5f, -0.03f);
                var label = CreateLogoLettering(
                    button.transform,
                    labels[i],
                    labelLocal,
                    PrototypeVisualMetrics.HomeNavLabelSize,
                    390,
                    SummitEnamelTone.Ivory);
                label.gameObject.name = names[i] + " Label";
                var enamel = label.GetComponent<SummitEnamelText>() ?? label.GetComponentInParent<SummitEnamelText>();
                if (enamel != null)
                {
                    var wrap = labels[i].IndexOf('\n') >= 0
                        ? TextWrappingModes.Normal
                        : TextWrappingModes.NoWrap;
                    var fit = new Vector2(
                        tabWidth * PrototypeVisualMetrics.HomeNavLabelWidthFraction,
                        bodyHeight * PrototypeVisualMetrics.HomeNavLabelFitHeightFraction);
                    enamel.ApplyLayout(fit, wrap, TextOverflowModes.Truncate, TextAlignmentOptions.Center);
                    enamel.FitAutoSize(
                        fit,
                        PrototypeVisualMetrics.HomeNavLabelMinSize * 10f,
                        PrototypeVisualMetrics.HomeNavLabelSize * 10f);
                    enamel.PinVisualCenterTo(button.transform, labelLocal);
                }
            }
        }

        private void SelectHomeHubTab(HomeHubTab tab)
        {
            _homeHubTab = tab;
            HidePlaySheet();
            HideMissionsHub();
            HideStoreHub();
            HideProfileHub();
            HideStatsHub();

            var home = tab == HomeHubTab.Home;
            SetHomePlayGridVisible(home);
            if (tab == HomeHubTab.LifetimeStats)
            {
                if (_homeHubStubRoot != null)
                {
                    _homeHubStubRoot.gameObject.SetActive(false);
                }

                ShowStatsHub();
                return;
            }

            if (tab == HomeHubTab.Profile)
            {
                if (_homeHubStubRoot != null)
                {
                    _homeHubStubRoot.gameObject.SetActive(false);
                }

                ShowProfileHub();
                return;
            }

            if (_homeHubStubRoot != null)
            {
                _homeHubStubRoot.gameObject.SetActive(!home);
            }

            if (!home)
            {
                RefreshHomeHubStub();
            }
        }

        private void RefreshHomeHubStub()
        {
            if (_homeHubStubTitle == null || _homeHubStubBody == null)
            {
                return;
            }

            LoadProfile();
            switch (_homeHubTab)
            {
                case HomeHubTab.Tournaments:
                    SetLayeredText(_homeHubStubTitle, "COMPETE");
                    SetLayeredText(_homeHubStubBody, "COMING LATER");
                    break;
                case HomeHubTab.LifetimeStats:
                    SetLayeredText(_homeHubStubTitle, "STATS");
                    SetLayeredText(_homeHubStubBody, "");
                    break;
                case HomeHubTab.Profile:
                    var profile = ProfileHub.Snapshot(_profile);
                    SetLayeredText(_homeHubStubTitle, "PROFILE");
                    SetLayeredText(_homeHubStubBody, string.IsNullOrEmpty(profile.DisplayName) ? "CLIMBER" : profile.DisplayName.ToUpperInvariant());
                    break;
                default:
                    SetLayeredText(_homeHubStubTitle, "HOME");
                    SetLayeredText(_homeHubStubBody, "");
                    break;
            }
        }

        private void RefreshHomeLevelButton()
        {
            LoadCampaignProgress();
            SetLayeredText(_homeLevelButtonLabel, PrototypeVisualMetrics.CampaignLevelLabel(_selectedCampaignLevelId));
            FitHomeLevelButtonLabel();
            RefreshHomeLivesLabel();
            RefreshHomeCoinLabel();
            RefreshMissionsBadge();
        }

        private void RefreshHomeLivesLabel()
        {
            if (_homeLivesLabel == null)
            {
                return;
            }

            LoadProfile();
            if (_economy == null)
            {
                return;
            }

            var livesBefore = _economy.Lives;
            var now = DateTime.UtcNow;
            _economy.Tick(now);
            if (_economy.Lives != livesBefore)
            {
                SaveProfile();
            }

            var next = _economy.LivesHubLabel(now);
            if (next == _homeLivesHubText)
            {
                return;
            }

            _homeLivesHubText = next;
            SetLayeredText(_homeLivesLabel, next);
            LayoutHomeHeaderWell(_homeLivesRibbon, _homeLivesIcon, _homeLivesLabel);
            PlaceHomeHeader();
        }

        private void RefreshHomeCoinLabel()
        {
            if (_homeCoinLabel == null)
            {
                return;
            }

            LoadProfile();
            SetLayeredText(_homeCoinLabel, _economy != null ? _economy.Coins.ToString() : "0");
            LayoutHomeHeaderWell(_homeCoinRibbon, _homeCoinIcon, _homeCoinLabel);
            PlaceHomeHeader();
        }

        private int GetCampaignBestScore(int levelId)
        {
            LoadProfile();
            return PlayerProfiles.GetBestScore(_profile, levelId);
        }

        private void LoadCampaignProgress()
        {
            LoadProfile();
            PlayerProfiles.Clamp(_profile);
            _highestUnlockedCampaignLevel = _profile.campaign.highestUnlocked;
            _selectedCampaignLevelId = _profile.campaign.selectedLevelId;
        }

        private int GetCampaignLastSeed(int levelId)
        {
            LoadProfile();
            return PlayerProfiles.GetLastSeed(_profile, levelId);
        }

        private void SetCampaignLastSeed(int levelId, int seed)
        {
            LoadProfile();
            PlayerProfiles.SetLastSeed(_profile, levelId, seed);
            SaveProfile();
        }

        private static int SeedAsInt(object seed)
        {
            if (seed is int intSeed)
            {
                return intSeed;
            }

            return (int)LcgRng.NormalizeSeed(seed);
        }

        private bool TryHandleHomePointerInput()
        {
            if (!_homeVisible || _settingsVisible || _endConfirmVisible || _resultsVisible || _dailyPayoutVisible)
            {
                return false;
            }

            if (TryGetPointerDown(out var downWorld))
            {
                _pointerPressed = true;
                _pressWorld = downWorld;
                var clickTarget = FindTopClickTargetAt(downWorld);
                if (_playSheetVisible)
                {
                    if (IsPlaySheetClickTarget(clickTarget))
                    {
                        clickTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + clickTarget.name);
                    }
                    else
                    {
                        NoteInput("play sheet press");
                    }

                    return true;
                }

                if (IsHomeChromeClickTarget(clickTarget))
                {
                    clickTarget.InvokeClick();
                    PlaySound("button_tap");
                    NoteInput("click " + clickTarget.name);
                }
                else if (_missionsVisible)
                {
                    if (IsMissionsClickTarget(clickTarget))
                    {
                        clickTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + clickTarget.name);
                    }
                    else
                    {
                        NoteInput("missions press");
                    }
                }
                else if (_profileVisible)
                {
                    if (IsProfileClickTarget(clickTarget))
                    {
                        clickTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + clickTarget.name);
                    }
                    else
                    {
                        NoteInput("profile press");
                    }
                }
                else if (_statsVisible)
                {
                    NoteInput("stats press");
                }
                else if (_storeVisible)
                {
                    if (_storeScroll != null)
                    {
                        _storeScroll.Begin(downWorld);
                    }

                    _storePressTarget = IsStoreMerchandiseTarget(clickTarget) ? clickTarget : null;
                    NoteInput("store press");
                }
                else
                {
                    NoteInput("home press");
                }

                return true;
            }

            if (_pointerPressed && _storeVisible && TryGetPointerHeld(out var heldWorld))
            {
                if (_storeScroll != null)
                {
                    _storeScroll.Move(heldWorld);
                }
            }

            if (_pointerPressed && TryGetPointerUp(out _))
            {
                _pointerPressed = false;
                if (_storeVisible)
                {
                    var dragged = _storeScroll != null && _storeScroll.End();
                    if (!dragged && _storePressTarget != null)
                    {
                        _storePressTarget.InvokeClick();
                        PlaySound("button_tap");
                        NoteInput("click " + _storePressTarget.name);
                    }

                    _storePressTarget = null;
                }

                return true;
            }

            return _pointerPressed;
        }

        private static bool IsStoreMerchandiseTarget(PrototypeClickTarget target)
        {
            return target != null &&
                (target.name.StartsWith("Store Offer ", StringComparison.Ordinal) ||
                 target.name == "Store Restore Button");
        }

        private static bool IsHomeChromeClickTarget(PrototypeClickTarget target)
        {
            return target != null &&
                (target.name == "Home Options Button" ||
                 target.name == "Home Level Button" ||
                 target.name == "Home Store Button" ||
                 target.name == "Home Daily Puzzle Button" ||
                 target.name == "Home Leaderboard Button" ||
                 target.name == "Home Missions Button" ||
                 target.name == "Home Daily Spin Button" ||
                 target.name.StartsWith("Home Nav ", StringComparison.Ordinal));
        }

        private static bool IsPlaySheetClickTarget(PrototypeClickTarget target)
        {
            return target != null &&
                (target.name == "Home Play Button" ||
                 target.name == "Home Play Close Button" ||
                 target.name == "Home Play Sheet Dim Scrim");
        }

        private static bool IsMissionsClickTarget(PrototypeClickTarget target)
        {
            return target != null &&
                (target.name.StartsWith("Missions Claim ", StringComparison.Ordinal) ||
                 target.name.StartsWith("Missions Stage ", StringComparison.Ordinal));
        }

        private static bool IsProfileClickTarget(PrototypeClickTarget target)
        {
            return target != null &&
                target.name.StartsWith("Profile ", StringComparison.Ordinal);
        }

        private void CreatePlaySheetOverlay()
        {
            _playSheetRoot = new GameObject("Home Play Sheet").transform;
            _playSheetRoot.SetParent(_uiRoot);

            CreateDimScrim(_playSheetRoot, "Home Play Sheet Dim Scrim", ModalScrimSortingOrder);
            var scrim = _playSheetRoot.Find("Home Play Sheet Dim Scrim");
            if (scrim != null)
            {
                var target = scrim.GetComponent<PrototypeClickTarget>();
                if (target != null)
                {
                    target.Initialize(HidePlaySheet);
                }
            }

            GetAreYouSurePanelWorldSize(out var panelWidth, out var panelHeight);
            PlaceOverlayPanel(
                _playSheetRoot,
                "Home Play Sheet Art",
                PrototypeSpriteFactory.CreateOverlayDialogSprite(),
                Vector3.zero,
                new Vector2(panelWidth, panelHeight));

            _playSheetTitleText = CreateLogoLettering(
                _playSheetRoot,
                "Level 1",
                new Vector3(0f, panelHeight * 0.18f, -0.9f),
                PrototypeVisualMetrics.OverlayTitleSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Ivory);
            _playSheetTitleText.gameObject.name = "Home Play Sheet Title";
            FitCaption(
                _playSheetTitleText,
                panelWidth * 0.78f,
                panelHeight * 0.22f,
                0.28f,
                PrototypeVisualMetrics.OverlayTitleSize);

            var playY = -panelHeight * 0.08f;
            var playButton = CreateSummitTextButton(
                "Home Play Button",
                "PLAY",
                new Vector3(0f, playY, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            playButton.transform.SetParent(_playSheetRoot);
            playButton.AddComponent<PrototypeClickTarget>().Initialize(ConfirmPlaySheet, pressSquash: true);

            var closeButton = CreateSummitTextButton(
                "Home Play Close Button",
                "CLOSE",
                new Vector3(0f, playY - AreYouSureButtonSpacing, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            closeButton.transform.SetParent(_playSheetRoot);
            closeButton.AddComponent<PrototypeClickTarget>().Initialize(HidePlaySheet, pressSquash: true);

            SetPlaySheetVisible(false);
        }

        private void ShowPlaySheet()
        {
            LoadCampaignProgress();
            GetAreYouSurePanelWorldSize(out var panelWidth, out var panelHeight);
            SetLayeredText(_playSheetTitleText, PrototypeVisualMetrics.CampaignLevelLabel(_selectedCampaignLevelId));
            FitCaption(
                _playSheetTitleText,
                panelWidth * 0.78f,
                panelHeight * 0.22f,
                0.28f,
                PrototypeVisualMetrics.OverlayTitleSize);
            SetDailyPayoutVisible(false);
            HideMissionsHub();
            SetPlaySheetVisible(true);
        }

        private void ConfirmPlaySheet()
        {
            HidePlaySheet();
            StartCampaignLevel(_selectedCampaignLevelId);
        }

        private void HidePlaySheet()
        {
            SetPlaySheetVisible(false);
        }

        private void SetPlaySheetVisible(bool visible)
        {
            _playSheetVisible = visible;
            if (_playSheetRoot != null)
            {
                _playSheetRoot.gameObject.SetActive(visible);
            }
        }

        private void CreateEndConfirmationOverlay()
        {
            _endConfirmRoot = new GameObject("End Confirmation Overlay").transform;
            _endConfirmRoot.SetParent(_uiRoot);

            CreateDimScrim(_endConfirmRoot, "End Confirmation Dim Scrim", ModalScrimSortingOrder);

            GetAreYouSurePanelWorldSize(out var panelWidth, out var panelHeight);
            PlaceOverlayPanel(
                _endConfirmRoot,
                "Are You Sure Overlay Art",
                PrototypeSpriteFactory.CreateOverlayDialogSprite(),
                Vector3.zero,
                new Vector2(panelWidth, panelHeight));

            var title = CreateLogoLettering(
                _endConfirmRoot,
                "ARE YOU SURE?",
                new Vector3(0f, panelHeight * 0.26f, -0.9f),
                PrototypeVisualMetrics.OverlayDialogTitleSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Ivory);
            title.gameObject.name = "Are You Sure Title";
            FitCaption(
                title,
                panelWidth * 0.86f,
                panelHeight * 0.22f,
                0.28f,
                PrototypeVisualMetrics.OverlayDialogTitleSize);

            var yesY = -panelHeight * 0.04f;
            var yesButton = CreateSummitTextButton(
                "End Yes Button",
                "YES",
                new Vector3(0f, yesY, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            yesButton.transform.SetParent(_endConfirmRoot);
            yesButton.AddComponent<PrototypeClickTarget>().Initialize(ConfirmEndRound, pressSquash: true);

            var noButton = CreateSummitTextButton(
                "End No Button",
                "NO",
                new Vector3(0f, yesY - AreYouSureButtonSpacing, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            noButton.transform.SetParent(_endConfirmRoot);
            noButton.AddComponent<PrototypeClickTarget>().Initialize(HideEndConfirmation, pressSquash: true);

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
            _resultsButtonsGroup = CreateUiGroup(_resultsRoot, "Results Buttons Group");

            GetResultsPanelWorldSize(out var panelWidth, out var panelHeight);
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var background = CreateSprite(
                "Round Over Background",
                PrototypeSpriteFactory.CreateFeltSprite(),
                Vector3.forward * 0.84f,
                300,
                1f);
            background.transform.SetParent(_resultsPanelRoot);
            SetSpriteWorldSize(background, worldWidth, PrototypeVisualMetrics.PortraitWorldHeight);
            var backgroundCollider = background.gameObject.AddComponent<BoxCollider2D>();
            backgroundCollider.isTrigger = true;
            backgroundCollider.size = new Vector2(worldWidth, PrototypeVisualMetrics.PortraitWorldHeight);
            background.gameObject.AddComponent<PrototypeClickTarget>().Initialize(() => { });

            PlaceOverlayPanel(
                _resultsPanelRoot,
                "Round Over Overlay Art",
                PrototypeSpriteFactory.CreateOverlayResultsSprite(),
                new Vector3(0f, ResultsOverlayCenterY, -0.92f),
                new Vector2(panelWidth, panelHeight),
                320);

            var wells = PrototypeVisualMetrics.OverlayResultsWellFracY;
            _resultsTitleText = CreateLogoLettering(
                _resultsTitleGroup,
                "ROUND OVER",
                OverlayPoint(PrototypeVisualMetrics.OverlayResultsTitleFracY, panelHeight, ResultsOverlayCenterY),
                0.26f,
                350,
                SummitEnamelTone.Ivory);
            _resultsTitleText.gameObject.name = "Results Title";
            FitCaption(
                _resultsTitleText,
                panelWidth * 0.78f,
                panelHeight * 0.028f,
                0.16f,
                0.26f);

            _resultsTargetLabelText = CreateOverlayWellLabel(
                _resultsTargetGroup,
                "TARGET SCORE",
                wells[0],
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayWellLabelSize,
                350);
            _resultsTargetLabelText.gameObject.name = "Results Target Label";
            _resultsTargetText = CreateOverlayWellValue(
                _resultsTargetGroup,
                "0",
                wells[0],
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayFatWellValueSize,
                350);

            _resultsFinalLabelText = CreateOverlayWellLabel(
                _resultsScoreGroup,
                "FINAL SCORE",
                wells[1],
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayWellLabelSize,
                350);
            _resultsFinalScoreText = CreateOverlayWellValue(
                _resultsScoreGroup,
                "0",
                wells[1],
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayFatWellValueSize,
                350);

            _resultsRankText = CreateLogoLettering(
                _resultsScoreGroup,
                "",
                new Vector3(
                    0f,
                    ResultsOverlayCenterY - panelHeight * 0.5f - PrototypeVisualMetrics.OverlayResultsRankGap,
                    -0.9f),
                0.16f,
                350,
                SummitEnamelTone.Gold);
            _resultsRankText.gameObject.name = "Results Rank";
            _resultsRankText.textWrappingMode = TextWrappingModes.NoWrap;
            _resultsRankText.rectTransform.sizeDelta = new Vector2(panelWidth * 0.78f, 0.4f);

            _breakdownRoot = new GameObject("Score Breakdown").transform;
            _breakdownRoot.SetParent(_resultsRoot);
            _breakdownMatchesText = CreateOverlayBreakdownRow("MATCHES", wells[2], panelWidth, panelHeight);
            _breakdownStreakText = CreateOverlayBreakdownRow("STREAK BONUS", wells[3], panelWidth, panelHeight);
            _breakdownRedrawText = CreateOverlayBreakdownRow("REDRAW COST", wells[4], panelWidth, panelHeight);
            _breakdownStonesText = CreateOverlayBreakdownRow("TILES REMAINING", wells[5], panelWidth, panelHeight);
            _breakdownCompletionText = CreateOverlayBreakdownRow("COMPLETION BONUS", wells[6], panelWidth, panelHeight);
            _breakdownTimeText = CreateOverlayBreakdownRow(
                "TIME BONUS",
                wells[7],
                panelWidth,
                panelHeight);

            var buttonY = ResultsButtonsY();
            var resultsButtonSize = new Vector2(2.72f, 1.08f);
            var tryAgainButton = CreateSummitTextButton(
                "Try Again Button",
                "TRY AGAIN",
                new Vector3(-1.90f, buttonY, -0.9f),
                360,
                resultsButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize,
                expandToFitLabel: false);
            tryAgainButton.transform.SetParent(_resultsButtonsGroup);
            tryAgainButton.AddComponent<PrototypeClickTarget>().Initialize(StartRetryRound, pressSquash: true);
            _resultsTryAgainButton = tryAgainButton;

            var homeButton = CreateSummitTextButton(
                "Results Home Button",
                "HOME",
                new Vector3(1.90f, buttonY, -0.9f),
                360,
                resultsButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize,
                expandToFitLabel: false);
            homeButton.transform.SetParent(_resultsButtonsGroup);
            homeButton.AddComponent<PrototypeClickTarget>().Initialize(ReturnHome, pressSquash: true);
            _resultsHomeButton = homeButton;

            SetResultsButtonsInteractable(false);
            SetResultsVisible(false);
        }

        private TextMeshPro CreateOverlayBreakdownRow(string label, float fracFromTop, float panelWidth, float panelHeight)
        {
            var labelFace = CreateOverlayWellLabel(
                _breakdownRoot,
                label,
                fracFromTop,
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayBreakdownLabelSize,
                350);
            labelFace.gameObject.name = label + " Label";
            var valueFace = CreateOverlayWellValue(
                _breakdownRoot,
                "0",
                fracFromTop,
                panelWidth,
                panelHeight,
                ResultsOverlayCenterY,
                PrototypeVisualMetrics.OverlayBreakdownValueSize,
                350);
            valueFace.gameObject.name = label + " Value";
            return valueFace;
        }

        private enum SummitTextPreset
        {
            Gold,
            WarningRed
        }

        private void ApplySummitTextStyle(TextMeshPro text, SummitTextPreset preset)
        {
            if (text == null)
            {
                return;
            }

            var alpha = text.color.a;
            text.font = DisplayFontAsset();
            text.alignment = TextAlignmentOptions.Center;
            text.horizontalAlignment = HorizontalAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.fontStyle = FontStyles.Normal;
            text.characterSpacing = 0f;
            text.extraPadding = true;
            SummitEnamelText.ApplySingleLayerFinish(
                text,
                preset == SummitTextPreset.WarningRed ? SummitEnamelTone.Life : SummitEnamelTone.Gold);
            var color = text.color;
            color.a *= alpha;
            text.color = color;
        }

        private static Vector3 OverlayPoint(float fracFromTop, float panelHeight, float centerY = 0f, float z = -0.9f)
        {
            return new Vector3(0f, centerY + (0.5f - fracFromTop) * panelHeight, z);
        }

        private static float ResultsButtonsY()
        {
            GetResultsPanelWorldSize(out _, out var panelHeight);
            return ResultsOverlayCenterY - panelHeight * 0.5f - PrototypeVisualMetrics.OverlayResultsButtonsGap;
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

        private static void GetAreYouSurePanelWorldSize(out float width, out float height)
        {
            GetOverlayPanelWorldSize(
                PrototypeVisualMetrics.OverlayDialogWidthFraction,
                PrototypeVisualMetrics.OverlayDialogHeightToWidth,
                out width,
                out height);
        }

        private static void GetSettingsPanelWorldSize(out float width, out float height)
        {
            GetOverlayPanelWorldSize(
                PrototypeVisualMetrics.OverlaySettingsWidthFraction,
                PrototypeVisualMetrics.OverlaySettingsHeightToWidth,
                out width,
                out height);
        }

        private static void GetResultsPanelWorldSize(out float width, out float height)
        {
            GetOverlayPanelWorldSize(
                PrototypeVisualMetrics.OverlayResultsWidthFraction,
                PrototypeVisualMetrics.OverlayResultsHeightToWidth,
                out width,
                out height);
        }

        private static void GetOverlayPanelWorldSize(float widthFraction, float heightToWidth, out float width, out float height)
        {
            var screenWorldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            width = screenWorldWidth * widthFraction;
            height = width * heightToWidth;
        }

        private SpriteRenderer PlaceOverlayPanel(Transform parent, string name, Sprite sprite, Vector3 position, Vector2 size, int sortingOrder = ModalPanelSortingOrder)
        {
            var overlay = CreateSprite(name, sprite, position, sortingOrder, 1f);
            overlay.transform.SetParent(parent, worldPositionStays: true);
            if (sprite != null && sprite.border.sqrMagnitude > 0f)
            {
                overlay.drawMode = SpriteDrawMode.Sliced;
                overlay.transform.localScale = Vector3.one;
                overlay.size = size;
            }
            else
            {
                SetSpriteWorldSize(overlay, size.x, size.y);
            }
            return overlay;
        }

        private TextMeshPro CreateOverlayWellLabel(
            Transform parent,
            string label,
            float fracFromTop,
            float panelWidth,
            float panelHeight,
            float centerY,
            float textSize,
            int sortingOrder = ModalButtonSortingOrder)
        {
            var face = CreateLogoLettering(
                parent,
                label,
                OverlayPoint(fracFromTop, panelHeight, centerY) + new Vector3(-panelWidth * 0.16f, 0f, 0f),
                textSize,
                sortingOrder,
                SummitEnamelTone.Ivory);
            FitCaption(face, panelWidth * 0.48f, panelHeight * 0.09f, textSize * 0.70f, textSize);
            return face;
        }

        private TextMeshPro CreateOverlayWellValue(
            Transform parent,
            string value,
            float fracFromTop,
            float panelWidth,
            float panelHeight,
            float centerY,
            float textSize,
            int sortingOrder = ModalButtonSortingOrder)
        {
            var face = CreateLogoLettering(
                parent,
                value,
                OverlayPoint(fracFromTop, panelHeight, centerY) + new Vector3(panelWidth * 0.22f, 0f, 0f),
                textSize,
                sortingOrder,
                SummitEnamelTone.Gold);
            FitCaption(face, panelWidth * 0.30f, panelHeight * 0.09f, textSize * 0.70f, textSize);
            return face;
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

        private void CreateSettingsOverlay()
        {
            LoadSettings();

            _settingsRoot = new GameObject("Settings Overlay").transform;
            _settingsRoot.SetParent(_uiRoot);

            CreateDimScrim(_settingsRoot, "Settings Dim Scrim", ModalScrimSortingOrder);

            GetSettingsPanelWorldSize(out var panelWidth, out var panelHeight);
            PlaceOverlayPanel(
                _settingsRoot,
                "Settings Overlay Art",
                PrototypeSpriteFactory.CreateOverlaySettingsSprite(),
                Vector3.zero,
                new Vector2(panelWidth, panelHeight));

            var title = CreateLogoLettering(
                _settingsRoot,
                "SETTINGS",
                OverlayPoint(PrototypeVisualMetrics.OverlaySettingsTitleFracY, panelHeight),
                PrototypeVisualMetrics.OverlayTitleSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Ivory);
            title.gameObject.name = "Settings Title";
            FitCaption(title, panelWidth * 0.78f, panelHeight * 0.12f, 0.28f, PrototypeVisualMetrics.OverlayTitleSize);

            var wells = PrototypeVisualMetrics.OverlaySettingsWellFracY;
            CreateOverlayWellLabel(
                _settingsRoot,
                "MUSIC",
                wells[0],
                panelWidth,
                panelHeight,
                0f,
                PrototypeVisualMetrics.OverlayWellLabelSize).gameObject.name = "Settings Music Label";
            CreateOverlayWellLabel(
                _settingsRoot,
                "SOUND FX",
                wells[1],
                panelWidth,
                panelHeight,
                0f,
                PrototypeVisualMetrics.OverlayWellLabelSize).gameObject.name = "Settings Sound Label";
            CreateOverlayWellLabel(
                _settingsRoot,
                "VIBRATIONS",
                wells[2],
                panelWidth,
                panelHeight,
                0f,
                PrototypeVisualMetrics.OverlayWellLabelSize).gameObject.name = "Settings Vibrations Label";
            _musicValueText = CreateSettingsToggle(
                "Music Setting",
                OverlayPoint(wells[0], panelHeight) + new Vector3(panelWidth * 0.22f, 0f, 0f),
                ToggleMusic);
            _soundValueText = CreateSettingsToggle(
                "Sound Setting",
                OverlayPoint(wells[1], panelHeight) + new Vector3(panelWidth * 0.22f, 0f, 0f),
                ToggleSound);
            _vibrationsValueText = CreateSettingsToggle(
                "Vibrations Setting",
                OverlayPoint(wells[2], panelHeight) + new Vector3(panelWidth * 0.22f, 0f, 0f),
                ToggleVibrations);

            var closeButton = CreateSummitTextButton(
                "Settings Close Button",
                "CLOSE",
                OverlayPoint(PrototypeVisualMetrics.OverlaySettingsCloseFracY, panelHeight),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            closeButton.transform.SetParent(_settingsRoot);
            closeButton.AddComponent<PrototypeClickTarget>().Initialize(HideSettingsOverlay, pressSquash: true);

            RefreshSettingsLabels();
            SetSettingsVisible(false);
        }



        private void CreateAccountDeleteOverlay()
        {
            _accountDeleteRoot = new GameObject("Account Delete Overlay").transform;
            _accountDeleteRoot.SetParent(_uiRoot);

            CreateDimScrim(_accountDeleteRoot, "Account Delete Dim Scrim", ModalScrimSortingOrder);

            GetAreYouSurePanelWorldSize(out var panelWidth, out var panelHeight);
            PlaceOverlayPanel(
                _accountDeleteRoot,
                "Account Delete Overlay Art",
                PrototypeSpriteFactory.CreateOverlayDialogSprite(),
                Vector3.zero,
                new Vector2(panelWidth, panelHeight));

            var title = CreateLogoLettering(
                _accountDeleteRoot,
                "DELETE ACCOUNT?",
                new Vector3(0f, panelHeight * 0.26f, -0.9f),
                PrototypeVisualMetrics.OverlayDialogTitleSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Ivory);
            title.gameObject.name = "Account Delete Title";
            FitCaption(
                title,
                panelWidth * 0.86f,
                panelHeight * 0.22f,
                0.24f,
                PrototypeVisualMetrics.OverlayDialogTitleSize);

            var yesY = -panelHeight * 0.04f;
            var yesButton = CreateSummitTextButton(
                "Account Delete Yes Button",
                "YES",
                new Vector3(0f, yesY, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            yesButton.transform.SetParent(_accountDeleteRoot);
            yesButton.AddComponent<PrototypeClickTarget>().Initialize(ConfirmDeleteAccount, pressSquash: true);

            var noButton = CreateSummitTextButton(
                "Account Delete No Button",
                "NO",
                new Vector3(0f, yesY - AreYouSureButtonSpacing, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            noButton.transform.SetParent(_accountDeleteRoot);
            noButton.AddComponent<PrototypeClickTarget>().Initialize(HideAccountDeleteOverlay, pressSquash: true);

            _accountDeleteRoot.gameObject.SetActive(false);
        }

        private void CreateDailyPayoutOverlay()
        {
            _dailyPayoutRoot = new GameObject("Daily Payout Overlay").transform;
            _dailyPayoutRoot.SetParent(_uiRoot);

            CreateDimScrim(_dailyPayoutRoot, "Daily Payout Dim Scrim", ModalScrimSortingOrder);

            GetAreYouSurePanelWorldSize(out var panelWidth, out var panelHeight);
            PlaceOverlayPanel(
                _dailyPayoutRoot,
                "Daily Payout Overlay Art",
                PrototypeSpriteFactory.CreateOverlayDialogSprite(),
                Vector3.zero,
                new Vector2(panelWidth, panelHeight));

            _dailyPayoutTitleText = CreateLogoLettering(
                _dailyPayoutRoot,
                "YOU WON",
                new Vector3(0f, panelHeight * 0.26f, -0.9f),
                PrototypeVisualMetrics.OverlayDialogTitleSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Ivory);
            _dailyPayoutTitleText.gameObject.name = "Daily Payout Title";

            _dailyPayoutLineText = CreateLogoLettering(
                _dailyPayoutRoot,
                "",
                new Vector3(0f, -0.04f, -0.9f),
                PrototypeVisualMetrics.OverlayWellValueSize,
                ModalButtonSortingOrder,
                SummitEnamelTone.Gold);

            var okButton = CreateSummitTextButton(
                "Daily Payout Ok Button",
                "OK",
                new Vector3(0f, -panelHeight * 0.22f, -0.9f),
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayDialogButtonSize,
                PrototypeVisualMetrics.OverlayButtonLabelSize);
            okButton.transform.SetParent(_dailyPayoutRoot);
            okButton.AddComponent<PrototypeClickTarget>().Initialize(HideDailyPayoutOverlay, pressSquash: true);

            SetDailyPayoutVisible(false);
        }

        private void CreateTutorialOverlay()
        {
            _tutorialRoot = new GameObject("Tutorial Overlay").transform;
            _tutorialRoot.SetParent(_uiRoot);

            CreateDimScrim(_tutorialRoot, "Tutorial Dim Scrim", TutorialScrimSortingOrder);
            var scrim = _tutorialRoot.Find("Tutorial Dim Scrim");
            if (scrim != null)
            {
                _tutorialScrimCollider = scrim.GetComponent<Collider2D>();
                var target = scrim.GetComponent<PrototypeClickTarget>();
                if (target != null)
                {
                    target.Initialize(OnTutorialContinue);
                }
            }

            var card = CreateSprite(
                "Tutorial Card",
                PrototypeSpriteFactory.CreateRoundedSprite(
                    SolivereTheme.Sapphire,
                    SolivereTheme.Gold,
                    12f,
                    512,
                    256,
                    128f),
                new Vector3(0f, 6.15f, -0.82f),
                TutorialPanelSortingOrder,
                1f);
            card.transform.SetParent(_tutorialRoot, worldPositionStays: true);
            SetSpriteWorldSize(card, 6.9f, 2.35f);

            _tutorialTitleText = CreateLogoLettering(
                _tutorialRoot,
                "TUTORIAL",
                new Vector3(0f, 6.72f, -0.9f),
                0.26f,
                TutorialButtonSortingOrder,
                SummitEnamelTone.Gold);
            _tutorialTitleText.gameObject.name = "Tutorial Title";

            _tutorialBodyText = CreateLogoLettering(
                _tutorialRoot,
                "",
                new Vector3(0f, 6.18f, -0.9f),
                0.18f,
                TutorialButtonSortingOrder,
                SummitEnamelTone.Ivory);
            _tutorialBodyText.gameObject.name = "Tutorial Body";
            _tutorialBodyText.textWrappingMode = TextWrappingModes.Normal;
            _tutorialBodyText.overflowMode = TextOverflowModes.Overflow;
            _tutorialBodyText.rectTransform.sizeDelta = new Vector2(6.2f, 1.15f);
            _tutorialBodyText.alignment = TextAlignmentOptions.Center;

            _tutorialContinueButton = CreateSummitTextButton(
                "Tutorial Continue Button",
                "CONTINUE",
                new Vector3(0f, 5.42f, -0.92f),
                TutorialButtonSortingOrder,
                new Vector2(2.5f, 0.72f));
            _tutorialContinueButton.transform.SetParent(_tutorialRoot, worldPositionStays: true);
            _tutorialContinueButton.AddComponent<PrototypeClickTarget>().Initialize(OnTutorialContinue, pressSquash: true);

            _tutorialSkipButton = CreateSummitTextButton(
                "Tutorial Skip Button",
                "SKIP",
                new Vector3(2.55f, 6.78f, -0.92f),
                TutorialButtonSortingOrder,
                new Vector2(1.35f, 0.58f),
                0.16f);
            _tutorialSkipButton.transform.SetParent(_tutorialRoot, worldPositionStays: true);
            _tutorialSkipButton.AddComponent<PrototypeClickTarget>().Initialize(OnTutorialSkip, pressSquash: true);

            SetTutorialVisible(false);
        }

        private void RefreshTutorialCoach()
        {
            if (!_tutorialMode || _tutorialSession == null || _tutorialRoot == null)
            {
                SetTutorialVisible(false);
                return;
            }

            if (_tutorialSession.IsComplete)
            {
                CompleteTutorial();
                return;
            }

            SetTutorialVisible(true);
            var step = _tutorialSession.Current;
            if (step == null)
            {
                CompleteTutorial();
                return;
            }

            SetLayeredText(_tutorialTitleText, step.title);
            SetLayeredText(_tutorialBodyText, step.body);
            var infoStep = step.requiredAction == TutorialAction.None;
            if (_tutorialContinueButton != null)
            {
                _tutorialContinueButton.SetActive(infoStep);
            }

            if (_tutorialScrimCollider != null)
            {
                _tutorialScrimCollider.enabled = infoStep;
            }
        }

        private void OnTutorialContinue()
        {
            if (!_tutorialMode || _tutorialSession == null)
            {
                return;
            }

            if (!_tutorialSession.TryAcknowledge())
            {
                return;
            }

            PlaySound("button_tap");
            RefreshTutorialCoach();
        }

        private void OnTutorialSkip()
        {
            if (!_tutorialMode)
            {
                return;
            }

            LoadProfile();
            TutorialFlow.Skip(_profile, _economy);
            SaveProfile();
            PlaySound("button_tap");
            HideTutorialCoach();
            _tutorialMode = false;
            _tutorialSession = null;
            _ended = true;
            _timerRunning = false;
            ReturnHome();
        }

        private void CompleteTutorial()
        {
            LoadProfile();
            TutorialFlow.Complete(_profile, _economy);
            SaveProfile();
            HideTutorialCoach();
            _tutorialMode = false;
            _tutorialSession = null;
            _ended = true;
            _timerRunning = false;
            ReturnHome();
        }

        private void AbandonTutorial()
        {
            HideTutorialCoach();
            _tutorialMode = false;
            _tutorialSession = null;
            _ended = true;
            _timerRunning = false;
            ReturnHome();
        }

        private void HideTutorialCoach()
        {
            SetTutorialVisible(false);
        }

        private void SetTutorialVisible(bool visible)
        {
            if (_tutorialRoot != null)
            {
                _tutorialRoot.gameObject.SetActive(visible);
            }
        }

        private bool RejectTutorialAction(TutorialAction action, int tileId = 0, int otherTileId = 0)
        {
            if (!_tutorialMode || _tutorialSession == null || !_tutorialSession.IsOpen)
            {
                return false;
            }

            if (_tutorialSession.Allows(action, tileId, otherTileId))
            {
                return false;
            }

            PlayHaptic(SummitHapticKind.Warning);
            return true;
        }

        private void RecordTutorialAction(TutorialAction action, int tileId = 0, int otherTileId = 0)
        {
            if (!_tutorialMode || _tutorialSession == null)
            {
                return;
            }

            if (!_tutorialSession.TryRecord(action, tileId, otherTileId))
            {
                return;
            }

            RefreshTutorialCoach();
        }

        private void TryClaimYesterdayDailyPayout()
        {
            LoadProfile();
            if (_dailyPayoutClaimInFlight || !DailyPayout.ShouldAttempt(_profile, DateTime.UtcNow))
            {
                return;
            }

            _dailyPayoutClaimInFlight = true;
            StartCoroutine(ClaimYesterdayDailyPayoutRoutine());
        }

        private System.Collections.IEnumerator ClaimYesterdayDailyPayoutRoutine()
        {
            var dateKey = _profile != null ? _profile.daily.playedDateKey : "";
            var playerId = _profile != null ? _profile.installId : "";
            var query = DailyLeaderboardQuery.Fail;
            var done = false;
            DailyLeaderboardClient.GetArchivedStanding(playerId, dateKey, result =>
            {
                query = result;
                done = true;
            });

            while (!done)
            {
                yield return null;
            }

            _dailyPayoutClaimInFlight = false;
            if (!query.Succeeded || !_homeVisible)
            {
                yield break;
            }

            LoadProfile();
            var settled = DailyPayout.Settle(_profile, _economy, dateKey, query.Standing);
            PlayerProfiles.DiscardExpiredDailyReview(_profile, DateTime.UtcNow);
            if (settled.Claimed)
            {
                SaveProfile();
            }

            RefreshHomeCoinLabel();
            if (!settled.ShowsOverlay)
            {
                yield break;
            }

            ShowDailyPayoutOverlay(DailyPayout.FormatTitle(settled.Rank), DailyPayout.FormatLine(settled.Rank, settled.Coins));
        }

        private void ShowDailyPayoutOverlay(string title, string line)
        {
            if (_dailyPayoutTitleText != null)
            {
                SetLayeredText(_dailyPayoutTitleText, title ?? "YOU WON");
            }

            if (_dailyPayoutLineText != null)
            {
                SetLayeredText(_dailyPayoutLineText, line ?? "");
            }

            SetDailyPayoutVisible(true);
            PlayHaptic(SummitHapticKind.Success);
            PlaySound("game_complete");
            StartCoroutine(PulseDailyPayoutChrome());
            StartCoroutine(PulseHomeCoinChrome());
        }

        private void HideDailyPayoutOverlay()
        {
            PlaySound("button_tap");
            SetDailyPayoutVisible(false);
        }

        private void SetDailyPayoutVisible(bool visible)
        {
            _dailyPayoutVisible = visible;
            if (_dailyPayoutRoot != null)
            {
                _dailyPayoutRoot.gameObject.SetActive(visible);
            }
        }

        private System.Collections.IEnumerator PulseDailyPayoutChrome()
        {
            if (_dailyPayoutRoot == null)
            {
                yield break;
            }

            var root = _dailyPayoutRoot;
            var baseScale = Vector3.one;
            var elapsed = 0f;
            const float duration = 0.55f;
            while (elapsed < duration && _dailyPayoutVisible)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var bump = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
                root.localScale = baseScale * bump;
                yield return null;
            }

            if (_dailyPayoutRoot != null)
            {
                _dailyPayoutRoot.localScale = Vector3.one;
            }
        }

        private System.Collections.IEnumerator PulseHomeCoinChrome()
        {
            if (_homeCoinRoot == null)
            {
                yield break;
            }

            var root = _homeCoinRoot;
            var baseScale = Vector3.one;
            var elapsed = 0f;
            const float duration = 0.48f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                root.localScale = baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.10f);
                yield return null;
            }

            root.localScale = Vector3.one;
        }

        private TextMeshPro CreateSettingsToggle(string name, Vector3 position, System.Action onClick)
        {
            var button = CreateSummitTextButton(
                name,
                "OFF",
                position,
                ModalButtonSortingOrder,
                PrototypeVisualMetrics.OverlayToggleSize,
                PrototypeVisualMetrics.OverlayToggleLabelSize);
            button.transform.SetParent(_settingsRoot);
            button.AddComponent<PrototypeClickTarget>().Initialize(onClick, pressSquash: true);
            return button.GetComponentInChildren<TextMeshPro>(true);
        }

        private void ShowSettingsOverlay()
        {
            if (_clearCelebrationActive)
            {
                return;
            }

            ClearSelection();
            _pressedTile = null;
            _dragTile = null;
            _pointerPressed = false;
            _settingsOpenedFromHome = _screenState == PrototypeScreenState.Home;
            HidePlaySheet();
            SetDailyPayoutVisible(false);
            RefreshSettingsLabels();
            SetSettingsVisible(true);
        }

        private void ShowHome()
        {
            ReturnHome();
        }

        private void ReturnHome()
        {
            TickEconomy();
            StopAllCoroutines();
            ResetTransientPresentation();
            _progressRoutine = null;
            _hudScoreRoutine = null;
            _progressImpactRoutine = null;
            _resultsRevealRoutine = null;
            _clearCelebrationRoutine = null;
            TeardownClearCelebration();
            ClearSelection();
            _round = null;
            _roundSession?.Close();
            _roundSession = null;
            _ended = true;
            _inputLocked = false;
            _visualInputLockCount = 0;
            _pointerPressed = false;
            _pressedTile = null;
            _dragTile = null;
            _dailyMode = false;
            _tutorialMode = false;
            _tutorialSession = null;
            SetTutorialVisible(false);
            _reviewingDailyStatus = false;
            _settingsOpenedFromHome = false;
            _dailyPayoutClaimInFlight = false;
            _dailySubmitRetryInFlight = false;
            HidePlaySheet();
            HideMissionsHub();
            HideProfileHub();
            HideStatsHub();
            SetDailyPayoutVisible(false);
            ApplyHudModeLayout();

            foreach (Transform child in _tilesRoot)
            {
                Destroy(child.gameObject);
            }

            _viewsByTileId.Clear();
            SetEndConfirmVisible(false);
            SetAccountDeleteVisible(false);
            SetResultsVisible(false);
            SetSettingsVisible(false);
            SetHomeVisible(true);
            SelectHomeHubTab(HomeHubTab.Home);
            if (_pendingHomeClimbPulse)
            {
                _pendingHomeClimbPulse = false;
                StartCoroutine(PulseHomeClimbChrome());
            }

            if (_scoreText != null)
            {
                SetLayeredText(_scoreText, "0");
            }

            if (_timerText != null)
            {
                SetLayeredText(_timerText, "4:00");
                ResetTimerUrgencyVisual();
            }

            if (_messageText != null)
            {
                _messageText.text = "";
            }

            _displayedHudScore = 0;
            _progressGoalCelebrated = false;
            SetProgressBarImmediate(0f);
            SetHudScoreImmediate(0);
            WarmUpDailyLeaderboard();
            LoadProfile();
            PlayerProfiles.DiscardExpiredDailyReview(_profile, DateTime.UtcNow);
            SaveProfile();
            RefreshHomeLivesLabel();
            RefreshHomeCoinLabel();
            TryFlushPendingDailySubmit();
            TryClaimYesterdayDailyPayout();
        }

        private void SetHomeVisible(bool visible)
        {
            if (!visible)
            {
                HidePlaySheet();
                HideMissionsHub();
                HideProfileHub();
                HideStatsHub();
            }

            SetScreenState(visible ? PrototypeScreenState.Home : PrototypeScreenState.Playing);
            if (visible)
            {
                RefreshHomeLevelButton();
                RefreshDailyPuzzleButton(DateTime.UtcNow);
            }
        }

        private System.Collections.IEnumerator PulseHomeClimbChrome()
        {
            if (_homeLevelButton == null)
            {
                yield break;
            }

            var root = _homeLevelButton.transform;
            var baseScale = root.localScale;
            var elapsed = 0f;
            const float duration = 0.42f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var bump = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                root.localScale = baseScale * bump;
                yield return null;
            }

            root.localScale = baseScale;
        }

        private void SetScreenState(PrototypeScreenState state)
        {
            _screenState = state;
            _homeVisible = state == PrototypeScreenState.Home;
            _settingsVisible = state == PrototypeScreenState.Settings;
            _endConfirmVisible = state == PrototypeScreenState.EndConfirmation;
            _accountDeleteVisible = state == PrototypeScreenState.AccountDelete;
            _resultsVisible = state == PrototypeScreenState.Results;

            if (_homeRoot != null)
            {
                _homeRoot.gameObject.SetActive(
                    _homeVisible ||
                    ((_settingsVisible || _accountDeleteVisible) && _settingsOpenedFromHome));
            }

            if (_settingsRoot != null)
            {
                _settingsRoot.gameObject.SetActive(_settingsVisible);
            }

            if (_accountDeleteRoot != null)
            {
                _accountDeleteRoot.gameObject.SetActive(_accountDeleteVisible);
            }

            if (_endConfirmRoot != null)
            {
                _endConfirmRoot.gameObject.SetActive(_endConfirmVisible);
            }

            if (_resultsRoot != null)
            {
                _resultsRoot.gameObject.SetActive(_resultsVisible);
            }

            if (!_homeVisible)
            {
                _dailyPayoutVisible = false;
            }

            if (_dailyPayoutRoot != null)
            {
                _dailyPayoutRoot.gameObject.SetActive(_dailyPayoutVisible);
            }

            SetPlayHudVisible(_screenState == PrototypeScreenState.Playing);
        }

        private void SetPlayHudVisible(bool visible)
        {
            if (_timerHudRoot != null)
            {
                _timerHudRoot.gameObject.SetActive(visible);
            }

            if (_endButton != null)
            {
                _endButton.SetActive(visible);
            }

            if (_settingsButton != null)
            {
                _settingsButton.SetActive(visible);
            }

            if (_dividerRenderer != null)
            {
                _dividerRenderer.gameObject.SetActive(visible);
            }

            if (_progressFillRenderer != null)
            {
                _progressFillRenderer.gameObject.SetActive(visible);
            }

            if (_scoreText != null)
            {
                _scoreText.gameObject.SetActive(visible);
            }

            if (_playBoosterRoot != null)
            {
                _playBoosterRoot.gameObject.SetActive(visible);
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

        private void CreateHomeMissionsBadge()
        {
            if (_homeMissionsButton == null)
            {
                return;
            }

            var cell = _homeMissionsButton.GetComponent<BoxCollider2D>().size;
            var root = new GameObject("Home Missions Badge");
            root.transform.SetParent(_homeMissionsButton.transform, false);
            root.transform.localPosition = new Vector3(cell.x * 0.36f, cell.y * 0.36f, -0.05f);

            var disc = new GameObject("Home Missions Badge Disc");
            disc.transform.SetParent(root.transform, false);
            var renderer = disc.AddComponent<SpriteRenderer>();
            renderer.sprite = PrototypeSpriteFactory.CreateMissionsBadgeSprite();
            renderer.sortingOrder = 380;
            SetSpriteWorldSize(
                renderer,
                PrototypeVisualMetrics.MissionBadgeSize,
                PrototypeVisualMetrics.MissionBadgeSize);

            _homeMissionsBadgeLabel = CreateLogoLettering(
                root.transform,
                "0",
                new Vector3(0f, 0f, -0.02f),
                0.22f,
                390,
                SummitEnamelTone.Ink);
            _homeMissionsBadgeLabel.gameObject.name = "Home Missions Badge Label";
            FitCaption(
                _homeMissionsBadgeLabel,
                PrototypeVisualMetrics.MissionBadgeSize * 0.72f,
                PrototypeVisualMetrics.MissionBadgeSize * 0.72f,
                0.12f,
                0.22f);

            _homeMissionsBadge = root.transform;
            root.SetActive(false);
        }

        private void ShowMissionsHub()
        {
            HidePlaySheet();
            HideStoreHub();
            HideProfileHub();
            HideStatsHub();
            SetDailyPayoutVisible(false);
            SetHomePlayGridVisible(false);
            if (_homeHubStubRoot != null)
            {
                _homeHubStubRoot.gameObject.SetActive(false);
            }

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out _);
            _missionsFocusPinned = false;
            RefreshMissionsBoard();
            ApplyMissionsWellClip(top, bottom);
            SetMissionsVisible(true);
        }

        private void HideMissionsHub()
        {
            SetMissionsVisible(false);
        }

        private void SetMissionsVisible(bool visible)
        {
            _missionsVisible = visible;
            if (_missionsRoot != null)
            {
                _missionsRoot.gameObject.SetActive(visible);
            }
        }

        private void SelectMission(int index)
        {
            if (index < 0 || index >= _missionStageNodes.Length)
            {
                return;
            }

            _selectedMissionIndex = index;
            _missionsFocusPinned = true;
            RefreshMissionsFocus();
        }

        private void ClaimMissionTier(int index)
        {
            LoadProfile();
            var result = Missions.TryClaim(
                _profile,
                _economy,
                index,
                DateTime.UtcNow,
                _highestUnlockedCampaignLevel);
            if (!result.Success)
            {
                return;
            }

            SaveProfile();
            RefreshHomeCoinLabel();
            RefreshHomeLivesLabel();
            RefreshMissionsBoard();
            RefreshMissionsBadge();
        }

        private void RefreshMissionsBoard()
        {
            if (_missionsRoot == null)
            {
                return;
            }

            LoadProfile();
            var board = Missions.ReadBoard(_profile, DateTime.UtcNow, _highestUnlockedCampaignLevel);
            _missionsShownWindowId = board.Window.Id;
            if (!_missionsFocusPinned)
            {
                _selectedMissionIndex = DefaultMissionFocus(board);
                _missionsFocusPinned = true;
            }

            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCenterY(_camera);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out _, out _, out var width);
            var height = PrototypeVisualMetrics.MissionRowHeight;
            MissionRowLayout(
                width,
                height,
                out _,
                out _,
                out _,
                out var textWidth,
                out _,
                out var barWidth,
                out _,
                out var rewardBox,
                out _);
            var completed = 0;
            for (var i = 0; i < board.Tiers.Length && i < _missionWellRenderers.Length; i++)
            {
                var tier = board.Tiers[i];
                if (tier.Complete)
                {
                    completed++;
                }

                var rowDim = tier.Locked
                    ? Color.Lerp(Color.white, SolivereTheme.Ink, 0.28f)
                    : Color.white;
                var rewardDim = tier.Locked
                    ? Color.Lerp(Color.white, SolivereTheme.Ink, 0.16f)
                    : Color.white;
                if (_missionWellRenderers[i] != null)
                {
                    _missionWellRenderers[i].color = rowDim;
                }

                if (_missionRowPips[i] != null)
                {
                    _missionRowPips[i].color = rowDim;
                }

                if (_missionRewardIcons[i] != null)
                {
                    _missionRewardIcons[i].sprite = PrototypeSpriteFactory.CreateMissionsRewardSprite(tier.Reward);
                    SetSpriteContainWorldSize(_missionRewardIcons[i], rewardBox, rewardBox);
                    _missionRewardIcons[i].color = rewardDim;
                    _missionRewardIcons[i].gameObject.SetActive(true);
                }

                if (_missionStageRewardIcons[i] != null)
                {
                    _missionStageRewardIcons[i].sprite = PrototypeSpriteFactory.CreateMissionsRewardSprite(tier.Reward);
                    SetSpriteContainWorldSize(
                        _missionStageRewardIcons[i],
                        PrototypeVisualMetrics.MissionStageIconSize,
                        PrototypeVisualMetrics.MissionStageIconSize);
                    _missionStageRewardIcons[i].color = rewardDim;
                    _missionStageRewardIcons[i].gameObject.SetActive(true);
                }

                if (_missionStageRewardTexts[i] != null)
                {
                    SetLayeredText(
                        _missionStageRewardTexts[i],
                        MissionCatalog.FormatRewardAmount(tier.Reward));
                    FitCaption(
                        _missionStageRewardTexts[i],
                        PrototypeVisualMetrics.MissionNodeSize + 0.28f,
                        PrototypeVisualMetrics.MissionStageLabelHeight,
                        0.14f,
                        PrototypeVisualMetrics.MissionStageLabelSize);
                    _missionStageRewardTexts[i].gameObject.SetActive(true);
                }

                if (_missionObjectiveTexts[i] != null)
                {
                    SetLayeredText(_missionObjectiveTexts[i], tier.Objective);
                    FitCaption(
                        _missionObjectiveTexts[i],
                        textWidth,
                        PrototypeVisualMetrics.StoreTitleLineHeight,
                        PrototypeVisualMetrics.StoreTitleSize * 0.72f,
                        PrototypeVisualMetrics.StoreTitleSize);
                }

                if (_missionProgressTexts[i] != null)
                {
                    SetLayeredText(_missionProgressTexts[i], tier.ProgressLabel);
                    FitCaption(
                        _missionProgressTexts[i],
                        textWidth,
                        PrototypeVisualMetrics.StoreSubtitleLineHeight,
                        PrototypeVisualMetrics.StoreSubtitleSize * 0.72f,
                        PrototypeVisualMetrics.StoreSubtitleSize);
                }

                ApplyMissionRowProgress(i, tier.ProgressFraction, barWidth);

                if (_missionClaimButtons[i] != null)
                {
                    _missionClaimButtons[i].SetActive(tier.Claimable);
                }
            }

            ApplyMissionRailFill(completed / (float)MissionCatalog.TierCount, width);
            RefreshMissionsFocus();
            RefreshMissionsTimer();
        }

        private void ApplyMissionRowProgress(int index, float fraction, float barWidth)
        {
            var track = _missionProgressTracks[index];
            var fill = _missionProgressFills[index];
            if (track == null || fill == null)
            {
                return;
            }

            var progress = Mathf.Clamp01(fraction);
            fill.enabled = progress > 0.001f;
            if (!fill.enabled)
            {
                return;
            }

            PrototypeSpriteFactory.GetProgressBarChannelWorld(
                track.transform.position,
                barWidth,
                PrototypeVisualMetrics.MissionProgressBarHeight,
                out var channelLeft,
                out var channelWidth,
                out var channelHeight);
            var fillWidth = Mathf.Max(channelHeight, channelWidth * progress);
            SetSlicedSpriteWorldSize(fill, new Vector2(fillWidth, channelHeight));
            fill.transform.position = new Vector3(
                channelLeft.x + fillWidth * 0.5f,
                channelLeft.y,
                track.transform.position.z - 0.01f);
        }

        private void ApplyMissionRailFill(float fraction, float width)
        {
            if (_missionsRailFillRenderer == null)
            {
                return;
            }

            var progress = Mathf.Clamp01(fraction);
            _missionsRailFillRenderer.enabled = progress > 0.001f;
            if (!_missionsRailFillRenderer.enabled)
            {
                return;
            }

            var trackWidth = width * 0.72f;
            var trackHeight = PrototypeVisualMetrics.MissionRailTrackHeight * 0.55f;
            var fillWidth = Mathf.Max(trackHeight, trackWidth * progress);
            SetSlicedSpriteWorldSize(_missionsRailFillRenderer, new Vector2(fillWidth, trackHeight));
            var rail = _missionsRailFillRenderer.transform.parent;
            var center = rail != null ? rail.position : _missionsRailFillRenderer.transform.position;
            _missionsRailFillRenderer.transform.position = new Vector3(
                center.x - trackWidth * 0.5f + fillWidth * 0.5f,
                center.y - 0.08f,
                center.z - 0.01f);
        }

        private void RefreshMissionsFocus()
        {
            for (var i = 0; i < _missionStageNodes.Length; i++)
            {
                var selected = i == _selectedMissionIndex;
                var scale = selected ? 1.12f : 0.94f;
                if (_missionStageNodes[i] != null)
                {
                    _missionStageNodes[i].transform.parent.localScale = new Vector3(scale, scale, 1f);
                }

                if (_missionWellRenderers[i] != null)
                {
                    var row = _missionWellRenderers[i].transform.parent;
                    if (row != null)
                    {
                        row.localScale = selected ? new Vector3(1.02f, 1.02f, 1f) : Vector3.one;
                    }
                }
            }
        }

        private static int DefaultMissionFocus(MissionBoardView board)
        {
            for (var i = 0; i < board.Tiers.Length; i++)
            {
                if (board.Tiers[i].Claimable)
                {
                    return i;
                }
            }

            for (var i = 0; i < board.Tiers.Length; i++)
            {
                if (!board.Tiers[i].Locked && !board.Tiers[i].Claimed)
                {
                    return i;
                }
            }

            return 0;
        }

        private void RefreshMissionsTimer()
        {
            if (_missionsTimerText == null)
            {
                return;
            }

            var now = DateTime.UtcNow;
            var window = MissionWindowSchedule.WindowAt(now);
            if (_missionsVisible && window.Id != _missionsShownWindowId)
            {
                RefreshMissionsBoard();
                RefreshMissionsBadge();
                return;
            }

            SetLayeredText(
                _missionsTimerText,
                "ENDS IN " + MissionWindowSchedule.FormatRemaining(window.Remaining(now)));
        }

        private void RefreshMissionsBadge()
        {
            if (_homeMissionsBadge == null)
            {
                return;
            }

            LoadProfile();
            var board = Missions.ReadBoard(_profile, DateTime.UtcNow, _highestUnlockedCampaignLevel);
            var count = board.ClaimableCount;
            _homeMissionsBadge.gameObject.SetActive(count > 0);
            if (count <= 0 || _homeMissionsBadgeLabel == null)
            {
                return;
            }

            SetLayeredText(_homeMissionsBadgeLabel, count.ToString());
            FitCaption(
                _homeMissionsBadgeLabel,
                PrototypeVisualMetrics.MissionBadgeSize * 0.72f,
                PrototypeVisualMetrics.MissionBadgeSize * 0.72f,
                0.12f,
                0.22f);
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
            LoadProfile();
            _musicEnabled = _profile.settings.music;
            _soundEnabled = _profile.settings.sound;
            _vibrationsEnabled = _profile.settings.vibrations;
        }

        private void SaveSettings()
        {
            LoadProfile();
            _profile.settings.music = _musicEnabled;
            _profile.settings.sound = _soundEnabled;
            _profile.settings.vibrations = _vibrationsEnabled;
            SaveProfile();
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

            RefreshProfileHub();
        }

        private void OnAppleSignInPressed()
        {
            PlaySound("button_tap");
            if (PlayerProfiles.HasLinkedProvider(_profile))
            {
                SignOutLinkedAccount();
                return;
            }

            SetAccountStatus("SIGNING IN...");
            SummitPlatformAuth.SignInWithApple(
                token => LinkPlatformIdentity("apple", token),
                error => SetAccountStatus(error));
        }

        private void OnGoogleSignInPressed()
        {
            PlaySound("button_tap");
            if (PlayerProfiles.HasLinkedProvider(_profile))
            {
                ShowAccountDeleteOverlay();
                return;
            }

            SetAccountStatus("SIGNING IN...");
            SummitPlatformAuth.SignInWithGoogle(
                token => LinkPlatformIdentity("google", token),
                error => SetAccountStatus(error));
        }

        private void LinkPlatformIdentity(string provider, string idToken)
        {
            if (!(DailyLeaderboardClient is UnityDailyLeaderboardClient client) || _profile == null)
            {
                SetAccountStatus("Sign-in is unavailable.");
                return;
            }

            client.LinkIdentity(_profile, provider, idToken, result =>
            {
                if (!result.Ok)
                {
                    SetAccountStatus(string.IsNullOrEmpty(result.Error) ? "Could not link that account." : result.Error);
                    return;
                }

                if (result.RestoredExistingAccount && result.RestoredProfile != null)
                {
                    ApplyRestoredProfile(result.RestoredProfile);
                    SetAccountStatus("RESTORED");
                    RefreshSettingsLabels();
                    return;
                }

                PlayerProfiles.CaptureAuth(_profile, result.PlayerId, result.LinkedProvider);
                SaveProfile();
                RefreshSettingsLabels();
            });
        }

        private void SignOutLinkedAccount()
        {
            if (DailyLeaderboardClient is UnityDailyLeaderboardClient client)
            {
                client.SignOut(_profile);
            }
            else
            {
                PlayerProfiles.ClearLinkedProvider(_profile);
            }

            SaveProfile();
            RefreshSettingsLabels();
        }

        private void ShowAccountDeleteOverlay()
        {
            SetScreenState(PrototypeScreenState.AccountDelete);
        }

        private void HideAccountDeleteOverlay()
        {
            SetScreenState(PrototypeScreenState.Settings);
            RefreshSettingsLabels();
        }

        private void SetAccountDeleteVisible(bool visible)
        {
            SetScreenState(visible ? PrototypeScreenState.AccountDelete : PrototypeScreenState.Playing);
        }

        private void ConfirmDeleteAccount()
        {
            PlaySound("button_tap");
            if (_settingsOpenedFromHome)
            {
                _settingsOpenedFromHome = false;
                SetScreenState(PrototypeScreenState.Home);
            }
            else
            {
                SetScreenState(PrototypeScreenState.Playing);
            }

            if (DailyLeaderboardClient is UnityDailyLeaderboardClient client)
            {
                client.DeleteAccount(_profile, FinishDeletedAccount);
                return;
            }

            FinishDeletedAccount();
        }

        private void FinishDeletedAccount()
        {
            PlayerProfileStore.DeleteAll();
            _profile = null;
            _economy = null;
            LoadProfile();
            if (!_homeVisible)
            {
                ReturnHome();
            }
            else
            {
                RefreshHomeLevelButton();
            }

            WarmUpDailyLeaderboard();
        }

        private void ApplyRestoredProfile(PlayerProfile remote)
        {
            _profile = remote;
            PlayerProfiles.Clamp(_profile);
            _economy = PlayerProfiles.HydrateEconomy(_profile);
            _musicEnabled = _profile.settings.music;
            _soundEnabled = _profile.settings.sound;
            _vibrationsEnabled = _profile.settings.vibrations;
            _highestUnlockedCampaignLevel = _profile.campaign.highestUnlocked;
            _selectedCampaignLevelId = _profile.campaign.selectedLevelId;
            SaveProfile();
            RefreshHomeLevelButton();
        }

        private void SetSummitButtonLabel(GameObject button, string label)
        {
            if (button == null)
            {
                return;
            }

            var text = button.GetComponentInChildren<TextMeshPro>(true);
            if (text != null)
            {
                SetLayeredText(text, label ?? "");
            }
        }

        private void SetAccountStatus(string value)
        {
            if (_accountStatusText != null)
            {
                SetLayeredText(_accountStatusText, value ?? "GUEST");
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

            if (RejectTutorialAction(TutorialAction.Draw))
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
                PlayHaptic(SummitHapticKind.Light);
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
                RecordTutorialAction(TutorialAction.Draw);
            }
        }

        private void Undo()
        {
            if (_tutorialMode || _round == null || _ended)
            {
                return;
            }

            ClearSelection();
            if (!_round.CanUndo)
            {
                PlayHaptic(SummitHapticKind.Warning);
                return;
            }

            var previousPositions = CaptureTileViewPositions();
            var previousActive = CaptureTileViewActive();
            if (!_round.Undo())
            {
                PlayHaptic(SummitHapticKind.Warning);
                return;
            }

            PlayHaptic(SummitHapticKind.Light);
            RefreshAllViews("Undo", arrivalStarts: BuildUndoRewindStarts(previousPositions, previousActive));
            LockVisualInput(PrototypeVisualMetrics.TileArrivalAnimationSeconds);
        }

        private void StoreSelectedInHold()
        {
            if (_selectedTile == null || _round == null || _ended)
            {
                return;
            }

            var selected = _selectedTile;
            var start = selected.transform.position;
            if (RejectTutorialAction(TutorialAction.Hold, selected.TileId))
            {
                return;
            }

            ClearSelection();
            if (_round.StoreHold(selected.TileId).Success)
            {
                StartTimerForPlayerMove();
                PlaySound("hold_add");
                PlayHaptic(SummitHapticKind.Light);
                if (_round.GameFinalized)
                {
                    _clearCelebrationOrigin = start;
                }

                RefreshAllViews("Held", arrivalStarts: ArrivalStarts(selected.TileId, start));
                RecordTutorialAction(TutorialAction.Hold, selected.TileId);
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

            if (_tutorialMode)
            {
                if (reason == "Complete")
                {
                    CompleteTutorial();
                    return;
                }

                AbandonTutorial();
                return;
            }

            _round.FinalizeScore(_remainingSeconds);
            _ended = true;
            _timerRunning = false;
            _inputLocked = false;
            _visualInputLockCount = 0;
            _resultsReason = reason;
            RefreshAllViews(reason + " - Final");
            if (reason == "Ended")
            {
                SettleRound();
                _clearCelebrationOrigin = new Vector3(0f, 1.2f, 0f);
                StartSummitClearCelebration();
                return;
            }

            PlaySound("game_complete");
            PlayHaptic(SummitHapticKind.Success);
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
            // Single rules-to-view sync:
            // 1. Removed tiles pop or hide. They never take the live path.
            // 2. Hidden stock/waste stay inactive unless a recycle/bury animation is in flight.
            // 3. Live tiles are shown at their rules slot, optionally arriving from a start point.
            if (_round == null)
            {
                return;
            }

            foreach (var tile in _round.Tiles)
            {
                var view = _viewsByTileId[tile.Id];
                if (tile.IsRemoved)
                {
                    PresentRemovedTile(view, removalTargets);
                    continue;
                }

                if (!ShouldRenderTile(tile))
                {
                    if (recycleStarts != null && recycleStarts.TryGetValue(tile.Id, out var recycle))
                    {
                        var recycleTarget = RecycleTargetPosition(recycle);
                        var tileWidth = _layout.TileWidth;
                        view.gameObject.SetActive(true);
                        view.SetSprite(PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBackResource));
                        view.SetTargetWorldSize(tileWidth, _layout.TileVisualWidth);
                        view.SetHome(recycleTarget, RecycleEndRotation(recycle.OrderIndex));
                        view.SetSortingOrder(GetRecycleStackSortingOrder(recycle));
                        view.SetTemporarySortingOrder(GetRecycleSortingOrder(recycle));
                        view.SetVisualState(blocked: false, selected: false, dragging: false);
                        view.SetSettledWellScale(WellRestScaleFor(TileZone.Stock));
                        view.AnimateRecycleVacuumFrom(
                            recycle.Start,
                            RecycleSpreadPoint(recycle),
                            recycleTarget,
                            RecycleProfile(recycle, 1f));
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

                view.ClearRemovedState();
                view.gameObject.SetActive(true);
                view.SetSprite(SpriteFor(tile));
                ApplyTileWorldSize(view, _round.GetTileZone(tile.Id));
                var hasArrival = arrivalStarts != null && arrivalStarts.ContainsKey(tile.Id);
                view.SetHome(
                    GetPositionForTile(tile),
                    GetHomeRotationForTile(tile),
                    snapToHome: view != _dragTile && !hasArrival);
                view.SetSortingOrder(GetSortingOrder(tile));
                ApplyVectorTileVisual(view, tile);
                view.SetVisualState(_round.IsBlocked(tile.Id), _selectedTile != null && _selectedTile.TileId == tile.Id, false);
                if (view != _dragTile)
                {
                    view.SetSettledWellScale(WellRestScaleFor(_round.GetTileZone(tile.Id)));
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
                            view.AnimateFrom(start, view.HomePosition, PrototypeVisualMetrics.TileArrivalAnimationSeconds, 0f, 1f, 1f);
                        }
                    }
                    else if (view.ShouldAnimateHomeSnap)
                    {
                        view.AnimateToHome(PrototypeVisualMetrics.TileSnapAnimationSeconds);
                    }
                    else
                    {
                        view.SettleWellRest();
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
            SetLayeredText(_levelText, _tutorialMode ? "TUTORIAL" : (_dailyMode ? "DAILY" : PrototypeVisualMetrics.CampaignLevelLabel(_level.Id)));
            FitCaption(
                _levelText,
                PrototypeVisualMetrics.TimerPlaqueWidth * 0.90f,
                PrototypeVisualMetrics.HudLevelLabelSize * 1.75f,
                PrototypeVisualMetrics.HudLevelLabelSize * 0.5f,
                PrototypeVisualMetrics.HudLevelLabelSize);
            if (_messageText != null)
            {
                _messageText.text = message ?? "";
            }

            RefreshPlayBoosterTray();

            if (_round.GameFinalized && !_ended)
            {
                if (_tutorialMode)
                {
                    CompleteTutorial();
                    return;
                }

                _ended = true;
                _timerRunning = false;
                _resultsReason = "Complete";
                SettleRound();
                StartSummitClearCelebration();
            }
        }

        private void PresentRemovedTile(PrototypeTileView view, IReadOnlyDictionary<int, Vector3> removalTargets)
        {
            if (view == null || !view.gameObject.activeSelf)
            {
                return;
            }

            if (removalTargets != null && removalTargets.TryGetValue(view.TileId, out var removalTarget))
            {
                if (!view.IsRemoving || !view.IsAnimating)
                {
                    view.AnimateMatchPopToward(removalTarget, _activeMatchPopSeconds);
                }

                return;
            }

            if (view.IsRemoving && view.IsAnimating)
            {
                return;
            }

            view.ForceHideRemoved();
        }

        private void ShowResults(string reason)
        {
            if (_resultsRoot == null)
            {
                return;
            }

            SetLayeredText(_resultsTitleText, "ROUND OVER");
            _resultsTargetText.text = _level.OneStarScore.ToString();
            _resultsFinalScoreText.text = _round.Scoring.Score.ToString();
            SettleRound();
            if (_breakdownRoot != null)
            {
                _breakdownRoot.gameObject.SetActive(true);
            }

            RefreshBreakdownLabels();

            var celebrateHandoff = reason == "Complete" || reason == "Ended";

            SetResultsVisible(true);
            if (_resultsTryAgainButton != null)
            {
                _resultsTryAgainButton.SetActive(!_dailyMode && !_reviewingDailyStatus);
            }

            if (_resultsHomeButton != null)
            {
                _resultsHomeButton.transform.localPosition = _dailyMode || _reviewingDailyStatus
                    ? new Vector3(0f, ResultsButtonsY(), -0.9f)
                    : new Vector3(1.85f, ResultsButtonsY(), -0.9f);
            }

            SetResultsButtonsInteractable(false);
            StartResultsReveal(_round.Scoring.Score, fadePanelIn: celebrateHandoff);
        }

        private void SettleRound()
        {
            if (_roundSettled || _round == null)
            {
                return;
            }

            _roundSettled = true;
            var dateKey = _roundSession != null ? _roundSession.DateKey : "";
            _roundSession?.Close();
            LoadProfile();
            var policy = RoundModePolicy.For(CurrentRoundMode());
            var timerLength = _level.TimeLimitSeconds > 0
                ? _level.TimeLimitSeconds
                : _round.Config.TimerLengthSeconds;
            var missionStats = MissionRoundStats.FromScoring(
                CurrentRoundMode(),
                RoundModePolicy.ParseReason(_resultsReason),
                _round.Scoring.State,
                _level.OneStarScore,
                timerLength,
                _remainingSeconds);
            var result = RoundSettlement.Apply(
                _profile,
                _economy,
                policy,
                RoundModePolicy.ParseReason(_resultsReason),
                _level.Id,
                _round.Scoring.Score,
                _level.OneStarScore,
                DateTime.UtcNow,
                dateKey,
                _remainingSeconds,
                timerLength,
                missionStats);
            _highestUnlockedCampaignLevel = _profile.campaign.highestUnlocked;
            _selectedCampaignLevelId = _profile.campaign.selectedLevelId;
            _pendingHomeClimbPulse = _pendingHomeClimbPulse || result.UnlockedNext;
            SaveProfile();
            if (result.DailyRecorded && _round != null)
            {
                PlayerProfiles.CaptureDailyResult(
                    _profile,
                    dateKey,
                    _round.Scoring.State,
                    _round.Scoring.Score,
                    _level.OneStarScore,
                    DailyLeaderboardStanding.None);
                SaveProfile();
            }

            SubmitDailyRankIfNeeded(policy, dateKey, _round.Scoring.Score, result.DailyRecorded);
        }

        private bool TryUseRoundBooster(BoosterKind kind, int? autoCompleteTileId = null)
        {
            if (_tutorialMode || _ended || _round == null || IsGameplayInputBlocked())
            {
                return false;
            }

            LoadProfile();
            var result = ShopService.TryUseBooster(
                _profile,
                _economy,
                _roundSession,
                _round,
                kind,
                autoCompleteTileId);
            if (result.WalletChanged)
            {
                SaveProfile();
            }

            if (!result.Success)
            {
                return false;
            }

            if (result.SecondsAdded > 0)
            {
                _remainingSeconds += result.SecondsAdded;
                SyncRoundTimer();
                RefreshTimerText();
            }

            RefreshAllViews();
            return true;
        }

        private RoundMode CurrentRoundMode()
        {
            if (_tutorialMode)
            {
                return RoundMode.Tutorial;
            }

            if (_dailyMode)
            {
                return RoundMode.Daily;
            }

            return RoundMode.Campaign;
        }

        private void TickEconomy()
        {
            LoadProfile();
            _economy.Tick(DateTime.UtcNow);
            SaveProfile();
        }

        private void LoadProfile()
        {
            if (_profile != null && _economy != null)
            {
                return;
            }

            _profile = PlayerProfileStore.Load(DateTime.UtcNow);
            _economy = PlayerProfiles.HydrateEconomy(_profile);
            _musicEnabled = _profile.settings.music;
            _soundEnabled = _profile.settings.sound;
            _vibrationsEnabled = _profile.settings.vibrations;
            _highestUnlockedCampaignLevel = _profile.campaign.highestUnlocked;
            _selectedCampaignLevelId = _profile.campaign.selectedLevelId;
        }

        private void SaveProfile()
        {
            if (_profile == null)
            {
                return;
            }

            _profile.settings.music = _musicEnabled;
            _profile.settings.sound = _soundEnabled;
            _profile.settings.vibrations = _vibrationsEnabled;
            _profile.campaign.highestUnlocked = _highestUnlockedCampaignLevel;
            _profile.campaign.selectedLevelId = _selectedCampaignLevelId;
            PlayerProfiles.CaptureEconomy(_profile, _economy);
            PlayerProfiles.TouchUpdated(_profile, DateTime.UtcNow);
            PlayerProfiles.MarkCloudSavePending(_profile);
            PlayerProfileStore.Save(_profile);
            if (DailyLeaderboardClient is UnityDailyLeaderboardClient client)
            {
                client.QueuePush(_profile);
            }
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

        private void StartSummitClearCelebration()
        {
            if (!isActiveAndEnabled)
            {
                ShowResults(CurrentResultsReason());
                return;
            }

            if (_clearCelebrationRoutine != null)
            {
                StopCoroutine(_clearCelebrationRoutine);
            }

            _clearCelebrationRoutine = StartCoroutine(AnimateSummitClearCelebration());
        }

        private System.Collections.IEnumerator AnimateSummitClearCelebration()
        {
            _clearCelebrationActive = true;
            _clearCelebrationSkipArmed = false;
            _timerRunning = false;

            TeardownClearCelebration(keepActive: true);
            _clearCelebration = SummitClearCelebration.Create(_uiRoot, DisplayFontAsset(), SkipClearCelebrationToResults);
            var origin = _clearCelebrationOrigin.sqrMagnitude > 0.01f
                ? _clearCelebrationOrigin
                : new Vector3(0f, 1.2f, 0f);
            _clearCelebration.SpawnAscentMotes(origin, _layout.TimerPosition);

            var lastMatch = PrototypeVisualMetrics.ClearCelebrationLastMatchSeconds;
            var mountain = PrototypeVisualMetrics.ClearCelebrationMountainSeconds;
            var lockup = PrototypeVisualMetrics.ClearCelebrationLockupSeconds;
            var handoff = PrototypeVisualMetrics.ClearCelebrationHandoffSeconds;

            yield return AnimateClearLastMatchHold(lastMatch);
            yield return AnimateClearTileSweep();
            yield return AnimateClearMountain(mountain);
            yield return AnimateClearLockup(lockup);
            yield return AnimateClearHandoff(handoff);
            FinishClearCelebrationIntoResults();
        }

        private System.Collections.IEnumerator AnimateClearLastMatchHold(float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                _clearCelebration.SetPeakGlow(t * 0.22f);
                yield return null;
            }
        }

        private System.Collections.IEnumerator AnimateClearTileSweep()
        {
            if (_round == null || !_round.IsBoardCleared())
            {
                yield break;
            }

            var leftovers = CollectLeftoverSweepViews();
            if (leftovers.Count == 0)
            {
                yield break;
            }

            HideDrawStackForSweep();
            var sink = _layout.DividerPosition + new Vector3(0f, 0.005f, -0.2f);
            leftovers.Sort((a, b) =>
            {
                var da = (a.transform.position - sink).sqrMagnitude;
                var db = (b.transform.position - sink).sqrMagnitude;
                return db.CompareTo(da);
            });

            yield return new WaitForSeconds(PrototypeVisualMetrics.ClearCelebrationSweepPresentSeconds);

            PlayHaptic(SummitHapticKind.Light);
            var gather = PrototypeVisualMetrics.ClearCelebrationSweepGatherSeconds;
            var duration = PrototypeVisualMetrics.ClearCelebrationSweepSeconds;
            var stagger = leftovers.Count <= 3
                ? PrototypeVisualMetrics.ClearCelebrationSweepStaggerSeconds
                : leftovers.Count <= 8
                    ? 0.042f
                    : 0.028f;
            for (var i = 0; i < leftovers.Count; i++)
            {
                leftovers[i].SetTemporarySortingOrder(AnimationSortingBaseOrder + i);
                leftovers[i].AnimateVacuumToward(sink, duration, i * stagger, gather);
                if (i == leftovers.Count - 1)
                {
                    StartCoroutine(PulseSweepCatch(gather + i * stagger + duration * 0.78f));
                }
            }

            yield return new WaitForSeconds(gather + duration + Mathf.Max(0, leftovers.Count - 1) * stagger);
        }

        private System.Collections.IEnumerator PulseSweepCatch(float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            if (!_clearCelebrationActive)
            {
                yield break;
            }

            PlayProgressAcceptImpact(1);
            PlayHaptic(SummitHapticKind.Light);
        }

        private List<PrototypeTileView> CollectLeftoverSweepViews()
        {
            var leftovers = new List<PrototypeTileView>();
            var stockIndex = 0;
            var buriedIndex = 0;
            foreach (var tile in _round.Tiles)
            {
                if (tile.IsRemoved || !_viewsByTileId.TryGetValue(tile.Id, out var view) || view == null)
                {
                    continue;
                }

                if (view.IsRemoving)
                {
                    continue;
                }

                var zone = _round.GetTileZone(tile.Id);
                if (zone == TileZone.Board || zone == TileZone.Removed)
                {
                    continue;
                }

                RevealLeftoverForSweep(view, tile, zone, ref stockIndex, ref buriedIndex);
                leftovers.Add(view);
            }

            return leftovers;
        }

        private void RevealLeftoverForSweep(
            PrototypeTileView view,
            TileInstance tile,
            TileZone zone,
            ref int stockIndex,
            ref int buriedIndex)
        {
            var start = view.gameObject.activeSelf
                ? view.transform.position
                : SweepRevealPosition(tile, zone, ref stockIndex, ref buriedIndex);
            if (!view.gameObject.activeSelf)
            {
                view.gameObject.SetActive(true);
                view.transform.position = start;
            }

            view.SetHome(start, 0f, snapToHome: false);
            if (zone == TileZone.Stock || zone == TileZone.WasteBuried)
            {
                view.SetSprite(PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBackResource));
                view.SetTargetWorldSize(
                    PrototypeVisualMetrics.TileWidthForZone(TileZone.Stock, _layout.TileWidth),
                    PrototypeVisualMetrics.TileVisualWidthForZone(TileZone.Stock, _layout.TileWidth, _layout.TileVisualWidth));
                view.SetSettledWellScale(WellRestScaleFor(TileZone.Stock));
            }

            view.SetVisualState(blocked: false, selected: false, dragging: false);
            view.SetOverlayTint(Color.white);
        }

        private Vector3 SweepRevealPosition(TileInstance tile, TileZone zone, ref int stockIndex, ref int buriedIndex)
        {
            if (zone == TileZone.Hold || zone == TileZone.WasteVisible)
            {
                return GetPositionForTile(tile);
            }

            if (zone == TileZone.Stock)
            {
                var depth = stockIndex++;
                return _drawPosition + new Vector3(depth * 0.018f, -0.02f - depth * 0.028f, 0.05f * depth);
            }

            var buried = buriedIndex++;
            return _drawPosition + new Vector3((buried % 3 - 1) * 0.07f, -0.05f - (buried / 3) * 0.03f, 0.08f);
        }

        private void HideDrawStackForSweep()
        {
            StopDrawStackPulse();
            if (_drawStackRenderer != null)
            {
                _drawStackRenderer.enabled = false;
            }

            if (_drawRecycleArrowRenderer != null)
            {
                _drawRecycleArrowRenderer.enabled = false;
            }
        }

        private void HideLeftoverSweepViews()
        {
            if (_round == null)
            {
                return;
            }

            foreach (var tile in _round.Tiles)
            {
                if (tile.IsRemoved || !_viewsByTileId.TryGetValue(tile.Id, out var view) || view == null)
                {
                    continue;
                }

                if (_round.GetTileZone(tile.Id) == TileZone.Board)
                {
                    continue;
                }

                if (view.gameObject.activeSelf || view.IsAnimating)
                {
                    view.ForceHideRemoved();
                }
            }

            HideDrawStackForSweep();
        }

        private System.Collections.IEnumerator AnimateClearMountain(float duration)
        {
            var timerBase = _timerHudRoot != null ? _timerHudRoot.localScale : Vector3.one;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOutCubic(t);
                _clearCelebration.SetPeakGlow(0.22f + eased * 0.78f);
                if (_timerHudRoot != null)
                {
                    var pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.03f;
                    _timerHudRoot.localScale = timerBase * pulse;
                }

                ApplyCelebrationCabinWarmth(eased);
                ApplyCelebrationTileFrost(eased);
                if (_dividerRenderer != null)
                {
                    var breath = 1f + Mathf.Sin(t * Mathf.PI) * 0.012f;
                    SizeScoreProgressTrack(breath);
                }

                yield return null;
            }

            if (_timerHudRoot != null)
            {
                _timerHudRoot.localScale = timerBase;
            }

            if (_dividerRenderer != null)
            {
                SizeScoreProgressTrack();
            }
        }

        private System.Collections.IEnumerator AnimateClearLockup(float duration)
        {
            PlaySound("game_complete");
            PlayHaptic(SummitHapticKind.Success);
            _clearCelebrationSkipArmed = true;
            _clearCelebration.SetSkipArmed(true);

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var appear = EaseOutBack(Mathf.Clamp01(t / 0.38f));
                _clearCelebration.SetLockup(appear, 0f);
                yield return null;
            }

            _clearCelebration.SetLockup(1f, 0f);
        }

        private System.Collections.IEnumerator AnimateClearHandoff(float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseInCubic(t);
                _clearCelebration.SetLockup(1f, eased);
                _clearCelebration.SetPeakGlow(1f - eased);
                yield return null;
            }
        }

        private void SkipClearCelebrationToResults()
        {
            if (!_clearCelebrationActive || !_clearCelebrationSkipArmed)
            {
                return;
            }

            FinishClearCelebrationIntoResults();
        }

        private void FinishClearCelebrationIntoResults()
        {
            if (!_clearCelebrationActive && _resultsVisible)
            {
                return;
            }

            if (_clearCelebrationRoutine != null)
            {
                StopCoroutine(_clearCelebrationRoutine);
                _clearCelebrationRoutine = null;
            }

            _clearCelebrationActive = false;
            _clearCelebrationSkipArmed = false;
            if (_round != null && _round.IsBoardCleared())
            {
                HideLeftoverSweepViews();
            }

            RestoreCelebrationPresentation();
            TeardownClearCelebration();
            ShowResults(CurrentResultsReason());
        }

        private string CurrentResultsReason()
        {
            return string.IsNullOrEmpty(_resultsReason) ? "Complete" : _resultsReason;
        }

        private void TeardownClearCelebration(bool keepActive = false)
        {
            if (_clearCelebration != null)
            {
                Destroy(_clearCelebration.gameObject);
                _clearCelebration = null;
            }

            if (!keepActive)
            {
                _clearCelebrationSkipArmed = false;
                _clearCelebrationActive = false;
            }

            if (_timerHudRoot != null)
            {
                _timerHudRoot.localScale = Vector3.one;
            }

            _clearCelebrationOrigin = Vector3.zero;
            _resultsReason = "Complete";
        }

        private void ApplyCelebrationCabinWarmth(float t)
        {
            var warm = Color.Lerp(Color.white, new Color(1f, 0.90f, 0.72f, 1f), t);
            if (_drawWellRenderer != null)
            {
                _drawWellRenderer.color = warm;
            }

            if (_holdRenderer != null)
            {
                _holdRenderer.color = warm;
            }

            if (_holdGlowRenderer != null)
            {
                _holdGlowRenderer.color = Color.Lerp(
                    new Color(1f, 0.86f, 0.24f, 0.24f),
                    new Color(1f, 0.72f, 0.18f, 0.42f),
                    t);
            }
        }

        private void ApplyCelebrationTileFrost(float t)
        {
            var frost = Color.Lerp(Color.white, new Color(0.72f, 0.84f, 0.98f, 1f), t);
            foreach (var view in _viewsByTileId.Values)
            {
                if (view != null && view.gameObject.activeSelf && !view.IsRemoving)
                {
                    view.SetOverlayTint(frost);
                }
            }
        }

        private void RestoreCelebrationPresentation()
        {
            ApplyCelebrationCabinWarmth(0f);
            foreach (var view in _viewsByTileId.Values)
            {
                if (view != null)
                {
                    view.SetOverlayTint(Color.white);
                }
            }

            if (_dividerRenderer != null)
            {
                SizeScoreProgressTrack();
            }
        }

        private void StartResultsReveal(int finalScore, bool fadePanelIn = false)
        {
            if (_resultsRevealRoutine != null)
            {
                StopCoroutine(_resultsRevealRoutine);
            }

            _resultsRevealRoutine = StartCoroutine(AnimateResultsReveal(finalScore, fadePanelIn));
        }

        private System.Collections.IEnumerator AnimateResultsReveal(int finalScore, bool fadePanelIn)
        {
            PrepareResultsGroup(_resultsPanelRoot, fadePanelIn ? 0f : 1f, Vector3.zero, fadePanelIn ? 1.02f : 1f);
            PrepareResultsGroup(_resultsTitleGroup, 0f, new Vector3(0f, 0.24f, 0f), 0.92f);
            PrepareResultsGroup(_resultsTargetGroup, 0f, new Vector3(0f, 0.18f, 0f), 0.96f);
            PrepareResultsGroup(_resultsScoreGroup, 0f, new Vector3(0f, 0.18f, 0f), 0.96f);
            PrepareResultsGroup(_breakdownRoot, 0f, new Vector3(0f, -0.10f, 0f), 0.98f);
            PrepareResultsGroup(_resultsButtonsGroup, 0f, new Vector3(0f, -0.22f, 0f), 0.96f);

            ResetResultsCounters();
            RefreshBreakdownLabels();

            if (fadePanelIn)
            {
                yield return AnimateResultsGroup(_resultsPanelRoot, 0.28f, Vector3.zero, 1f, EaseOutCubic);
            }

            yield return AnimateResultsGroup(_resultsTitleGroup, 0.16f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateResultsGroup(_resultsTargetGroup, 0.12f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateTextCounter(_resultsTargetText, _level.OneStarScore, 0.34f);
            yield return AnimateResultsGroup(_resultsScoreGroup, 0.18f, Vector3.zero, 1f, EaseOutBack);
            yield return AnimateTextCounter(_resultsFinalScoreText, finalScore, 0.58f);
            yield return AnimateResultsScorePulse();
            yield return AnimateResultsGroup(_breakdownRoot, 0.16f, Vector3.zero, 1f, EaseOutCubic);
            yield return AnimateResultsGroup(_resultsButtonsGroup, 0.14f, Vector3.zero, 1f, EaseOutBack);
            SetResultsButtonsInteractable(true);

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

        private void SetResultsButtonsInteractable(bool interactable)
        {
            SetButtonColliderEnabled(_resultsTryAgainButton, interactable && (_resultsTryAgainButton == null || _resultsTryAgainButton.activeSelf));
            SetButtonColliderEnabled(_resultsHomeButton, interactable);
        }

        private static void SetButtonColliderEnabled(GameObject button, bool enabled)
        {
            if (button == null)
            {
                return;
            }

            var collider = button.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                collider.enabled = enabled;
            }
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

        private void RefreshBreakdownLabels()
        {
            if (_round == null)
            {
                return;
            }

            ApplyBreakdown(_round.Scoring.State);
        }

        private void ApplyBreakdown(ScoringState state)
        {
            SetText(_breakdownMatchesText, state.Matches);
            SetText(_breakdownStreakText, state.StreakBonus);
            SetText(_breakdownRedrawText, state.RedrawPenalty > 0 ? "-" + state.RedrawPenalty : "0");
            SetText(_breakdownStonesText, state.StonesRemaining);
            SetText(_breakdownCompletionText, state.CompletionBonus);
            SetText(_breakdownTimeText, state.TimeBonus);
        }

        private void ShowDailyStatusOverlay()
        {
            if (_resultsRoot == null)
            {
                return;
            }

            LoadProfile();
            TryFlushPendingDailySubmit(RefreshLiveDailyStanding);
            _reviewingDailyStatus = true;
            HidePlaySheet();
            SetLayeredText(_resultsTitleText, "ROUND OVER");
            _resultsTargetText.text = _profile.daily.lastTargetScore.ToString();
            _resultsFinalScoreText.text = _profile.daily.lastScore.ToString();
            ApplyBreakdown(PlayerProfiles.LastDailyScoring(_profile));
            SetDailyRankText(PlayerProfiles.LastDailyStanding(_profile).FormatLine());
            if (_breakdownRoot != null)
            {
                _breakdownRoot.gameObject.SetActive(true);
            }

            if (_resultsTryAgainButton != null)
            {
                _resultsTryAgainButton.SetActive(false);
            }

            if (_resultsHomeButton != null)
            {
                _resultsHomeButton.transform.localPosition = new Vector3(0f, ResultsButtonsY(), -0.9f);
            }

            SnapResultsOverlayVisible();
            if (PlayerProfiles.HasPendingDailySubmit(_profile, DateTime.UtcNow))
            {
                SetDailyRankText(DailyLeaderboard.RankingPlaceholder);
            }
        }

        private void SnapResultsOverlayVisible()
        {
            if (_resultsRevealRoutine != null)
            {
                StopCoroutine(_resultsRevealRoutine);
                _resultsRevealRoutine = null;
            }

            PrepareResultsGroup(_resultsPanelRoot, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsTitleGroup, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsTargetGroup, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsScoreGroup, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_breakdownRoot, 1f, Vector3.zero, 1f);
            PrepareResultsGroup(_resultsButtonsGroup, 1f, Vector3.zero, 1f);
            SetResultsVisible(true);
            SetResultsButtonsInteractable(true);
        }

        private void RefreshLiveDailyStanding()
        {
            if (_profile == null || string.IsNullOrEmpty(_profile.daily.playedDateKey))
            {
                return;
            }

            var serial = ++_rankSubmitSerial;
            var dateKey = _profile.daily.playedDateKey;
            var playerId = _profile.installId;
            DailyLeaderboardClient.GetStanding(playerId, dateKey, standing =>
            {
                if (serial != _rankSubmitSerial)
                {
                    return;
                }

                if (!standing.Available)
                {
                    return;
                }

                LoadProfile();
                PlayerProfiles.UpdateDailyStanding(_profile, standing);
                SaveProfile();
                SetDailyRankText(standing.FormatLine());
            });
        }

        private void ApplyHudModeLayout()
        {
            if (_timerHudRoot != null)
            {
                _timerHudRoot.position = _layout.TimerPosition;
            }

            if (_scoreText != null)
            {
                _scoreText.transform.position = _layout.DividerPosition + new Vector3(0f, 0.005f, -0.14f);
            }

            if (_messageText != null)
            {
                _messageText.transform.position = _layout.MessagePosition;
            }
        }

        private IDailyLeaderboardClient DailyLeaderboardClient
        {
            get
            {
                if (LeaderboardClientOverride != null)
                {
                    return LeaderboardClientOverride;
                }

                return _dailyLeaderboardClient ??= new UnityDailyLeaderboardClient(this);
            }
        }

        private void WarmUpDailyLeaderboard()
        {
            if (LeaderboardClientOverride != null || _profile == null)
            {
                return;
            }

            if (DailyLeaderboardClient is UnityDailyLeaderboardClient client)
            {
                client.WarmUp(_profile, restored =>
                {
                    if (restored != null)
                    {
                        ApplyRestoredProfile(restored);
                    }
                });
            }
        }

        private void SubmitDailyRankIfNeeded(
            RoundModePolicy policy,
            string dateKey,
            int score,
            bool dailyRecorded)
        {
            if (!dailyRecorded || !DailyLeaderboard.ShouldSubmit(policy) || string.IsNullOrEmpty(dateKey))
            {
                SetDailyRankText("");
                return;
            }

            var serial = ++_rankSubmitSerial;
            SetDailyRankText(DailyLeaderboard.RankingPlaceholder);
            PlayerProfiles.QueueDailySubmit(_profile, dateKey, score);
            SaveProfile();
            var playerId = _profile != null ? _profile.installId : "";
            DailyLeaderboardClient.Submit(playerId, dateKey, score, standing =>
            {
                if (serial != _rankSubmitSerial)
                {
                    return;
                }

                if (standing.Available)
                {
                    LoadProfile();
                    PlayerProfiles.MarkDailySubmitComplete(_profile);
                    PlayerProfiles.UpdateDailyStanding(_profile, standing);
                    SaveProfile();
                    _dailySubmitRetryCount = 0;
                }
                else
                {
                    SchedulePendingDailySubmitRetry();
                }

                SetDailyRankText(standing.FormatLine());
            });
        }

        private void TryFlushPendingDailySubmit(Action completed = null)
        {
            LoadProfile();
            if (!PlayerProfiles.HasPendingDailySubmit(_profile, DateTime.UtcNow) || _dailySubmitRetryInFlight)
            {
                completed?.Invoke();
                return;
            }

            _dailySubmitRetryInFlight = true;
            var dateKey = _profile.daily.pendingSubmitDateKey;
            var score = _profile.daily.pendingSubmitScore;
            var playerId = _profile.installId;
            var serial = ++_rankSubmitSerial;
            DailyLeaderboardClient.Submit(playerId, dateKey, score, standing =>
            {
                _dailySubmitRetryInFlight = false;
                if (serial != _rankSubmitSerial)
                {
                    completed?.Invoke();
                    return;
                }

                if (standing.Available)
                {
                    LoadProfile();
                    PlayerProfiles.MarkDailySubmitComplete(_profile);
                    PlayerProfiles.UpdateDailyStanding(_profile, standing);
                    SaveProfile();
                    _dailySubmitRetryCount = 0;
                    SetDailyRankText(standing.FormatLine());
                }
                else
                {
                    SchedulePendingDailySubmitRetry();
                }

                completed?.Invoke();
            });
        }

        private void SchedulePendingDailySubmitRetry()
        {
            if (_dailySubmitRetryCount >= 8 || !isActiveAndEnabled)
            {
                return;
            }

            _dailySubmitRetryCount++;
            StartCoroutine(RetryPendingDailySubmitRoutine());
        }

        private System.Collections.IEnumerator RetryPendingDailySubmitRoutine()
        {
            var delay = Mathf.Min(10f, 1.25f * _dailySubmitRetryCount);
            yield return new WaitForSecondsRealtime(delay);
            TryFlushPendingDailySubmit();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                FlushCloudSave();
                return;
            }

            FlushCloudSave();
            if (!_homeVisible)
            {
                return;
            }

            TryFlushPendingDailySubmit();
            TryClaimYesterdayDailyPayout();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                FlushCloudSave();
            }
        }

        private void FlushCloudSave()
        {
            if (_profile == null ||
                !PlayerProfiles.HasPendingCloudSave(_profile) ||
                !(DailyLeaderboardClient is UnityDailyLeaderboardClient client))
            {
                return;
            }

            client.FlushPush(_profile);
        }

        private void SetDailyRankText(string value)
        {
            if (_resultsRankText == null)
            {
                return;
            }

            _resultsRankText.text = value ?? "";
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
            SyncRoundTimer();
            if (_messageText != null)
            {
                _messageText.text = "";
            }

            RefreshTimerText();
        }

        private void SyncRoundTimer()
        {
            if (_round == null || _round.GameFinalized)
            {
                return;
            }

            _round.SetRemainingSeconds(_remainingSeconds);
        }

        private void RefreshTimerText()
        {
            if (_timerText != null)
            {
                var visibleSecond = Mathf.CeilToInt(_remainingSeconds);
                if (visibleSecond != _displayedRemainingSecond)
                {
                    _displayedRemainingSecond = visibleSecond;
                    SetLayeredText(_timerText, FormatTime(_remainingSeconds));
                }
            }

            if (_messageText != null && !_timerRunning && _round != null && !_ended && !_inputLocked)
            {
                _messageText.text = "";
            }
        }

        private void UpdateTimerUrgency()
        {
            if (_timerText == null)
            {
                return;
            }

            if (_round == null || _ended || _remainingSeconds > PrototypeVisualMetrics.TimerUrgentSeconds)
            {
                ResetTimerUrgencyVisual();
                return;
            }

            var critical = _remainingSeconds <= PrototypeVisualMetrics.TimerCriticalSeconds;
            var urgentColor = critical
                ? new Color(1f, 0.42f, 0.32f, 1f)
                : new Color(1f, 0.78f, 0.28f, 1f);
            var mix = critical
                ? 1f
                : 1f - ((_remainingSeconds - PrototypeVisualMetrics.TimerCriticalSeconds) /
                         (PrototypeVisualMetrics.TimerUrgentSeconds - PrototypeVisualMetrics.TimerCriticalSeconds));
            _timerText.color = Color.Lerp(_timerCalmColor, urgentColor, mix);
            var pulseAmp = critical ? 0.12f : 0.06f;
            var pulseHz = critical ? 2.4f : 1.35f;
            _timerText.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * pulseHz * Mathf.PI * 2f) * pulseAmp);
        }

        private void ResetTimerUrgencyVisual()
        {
            if (_timerText == null)
            {
                return;
            }

            _timerText.color = _timerCalmColor;
            _timerText.transform.localScale = Vector3.one;
        }

        private void PlayHaptic(SummitHapticKind kind)
        {
            SummitHaptics.Play(kind, _vibrationsEnabled);
        }

        private void PresentSuccessfulClear(
            string message,
            int scoreDelta,
            Vector3 impact,
            IReadOnlyDictionary<int, Vector3> removalTargets,
            HashSet<int> previouslyBlocked)
        {
            var completing = _round != null && _round.GameFinalized;
            _activeMatchPopSeconds = completing
                ? PrototypeVisualMetrics.LastMatchSnapAnimationSeconds
                : PrototypeVisualMetrics.MatchSnapAnimationSeconds;
            if (completing)
            {
                _clearCelebrationOrigin = impact;
            }

            DeferPositiveProgressUpdate(scoreDelta);
            PlaySound("match_clear");
            SpawnMatchImpact(impact);
            if (_playFeltMotion != null)
            {
                _playFeltMotion.PlayRipple(impact);
            }
            RefreshAllViews(message, removalTargets);
            ShowScorePopup(scoreDelta, impact);
            var streak = _round != null ? _round.Scoring.Streak : 0;
            if (streak >= 2 && !completing)
            {
                ShowStreakCallout(streak, impact);
            }

            PlayHaptic(completing
                ? SummitHapticKind.Success
                : (streak >= 2 ? SummitHapticKind.Heavy : SummitHapticKind.Medium));
            WakeNewlyUncoveredTiles(previouslyBlocked);
            if (!completing)
            {
                LockVisualInput();
            }

            _activeMatchPopSeconds = PrototypeVisualMetrics.MatchSnapAnimationSeconds;
        }

        private HashSet<int> SnapshotBlockedTileIds()
        {
            var blocked = new HashSet<int>();
            if (_round == null)
            {
                return blocked;
            }

            foreach (var tile in _round.Tiles)
            {
                if (!tile.IsRemoved && _round.IsBlocked(tile.Id))
                {
                    blocked.Add(tile.Id);
                }
            }

            return blocked;
        }

        private void WakeNewlyUncoveredTiles(HashSet<int> previouslyBlocked)
        {
            if (_round == null || previouslyBlocked == null || previouslyBlocked.Count == 0)
            {
                return;
            }

            foreach (var tileId in previouslyBlocked)
            {
                var tile = _round.GetTile(tileId);
                if (tile == null || tile.IsRemoved || _round.IsBlocked(tileId))
                {
                    continue;
                }

                if (_viewsByTileId.TryGetValue(tileId, out var view) && view.gameObject.activeInHierarchy)
                {
                    view.AnimateUncoverWake();
                }
            }
        }

        private Dictionary<int, Vector3> CaptureTileViewPositions()
        {
            var positions = new Dictionary<int, Vector3>(_viewsByTileId.Count);
            foreach (var pair in _viewsByTileId)
            {
                positions[pair.Key] = pair.Value.transform.position;
            }

            return positions;
        }

        private Dictionary<int, bool> CaptureTileViewActive()
        {
            var active = new Dictionary<int, bool>(_viewsByTileId.Count);
            foreach (var pair in _viewsByTileId)
            {
                active[pair.Key] = pair.Value.gameObject.activeSelf;
            }

            return active;
        }

        private Dictionary<int, Vector3> BuildUndoRewindStarts(
            Dictionary<int, Vector3> previousPositions,
            Dictionary<int, bool> previousActive)
        {
            var rewind = new Dictionary<int, Vector3>();
            if (_round == null || previousPositions == null)
            {
                return rewind;
            }

            foreach (var tile in _round.Tiles)
            {
                if (!ShouldRenderTile(tile) || !previousPositions.TryGetValue(tile.Id, out var oldPosition))
                {
                    continue;
                }

                var newPosition = GetPositionForTile(tile);
                var becameVisible = previousActive != null &&
                                    previousActive.TryGetValue(tile.Id, out var wasActive) &&
                                    !wasActive;
                if (becameVisible || Vector3.Distance(oldPosition, newPosition) > 0.04f)
                {
                    rewind[tile.Id] = oldPosition;
                }
            }

            return rewind.Count > 0 ? rewind : null;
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
            return Mathf.Max(0, _level.OneStarScore);
        }

        private void SetHudScoreImmediate(int score)
        {
            _displayedHudScore = Mathf.Max(0, score);
            if (_scoreText != null)
            {
                SetLayeredText(_scoreText, _displayedHudScore.ToString());
                _scoreText.color = _scoreCalmColor;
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
                SetLayeredText(_scoreText, _displayedHudScore.ToString());
                _scoreText.color = Color.Lerp(_scoreCalmColor, ScoreEnamelHighlight, Mathf.Sin(t * Mathf.PI) * 0.45f);
                _scoreText.transform.localScale = baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.13f);
                yield return null;
            }

            _displayedHudScore = targetScore;
            SetLayeredText(_scoreText, targetScore.ToString());
            _scoreText.color = _scoreCalmColor;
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
                ApplyProgressFillGeometry(_progressValue > 0.001f, _progressValue, 1f + pulse * 0.08f);
                if (_dividerRenderer != null)
                {
                    _dividerRenderer.transform.localScale *= 1f + pulse * 0.006f;
                }

                yield return null;
                if (_dividerRenderer != null)
                {
                    SizeScoreProgressTrack();
                }
            }

            SetProgressBarImmediate(_progressValue);
            _progressImpactRoutine = null;
        }

        private System.Collections.IEnumerator AnimateProgressTo(float target, bool pulseAtEnd)
        {
            var current = _progressValue;
            var velocity = 0f;
            var elapsed = 0f;
            const float smoothTime = 0.18f;
            while (Mathf.Abs(current - target) > 0.0004f && elapsed < 1.2f)
            {
                elapsed += Time.deltaTime;
                current = Mathf.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, Time.deltaTime);
                SetProgressBarImmediate(current);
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
                    var fillHeightScale = Mathf.Lerp(1f, 1.08f, pulse);
                    ApplyProgressFillGeometry(_progressValue > 0.001f, _progressValue, fillHeightScale);
                    if (_scoreText != null)
                    {
                        _scoreText.color = Color.Lerp(_scoreCalmColor, ScoreEnamelHighlight, pulse);
                        _scoreText.transform.localScale = Vector3.one * (1f + pulse * 0.18f);
                    }

                    yield return null;
                }

                SetProgressBarImmediate(target);
                if (_scoreText != null)
                {
                    _scoreText.color = _scoreCalmColor;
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

            if (_progressFillRenderer.sprite == null)
            {
                _progressFillRenderer.sprite = CreateProgressFillSprite();
            }

            PrototypeSpriteFactory.GetProgressBarChannelWorld(
                _layout.DividerPosition,
                PrototypeVisualMetrics.ProgressBarWidth,
                PrototypeVisualMetrics.ProgressBarTrackHeight,
                out var channelLeft,
                out var channelWidth,
                out var channelHeight);
            var fillHeight = channelHeight * Mathf.Clamp(heightScale, 0.92f, 1.12f);
            var fillWidth = Mathf.Max(fillHeight, channelWidth * Mathf.Clamp01(progress));
            SetSlicedSpriteWorldSize(_progressFillRenderer, new Vector2(fillWidth, fillHeight));
            _progressFillRenderer.transform.position = new Vector3(
                channelLeft.x + fillWidth * 0.5f,
                channelLeft.y,
                _layout.DividerPosition.z - 0.05f);
        }

        private void SizeScoreProgressTrack(float widthBreath = 1f)
        {
            if (_dividerRenderer == null)
            {
                return;
            }

            SetSlicedSpriteWorldSize(
                _dividerRenderer,
                new Vector2(
                    PrototypeVisualMetrics.ProgressBarWidth * widthBreath,
                    PrototypeVisualMetrics.ProgressBarTrackHeight));
        }

        private static Sprite CreateProgressFillSprite()
        {
            return PrototypeSpriteFactory.CreateScoreProgressFillSprite();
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

        private static void SetSpriteCoverWorldSize(SpriteRenderer renderer, float viewportWidth, float viewportHeight)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            renderer.drawMode = SpriteDrawMode.Simple;
            var bounds = renderer.sprite.bounds.size;
            var scale = Mathf.Max(
                viewportWidth / Mathf.Max(bounds.x, 0.001f),
                viewportHeight / Mathf.Max(bounds.y, 0.001f));
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static void SetSpriteContainWorldSize(SpriteRenderer renderer, float maxWidth, float maxHeight)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            renderer.drawMode = SpriteDrawMode.Simple;
            var bounds = renderer.sprite.bounds.size;
            var scale = Mathf.Min(
                maxWidth / Mathf.Max(bounds.x, 0.001f),
                maxHeight / Mathf.Max(bounds.y, 0.001f));
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void PulseDrawStack(float intensity)
        {
            if (_drawStackRenderer == null || !_drawStackRenderer.gameObject.activeInHierarchy)
            {
                return;
            }

            StopDrawStackPulse();
            _drawStackPulseRoutine = StartCoroutine(AnimateDrawStackPulse(Mathf.Clamp(intensity, 0.03f, 0.18f)));
        }

        private System.Collections.IEnumerator AnimateDrawStackPulse(float intensity)
        {
            var transformRef = _drawStackRenderer.transform;
            var baseScale = _drawStackBaseScale;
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
            StartCoroutine(AnimateScorePopup(popup, delta));
        }

        private void ShowStreakCallout(int streak, Vector3 position)
        {
            if (streak < 2)
            {
                return;
            }

            var popup = RentScorePopup("x" + streak, position + new Vector3(0f, 0.72f, -1.25f), 0.42f, new Color(1f, 0.86f, 0.18f, 1f), 270);
            popup.name = "Streak Callout x" + streak;
            ApplySummitTextStyle(popup, SummitTextPreset.Gold);
            StartCoroutine(AnimateStreakCallout(popup));
        }

        private System.Collections.IEnumerator AnimateStreakCallout(TextMeshPro popup)
        {
            var start = popup.transform.position;
            var end = start + new Vector3(0f, 0.62f, 0f);
            var startColor = popup.color;
            var elapsed = 0f;
            const float duration = 0.72f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                popup.transform.position = Vector3.LerpUnclamped(start, end, EaseOutCubic(t));
                var scale = t < 0.22f
                    ? Mathf.Lerp(0.55f, 1.22f, EaseOutCubic(t / 0.22f))
                    : Mathf.Lerp(1.22f, 0.92f, EaseOutCubic((t - 0.22f) / 0.78f));
                popup.transform.localScale = Vector3.one * scale;
                var fade = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
                popup.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * fade);
                yield return null;
            }

            ReturnScorePopup(popup);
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
            popup.font = DisplayFontAsset();
            ApplySummitTextStyle(popup, text.StartsWith("-", StringComparison.Ordinal) ? SummitTextPreset.WarningRed : SummitTextPreset.Gold);
            popup.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            _liveScorePopups.Add(popup);
            _activeScorePopupCount++;
            return popup;
        }

        private void ReturnScorePopup(TextMeshPro popup)
        {
            if (popup == null || !_liveScorePopups.Remove(popup))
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
            _liveMatchEffects.Add(renderer);
            _activeMatchEffectCount++;
            return renderer;
        }

        private void ReturnMatchEffect(Queue<SpriteRenderer> pool, SpriteRenderer renderer)
        {
            if (renderer == null || !_liveMatchEffects.Remove(renderer))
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
                view.AnimateFrom(_drawPosition + new Vector3(0f, -0.25f, 0f), view.HomePosition, PrototypeVisualMetrics.TileArrivalAnimationSeconds, 0f, 1f, 1f, i * 0.014f);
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

        private void ApplyTileWorldSize(PrototypeTileView view, TileZone zone)
        {
            view.SetTargetWorldSize(
                PrototypeVisualMetrics.TileWidthForZone(zone, _layout.TileWidth),
                PrototypeVisualMetrics.TileVisualWidthForZone(zone, _layout.TileWidth, _layout.TileVisualWidth));
        }

        private float WellRestScaleFor(TileZone zone)
        {
            return PrototypeVisualMetrics.UsesWellRestScale(zone)
                ? PrototypeVisualMetrics.WellRestScale(_layout.TileWidth)
                : 1f;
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
                1f,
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

            if (_drawStackPulseRoutine == null)
            {
                ResetDrawStackScale();
            }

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

        private void RestoreDrawStackIfStockHasNoVisibleTiles()
        {
            if (_ended || _clearCelebrationActive)
            {
                return;
            }

            if (_round == null || _drawStackRenderer == null || _drawStackRenderer.enabled)
            {
                return;
            }

            if (_round.StockPile.Count == 0)
            {
                return;
            }

            foreach (var tileId in _round.StockPile)
            {
                if (!_viewsByTileId.TryGetValue(tileId, out var view) || view == null)
                {
                    continue;
                }

                if (view.gameObject.activeSelf || view.IsAnimating)
                {
                    return;
                }
            }

            UpdateDrawStackVisibility(null);
        }

        private void ResetTransientPresentation()
        {
            for (var i = _liveScorePopups.Count - 1; i >= 0; i--)
            {
                ReturnScorePopup(_liveScorePopups[i]);
            }

            for (var i = _liveMatchEffects.Count - 1; i >= 0; i--)
            {
                ReturnMatchEffect(_matchSparkPool, _liveMatchEffects[i]);
            }

            _drawStackPulseRoutine = null;
            ResetDrawStackScale();

            _drawRecycleArrowRoutine = null;
            if (_drawRecycleArrowRenderer != null)
            {
                _drawRecycleArrowRenderer.transform.localRotation = Quaternion.identity;
                _drawRecycleArrowRenderer.transform.localScale = _drawRecycleArrowBaseScale;
                _drawRecycleArrowRenderer.enabled = false;
            }

            _holdWellRoutine = null;
            if (_holdRenderer != null && _holdGlowRenderer != null)
            {
                ApplyHoldCabinPulse(1f);
                _holdRenderer.color = Color.white;
                _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * 1.18f;
                _holdGlowRenderer.color = new Color(1f, 0.86f, 0.24f, 0.24f);
            }

            _holdWellWasOccupied = false;
            _resultsRevealRoutine = null;
            _clearCelebrationRoutine = null;
            TeardownClearCelebration();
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

        private TileMotionProfile RecycleProfile(RecycleVisualInfo recycle, float startScale)
        {
            var depth = recycle.OrderIndex / Mathf.Max(1f, recycle.Count - 1f);
            var profileArc = Mathf.Lerp(0.08f, 0.22f, depth);
            var duration = RecycleAnimationSeconds(recycle.Count) * Mathf.Lerp(1f, 0.78f, depth);

            return new TileMotionProfile(
                duration,
                RecycleSlideDelay(recycle),
                Mathf.Max(startScale, 1f),
                1f,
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

        private static bool IsHudClickTarget(PrototypeClickTarget target)
        {
            if (target == null)
            {
                return false;
            }

            var name = target.name;
            return name == "Draw Hit Area" ||
                   name == "Hold Hit Area" ||
                   name == "End Button" ||
                   name == "Settings Button" ||
                   name.IndexOf("Undo", StringComparison.Ordinal) >= 0;
        }

        private static bool ShouldPreferHudClick(PrototypeClickTarget target, PrototypeTileView pressedTile)
        {
            if (!IsHudClickTarget(target))
            {
                return false;
            }

            if (IsPriorityHudButton(target))
            {
                return true;
            }

            return pressedTile == null || IsStrayFromHome(pressedTile);
        }

        private static bool IsPriorityHudButton(PrototypeClickTarget target)
        {
            if (target == null)
            {
                return false;
            }

            var name = target.name;
            return name == "End Button" ||
                name == "Settings Button" ||
                name == "Tutorial Continue Button" ||
                name == "Tutorial Skip Button" ||
                name == "Tutorial Dim Scrim";
        }

        private static bool IsStrayFromHome(PrototypeTileView tile)
        {
            return tile != null && Vector3.Distance(tile.transform.position, tile.HomePosition) > 0.35f;
        }

        private PrototypeTileView FindTopPressableTileAt(Vector3 world)
        {
            PrototypeTileView best = null;
            var bestOrder = int.MinValue;
            var hitCount = Physics2D.OverlapPointNonAlloc(world, _pointerHitBuffer);
            for (var i = 0; i < hitCount; i++)
            {
                var tile = _pointerHitBuffer[i].GetComponent<PrototypeTileView>();
                if (tile == null || !tile.gameObject.activeInHierarchy || tile.IsRemoving)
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
            return PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBaseResource);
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
            var summitResourcePath = "Solivere/shape_assets_use/" + shapeType + "_" + StateName(state);
            if (Resources.Load<Texture2D>(summitResourcePath) == null)
            {
                return default;
            }

            var summitSprite = PrototypeSpriteFactory.LoadSprite(summitResourcePath, 256f);
            return new BakedShapeAsset(summitSprite, null);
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

        private GameObject CreateInvisibleHitArea(string name, Vector3 position, Vector2 size, Action onClick)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_uiRoot);
            obj.transform.position = position;
            var collider = obj.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            obj.AddComponent<PrototypeClickTarget>().Initialize(onClick);
            return obj;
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

        private GameObject CreateSummitTextButton(string name, string label, Vector3 position, int sortingOrder, Vector2 worldSize, float textSize = -1f, bool expandToFitLabel = true, Sprite backgroundSprite = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_uiRoot);
            root.transform.position = position;
            root.transform.localScale = Vector3.one;

            if (textSize < 0f)
            {
                textSize = PrototypeVisualMetrics.TextButtonLabelSize(worldSize.y);
            }

            var background = new GameObject(name + " Background");
            background.transform.SetParent(root.transform, false);
            background.transform.localPosition = Vector3.zero;
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = backgroundSprite != null
                ? backgroundSprite
                : PrototypeSpriteFactory.LoadButtonTemplate();
            backgroundRenderer.sortingOrder = sortingOrder;

            SummitEnamelText enamel = null;
            if (!string.IsNullOrEmpty(label))
            {
                var text = CreateSummitButtonText(root.transform, label, textSize, sortingOrder + 10, worldSize);
                enamel = text.GetComponent<SummitEnamelText>() ?? text.GetComponentInParent<SummitEnamelText>();
                text.ForceMeshUpdate();
                if (expandToFitLabel)
                {
                    var fittedWidth = text.preferredWidth + worldSize.y * PrototypeVisualMetrics.TextButtonHorizontalPadToHeight;
                    worldSize.x = Mathf.Max(worldSize.x, fittedWidth);
                }
            }

            SetSlicedSpriteWorldSize(backgroundRenderer, worldSize);

            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = worldSize;
            if (enamel != null)
            {
                enamel.PinVisualCenterTo(root.transform, CapsuleButtonLabelLocal(worldSize.y));
            }

            return root;
        }

        private void CreateDrawHoldLabel(string name, string label, Vector3 position, int sortingOrder)
        {
            var text = CreateLogoLettering(
                _uiRoot,
                label,
                position,
                PrototypeVisualMetrics.DrawHoldLabelSize,
                sortingOrder,
                SummitEnamelTone.Gold);
            var enamel = text.GetComponentInParent<SummitEnamelText>();
            if (enamel != null)
            {
                enamel.gameObject.name = name;
            }
            else
            {
                text.gameObject.name = name;
            }
        }

        private static void SetSlicedSpriteWorldSize(SpriteRenderer renderer, Vector2 worldSize)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            var sprite = renderer.sprite;
            var nativeHeight = sprite.rect.height / sprite.pixelsPerUnit;
            var scale = worldSize.y / Mathf.Max(nativeHeight, 0.001f);
            var localWidth = Mathf.Max(worldSize.x / scale, nativeHeight);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(localWidth, nativeHeight);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static Vector3 CapsuleButtonLabelLocal(float buttonHeight, float z = -0.02f)
        {
            return new Vector3(0f, buttonHeight * PrototypeVisualMetrics.CapsuleButtonInnerFaceOffsetY, z);
        }

        private TextMeshPro CreateSummitButtonText(Transform parent, string label, float textSize, int sortingOrder, Vector2 worldSize)
        {
            return CreateLogoLettering(
                parent,
                label,
                CapsuleButtonLabelLocal(worldSize.y),
                textSize,
                sortingOrder,
                SummitEnamelTone.Ivory);
        }

        private TextMeshPro CreateSummitButtonLabelLayer(string label, Transform parent, Vector3 localPosition, float textSize, int sortingOrder)
        {
            return CreateLogoLettering(parent, label, localPosition, textSize, sortingOrder);
        }

        private TextMeshPro CreateLogoLettering(
            Transform parent,
            string label,
            Vector3 groupLocalPosition,
            float textSize,
            int sortingOrder,
            SummitEnamelTone tone = SummitEnamelTone.Cream,
            float characterSpacing = float.NaN)
        {
            return SummitEnamelText.Create(
                parent,
                DisplayFontAsset(),
                label,
                groupLocalPosition,
                textSize,
                sortingOrder,
                tone,
                characterSpacing).Face;
        }

        private static void SetLayeredText(TextMeshPro anchor, string value)
        {
            if (anchor == null)
            {
                return;
            }

            var enamel = anchor.GetComponent<SummitEnamelText>() ??
                         anchor.GetComponentInParent<SummitEnamelText>();
            if (enamel != null)
            {
                enamel.SetText(value);
                return;
            }

            anchor.text = value;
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

        private GameObject CreateContainedSpriteButton(string name, string resourcePath, Vector3 position, int sortingOrder, float worldSize, Vector2 hitSize)
        {
            var renderer = CreateSprite(
                name,
                PrototypeSpriteFactory.LoadContainedSprite(resourcePath, worldSize),
                position,
                sortingOrder,
                1f);
            var collider = renderer.gameObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = hitSize;
            return renderer.gameObject;
        }

        private SpriteRenderer CreateDrawHoldCabin(string name, string resourcePath, Vector3 cabinPosition, int sortingOrder)
        {
            var renderer = CreateSprite(
                name,
                PrototypeSpriteFactory.LoadSprite(resourcePath, 200f),
                cabinPosition,
                sortingOrder,
                1f);
            SetSpriteWorldSize(renderer, _layout.DrawHoldCabinWidth, _layout.DrawHoldCabinHeight);
            return renderer;
        }

        private SpriteRenderer CreateHoldGlow()
        {
            var renderer = CreateSprite(
                "Hold Open Glow",
                PrototypeSpriteFactory.CreateRoundedSprite(new Color(1f, 0.82f, 0.18f, 0.14f), new Color(1f, 0.95f, 0.42f, 0.28f), 16f, 512, 512, 256f),
                _holdPosition + new Vector3(0f, 0f, -0.06f),
                9,
                1f);
            SetSpriteWorldSize(renderer, _layout.DrawHoldWellWidth, _layout.DrawHoldWellHeight);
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
            ApplyHoldCabinPulse(1f);
            _holdRenderer.color = Color.white;
            _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * (open ? 1.18f : 0.88f);
            _holdGlowRenderer.color = open ? new Color(1f, 0.86f, 0.24f, 0.24f) : new Color(1f, 0.76f, 0.18f, 0.07f);
        }

        private void ApplyHoldCabinPulse(float scaleMul)
        {
            _holdRenderer.transform.localScale = _holdWellBaseScale * scaleMul;
            _holdRenderer.transform.position = new Vector3(
                _holdCabinBasePosition.x,
                _holdPosition.y + _layout.DrawHoldWellOffsetY * scaleMul,
                _holdCabinBasePosition.z);
        }

        private System.Collections.IEnumerator AnimateHoldReceive()
        {
            var duration = PrototypeVisualMetrics.HoldReceiveAnimationSeconds;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var pulse = Mathf.Sin(t * Mathf.PI);
                var scaleMul = 1f + PrototypeVisualMetrics.HoldReceivePulseScale * pulse;
                ApplyHoldCabinPulse(scaleMul);
                _holdRenderer.color = Color.white;
                _holdGlowRenderer.transform.localScale = _holdGlowBaseScale * Mathf.Lerp(1.18f, 0.88f, t) * scaleMul;
                _holdGlowRenderer.color = new Color(1f, 0.78f, 0.18f, Mathf.Lerp(0.28f, 0.07f, t) + pulse * 0.10f);

                yield return null;
            }

            ApplyHoldCabinPulse(1f);
            _holdRenderer.color = Color.white;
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
            mesh.font = DisplayFontAsset();
            mesh.extraPadding = true;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sortingOrder = sortingOrder;
            return mesh;
        }

        private TMP_FontAsset DisplayFontAsset()
        {
            if (_displayFontAsset != null)
            {
                return _displayFontAsset;
            }

            var font = Resources.Load<Font>(SolivereType.FontResource);
            if (font == null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            _displayFontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 10, GlyphRenderMode.SDFAA, 2048, 2048);
            _displayFontAsset.name = "Fredoka Bold Display SDF";
            _displayFontAsset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789:/+-x.!?,'");
            return _displayFontAsset;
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
                var clip = Resources.Load<AudioClip>("Solivere/audio/" + name);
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

        private sealed class PlayBoosterSlot
        {
            public BoosterKind Kind;
            public GameObject Root;
            public SpriteRenderer Icon;
            public Collider2D Hit;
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
