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

        public void Initialize(SolitaireSummitPrototypeController controller, int tileId, Sprite sprite, Camera camera, float targetWorldWidth, float visualWorldWidth)
        {
            TileId = tileId;
            _targetWorldWidth = targetWorldWidth;
            _visualWorldWidth = visualWorldWidth > 0f ? visualWorldWidth : targetWorldWidth;
            SpriteRenderer = GetComponent<SpriteRenderer>();
            SpriteRenderer.sprite = sprite;
            ApplyBaseScale();
            GetComponent<BoxCollider2D>().isTrigger = true;
            FitCollider();
            SetHome(transform.position);
        }

        public void SetSprite(Sprite sprite)
        {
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
            _baseScale = Vector3.one;
            if (_moveRoutine == null)
            {
                transform.localScale = _baseScale;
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
            _homePosition = position;
            _homeRotationZ = rotationZ;
            if (_moveRoutine == null)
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

            if (matchTarget)
            {
                color = new Color(0.82f, 1f, 0.72f, 1f);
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
        }

        public void SnapHome()
        {
            StopMoveRoutine();
            transform.position = _homePosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            transform.localScale = _baseScale;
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

        public void SetScaleMultiplier(float multiplier)
        {
            transform.localScale = _baseScale * multiplier;
        }

        public void SetDragMagnetEffect(Vector3 targetPosition, float strength)
        {
            strength = Mathf.Clamp01(strength);
            var direction = targetPosition - transform.position;
            var rotation = direction.sqrMagnitude <= 0.0001f ? 0f : Mathf.Clamp(-direction.normalized.x * 8f, -8f, 8f);
            transform.localScale = _baseScale * Mathf.Lerp(1.08f, 1.15f, strength);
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
            transform.localScale = _baseScale * scaleMultiplier;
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
            // Intentionally disabled: the old match-target overlay used a tinted,
            // enlarged copy of the whole tile and produced a large translucent ghost.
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
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(MoveTo(target, duration, lift, startScale, endScale));
        }

        public void AnimateFrom(Vector3 start, Vector3 target, float duration, float lift, float startScale, float endScale, float delay = 0f)
        {
            StopMoveRoutine();
            transform.position = start;
            transform.localScale = _baseScale * startScale;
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
            StopMoveRoutine();
            transform.position = start;
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.StartRotation);
            transform.localScale = _baseScale * profile.StartScale;
            _moveRoutine = StartCoroutine(MotionTo(target, profile));
        }

        public void AnimateRecycleVacuumFrom(Vector3 start, Vector3 spreadPoint, Vector3 target, TileMotionProfile profile)
        {
            StopMoveRoutine();
            transform.position = start;
            transform.localRotation = Quaternion.Euler(0f, 0f, profile.StartRotation);
            transform.localScale = _baseScale * profile.StartScale;
            _moveRoutine = StartCoroutine(RecycleVacuumTo(spreadPoint, target, profile));
        }

        public void AnimateMotionTo(Vector3 target, TileMotionProfile profile)
        {
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(MotionTo(target, profile));
        }

        public void AnimateRemove(float duration)
        {
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(Remove(transform.position, duration));
        }

        public void AnimateRemoveToward(Vector3 target, float duration)
        {
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(Remove(target, duration));
        }

        public void AnimateMatchPopToward(Vector3 target, float duration)
        {
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(MatchPop(target, duration));
        }

        public void AnimateInvalidReturn(float duration)
        {
            AnimateInvalidReturn(duration, Color.white);
        }

        public void AnimateInvalidReturn(float duration, Color finalColor)
        {
            StopMoveRoutine();
            _moveRoutine = StartCoroutine(InvalidReturn(duration, finalColor));
        }

        private System.Collections.IEnumerator MoveTo(Vector3 target, float duration, float lift, float startScale, float endScale, float delay = 0f)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var start = transform.position;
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
                transform.localScale = _baseScale * Mathf.LerpUnclamped(startScale, endScale, EaseOutCubic(t));
                yield return null;
            }

            transform.position = target;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            transform.localScale = _baseScale * endScale;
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
            var control = CalculateControlPoint(start, target, profile.ArcHeight);
            var elapsed = 0f;
            while (elapsed < profile.Duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, profile.Duration));
                var eased = EaseInOutCubic(t);
                transform.position = QuadraticBezier(start, control, target, eased);
                transform.localScale = _baseScale * Mathf.LerpUnclamped(profile.StartScale, profile.EndScale, EaseOutCubic(t));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(profile.StartRotation, profile.EndRotation, eased));
                yield return null;
            }

            transform.position = target;
            transform.localScale = _baseScale * profile.EndScale;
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
                transform.localScale = _baseScale * Mathf.LerpUnclamped(profile.StartScale, Mathf.Max(profile.StartScale, 1.05f), Mathf.Sin(t * Mathf.PI));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(profile.StartRotation, profile.StartRotation * 0.45f, eased));
                yield return null;
            }

            var vacuumStart = transform.position;
            var vacuumRotation = CurrentRotationZ();
            elapsed = 0f;
            while (elapsed < vacuumDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, vacuumDuration));
                var eased = EaseInCubic(t);
                transform.position = Vector3.LerpUnclamped(vacuumStart, target, eased);
                transform.localScale = _baseScale * Mathf.LerpUnclamped(1.02f, profile.EndScale, EaseInCubic(t));
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(vacuumRotation, profile.EndRotation, eased));
                yield return null;
            }

            transform.position = target;
            transform.localScale = _baseScale * profile.EndScale;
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
            var startScale = transform.localScale;
            var startColor = SpriteRenderer.color;
            var startPosition = transform.position;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var eased = EaseInCubic(t);
                transform.position = Vector3.LerpUnclamped(startPosition, target, eased);
                transform.localScale = Vector3.LerpUnclamped(startScale, startScale * 0.12f, eased);
                SpriteRenderer.color = Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0f), eased);
                yield return null;
            }

            transform.localScale = _baseScale;
            SpriteRenderer.color = Color.white;
            gameObject.SetActive(false);
            _moveRoutine = null;
        }

        private System.Collections.IEnumerator MatchPop(Vector3 target, float duration)
        {
            PutOnTop();
            SetHighlight(false, false);
            var startScale = transform.localScale;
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
                    transform.localScale = Vector3.LerpUnclamped(startScale, _baseScale * 1.13f, snapT);
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation, startRotation + rotationBump, snapT));
                    SpriteRenderer.color = Color.Lerp(startColor, new Color(1f, 0.96f, 0.66f, 1f), snapT);
                }
                else if (t < 0.52f)
                {
                    var impactT = EaseOutCubic((t - 0.34f) / 0.18f);
                    transform.position = Vector3.LerpUnclamped(snapTarget, settleTarget, impactT);
                    transform.localScale = Vector3.LerpUnclamped(_baseScale * 1.13f, _baseScale * 0.96f, impactT);
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation + rotationBump, startRotation - rotationBump * 0.25f, impactT));
                    SpriteRenderer.color = Color.Lerp(new Color(1f, 0.96f, 0.66f, 1f), Color.white, impactT);
                }
                else
                {
                    var popT = EaseInCubic((t - 0.52f) / 0.48f);
                    transform.position = Vector3.LerpUnclamped(settleTarget, settleTarget + direction * 0.09f, popT);
                    transform.localScale = Vector3.LerpUnclamped(_baseScale * 0.96f, _baseScale * 0.18f, popT);
                    transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startRotation - rotationBump * 0.25f, startRotation, popT));
                    SpriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 1f, 1f, 0f), popT);
                }

                yield return null;
            }

            transform.position = _homePosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            transform.localScale = _baseScale;
            SpriteRenderer.color = Color.white;
            gameObject.SetActive(false);
            _moveRoutine = null;
        }

        private System.Collections.IEnumerator InvalidReturn(float duration, Color finalColor)
        {
            var start = transform.position;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                var eased = EaseOutCubic(t);
                var shake = Mathf.Sin(t * Mathf.PI * 8f) * (1f - t) * 0.12f;
                transform.position = Vector3.LerpUnclamped(start, _homePosition, eased) + new Vector3(shake, 0f, 0f);
                transform.localScale = _baseScale * Mathf.LerpUnclamped(1.06f, 1f, eased);
                SpriteRenderer.color = Color.Lerp(new Color(1f, 0.72f, 0.62f, 1f), finalColor, eased);
                yield return null;
            }

            transform.position = _homePosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, _homeRotationZ);
            transform.localScale = _baseScale;
            SpriteRenderer.color = finalColor;
            SpriteRenderer.sortingOrder = _homeSortingOrder;
            SetHighlight(false, false);
            _moveRoutine = null;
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

        private void SetHighlight(bool selected, bool matchTarget)
        {
            // Intentionally disabled. Selection/match feedback must not create
            // a large translucent duplicate of the tile artwork.
        }

        private void SetHighlightSortingOrder(int order)
        {
            // No highlight renderer is used.
        }

        private void StopMoveRoutine()
        {
            if (_moveRoutine == null)
            {
                return;
            }

            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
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

            var scale = _targetWorldWidth / SpriteRenderer.sprite.bounds.size.x;
            _baseScale = Vector3.one * scale;
            if (_moveRoutine == null)
            {
                transform.localScale = _baseScale;
            }
        }

        private float CurrentScaleMultiplier()
        {
            return _baseScale.x <= 0f ? 1f : transform.localScale.x / _baseScale.x;
        }

        private void FitCollider()
        {
            var box = GetComponent<BoxCollider2D>();
            if (_usesVectorVisual)
            {
                box.size = new Vector2(_visualWorldWidth, _visualWorldWidth * PrototypeVisualMetrics.TileAspect);
                box.offset = Vector2.zero;
                return;
            }

            if (SpriteRenderer == null || SpriteRenderer.sprite == null)
            {
                box.size = new Vector2(1f, 1.5f);
                return;
            }

            box.size = SpriteRenderer.sprite.bounds.size;
        }
    }
}
