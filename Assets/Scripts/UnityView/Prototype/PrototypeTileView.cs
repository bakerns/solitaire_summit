using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PrototypeTileView : MonoBehaviour
    {
        private Vector3 _homePosition;
        private Vector3 _baseScale = Vector3.one;
        private float _targetWorldWidth = 1f;
        private float _visualWorldWidth = 1f;
        private int _homeSortingOrder;
        private float _homeRotationZ;
        private Coroutine _moveRoutine;
        private Coroutine _pressRoutine;
        private Coroutine _idleRoutine;
        private Coroutine _wellRestRoutine;
        private float _poseScale = 1f;
        private float _wellRestScale = 1f;
        private float _settledWellScale = 1f;
        private PrototypeVectorSpadeTileVisual _vectorVisual;
        private Sprite _vectorVisualSprite;
        private Texture2D _vectorVisualNormalMap;
        private string _vectorVisualShapeType;
        private TileState _vectorVisualState;
        private bool _usesVectorVisual;
        private Color _lastVisualStateColor;
        private bool _lastVisualStateSelected;
        private bool _lastVisualStateMatchTarget;
        private bool _lastVisualStateBlocked;
        private bool _lastVisualStateDragging;
        private bool _visualStateDirty = true;

        public int TileId { get; private set; }
        public SpriteRenderer SpriteRenderer { get; private set; }
        public Vector3 HomePosition => _homePosition;
        public int HomeSortingOrder => _homeSortingOrder;
        public bool IsAnimating => _moveRoutine != null;
        public bool IsRemoving { get; private set; }
        public float TargetWorldWidth => _targetWorldWidth;

        public void Initialize(SoliverePrototypeController controller, int tileId, Sprite sprite, Camera camera, float targetWorldWidth, float visualWorldWidth)
        {
            TileId = tileId;
            _targetWorldWidth = targetWorldWidth;
            _visualWorldWidth = visualWorldWidth > 0f ? visualWorldWidth : targetWorldWidth;
            SpriteRenderer = GetComponent<SpriteRenderer>();
            SpriteRenderer.sprite = sprite;
            StripLegacyContactShadow();
            ApplyBaseScale();
            GetComponent<BoxCollider2D>().isTrigger = true;
            SetColliderEnabled(true);
            FitCollider();
            SetHome(transform.position);
        }

        public void SetTargetWorldSize(float targetWorldWidth, float visualWorldWidth)
        {
            if (IsRemoving)
            {
                return;
            }

            var nextVisual = visualWorldWidth > 0f ? visualWorldWidth : targetWorldWidth;
            if (Mathf.Abs(_targetWorldWidth - targetWorldWidth) < 0.001f &&
                Mathf.Abs(_visualWorldWidth - nextVisual) < 0.001f)
            {
                return;
            }

            _targetWorldWidth = targetWorldWidth;
            _visualWorldWidth = nextVisual;
            if (_usesVectorVisual)
            {
                _baseScale = Vector3.one;
                if (_moveRoutine == null)
                {
                    ApplyPresentedScale();
                }

                if (_vectorVisual != null)
                {
                    _vectorVisual.Build(
                        _vectorVisualSprite,
                        _vectorVisualNormalMap,
                        _vectorVisualShapeType,
                        _vectorVisualState,
                        _visualWorldWidth,
                        _visualWorldWidth * PrototypeVisualMetrics.TileAspect);
                }
            }
            else
            {
                ApplyBaseScale();
            }

            FitCollider();
        }

        public void SetSprite(Sprite sprite)
        {
            if (IsRemoving)
            {
                return;
            }

            if (SpriteRenderer.sprite == sprite)
            {
                return;
            }

            ClearVectorVisual();
            SpriteRenderer.sprite = sprite;
            _visualStateDirty = true;

            ApplyBaseScale();
            FitCollider();
        }

        public void UseVectorTileVisual(Sprite symbolSprite, Texture2D normalMap, string shapeType, TileState state)
        {
            if (IsRemoving)
            {
                return;
            }

            _baseScale = Vector3.one;
            if (_moveRoutine == null)
            {
                ApplyPresentedScale();
            }

            if (_vectorVisual == null)
            {
                var visualObject = new GameObject("Unity Vector Tile Visual");
                visualObject.transform.SetParent(transform, false);
                visualObject.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                _vectorVisual = visualObject.AddComponent<PrototypeVectorSpadeTileVisual>();
            }

            if (_vectorVisualSprite != symbolSprite ||
                _vectorVisualNormalMap != normalMap ||
                _vectorVisualShapeType != shapeType ||
                _vectorVisualState != state)
            {
                _vectorVisual.Build(symbolSprite, normalMap, shapeType, state, _visualWorldWidth, _visualWorldWidth * PrototypeVisualMetrics.TileAspect);
                _vectorVisualSprite = symbolSprite;
                _vectorVisualNormalMap = normalMap;
                _vectorVisualShapeType = shapeType;
                _vectorVisualState = state;
            }

            _usesVectorVisual = true;
            SpriteRenderer.enabled = false;
            _vectorVisual.SetVisible(true);
            _vectorVisual.SetSortingOrder(_homeSortingOrder);
            FitCollider();
            _visualStateDirty = true;
        }

        public void ClearVectorVisual()
        {
            _usesVectorVisual = false;
            _visualStateDirty = true;
            if (SpriteRenderer != null)
            {
                SpriteRenderer.enabled = true;
            }

            if (_vectorVisual != null)
            {
                _vectorVisual.SetVisible(false);
            }
        }

        public void SetHome(Vector3 position)
        {
            SetHome(position, _homeRotationZ);
        }

        public void SetHome(Vector3 position, float rotationZ)
        {
            SetHome(position, rotationZ, snapToHome: true);
        }

        public void SetHome(Vector3 position, float rotationZ, bool snapToHome)
        {
            _homePosition = position;
            _homeRotationZ = rotationZ;
            if (snapToHome && _moveRoutine == null)
            {
                transform.position = position;
                transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            }
        }

        public void SetVisualState(bool blocked, bool selected, bool dragging, bool matchTarget = false)
        {
            var color = Color.white;
            if (blocked)
            {
                color = new Color(0.78f, 0.78f, 0.82f, 1f);
            }

            if (selected)
            {
                color = new Color(1f, 0.95f, 0.55f, 1f);
            }

            if (dragging)
            {
                color = Color.white;
            }

            if (!_visualStateDirty &&
                SpriteRenderer.color == color &&
                _lastVisualStateColor == color &&
                _lastVisualStateBlocked == blocked &&
                _lastVisualStateSelected == selected &&
                _lastVisualStateDragging == dragging &&
                _lastVisualStateMatchTarget == matchTarget)
            {
                return;
            }

            SpriteRenderer.color = color;
            if (_usesVectorVisual)
            {
                SpriteRenderer.enabled = false;
                _vectorVisual.SetTint(color);
                _vectorVisual.SetLightingState(blocked, selected, dragging, matchTarget);
            }

            SetHighlight(selected, matchTarget);
            _lastVisualStateColor = color;
            _lastVisualStateBlocked = blocked;
            _lastVisualStateSelected = selected;
            _lastVisualStateDragging = dragging;
            _lastVisualStateMatchTarget = matchTarget;
            _visualStateDirty = false;

            if (selected || dragging)
            {
                ClearWellRestImmediate();
            }
            else
            {
                SettleWellRest();
            }

            if (selected && !dragging && !blocked)
            {
                StartSelectedIdle();
            }
            else
            {
                StopSelectedIdle(restoreRestPose: !dragging && !IsRemoving);
            }
        }

        public void SnapHome()
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            transform.position = _homePosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            SetPoseScale(1f);
            SettleWellRest();
            SpriteRenderer.color = Color.white;
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            _visualStateDirty = true;
            if (_usesVectorVisual && _vectorVisual != null)
            {
                SpriteRenderer.enabled = false;
                _vectorVisual.SetSortingOrder(_homeSortingOrder);
                _vectorVisual.SetTint(Color.white);
                _vectorVisual.SetLightingState(blocked: false, selected: false, dragging: false, matchTarget: false);
            }

            SetHighlight(false, false);
        }

        public void SetSortingOrder(int order)
        {
            if (_homeSortingOrder == order && SpriteRenderer.sortingOrder == order)
            {
                return;
            }

            _homeSortingOrder = order;
            SpriteRenderer.sortingOrder = order;
            SetHighlightSortingOrder(order - 1);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetSortingOrder(order);
            }
        }

        public void PutOnTop()
        {
            SpriteRenderer.sortingOrder = 1000;
            SetHighlightSortingOrder(999);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetSortingOrder(1000);
            }
        }

        public void SetTemporarySortingOrder(int order)
        {
            if (SpriteRenderer.sortingOrder == order)
            {
                return;
            }

            SpriteRenderer.sortingOrder = order;
            SetHighlightSortingOrder(order - 1);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetSortingOrder(order);
            }
        }

        public bool ShouldAnimateHomeSnap
        {
            get
            {
                return _moveRoutine == null &&
                       _idleRoutine == null &&
                       _pressRoutine == null &&
                       Vector3.Distance(transform.position, _homePosition) > 0.02f;
            }
        }

        public float ContactShadowStrength => 0f;
        public float WellRestScale => _wellRestScale;

        public void SetSettledWellScale(float scale)
        {
            _settledWellScale = Mathf.Clamp(scale, 0.01f, 1f);
        }

        public void ClearWellRestImmediate()
        {
            StopWellRestRoutine();
            if (Mathf.Abs(_wellRestScale - 1f) < 0.001f)
            {
                return;
            }

            _wellRestScale = 1f;
            ApplyPresentedScale();
        }

        public void AnimatePressDown()
        {
            StopSelectedIdle(restoreRestPose: false);
            StopPressRoutine();
            ClearWellRestImmediate();
            _pressRoutine = StartCoroutine(PressSquash());
        }

        public void AnimatePickupLift()
        {
            AnimatePickupLift(PrototypeVisualMetrics.TilePickupScale);
        }

        public void AnimatePickupLift(float scaleMultiplier)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            PutOnTop();
            ClearWellRestImmediate();
            SetPoseScale(scaleMultiplier);
        }

        public void AnimateDropHome(float duration)
        {
            AnimateDropHome(duration, Color.white, shake: false);
        }

        public void AnimateDropHome(float duration, Color finalColor, bool shake)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            ClearWellRestImmediate();
            _moveRoutine = StartCoroutine(DropHome(duration, finalColor, shake));
        }

        public void SetScaleMultiplier(float multiplier)
        {
            SetPoseScale(multiplier);
        }

        public void SetOverlayTint(Color color)
        {
            SetPresentedColor(color);
        }

        private void SetPresentedColor(Color color)
        {
            SpriteRenderer.color = color;
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetTint(color);
            }

            _visualStateDirty = true;
        }

        public void SetDragMagnetEffect(Vector3 targetPosition, float strength)
        {
            strength = Mathf.Clamp01(strength);
            var direction = targetPosition - transform.position;
            var rotation = direction.sqrMagnitude <= 0.0001f ? 0f : Mathf.Clamp(-direction.normalized.x * 8f, -8f, 8f);
            SetPoseScale(Mathf.Lerp(1.08f, 1.15f, strength));
            transform.localRotation = Quaternion.Euler(0f, 0f, rotation * strength);
            SpriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.72f, 1f), strength * 0.75f);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetTint(SpriteRenderer.color);
                _vectorVisual.SetLightingState(blocked: false, selected: false, dragging: true, matchTarget: strength > 0.25f);
            }

            _visualStateDirty = true;
        }

        public void ClearDragMagnetEffect(float scaleMultiplier = 1f)
        {
            SetPoseScale(scaleMultiplier);
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            SpriteRenderer.color = Color.white;
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetTint(Color.white);
                _vectorVisual.SetLightingState(blocked: false, selected: false, dragging: false, matchTarget: false);
            }

            _visualStateDirty = true;
        }

        public void SetMatchTargetIntensity(float intensity)
        {
            intensity = Mathf.Clamp01(intensity);
            SetPoseScale(Mathf.Lerp(1f, PrototypeVisualMetrics.MatchTargetScale, intensity));
        }

        public void AnimateToHome(float duration)
        {
            AnimateTo(_homePosition, duration);
        }

        public void AnimateToHome(float duration, float lift, float startScale, float endScale)
        {
            AnimateTo(_homePosition, duration, lift, startScale, endScale);
        }

        public void AnimateTo(Vector3 target, float duration)
        {
            AnimateTo(target, duration, 0f, CurrentScaleMultiplier(), 1f);
        }

        public void AnimateTo(Vector3 target, float duration, float lift, float startScale, float endScale)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            ClearWellRestImmediate();
            _moveRoutine = StartCoroutine(MoveTo(target, duration, lift, startScale, endScale));
        }

        public void AnimateFrom(Vector3 start, Vector3 target, float duration, float lift, float startScale, float endScale, float delay = 0f)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            transform.position = start;
            ClearWellRestImmediate();
            SetPoseScale(startScale);
            _moveRoutine = StartCoroutine(MoveTo(target, duration, lift, startScale, endScale, delay));
        }

        public void AnimateSlideFrom(Vector3 start, Vector3 target, float duration, float delay, float startScale, float endScale)
        {
            AnimateMotionFrom(start, target, new TileMotionProfile(duration, delay, startScale, endScale, 0f, 0f, _homeRotationZ, hideAtEnd: false));
        }

        public void AnimateSlideToHidden(Vector3 target, float duration, float delay)
        {
            AnimateMotionTo(target, new TileMotionProfile(duration, delay, CurrentScaleMultiplier(), 0.94f, 0f, CurrentRotationZ(), _homeRotationZ, hideAtEnd: true));
        }

        public void AnimateSlideFromToHidden(Vector3 start, Vector3 target, float duration, float delay, float startScale, float endScale)
        {
            AnimateMotionFrom(start, target, new TileMotionProfile(duration, delay, startScale, endScale, 0f, 0f, _homeRotationZ, hideAtEnd: true));
        }

        public void AnimateMotionFrom(Vector3 start, Vector3 target, TileMotionProfile profile)
        {
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            transform.position = start;
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.StartRotation);
            ClearWellRestImmediate();
            SetPoseScale(profile.StartScale);
            _moveRoutine = StartCoroutine(MotionTo(target, profile));
        }

        public void AnimateRecycleVacuumFrom(Vector3 start, Vector3 spreadPoint, Vector3 target, TileMotionProfile profile)
        {
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            transform.position = start;
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.StartRotation);
            ClearWellRestImmediate();
            SetPoseScale(profile.StartScale);
            _moveRoutine = StartCoroutine(RecycleVacuumTo(spreadPoint, target, profile));
        }

        public void AnimateMotionTo(Vector3 target, TileMotionProfile profile)
        {
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            ClearWellRestImmediate();
            _moveRoutine = StartCoroutine(MotionTo(target, profile));
        }

        public void AnimateRemove(float duration)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: false);
            IsRemoving = true;
            ClearWellRestImmediate();
            _moveRoutine = StartCoroutine(Remove(transform.position, duration));
        }

        public void AnimateRemoveToward(Vector3 target, float duration)
        {
            StopMoveRoutine(completeRemoval: false);
            IsRemoving = true;
            ClearWellRestImmediate();
            _moveRoutine = StartCoroutine(Remove(target, duration));
        }

        public void AnimateMatchPopToward(Vector3 target, float duration)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: false);
            IsRemoving = true;
            ClearWellRestImmediate();
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _moveRoutine = StartCoroutine(MatchPop(target, duration));
        }

        public void AnimateVacuumToward(Vector3 target, float duration, float delay = 0f, float gatherDuration = 0f)
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: false);
            IsRemoving = true;
            ClearWellRestImmediate();
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _moveRoutine = StartCoroutine(VacuumToward(target, duration, delay, gatherDuration));
        }

        public void ForceHideRemoved()
        {
            StopMoveRoutine(completeRemoval: false);
            FinishRemoved();
        }

        public void ClearRemovedState()
        {
            StopMoveRoutine(completeRemoval: false);
            IsRemoving = false;
            SetColliderEnabled(true);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                SpriteRenderer.enabled = false;
                _vectorVisual.SetVisible(true);
            }
            else if (SpriteRenderer != null)
            {
                SpriteRenderer.enabled = true;
            }

            SetPresentedColor(Color.white);
            ClearWellRestImmediate();
            SetPoseScale(1f);
        }

        public void AnimateInvalidReturn(float duration)
        {
            AnimateInvalidReturn(duration, Color.white);
        }

        public void AnimateInvalidReturn(float duration, Color finalColor)
        {
            AnimateDropHome(duration, finalColor, shake: true);
        }

        public void AnimateUncoverWake()
        {
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            StopMoveRoutine(completeRemoval: true);
            if (!CanStartLiveMotion())
            {
                return;
            }

            _moveRoutine = StartCoroutine(UncoverWake());
        }

        private bool CanStartLiveMotion()
        {
            return !IsRemoving && isActiveAndEnabled;
        }

        private void StopMoveRoutine(bool completeRemoval = true)
        {
            if (_moveRoutine == null)
            {
                return;
            }

            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
            if (completeRemoval && IsRemoving)
            {
                FinishRemoved();
            }
        }

        private System.Collections.IEnumerator MoveTo(Vector3 target, float duration, float lift, float startScale, float endScale, float delay = 0f)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var start = transform.position;
            var wellFrom = _wellRestScale;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var eased = EaseOutBack(t);
                var position = Vector3.LerpUnclamped(start, target, Mathf.Clamp01(eased));
                if (lift > 0f)
                {
                    position.y += Mathf.Sin(t * Mathf.PI) * lift;
                }

                transform.position = position;
                ApplyWellRestAlongTravel(wellFrom, t);
                SetPoseScale(Mathf.LerpUnclamped(startScale, endScale, EaseOutCubic(t)));
                yield return null;
            }

            transform.position = target;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            _wellRestScale = _settledWellScale;
            SetPoseScale(endScale);
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            _moveRoutine = null;
        }

        private System.Collections.IEnumerator MotionTo(Vector3 target, TileMotionProfile profile)
        {
            if (profile.Delay > 0f)
            {
                yield return new WaitForSeconds(profile.Delay);
            }

            var start = transform.position;
            var wellFrom = _wellRestScale;
            var control = CalculateControlPoint(start, target, profile.ArcHeight);
            var elapsed = 0f;
            while (elapsed < profile.Duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, profile.Duration));
                var eased = EaseInOutCubic(t);
                transform.position = QuadraticBezier(start, control, target, eased);
                if (!profile.HideAtEnd)
                {
                    ApplyWellRestAlongTravel(wellFrom, t);
                }

                SetPoseScale(Mathf.LerpUnclamped(profile.StartScale, profile.EndScale, EaseOutCubic(t)));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(profile.StartRotation, profile.EndRotation, eased));
                yield return null;
            }

            transform.position = target;
            if (!profile.HideAtEnd)
            {
                _wellRestScale = _settledWellScale;
            }

            SetPoseScale(profile.EndScale);
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.HideAtEnd ? profile.EndRotation : _homeRotationZ);
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            SetHighlight(false, false);
            if (profile.HideAtEnd)
            {
                gameObject.SetActive(false);
            }

            _moveRoutine = null;
        }

        private System.Collections.IEnumerator RecycleVacuumTo(Vector3 spreadPoint, Vector3 target, TileMotionProfile profile)
        {
            if (profile.Delay > 0f)
            {
                yield return new WaitForSeconds(profile.Delay);
            }

            var start = transform.position;
            var gatherControl = CalculateControlPoint(start, spreadPoint, profile.ArcHeight);
            var elapsed = 0f;
            var spreadDuration = profile.Duration * 0.64f;
            var vacuumDuration = profile.Duration * 0.36f;

            while (elapsed < spreadDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, spreadDuration));
                var eased = EaseOutCubic(t);
                transform.position = QuadraticBezier(start, gatherControl, spreadPoint, eased);
                SetPoseScale(Mathf.LerpUnclamped(profile.StartScale, Mathf.Max(profile.StartScale, 1.05f), Mathf.Sin(t * Mathf.PI)));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(profile.StartRotation, profile.StartRotation * 0.45f, eased));
                yield return null;
            }

            var vacuumStart = transform.position;
            var vacuumRotation = CurrentRotationZ();
            var wellFrom = _wellRestScale;
            elapsed = 0f;
            while (elapsed < vacuumDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, vacuumDuration));
                var eased = EaseInCubic(t);
                transform.position = Vector3.LerpUnclamped(vacuumStart, target, eased);
                ApplyWellRestAlongTravel(wellFrom, t);
                SetPoseScale(Mathf.LerpUnclamped(profile.StartScale, profile.EndScale, eased));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(vacuumRotation, profile.EndRotation, eased));
                yield return null;
            }

            transform.position = target;
            _wellRestScale = _settledWellScale;
            SetPoseScale(profile.EndScale);
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.HideAtEnd ? profile.EndRotation : _homeRotationZ);
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            SetHighlight(false, false);
            if (profile.HideAtEnd)
            {
                gameObject.SetActive(false);
            }

            _moveRoutine = null;
        }

        private System.Collections.IEnumerator Remove(Vector3 target, float duration)
        {
            PutOnTop();
            var startPose = CurrentScaleMultiplier();
            var startColor = SpriteRenderer.color;
            var startPosition = transform.position;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var eased = EaseInCubic(t);
                transform.position = Vector3.LerpUnclamped(startPosition, target, eased);
                SetPoseScale(Mathf.LerpUnclamped(startPose, startPose * 0.12f, eased));
                SetPresentedColor(Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0f), eased));
                yield return null;
            }

            FinishRemoved();
        }

        private System.Collections.IEnumerator MatchPop(Vector3 target, float duration)
        {
            PutOnTop();
            SetHighlight(false, false);
            var startPose = CurrentScaleMultiplier();
            var peakPose = startPose * 1.05f;
            var settlePose = startPose * 0.89f;
            var endPose = startPose * 0.17f;
            var startColor = SpriteRenderer.color;
            var startPosition = transform.position;
            var startRotation = CurrentRotationZ();
            var travel = target - startPosition;
            var snapTarget = startPosition + Vector3.ClampMagnitude(travel, 0.62f);
            var direction = travel.sqrMagnitude <= 0.0001f ? Vector3.up : travel.normalized;
            var settleTarget = snapTarget - direction * 0.045f;
            var rotationBump = Mathf.Clamp(-direction.x * 7f, -7f, 7f);
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                if (t < 0.34f)
                {
                    var snapT = EaseOutCubic(t / 0.34f);
                    transform.position = Vector3.LerpUnclamped(startPosition, snapTarget, snapT);
                    SetPoseScale(Mathf.LerpUnclamped(startPose, peakPose, snapT));
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation, startRotation + rotationBump, snapT));
                    SetPresentedColor(Color.Lerp(startColor, new Color(1f, 0.96f, 0.66f, 1f), snapT));
                }
                else if (t < 0.52f)
                {
                    var impactT = EaseOutCubic((t - 0.34f) / 0.18f);
                    transform.position = Vector3.LerpUnclamped(snapTarget, settleTarget, impactT);
                    SetPoseScale(Mathf.LerpUnclamped(peakPose, settlePose, impactT));
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation + rotationBump, startRotation - rotationBump * 0.25f, impactT));
                    SetPresentedColor(Color.Lerp(new Color(1f, 0.96f, 0.66f, 1f), Color.white, impactT));
                }
                else
                {
                    var popT = EaseInCubic((t - 0.52f) / 0.48f);
                    transform.position = Vector3.LerpUnclamped(settleTarget, settleTarget + direction * 0.09f, popT);
                    SetPoseScale(Mathf.LerpUnclamped(settlePose, endPose, popT));
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation - rotationBump * 0.25f, startRotation, popT));
                    SetPresentedColor(Color.Lerp(Color.white, new Color(1f, 1f, 1f, 0f), popT));
                }

                yield return null;
            }

            FinishRemoved();
        }

        private System.Collections.IEnumerator VacuumToward(Vector3 target, float duration, float delay, float gatherDuration)
        {
            PutOnTop();
            SetHighlight(false, false);
            var startPose = CurrentScaleMultiplier();
            var startColor = SpriteRenderer.color;
            var startPosition = transform.position;
            var startRotation = CurrentRotationZ();
            var gold = new Color(1f, 0.90f, 0.52f, 1f);

            gatherDuration = Mathf.Max(0f, gatherDuration);
            if (gatherDuration > 0f)
            {
                var lift = startPosition + new Vector3(0f, 0.16f, -0.04f);
                var gatherElapsed = 0f;
                while (gatherElapsed < gatherDuration)
                {
                    gatherElapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(gatherElapsed / gatherDuration);
                    var eased = EaseOutCubic(t);
                    transform.position = Vector3.LerpUnclamped(startPosition, lift, eased);
                    SetPoseScale(Mathf.LerpUnclamped(startPose, startPose * 1.07f, eased));
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation, startRotation * 0.35f, eased));
                    SetPresentedColor(Color.Lerp(startColor, Color.Lerp(startColor, gold, 0.22f), eased));
                    yield return null;
                }

                startPosition = transform.position;
                startPose = CurrentScaleMultiplier();
                startColor = SpriteRenderer.color;
                startRotation = CurrentRotationZ();
            }

            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var travel = target - startPosition;
            var climb = Vector3.Lerp(startPosition, target, 0.40f);
            climb.y += Mathf.Max(0.62f, travel.magnitude * 0.16f);
            climb.x = Mathf.Lerp(startPosition.x, target.x, 0.58f);
            var spin = Mathf.Clamp(-travel.x * 6.5f, -11f, 11f);
            var elapsed = 0f;
            duration = Mathf.Max(0.001f, duration);
            var flightColor = startColor;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseInQuart(t);
                transform.position = QuadraticBezier(startPosition, climb, target, eased);
                var scaleT = Mathf.InverseLerp(0.38f, 1f, t);
                SetPoseScale(Mathf.LerpUnclamped(startPose, startPose * 0.07f, EaseInCubic(scaleT)));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation, startRotation + spin, eased));
                var gild = Mathf.SmoothStep(0.12f, 0.62f, t);
                var tinted = Color.Lerp(flightColor, gold, gild);
                var fade = Mathf.InverseLerp(0.72f, 1f, t);
                SetPresentedColor(Color.Lerp(tinted, new Color(gold.r, gold.g, gold.b, 0f), fade));
                yield return null;
            }

            FinishRemoved();
        }

        private void FinishRemoved()
        {
            IsRemoving = true;
            StopPressRoutine();
            StopSelectedIdle(restoreRestPose: false);
            SetColliderEnabled(false);
            if (_vectorVisual != null)
            {
                _vectorVisual.SetVisible(false);
            }

            if (SpriteRenderer != null)
            {
                SpriteRenderer.enabled = false;
            }

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            _moveRoutine = null;
        }

        private System.Collections.IEnumerator DropHome(float duration, Color finalColor, bool shake)
        {
            var start = transform.position;
            var startScale = CurrentScaleMultiplier();
            var wellFrom = _wellRestScale;
            var startRotation = CurrentRotationZ();
            var startColor = shake ? new Color(1f, 0.72f, 0.62f, 1f) : SpriteRenderer.color;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var eased = EaseOutCubic(t);
                var wobble = shake ? Mathf.Sin(t * Mathf.PI * 8f) * (1f - t) * 0.12f : 0f;
                transform.position = Vector3.LerpUnclamped(start, _homePosition, eased) + new Vector3(wobble, 0f, 0f);
                ApplyWellRestAlongTravel(wellFrom, t);
                SetPoseScale(Mathf.LerpUnclamped(startScale, 1f, eased));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation, _homeRotationZ, eased));
                SetPresentedColor(Color.Lerp(startColor, finalColor, eased));
                yield return null;
            }

            transform.position = _homePosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            _wellRestScale = _settledWellScale;
            SetPoseScale(1f);
            SetPresentedColor(finalColor);
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            SetHighlight(false, false);
            _moveRoutine = null;
        }

        private System.Collections.IEnumerator PressSquash()
        {
            var startScale = CurrentScaleMultiplier();
            var elapsed = 0f;
            const float duration = 0.05f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                SetPoseScale(Mathf.LerpUnclamped(startScale, PrototypeVisualMetrics.TilePressSquash, t));
                yield return null;
            }

            SetPoseScale(PrototypeVisualMetrics.TilePressSquash);
            _pressRoutine = null;
        }

        private void StartSelectedIdle()
        {
            if (_idleRoutine != null || _moveRoutine != null || !isActiveAndEnabled)
            {
                return;
            }

            _idleRoutine = StartCoroutine(SelectedIdle());
        }

        private void StopSelectedIdle(bool restoreRestPose)
        {
            if (_idleRoutine != null)
            {
                StopCoroutine(_idleRoutine);
                _idleRoutine = null;
            }

            if (restoreRestPose &&
                _moveRoutine == null &&
                _pressRoutine == null &&
                !IsRemoving &&
                Vector3.Distance(transform.position, _homePosition) < 0.08f)
            {
                transform.position = _homePosition;
                SetPoseScale(1f);
                SettleWellRest();
            }
        }

        private System.Collections.IEnumerator SelectedIdle()
        {
            while (true)
            {
                if (_moveRoutine == null && _pressRoutine == null)
                {
                    var wave = (Mathf.Sin(Time.unscaledTime * 2.15f) + 1f) * 0.5f;
                    var scale = 1.018f + PrototypeVisualMetrics.TileSelectedIdleScale * wave;
                    SetPoseScale(scale);
                    transform.position = _homePosition + new Vector3(0f, 0.012f + PrototypeVisualMetrics.TileSelectedIdleBob * wave, 0f);
                }

                yield return null;
            }
        }

        private void StripLegacyContactShadow()
        {
            var leftovers = new System.Collections.Generic.List<GameObject>();
            foreach (var child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && child.name == "Tile Contact Shadow")
                {
                    leftovers.Add(child.gameObject);
                }
            }

            for (var i = 0; i < leftovers.Count; i++)
            {
                Destroy(leftovers[i]);
            }
        }

        private void StopPressRoutine()
        {
            if (_pressRoutine == null)
            {
                return;
            }

            StopCoroutine(_pressRoutine);
            _pressRoutine = null;
        }

        private System.Collections.IEnumerator UncoverWake()
        {
            var start = _homePosition;
            var startColor = new Color(0.78f, 0.78f, 0.82f, 1f);
            ApplySurfaceColor(startColor, blockedLighting: true);
            var elapsed = 0f;
            var duration = PrototypeVisualMetrics.UncoverWakeSeconds;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var lift = Mathf.Sin(t * Mathf.PI) * PrototypeVisualMetrics.UncoverWakeLift;
                var scale = t < 0.45f
                    ? Mathf.Lerp(0.96f, 1.08f, EaseOutCubic(t / 0.45f))
                    : Mathf.Lerp(1.08f, 1f, EaseOutCubic((t - 0.45f) / 0.55f));
                transform.position = start + new Vector3(0f, lift, 0f);
                SetPoseScale(scale);
                ApplySurfaceColor(Color.Lerp(startColor, Color.white, EaseOutCubic(t)), blockedLighting: t < 0.35f);
                yield return null;
            }

            transform.position = _homePosition;
            SetPoseScale(1f);
            ApplySurfaceColor(Color.white, blockedLighting: false);
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            _visualStateDirty = true;
            _moveRoutine = null;
            SettleWellRest();
        }

        private void ApplySurfaceColor(Color color, bool blockedLighting)
        {
            SpriteRenderer.color = color;
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetTint(color);
                _vectorVisual.SetLightingState(blockedLighting, selected: false, dragging: false, matchTarget: false);
            }
        }

        public void RestoreSortingOrder()
        {
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            SetHighlightSortingOrder(_homeSortingOrder - 1);
            if (_usesVectorVisual && _vectorVisual != null)
            {
                _vectorVisual.SetSortingOrder(_homeSortingOrder);
            }
        }

        private void OnEnable()
        {
            StripLegacyContactShadow();
        }

        private void OnDisable()
        {
            if (IsRemoving)
            {
                if (_vectorVisual != null)
                {
                    _vectorVisual.SetVisible(false);
                }

                if (SpriteRenderer != null)
                {
                    SpriteRenderer.enabled = false;
                }
            }

            _moveRoutine = null;
            _pressRoutine = null;
            _idleRoutine = null;
            _wellRestRoutine = null;
        }

        private void SetHighlight(bool selected, bool matchTarget)
        {
            // Intentionally disabled. Selection/match feedback must not create
            // a large translucent duplicate of the tile artwork.
        }

        private void SetHighlightSortingOrder(int order)
        {
            // No highlight renderer is used.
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

        private static float EaseInQuart(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * t;
        }

        private static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static Vector3 CalculateControlPoint(Vector3 start, Vector3 target, float arcHeight)
        {
            var midpoint = (start + target) * 0.5f;
            var direction = target - start;
            if (direction.sqrMagnitude <= 0.0001f || Mathf.Approximately(arcHeight, 0f))
            {
                return midpoint;
            }

            var perpendicular = new Vector3(-direction.y, direction.x, 0f).normalized;
            return midpoint + perpendicular * arcHeight;
        }

        private static Vector3 QuadraticBezier(Vector3 start, Vector3 control, Vector3 target, float t)
        {
            var inverse = 1f - t;
            return inverse * inverse * start + 2f * inverse * t * control + t * t * target;
        }

        private float CurrentRotationZ()
        {
            return transform.localEulerAngles.z > 180f ? transform.localEulerAngles.z - 360f : transform.localEulerAngles.z;
        }

        private static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float overshoot = 1.28f;
            var shifted = t - 1f;
            return 1f + shifted * shifted * ((overshoot + 1f) * shifted + overshoot);
        }

        private void ApplyBaseScale()
        {
            if (SpriteRenderer == null || SpriteRenderer.sprite == null || SpriteRenderer.sprite.bounds.size.x <= 0f)
            {
                _baseScale = Vector3.one;
                return;
            }

            var width = _visualWorldWidth > 0.001f ? _visualWorldWidth : _targetWorldWidth;
            var height = width * PrototypeVisualMetrics.TileAspect;
            var bounds = SpriteRenderer.sprite.bounds.size;
            _baseScale = new Vector3(
                width / Mathf.Max(bounds.x, 0.001f),
                height / Mathf.Max(bounds.y, 0.001f),
                1f);
            if (_moveRoutine == null)
            {
                ApplyPresentedScale();
            }
        }

        private float CurrentScaleMultiplier()
        {
            return _poseScale;
        }

        private void SetPoseScale(float poseScale)
        {
            _poseScale = poseScale;
            ApplyPresentedScale();
        }

        private void ApplyPresentedScale()
        {
            transform.localScale = _baseScale * _poseScale * _wellRestScale;
            FitCollider();
        }

        private void ApplyWellRestAlongTravel(float from, float t)
        {
            _wellRestScale = Mathf.LerpUnclamped(from, _settledWellScale, EaseOutCubic(Mathf.Clamp01(t)));
        }

        public void SettleWellRest()
        {
            if (IsRemoving ||
                _moveRoutine != null ||
                _pressRoutine != null ||
                _lastVisualStateSelected ||
                _lastVisualStateDragging)
            {
                return;
            }

            if (Mathf.Abs(_wellRestScale - _settledWellScale) < 0.001f)
            {
                return;
            }

            if (!isActiveAndEnabled)
            {
                _wellRestScale = _settledWellScale;
                return;
            }

            StopWellRestRoutine();
            _wellRestRoutine = StartCoroutine(AnimateWellRest(_wellRestScale, _settledWellScale));
        }

        private void StopWellRestRoutine()
        {
            if (_wellRestRoutine == null)
            {
                return;
            }

            StopCoroutine(_wellRestRoutine);
            _wellRestRoutine = null;
        }

        private System.Collections.IEnumerator AnimateWellRest(float from, float to)
        {
            var elapsed = 0f;
            var duration = PrototypeVisualMetrics.WellRestAnimationSeconds;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                _wellRestScale = Mathf.LerpUnclamped(from, to, EaseOutCubic(t));
                ApplyPresentedScale();
                yield return null;
            }

            _wellRestScale = to;
            ApplyPresentedScale();
            _wellRestRoutine = null;
        }

        private void FitCollider()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box == null)
            {
                return;
            }

            var well = Mathf.Max(0.01f, _wellRestScale);
            if (_usesVectorVisual)
            {
                box.size = new Vector2(_visualWorldWidth, _visualWorldWidth * PrototypeVisualMetrics.TileAspect) / well;
                box.offset = Vector2.zero;
                return;
            }

            if (SpriteRenderer == null || SpriteRenderer.sprite == null)
            {
                box.size = new Vector2(1f, 1.5f);
                return;
            }

            box.size = SpriteRenderer.sprite.bounds.size / well;
        }

        private void SetColliderEnabled(bool enabled)
        {
            var box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.enabled = enabled;
            }
        }
    }
}
