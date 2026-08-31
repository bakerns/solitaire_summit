using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public enum HomePlaqueIconIdle
    {
        None,
        Coin,
        Calendar,
        Rocket,
        Wheel,
        Trophy,
        Store,
        LevelShape
    }

    public sealed class HomePlaqueIconMotion : MonoBehaviour
    {
        private HomePlaqueIconIdle _idle;
        private Transform _art;
        private SpriteRenderer _renderer;
        private Sprite[] _cycle;
        private int _cycleIndex;
        private float _iconWell;
        private Transform _flame;
        private SpriteRenderer _flameRenderer;
        private Vector3 _rootRest;
        private Vector3 _artRestEuler;
        private Vector3 _flameRestScale;
        private float _phase;
        private float _bounceClock;
        private float _nextEventAt;
        private float _eventElapsed;
        private float _eventDuration;
        private float _spinFrom;
        private float _spinDelta;
        private bool _eventPlaying;
        private bool _cycleSwapped;

        public void Initialize(HomePlaqueIconIdle idle, Transform art)
        {
            Initialize(idle, art, null, 0f);
        }

        public void Initialize(HomePlaqueIconIdle idle, Transform art, Sprite[] cycle, float iconWell)
        {
            _idle = idle;
            _art = art;
            _renderer = art != null ? art.GetComponent<SpriteRenderer>() : null;
            _cycle = cycle;
            _iconWell = iconWell;
            _rootRest = transform.localPosition;
            _artRestEuler = art.localEulerAngles;
            _phase = Random.Range(0f, Mathf.PI * 2f);
            _bounceClock = _phase;
            if (idle == HomePlaqueIconIdle.Rocket)
            {
                AttachRocketFlame();
            }

            _nextEventAt = Time.time + FirstDelay();
        }

        private void LateUpdate()
        {
            if (_idle == HomePlaqueIconIdle.None || _art == null)
            {
                return;
            }

            var dt = Time.deltaTime;
            _bounceClock += dt;
            ApplyIdle(dt);
        }

        private void ApplyIdle(float dt)
        {
            switch (_idle)
            {
                case HomePlaqueIconIdle.Coin:
                    ApplyBounce();
                    ApplyVerticalSpin(
                        dt,
                        1f,
                        PrototypeVisualMetrics.HomeIconCoinSpinDuration,
                        PrototypeVisualMetrics.HomeIconCoinSpinMinSeconds,
                        PrototypeVisualMetrics.HomeIconCoinSpinMaxSeconds,
                        false);
                    break;
                case HomePlaqueIconIdle.LevelShape:
                    ApplyBounce();
                    ApplyVerticalSpin(
                        dt,
                        1f,
                        PrototypeVisualMetrics.HomeIconCoinSpinDuration,
                        PrototypeVisualMetrics.HomeIconCoinSpinMinSeconds,
                        PrototypeVisualMetrics.HomeIconCoinSpinMaxSeconds,
                        true);
                    break;
                case HomePlaqueIconIdle.Calendar:
                    ApplyBounce();
                    break;
                case HomePlaqueIconIdle.Rocket:
                    ApplyRocketFlight();
                    break;
                case HomePlaqueIconIdle.Wheel:
                    ApplyBounce();
                    ApplyWheelSpin(dt);
                    break;
                case HomePlaqueIconIdle.Trophy:
                case HomePlaqueIconIdle.Store:
                    ApplyBounce();
                    break;
            }
        }

        private void ApplyBounce()
        {
            var wave = _bounceClock * (Mathf.PI * 2f / PrototypeVisualMetrics.HomeIconBounceSeconds);
            var lift = Mathf.Sin(wave + _phase) * PrototypeVisualMetrics.HomeIconBounceAmplitude
                + Mathf.Sin(wave * 2.05f + _phase * 0.7f) * PrototypeVisualMetrics.HomeIconBounceAmplitude * 0.16f;
            transform.localPosition = _rootRest + new Vector3(0f, lift, 0f);
        }

        private void ApplyRocketFlight()
        {
            var wave = _bounceClock * (Mathf.PI * 2f / PrototypeVisualMetrics.HomeIconRocketSeconds);
            var axis = new Vector3(0.68f, 1f, 0f).normalized;
            var perp = new Vector3(-axis.y, axis.x, 0f);
            var travel = Mathf.Sin(wave + _phase) * PrototypeVisualMetrics.HomeIconRocketAmplitude;
            var sway = Mathf.Sin(wave * 0.71f + 1.15f) * PrototypeVisualMetrics.HomeIconRocketAmplitude * 0.32f;
            transform.localPosition = _rootRest + axis * travel + perp * sway;
            _art.localEulerAngles = _artRestEuler + new Vector3(0f, 0f, Mathf.Sin(wave * 0.84f + _phase) * 5.5f);
            if (_flame == null)
            {
                return;
            }

            var flicker = 1f
                + 0.07f * Mathf.Sin(_bounceClock * 14f)
                + 0.05f * Mathf.Sin(_bounceClock * 23f + 1.3f);
            _flame.localScale = _flameRestScale * flicker;
        }

        private void ApplyVerticalSpin(float dt, float turns, float duration, float restMin, float restMax, bool cycleAtEdge)
        {
            if (!_eventPlaying)
            {
                _art.localRotation = Quaternion.Euler(_artRestEuler);
                if (Time.time < _nextEventAt)
                {
                    return;
                }

                _eventPlaying = true;
                _cycleSwapped = false;
                _eventElapsed = 0f;
                _eventDuration = duration;
                _spinDelta = 360f * turns;
            }

            _eventElapsed += dt;
            var t = Mathf.Clamp01(_eventElapsed / Mathf.Max(_eventDuration, 0.01f));
            if (cycleAtEdge && !_cycleSwapped && t >= 0.5f)
            {
                _cycleSwapped = true;
                AdvanceCycleSprite();
            }

            _art.localRotation = Quaternion.AngleAxis(EaseInOutCubic(t) * _spinDelta, Vector3.up) * Quaternion.Euler(_artRestEuler);
            if (t < 1f)
            {
                return;
            }

            _eventPlaying = false;
            _art.localRotation = Quaternion.Euler(_artRestEuler);
            _nextEventAt = Time.time + Random.Range(restMin, restMax);
        }

        private void AdvanceCycleSprite()
        {
            if (_cycle == null || _cycle.Length == 0 || _renderer == null)
            {
                return;
            }

            _cycleIndex = (_cycleIndex + 1) % _cycle.Length;
            var next = _cycle[_cycleIndex];
            if (next == null)
            {
                return;
            }

            _renderer.sprite = next;
            if (_iconWell <= 0f)
            {
                return;
            }

            _renderer.drawMode = SpriteDrawMode.Simple;
            var bounds = next.bounds.size;
            var scale = Mathf.Min(
                _iconWell / Mathf.Max(bounds.x, 0.001f),
                _iconWell / Mathf.Max(bounds.y, 0.001f));
            _art.localScale = new Vector3(scale, scale, 1f);
            PrototypeSpriteFactory.PinSpriteVisualCenter(_art, next);
        }

        private void ApplyWheelSpin(float dt)
        {
            if (!_eventPlaying)
            {
                if (Time.time < _nextEventAt)
                {
                    return;
                }

                _eventPlaying = true;
                _eventElapsed = 0f;
                _eventDuration = Random.Range(1.35f, 1.95f);
                _spinFrom = _art.localEulerAngles.z;
                _spinDelta = -360f * Random.Range(2.7f, 4.8f) - Random.Range(8f, 52f);
            }

            _eventElapsed += dt;
            var t = Mathf.Clamp01(_eventElapsed / Mathf.Max(_eventDuration, 0.01f));
            var z = _spinFrom + _spinDelta * EaseOutQuint(t);
            _art.localEulerAngles = new Vector3(_artRestEuler.x, _artRestEuler.y, z);
            if (t < 1f)
            {
                return;
            }

            _eventPlaying = false;
            _nextEventAt = Time.time + Random.Range(
                PrototypeVisualMetrics.HomeIconWheelRestMinSeconds,
                PrototypeVisualMetrics.HomeIconWheelRestMaxSeconds);
        }

        private void AttachRocketFlame()
        {
            var renderer = _art.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            if (!PrototypeSpriteFactory.TrySplitRocketFlame(renderer.sprite, out var body, out var flame, out var nozzleLocal))
            {
                return;
            }

            renderer.sprite = body;
            var flameObject = new GameObject("Flame");
            flameObject.transform.SetParent(_art, false);
            flameObject.transform.localPosition = nozzleLocal;
            flameObject.transform.localRotation = Quaternion.identity;
            var flameRenderer = flameObject.AddComponent<SpriteRenderer>();
            flameRenderer.sprite = flame;
            flameRenderer.sortingOrder = renderer.sortingOrder - 1;
            _flame = flameObject.transform;
            _flameRenderer = flameRenderer;
            _flameRestScale = Vector3.one;
        }

        private float FirstDelay()
        {
            switch (_idle)
            {
                case HomePlaqueIconIdle.Coin:
                case HomePlaqueIconIdle.LevelShape:
                    return Random.Range(1.8f, 4.4f);
                case HomePlaqueIconIdle.Wheel:
                    return Random.Range(1.2f, 3.6f);
                default:
                    return 0f;
            }
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        private static float EaseOutQuint(float t)
        {
            return 1f - Mathf.Pow(1f - t, 5f);
        }
    }
}
