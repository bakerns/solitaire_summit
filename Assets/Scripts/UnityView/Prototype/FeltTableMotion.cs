using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class FeltTableMotion : MonoBehaviour
    {
        public enum Presence
        {
            Home,
            Play
        }

        private Transform _lamp;
        private SpriteRenderer _lampRenderer;
        private SpriteMaskInteraction _maskInteraction;
        private float _lampZ;
        private Transform[] _bands;
        private SpriteRenderer[] _bandRenderers;
        private Ripple[] _ripples;
        private Vector3 _lightDir;
        private float _phase;
        private float _lampOpacity;
        private float _sheenOpacity;
        private float _rippleOpacity;

        private struct Ripple
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Elapsed;
            public bool Active;
        }

        public int ActiveRippleCount
        {
            get
            {
                if (_ripples == null)
                {
                    return 0;
                }

                var count = 0;
                for (var i = 0; i < _ripples.Length; i++)
                {
                    if (_ripples[i].Active)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public void Initialize(
            Presence presence,
            int sortingOrder,
            Sprite lampSprite = null,
            SpriteMaskInteraction maskInteraction = SpriteMaskInteraction.None)
        {
            _phase = presence == Presence.Home ? 0.18f : 0.71f;
            _maskInteraction = maskInteraction;
            _lampZ = maskInteraction == SpriteMaskInteraction.None ? 0f : -0.03f;
            _lampOpacity = presence == Presence.Home
                ? PrototypeVisualMetrics.HomeFeltLampOpacity
                : PrototypeVisualMetrics.PlayFeltLampOpacity;
            _sheenOpacity = presence == Presence.Home
                ? PrototypeVisualMetrics.HomeFeltSheenOpacity
                : PrototypeVisualMetrics.PlayFeltSheenOpacity;
            _rippleOpacity = presence == Presence.Home
                ? PrototypeVisualMetrics.HomeFeltRippleOpacity
                : PrototypeVisualMetrics.PlayFeltRippleOpacity;

            var light = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            _lightDir = new Vector3(Mathf.Cos(light), Mathf.Sin(light), 0f);

            _lampRenderer = CreateLayer(
                "Felt Lamp",
                lampSprite != null ? lampSprite : PrototypeSpriteFactory.CreateFeltLampPoolSprite(),
                maskInteraction == SpriteMaskInteraction.None ? sortingOrder + 1 : sortingOrder,
                PrototypeVisualMetrics.FeltLampWidth,
                PrototypeVisualMetrics.FeltLampHeight);
            _lamp = _lampRenderer.transform;
            _lamp.localPosition = LampWanderPosition(Time.time);
            SetOpacity(_lampRenderer, _lampOpacity);

            var bandCount = PrototypeVisualMetrics.FeltSheenBandCount;
            _bands = new Transform[bandCount];
            _bandRenderers = new SpriteRenderer[bandCount];
            var sheenRotation = Quaternion.Euler(0f, 0f, SolivereTheme.LightAngleDegrees - 90f);
            for (var i = 0; i < bandCount; i++)
            {
                _bandRenderers[i] = CreateLayer(
                    "Felt Sheen " + i,
                    PrototypeSpriteFactory.CreateFeltSheenBandSprite(),
                    sortingOrder + 2,
                    PrototypeVisualMetrics.FeltSheenWidth,
                    PrototypeVisualMetrics.FeltSheenThickness);
                _bands[i] = _bandRenderers[i].transform;
                _bands[i].localRotation = sheenRotation;
            }

            _ripples = new Ripple[PrototypeVisualMetrics.FeltRipplePoolCount];
            var rippleSprite = PrototypeSpriteFactory.CreateFeltRippleSprite();
            for (var i = 0; i < _ripples.Length; i++)
            {
                var renderer = CreateLayer(
                    "Felt Ripple " + i,
                    rippleSprite,
                    sortingOrder + 3,
                    PrototypeVisualMetrics.FeltRippleStartSize,
                    PrototypeVisualMetrics.FeltRippleStartSize);
                renderer.gameObject.SetActive(false);
                _ripples[i] = new Ripple
                {
                    Transform = renderer.transform,
                    Renderer = renderer
                };
            }
        }

        public void PlayRipple(Vector3 worldPosition)
        {
            if (_ripples == null || _ripples.Length == 0)
            {
                return;
            }

            var index = 0;
            var oldest = -1f;
            for (var i = 0; i < _ripples.Length; i++)
            {
                if (!_ripples[i].Active)
                {
                    index = i;
                    break;
                }

                if (_ripples[i].Elapsed > oldest)
                {
                    oldest = _ripples[i].Elapsed;
                    index = i;
                }
            }

            var ripple = _ripples[index];
            ripple.Active = true;
            ripple.Elapsed = 0f;
            ripple.Transform.position = new Vector3(worldPosition.x, worldPosition.y, transform.position.z);
            ripple.Renderer.gameObject.SetActive(true);
            SetWorldSize(ripple.Renderer, PrototypeVisualMetrics.FeltRippleStartSize, PrototypeVisualMetrics.FeltRippleStartSize);
            SetOpacity(ripple.Renderer, _rippleOpacity);
            _ripples[index] = ripple;
        }

        private void LateUpdate()
        {
            var time = Time.time;
            AnimateLamp(time);
            AnimateSheen(time);
            AnimateRipples();
        }

        private void AnimateLamp(float time)
        {
            if (_lamp == null)
            {
                return;
            }

            _lamp.localPosition = LampWanderPosition(time);
            SetOpacity(_lampRenderer, _lampOpacity);
        }

        private Vector3 LampWanderPosition(float time)
        {
            var halfWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect * 0.5f;
            var halfHeight = PrototypeVisualMetrics.PortraitWorldHeight * 0.5f;
            var rangeX = Mathf.Max(0.5f, halfWidth - PrototypeVisualMetrics.FeltLampWanderInsetX);
            var rangeY = Mathf.Max(0.5f, halfHeight - PrototypeVisualMetrics.FeltLampWanderInsetY);
            return new Vector3(
                Wander(
                    time,
                    PrototypeVisualMetrics.FeltLampWanderXSeconds,
                    PrototypeVisualMetrics.FeltLampWanderXDetailSeconds,
                    _phase) * rangeX,
                Wander(
                    time,
                    PrototypeVisualMetrics.FeltLampWanderYSeconds,
                    PrototypeVisualMetrics.FeltLampWanderYDetailSeconds,
                    _phase + 1.13f) * rangeY,
                _lampZ);
        }

        private static float Wander(float time, float primarySeconds, float detailSeconds, float phase)
        {
            var primary = Mathf.Sin(time * (Mathf.PI * 2f / Mathf.Max(primarySeconds, 0.01f)) + phase);
            var detail = Mathf.Sin(time * (Mathf.PI * 2f / Mathf.Max(detailSeconds, 0.01f)) + phase * 1.37f + 0.9f);
            return primary * 0.74f + detail * 0.26f;
        }

        private void AnimateSheen(float time)
        {
            if (_bands == null)
            {
                return;
            }

            var span = PrototypeVisualMetrics.FeltSheenTravelSpan;
            var duration = PrototypeVisualMetrics.FeltSheenTravelSeconds;
            for (var i = 0; i < _bands.Length; i++)
            {
                var u = Mathf.Repeat(time / duration + i / (float)_bands.Length + _phase * 0.15f, 1f);
                _bands[i].localPosition = _lightDir * Mathf.Lerp(-span * 0.5f, span * 0.5f, u);
                var edge = Mathf.SmoothStep(0f, 0.08f, u) * Mathf.SmoothStep(0f, 0.08f, 1f - u);
                SetOpacity(_bandRenderers[i], _sheenOpacity * edge);
            }
        }

        private void AnimateRipples()
        {
            if (_ripples == null)
            {
                return;
            }

            var dt = Time.deltaTime;
            var duration = Mathf.Max(PrototypeVisualMetrics.FeltRippleDuration, 0.01f);
            for (var i = 0; i < _ripples.Length; i++)
            {
                var ripple = _ripples[i];
                if (!ripple.Active)
                {
                    continue;
                }

                ripple.Elapsed += dt;
                var t = Mathf.Clamp01(ripple.Elapsed / duration);
                var size = Mathf.Lerp(
                    PrototypeVisualMetrics.FeltRippleStartSize,
                    PrototypeVisualMetrics.FeltRippleEndSize,
                    1f - Mathf.Pow(1f - t, 3f));
                SetWorldSize(ripple.Renderer, size, size);
                SetOpacity(ripple.Renderer, _rippleOpacity * (1f - t) * (1f - t));
                if (t >= 1f)
                {
                    ripple.Active = false;
                    ripple.Renderer.gameObject.SetActive(false);
                }

                _ripples[i] = ripple;
            }
        }

        private SpriteRenderer CreateLayer(string name, Sprite sprite, int sortingOrder, float width, float height)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            renderer.maskInteraction = _maskInteraction;
            renderer.drawMode = SpriteDrawMode.Simple;
            SetWorldSize(renderer, width, height);
            return renderer;
        }

        private static void SetWorldSize(SpriteRenderer renderer, float width, float height)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            var bounds = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                width / Mathf.Max(bounds.x, 0.001f),
                height / Mathf.Max(bounds.y, 0.001f),
                1f);
        }

        private static void SetOpacity(SpriteRenderer renderer, float opacity)
        {
            if (renderer == null)
            {
                return;
            }

            var color = Color.white;
            color.a = Mathf.Clamp01(opacity);
            renderer.color = color;
        }
    }
}
