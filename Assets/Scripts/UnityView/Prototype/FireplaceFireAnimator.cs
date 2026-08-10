using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class FireplaceFireAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private float swayAmount = 0.035f;
        [SerializeField] private float pulseAmount = 0.055f;
        [SerializeField] private float flickerSpeed = 7.5f;

        private SpriteRenderer _glowRenderer;
        private SpriteRenderer _warmRenderer;
        private SpriteRenderer _hotRenderer;
        private ParticleSystem _sparks;
        private Vector3 _baseScale;
        private float _phase;

        private void Awake()
        {
            if (baseRenderer == null)
            {
                baseRenderer = GetComponent<SpriteRenderer>();
            }

            _baseScale = transform.localScale;
            _phase = Random.Range(0f, 100f);

            if (baseRenderer == null || baseRenderer.sprite == null)
            {
                enabled = false;
                return;
            }

            BuildFlameLayers();
            BuildSparks();
        }

        private void OnEnable()
        {
            if (_sparks != null)
            {
                _sparks.Play();
            }
        }

        private void OnDisable()
        {
            if (_sparks != null)
            {
                _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void Update()
        {
            var time = Time.time + _phase;
            var slow = Mathf.Sin(time * 2.1f);
            var quick = Mathf.Sin(time * flickerSpeed);
            var noise = Mathf.PerlinNoise(time * 1.4f, 0.37f) - 0.5f;
            var pulse = 1f + (slow * 0.55f + quick * 0.25f + noise * 0.35f) * pulseAmount;
            var stretch = 1f + (quick * 0.35f + noise * 0.65f) * pulseAmount;

            transform.localScale = new Vector3(_baseScale.x * pulse, _baseScale.y * stretch, _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, slow * 1.2f + noise * 1.8f);

            var sway = Mathf.Sin(time * 3.2f) * swayAmount + noise * swayAmount;
            if (_warmRenderer != null)
            {
                _warmRenderer.transform.localPosition = new Vector3(sway * 0.45f, Mathf.Abs(quick) * 0.025f, -0.012f);
                _warmRenderer.transform.localScale = Vector3.one * (0.98f + Mathf.Abs(quick) * 0.035f);
                _warmRenderer.color = new Color(1f, 0.55f, 0.16f, 0.18f + Mathf.Abs(noise) * 0.12f);
            }

            if (_hotRenderer != null)
            {
                _hotRenderer.transform.localPosition = new Vector3(-sway * 0.25f, 0.045f + Mathf.Abs(slow) * 0.02f, -0.018f);
                _hotRenderer.transform.localScale = Vector3.one * (0.82f + Mathf.Abs(slow) * 0.055f);
                _hotRenderer.color = new Color(1f, 0.92f, 0.42f, 0.12f + Mathf.Abs(quick) * 0.14f);
            }

            if (_glowRenderer != null)
            {
                _glowRenderer.transform.localScale = Vector3.one * (1.22f + Mathf.Abs(slow) * 0.08f);
                _glowRenderer.color = new Color(1f, 0.46f, 0.04f, 0.16f + Mathf.Abs(noise) * 0.08f);
            }
        }

        private void BuildFlameLayers()
        {
            _glowRenderer = CreateLayer("Fire Glow", new Color(1f, 0.46f, 0.04f, 0.18f), 1.22f, -2);
            _warmRenderer = CreateLayer("Fire Warm Flicker", new Color(1f, 0.56f, 0.12f, 0.22f), 0.98f, 1);
            _hotRenderer = CreateLayer("Fire Hot Flicker", new Color(1f, 0.92f, 0.36f, 0.16f), 0.82f, 2);
        }

        private SpriteRenderer CreateLayer(string layerName, Color color, float scale, int sortingOffset)
        {
            var layer = new GameObject(layerName);
            layer.transform.SetParent(transform, false);
            layer.transform.localPosition = Vector3.zero;
            layer.transform.localScale = Vector3.one * scale;

            var renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = baseRenderer.sprite;
            renderer.color = color;
            renderer.sortingLayerID = baseRenderer.sortingLayerID;
            renderer.sortingOrder = baseRenderer.sortingOrder + sortingOffset;
            return renderer;
        }

        private void BuildSparks()
        {
            var sparksObject = new GameObject("Fire Sparks");
            sparksObject.transform.SetParent(transform, false);
            sparksObject.transform.localPosition = new Vector3(0f, 0.08f, -0.04f);
            _sparks = sparksObject.AddComponent<ParticleSystem>();

            var main = _sparks.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.82f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.045f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.94f, 0.30f, 0.72f),
                new Color(1f, 0.45f, 0.08f, 0.42f));
            main.gravityModifier = -0.035f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 18;

            var emission = _sparks.emission;
            emission.rateOverTime = 4.5f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.05f, (short)1, (short)2, 1, 0.55f)
            });

            var shape = _sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Rectangle;
            shape.scale = new Vector3(0.55f, 0.05f, 0.01f);

            var velocity = _sparks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);

            var color = _sparks.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.92f, 0.26f), 0f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.55f),
                    new GradientColorKey(new Color(1f, 0.18f, 0.02f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.78f, 0.14f),
                    new GradientAlphaKey(0f, 1f)
                });
            color.color = gradient;

            var renderer = sparksObject.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerID = baseRenderer.sortingLayerID;
            renderer.sortingOrder = baseRenderer.sortingOrder + 4;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                renderer.material = new Material(shader);
            }
        }
    }
}
