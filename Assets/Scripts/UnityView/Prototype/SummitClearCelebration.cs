using TMPro;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class SummitClearCelebration : MonoBehaviour
    {
        public const string RootName = "Clear Celebration";
        public const string SkipButtonName = "Clear Celebration Skip";
        public const string LockupName = "Clear Celebration Lockup";

        private SpriteRenderer _peakGlow;
        private Transform _lockupRoot;
        private BoxCollider2D _skipCollider;
        private Sprite _moteSprite;
        private readonly Vector3 _lockupRest = new Vector3(0f, 0.85f, -1.2f);
        private readonly Vector3 _lockupExit = new Vector3(0f, 2.4f, -1.2f);

        public Transform LockupRoot => _lockupRoot;

        public static SummitClearCelebration Create(Transform parent, TMP_FontAsset font, System.Action onSkip)
        {
            var root = new GameObject(RootName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            var celebration = root.AddComponent<SummitClearCelebration>();
            celebration.Build(font, onSkip);
            return celebration;
        }

        public void SetPeakGlow(float t)
        {
            if (_peakGlow == null)
            {
                return;
            }

            var amount = Mathf.Clamp01(t);
            _peakGlow.color = new Color(1f, 0.58f, 0.32f, 0.34f * amount);
            var size = Mathf.Lerp(5.2f, 7.1f, amount);
            FitWorldSize(_peakGlow, size, size * 0.82f);
        }

        public void SetLockup(float shown, float recede)
        {
            if (_lockupRoot == null)
            {
                return;
            }

            shown = Mathf.Clamp01(shown);
            recede = Mathf.Clamp01(recede);
            var pop = shown < 0.001f ? 0f : Mathf.Lerp(0.78f, 1f, shown);
            var shrink = Mathf.Lerp(1f, 0.72f, recede);
            _lockupRoot.localPosition = Vector3.Lerp(_lockupRest, _lockupExit, recede);
            _lockupRoot.localScale = Vector3.one * pop * shrink;
            _lockupRoot.gameObject.SetActive(shown > 0.02f);
        }

        public void SetSkipArmed(bool armed)
        {
            if (_skipCollider != null)
            {
                _skipCollider.enabled = armed;
            }
        }

        public void SpawnAscentMotes(Vector3 from, Vector3 to)
        {
            if (_moteSprite == null)
            {
                _moteSprite = CreateSoftGlowSprite(96);
            }

            const int count = 10;
            for (var i = 0; i < count; i++)
            {
                var gold = i % 2 == 0;
                var mote = CreateSprite(
                    "Summit Mote",
                    _moteSprite,
                    from + new Vector3(Random.Range(-0.16f, 0.16f), Random.Range(-0.06f, 0.10f), -1.3f),
                    430 + i,
                    gold ? 0.42f : 0.32f);
                mote.color = gold
                    ? new Color(1f, 0.86f, 0.42f, 0.85f)
                    : new Color(0.80f, 0.94f, 1f, 0.78f);
                var drift = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.20f, 0.70f), 0f);
                StartCoroutine(AnimateMote(mote, to + drift, 0.48f + i * 0.02f));
            }
        }

        private void Build(TMP_FontAsset font, System.Action onSkip)
        {
            var screenWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var screenHeight = PrototypeVisualMetrics.PortraitWorldHeight;

            _peakGlow = CreateSprite(
                "Peak Glow",
                CreateSoftGlowSprite(256),
                new Vector3(0f, 3.15f, 3.6f),
                -90,
                1f);
            FitWorldSize(_peakGlow, 5.2f, 4.3f);
            _peakGlow.color = new Color(1f, 0.58f, 0.32f, 0f);

            var lockup = SummitEnamelText.Create(
                transform,
                font,
                "COMPLETE",
                _lockupRest,
                0.68f,
                420,
                SummitEnamelTone.Gold);
            lockup.gameObject.name = LockupName;
            _lockupRoot = lockup.transform;
            _lockupRoot.localScale = Vector3.zero;
            _lockupRoot.gameObject.SetActive(false);

            var skip = new GameObject(SkipButtonName);
            skip.transform.SetParent(transform, false);
            skip.transform.position = Vector3.zero;
            _skipCollider = skip.AddComponent<BoxCollider2D>();
            _skipCollider.isTrigger = true;
            _skipCollider.size = new Vector2(screenWidth, screenHeight);
            _skipCollider.enabled = false;
            skip.AddComponent<PrototypeClickTarget>().Initialize(onSkip ?? (() => { }));
        }

        private SpriteRenderer CreateSprite(string name, Sprite sprite, Vector3 position, int sortingOrder, float scale)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            obj.transform.position = position;
            obj.transform.localScale = Vector3.one * scale;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private System.Collections.IEnumerator AnimateMote(SpriteRenderer mote, Vector3 end, float duration)
        {
            var start = mote.transform.position;
            var lift = Vector3.Lerp(start, end, 0.45f) + new Vector3(0f, 0.55f, 0f);
            var startScale = mote.transform.localScale;
            var startColor = mote.color;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var a = Vector3.LerpUnclamped(start, lift, EaseOutCubic(t));
                var b = Vector3.LerpUnclamped(lift, end, t * t);
                mote.transform.position = Vector3.LerpUnclamped(a, b, t);
                mote.transform.localScale = Vector3.LerpUnclamped(startScale * 1.15f, startScale * 0.20f, t);
                mote.color = Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0f), t * t);
                yield return null;
            }

            if (mote != null)
            {
                Destroy(mote.gameObject);
            }
        }

        private static Sprite CreateSoftGlowSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = (size - 1) * 0.5f;
            var radius = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / radius;
                    var dy = (y - center) / radius;
                    var n = Mathf.Sqrt(dx * dx + dy * dy);
                    var falloff = Mathf.Clamp01(1f - n);
                    falloff *= falloff;
                    falloff *= falloff;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, falloff);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "summit_soft_glow";
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.5f);
        }

        private static void FitWorldSize(SpriteRenderer renderer, float worldWidth, float worldHeight)
        {
            if (renderer == null || renderer.sprite == null)
            {
                return;
            }

            var size = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(size.x, 0.001f),
                worldHeight / Mathf.Max(size.y, 0.001f),
                1f);
        }

        private static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            var inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }
    }
}
