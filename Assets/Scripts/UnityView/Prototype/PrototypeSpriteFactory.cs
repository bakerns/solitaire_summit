using System.Collections.Generic;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class PrototypeSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private const float TilePixelsPerUnit = 360f;
        private const int TileTextureWidth = 768;
        private const int TileTextureHeight = 1080;
        private const string ProgressBarArtVersion = "premium-v10-flat-gold-white-track";
        private const string EnamelUiArtVersion = "gold-button-v2";

        private static class Enamel
        {
            public static readonly Color GoldDark = new Color(0.43f, 0.21f, 0.015f, 1f);
            public static readonly Color GoldMid = new Color(0.98f, 0.58f, 0.05f, 1f);
            public static readonly Color GoldHot = new Color(1f, 0.78f, 0.12f, 1f);
            public static readonly Color GoldHighlight = new Color(1f, 0.94f, 0.42f, 1f);
            public static readonly Color NavyDeep = new Color(0.012f, 0.045f, 0.13f, 1f);
            public static readonly Color NavyEnamel = new Color(0.035f, 0.14f, 0.34f, 1f);
            public static readonly Color ContactShadow = new Color(0.045f, 0.018f, 0f, 1f);
            public static readonly Color CreamTop = new Color(0.98f, 0.96f, 0.82f, 1f);
            public static readonly Color CreamBottom = new Color(0.60f, 0.55f, 0.34f, 1f);
            public static readonly Color WellCavity = new Color(0.18f, 0.14f, 0.075f, 1f);
        }

        public static Sprite LoadSprite(string resourcePath, float pixelsPerUnit = 120f)
        {
            var cacheKey = resourcePath + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var sprite))
            {
                return sprite;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                texture = CreateFallbackTexture();
            }

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = sprite;
            return sprite;
        }

        public static Sprite CreateSolidSprite(Color color, int width = 32, int height = 32, float pixelsPerUnit = 32f)
        {
            return CreateRoundedSprite(color, color, 0f, width, height, pixelsPerUnit);
        }

        public static Sprite CreateRoundedSprite(Color fill, Color border, float borderWidth, int width = 256, int height = 256, float pixelsPerUnit = 128f)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var radius = Mathf.Min(width, height) * 0.18f;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var distance = RoundedRectDistance(x + 0.5f, y + 0.5f, width, height, radius);
                    var alpha = Mathf.Clamp01(0.5f - distance);
                    var color = distance > -borderWidth ? border : fill;
                    color.a *= alpha;
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        public static Sprite CreatePremiumButtonSprite(Color baseColor, int width = 512, int height = 256, float pixelsPerUnit = 256f)
        {
            var cacheKey = "premium-button:" + EnamelUiArtVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var rect = new Rect(height * 0.060f, height * 0.255f, width - height * 0.12f, height * 0.57f);
            var radius = height * 0.245f;
            var shadowRect = new Rect(rect.x + height * 0.070f, rect.y - height * 0.170f, rect.width, rect.height);
            var bottomExtrudeRect = new Rect(rect.x, rect.y - height * 0.165f, rect.width, rect.height);
            var innerRect = new Rect(rect.x + height * 0.082f, rect.y + height * 0.080f, rect.width - height * 0.164f, rect.height - height * 0.155f);
            var highlightRect = new Rect(rect.x + height * 0.12f, rect.y + rect.height * 0.55f, rect.width - height * 0.24f, rect.height * 0.28f);
            var shadow = new Color(0.11f, 0.055f, 0.005f, 1f);
            var bottomDark = new Color(0.68f, 0.22f, 0.000f, 1f);
            var bottomHot = new Color(1f, 0.43f, 0.018f, 1f);
            var faceLow = new Color(1f, 0.62f, 0.025f, 1f);
            var faceMid = new Color(1f, 0.76f, 0.080f, 1f);
            var faceHigh = new Color(1f, 0.92f, 0.255f, 1f);
            var edge = new Color(1f, 0.985f, 0.52f, 1f);
            var innerLine = new Color(0.68f, 0.30f, 0.000f, 1f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(shadow);

                    var shadowDistance = RoundedRectDistance(px, py, shadowRect, radius);
                    var shadowAlpha = SoftCoverage(-shadowDistance, 10f) * 0.56f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(WithAlpha(shadow, shadowAlpha), color);
                    }

                    var extrudeDistance = RoundedRectDistance(px, py, bottomExtrudeRect, radius);
                    var extrudeAlpha = SoftCoverage(-extrudeDistance, 1.4f);
                    if (extrudeAlpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(bottomExtrudeRect.xMin, bottomExtrudeRect.xMax, px);
                        var ny = Mathf.InverseLerp(bottomExtrudeRect.yMin, bottomExtrudeRect.yMax, py);
                        var extrude = Color.Lerp(bottomDark, bottomHot, Mathf.Clamp01(ny * 1.22f));
                        extrude = Color.Lerp(extrude, shadow, Mathf.SmoothStep(0.0f, 0.25f, 1f - ny) * 0.36f);
                        extrude = Color.Lerp(extrude, Color.white, Mathf.Clamp01((0.48f - Mathf.Abs(nx - 0.25f)) * 0.10f));
                        color = AlphaOver(WithAlpha(extrude, extrudeAlpha), color);
                    }

                    var distance = RoundedRectDistance(px, py, rect, radius);
                    var alpha = SoftCoverage(-distance, 1.3f);
                    if (alpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(rect.xMin, rect.xMax, px);
                        var ny = Mathf.InverseLerp(rect.yMin, rect.yMax, py);
                        var body = Color.Lerp(faceLow, faceHigh, Mathf.SmoothStep(0f, 1f, ny));
                        body = Color.Lerp(body, faceMid, Mathf.SmoothStep(0.16f, 0.88f, nx) * 0.24f);
                        body = Color.Lerp(body, Color.white, Mathf.Clamp01((0.68f - Mathf.Abs(nx - 0.30f)) * 0.18f));

                        var bevel = Mathf.SmoothStep(0f, height * 0.085f, -distance);
                        body = Color.Lerp(edge, body, bevel);
                        body = Color.Lerp(body, bottomHot, Mathf.SmoothStep(0.00f, 0.30f, 1f - ny) * 0.46f);
                        body = Color.Lerp(body, shadow, Mathf.SmoothStep(0.0f, 0.13f, 1f - ny) * 0.20f);

                        var glossDistance = RoundedRectDistance(px, py, highlightRect, highlightRect.height * 0.5f);
                        var glossAlpha = SoftCoverage(-glossDistance, 2.8f) * Mathf.SmoothStep(1f, 0.12f, ny) * 0.48f;
                        body = Color.Lerp(body, Color.white, glossAlpha);

                        var innerDistance = RoundedRectDistance(px, py, innerRect, radius * 0.82f);
                        if (innerDistance > -height * 0.026f && innerDistance < height * 0.008f)
                        {
                            body = innerDistance < -height * 0.010f
                                ? Color.Lerp(body, Color.white, 0.18f)
                                : Color.Lerp(body, innerLine, 0.34f);
                        }

                        color = AlphaOver(WithAlpha(body, alpha), color);
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateCircleSprite(Color fill, Color border, float borderWidth, int size = 512, float pixelsPerUnit = 256f)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = size * 0.5f;
            var radius = size * 0.47f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x + 0.5f - center;
                    var dy = y + 0.5f - center;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var edgeDistance = distance - radius;
                    var alpha = Mathf.Clamp01(0.5f - edgeDistance);
                    var color = edgeDistance > -borderWidth ? border : fill;
                    color.a *= alpha;
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        public static Sprite CreateLuxuryWellSprite(string key, int size = 1024, float pixelsPerUnit = 512f)
        {
            var cacheKey = "luxury-square-well:" + EnamelUiArtVersion + ":" + key + ":" + size + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var shadowRect = new Rect(size * 0.095f, size * 0.055f, size * 0.81f, size * 0.81f);
            var outerRect = new Rect(size * 0.075f, size * 0.12f, size * 0.85f, size * 0.74f);
            var rimInnerRect = new Rect(size * 0.155f, size * 0.205f, size * 0.69f, size * 0.555f);
            var cavityRect = new Rect(size * 0.205f, size * 0.255f, size * 0.59f, size * 0.455f);
            var outerRadius = size * 0.090f;
            var innerRadius = size * 0.064f;
            var cavityRadius = size * 0.048f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(Enamel.NavyDeep);

                    var shadowDistance = RoundedRectDistance(px, py, shadowRect, outerRadius);
                    var shadowAlpha = SoftCoverage(-shadowDistance, 11f) * 0.34f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(WithAlpha(Enamel.ContactShadow, shadowAlpha), color);
                    }

                    var outerDistance = RoundedRectDistance(px, py, outerRect, outerRadius);
                    var outerAlpha = SoftCoverage(-outerDistance, 2.2f);
                    if (outerAlpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(outerRect.xMin, outerRect.xMax, px);
                        var ny = Mathf.InverseLerp(outerRect.yMin, outerRect.yMax, py);
                        var wall = Color.Lerp(Enamel.GoldDark, Enamel.GoldHot, Mathf.Clamp01(ny * 1.18f));
                        wall = Color.Lerp(wall, Enamel.GoldHighlight, Mathf.SmoothStep(0.62f, 1f, ny) * 0.34f);
                        wall = Color.Lerp(wall, new Color(0.78f, 0.36f, 0.025f, 1f), Mathf.SmoothStep(0.0f, 0.24f, 1f - ny) * 0.50f);
                        wall = Color.Lerp(wall, Color.white, Mathf.Clamp01((0.55f - Mathf.Abs(nx - 0.22f)) * 0.16f));
                        if (outerDistance > -size * 0.020f)
                        {
                            wall = Color.Lerp(wall, Enamel.GoldHighlight, 0.32f);
                        }

                        color = AlphaOver(WithAlpha(wall, outerAlpha), color);
                    }

                    var innerDistance = RoundedRectDistance(px, py, rimInnerRect, innerRadius);
                    var innerAlpha = SoftCoverage(-innerDistance, 1.8f);
                    if (innerAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(rimInnerRect.yMin, rimInnerRect.yMax, py);
                        var enamel = Color.Lerp(Enamel.CreamBottom, Enamel.CreamTop, Mathf.Clamp01(ny));
                        enamel = Color.Lerp(enamel, Color.white, Mathf.SmoothStep(0.70f, 1f, ny) * 0.14f);
                        if (innerDistance > -size * 0.020f)
                        {
                            enamel = Color.Lerp(enamel, Enamel.ContactShadow, 0.26f);
                        }

                        var cavityDistance = RoundedRectDistance(px, py, cavityRect, cavityRadius);
                        if (cavityDistance < 0f)
                        {
                            var cavityT = Mathf.InverseLerp(cavityRect.yMin, cavityRect.yMax, py);
                            var cavity = Color.Lerp(Enamel.WellCavity, Enamel.CreamBottom, cavityT * 0.32f);
                            cavity = Color.Lerp(cavity, Enamel.ContactShadow, Mathf.SmoothStep(-size * 0.16f, 0f, cavityDistance) * 0.24f);
                            enamel = Color.Lerp(enamel, cavity, 0.72f);
                        }

                        var glossX = (Mathf.InverseLerp(rimInnerRect.xMin, rimInnerRect.xMax, px) - 0.28f) * 1.7f;
                        var glossY = (ny - 0.82f) * 1.1f;
                        var gloss = Mathf.Clamp01(1f - (glossX * glossX + glossY * glossY) * 4.2f) * 0.13f;
                        enamel = Color.Lerp(enamel, Color.white, gloss);

                        color = AlphaOver(WithAlpha(enamel, innerAlpha), color);
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateProgressTrackSprite(int width = 1280, int height = 128, float pixelsPerUnit = 256f)
        {
            var cacheKey = "progress-track:" + ProgressBarArtVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var shellRect = new Rect(height * 0.105f, height * 0.220f, width - height * 0.21f, height * 0.56f);
            var shadowRect = new Rect(shellRect.x + height * 0.045f, shellRect.y - height * 0.040f, shellRect.width, shellRect.height);
            var faceRect = shellRect;
            var channelRect = new Rect(shellRect.x + height * 0.185f, shellRect.y + height * 0.142f, shellRect.width - height * 0.37f, shellRect.height * 0.47f);
            var innerLipRect = new Rect(channelRect.x - height * 0.048f, channelRect.y - height * 0.050f, channelRect.width + height * 0.096f, channelRect.height + height * 0.100f);
            var topGlossRect = new Rect(shellRect.x + height * 0.18f, shellRect.y + shellRect.height * 0.54f, shellRect.width - height * 0.36f, shellRect.height * 0.28f);
            var radius = shellRect.height * 0.5f;
            var channelRadius = channelRect.height * 0.5f;
            var lipRadius = innerLipRect.height * 0.5f;
            var shadow = new Color(0.08f, 0.035f, 0.006f, 1f);
            var faceLow = new Color(1f, 0.70f, 0.05f, 1f);
            var faceMid = new Color(1f, 0.76f, 0.07f, 1f);
            var faceHigh = new Color(1f, 0.94f, 0.28f, 1f);
            var edge = new Color(1f, 0.99f, 0.55f, 1f);
            var channelDark = new Color(0.86f, 0.86f, 0.76f, 1f);
            var channelMid = new Color(0.98f, 0.98f, 0.91f, 1f);
            var channelLight = Color.white;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(shadow);

                    var shadowDistance = RoundedRectDistance(px, py, shadowRect, radius);
                    var shadowAlpha = SoftCoverage(-shadowDistance, 9f) * 0.50f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(WithAlpha(shadow, shadowAlpha), color);
                    }

                    var faceDistance = RoundedRectDistance(px, py, faceRect, radius);
                    var faceAlpha = SoftCoverage(-faceDistance, 1.3f);
                    if (faceAlpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(faceRect.xMin, faceRect.xMax, px);
                        var ny = Mathf.InverseLerp(faceRect.yMin, faceRect.yMax, py);
                        var face = Color.Lerp(faceLow, faceHigh, Mathf.SmoothStep(0f, 1f, ny));
                        face = Color.Lerp(face, faceMid, Mathf.SmoothStep(0.15f, 0.88f, nx) * 0.20f);
                        face = Color.Lerp(face, edge, Mathf.SmoothStep(0f, height * 0.075f, -faceDistance) < 0.5f ? 0.44f : 0f);
                        face = Color.Lerp(face, shadow, Mathf.SmoothStep(0.0f, 0.12f, 1f - ny) * 0.16f);

                        var glossDistance = RoundedRectDistance(px, py, topGlossRect, topGlossRect.height * 0.5f);
                        var glossAlpha = SoftCoverage(-glossDistance, 2.6f) * Mathf.SmoothStep(1f, 0.15f, ny) * 0.42f;
                        face = Color.Lerp(face, Color.white, glossAlpha);

                        color = AlphaOver(WithAlpha(face, faceAlpha), color);
                    }

                    var lipDistance = RoundedRectDistance(px, py, innerLipRect, lipRadius);
                    var lipAlpha = SoftCoverage(-lipDistance, 1.2f);
                    if (lipAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(innerLipRect.yMin, innerLipRect.yMax, py);
                        var lip = Color.Lerp(new Color(0.48f, 0.20f, 0.00f, 1f), Enamel.GoldHighlight, Mathf.SmoothStep(0.28f, 1f, ny));
                        if (lipDistance < -height * 0.030f)
                        {
                            lip = Color.Lerp(lip, new Color(0.60f, 0.25f, 0.00f, 1f), 0.32f);
                        }

                        color = AlphaOver(WithAlpha(lip, lipAlpha), color);
                    }

                    var channelDistance = RoundedRectDistance(px, py, channelRect, channelRadius);
                    var channelAlpha = SoftCoverage(-channelDistance, 1.1f);
                    if (channelAlpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(channelRect.xMin, channelRect.xMax, px);
                        var ny = Mathf.InverseLerp(channelRect.yMin, channelRect.yMax, py);
                        var channel = Color.Lerp(channelDark, channelMid, Mathf.SmoothStep(0f, 1f, ny));
                        channel = Color.Lerp(channel, channelLight, Mathf.Clamp01((0.42f - Mathf.Abs(nx - 0.26f)) * 0.18f));
                        channel = Color.Lerp(channel, Color.white, Mathf.SmoothStep(0.70f, 0.94f, ny) * 0.26f);
                        color = AlphaOver(WithAlpha(channel, channelAlpha), color);
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateProgressFillSprite(string key, Color baseColor, Color stripeColor, Color edgeColor, float fillFraction, float heightScale = 1f, int width = 1280, int height = 128, float pixelsPerUnit = 256f)
        {
            var fillBucket = Mathf.RoundToInt(Mathf.Clamp01(fillFraction) * 80f);
            var heightBucket = Mathf.RoundToInt(Mathf.Clamp(heightScale, 0.7f, 1.25f) * 32f);
            var cacheKey = "progress-fill:" + ProgressBarArtVersion + ":" + key + ":" + fillBucket + ":" + heightBucket + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var shellRect = new Rect(height * 0.105f, height * 0.220f, width - height * 0.21f, height * 0.56f);
            var channelRect = new Rect(shellRect.x + height * 0.185f, shellRect.y + height * 0.142f, shellRect.width - height * 0.37f, shellRect.height * 0.47f);
            var innerX = channelRect.x;
            var innerWidth = channelRect.width;
            var innerHeight = channelRect.height * Mathf.Clamp(heightScale, 0.74f, 1.10f);
            var innerCenterY = channelRect.center.y;
            var fillWidth = innerWidth * (fillBucket / 80f);
            var pill = new Rect(innerX, innerCenterY - innerHeight * 0.5f, fillWidth, innerHeight);
            var radius = Mathf.Min(pill.height, pill.width) * 0.5f;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(baseColor);
                    if (fillWidth > 0.01f)
                    {
                        var d = fillWidth < innerHeight
                            ? CircleDistance(px, py, new Vector2(pill.x + fillWidth * 0.5f, innerCenterY), fillWidth * 0.5f)
                            : RoundedRectDistance(px, py, pill, radius);
                        var alpha = SoftCoverage(-d, 1.4f);
                        if (alpha > 0f)
                        {
                            var ny = Mathf.InverseLerp(pill.yMin, pill.yMax, py);
                            var nx = Mathf.InverseLerp(pill.xMin, pill.xMax, px);
                            var lowerShade = Color.Lerp(baseColor, Color.black, 0.36f);
                            color = Color.Lerp(lowerShade, stripeColor, Mathf.SmoothStep(0f, 1f, ny));
                            color = Color.Lerp(color, baseColor, Mathf.SmoothStep(0.18f, 0.78f, nx) * 0.16f);

                            var glossRect = new Rect(pill.x + pill.height * 0.20f, pill.y + pill.height * 0.54f, Mathf.Max(0f, pill.width - pill.height * 0.40f), pill.height * 0.26f);
                            var glossDistance = RoundedRectDistance(px, py, glossRect, glossRect.height * 0.5f);
                            var glossAlpha = SoftCoverage(-glossDistance, 2.0f) * 0.42f;
                            color = Color.Lerp(color, Color.white, glossAlpha);

                            var shine = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat((px + py * 1.35f) / 190f, 1f) - 0.42f) * 7.5f);
                            color = Color.Lerp(color, Color.white, shine * 0.075f);

                            if (d > -height * 0.028f)
                            {
                                color = Color.Lerp(color, edgeColor, 0.34f);
                            }

                            color.a *= alpha;
                        }
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateTileSprite(TileDef definition)
        {
            var key = "tile:" + definition.ShapeType + ":" + definition.State;
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var sprite = CreateTileSpriteInternal(definition);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite CreateTileBackSprite()
        {
            const string key = "tile:back";
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(TileTextureWidth, TileTextureHeight, TextureFormat.RGBA32, false);
            var pixels = new Color[TileTextureWidth * TileTextureHeight];
            var cardRect = new Rect(62f, 62f, TileTextureWidth - 124f, TileTextureHeight - 124f);
            var shadowRect = new Rect(cardRect.x + 16f, cardRect.y - 18f, cardRect.width, cardRect.height);
            var navy = new Color(0.08f, 0.16f, 0.31f, 1f);
            var cyan = new Color(0.10f, 0.47f, 0.78f, 1f);
            var edge = new Color(0.86f, 0.96f, 1f, 1f);
            for (var y = 0; y < TileTextureHeight; y++)
            {
                for (var x = 0; x < TileTextureWidth; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(new Color(0.96f, 0.98f, 0.94f, 1f));
                    var shadowAlpha = SoftCoverage(-RoundedRectDistance(px, py, shadowRect, 82f), 16f) * 0.28f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(new Color(0f, 0.04f, 0.10f, shadowAlpha), color);
                    }

                    var d = RoundedRectDistance(px, py, cardRect, 82f);
                    var cardAlpha = SoftCoverage(-d, 1.5f);
                    if (cardAlpha > 0f)
                    {
                        var nx = Mathf.InverseLerp(cardRect.xMin, cardRect.xMax, px);
                        var ny = Mathf.InverseLerp(cardRect.yMin, cardRect.yMax, py);
                        var diagonal = Mathf.Sin((px + py) * 0.045f) * 0.5f + 0.5f;
                        var baseColor = Color.Lerp(navy, cyan, 0.48f + diagonal * 0.18f);
                        baseColor = Color.Lerp(baseColor, Color.white, Mathf.Clamp01((ny - 0.55f) * 0.18f));
                        if (d > -18f)
                        {
                            baseColor = edge;
                        }
                        else if (d > -34f)
                        {
                            baseColor = Color.Lerp(new Color(0.28f, 0.56f, 0.86f, 1f), edge, 0.35f);
                        }
                        else if (Mathf.Abs(Mathf.Sin((px - py) * 0.07f)) > 0.91f)
                        {
                            baseColor = Color.Lerp(baseColor, Color.white, 0.13f);
                        }

                        color = AlphaOver(WithAlpha(baseColor, cardAlpha), color);
                    }

                    pixels[y * TileTextureWidth + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(texture, new Rect(0, 0, TileTextureWidth, TileTextureHeight), new Vector2(0.5f, 0.5f), TilePixelsPerUnit, 0, SpriteMeshType.FullRect);
            Cache[key] = cached;
            return cached;
        }

        private static Sprite CreateTileSpriteInternal(TileDef definition)
        {
            const int width = TileTextureWidth;
            const int height = TileTextureHeight;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var cardRect = new Rect(62f, 62f, width - 124f, height - 124f);
            var shadowRect = new Rect(cardRect.x + 17f, cardRect.y - 20f, cardRect.width, cardRect.height);
            var faceTop = new Color(1f, 1f, 0.97f, 1f);
            var faceBottom = new Color(0.84f, 0.85f, 0.82f, 1f);
            var rim = new Color(0.44f, 0.46f, 0.45f, 1f);
            var bevel = new Color(0.73f, 0.74f, 0.70f, 1f);
            var innerRim = new Color(0.95f, 0.95f, 0.90f, 1f);
            var outline = new Color(0.95f, 0.78f, 0.03f, 1f);
            var palette = ShapePalette(definition.ShapeType);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var nx = (px / width - 0.5f) * 2f;
                    var ny = (py / height - 0.5f) * 2f;
                    var color = TransparentBleed(faceBottom);

                    var shadowAlpha = SoftCoverage(-RoundedRectDistance(px, py, shadowRect, 82f), 18f) * 0.30f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(new Color(0f, 0.03f, 0.08f, shadowAlpha), color);
                    }

                    var d = RoundedRectDistance(px, py, cardRect, 82f);
                    var cardAlpha = SoftCoverage(-d, 1.5f);
                    if (cardAlpha > 0f)
                    {
                        var vertical = Mathf.InverseLerp(cardRect.yMin, cardRect.yMax, py);
                        var horizontal = Mathf.Abs(Mathf.InverseLerp(cardRect.xMin, cardRect.xMax, px) - 0.5f) * 2f;
                        var face = Color.Lerp(faceBottom, faceTop, vertical);
                        face = Color.Lerp(face, Color.white, Mathf.Clamp01((1f - horizontal) * 0.08f));

                        if (d > -15f)
                        {
                            face = rim;
                        }
                        else if (d > -31f)
                        {
                            face = bevel;
                        }
                        else if (d > -48f)
                        {
                            face = innerRim;
                        }

                        var inset = RoundedRectDistance(px, py, new Rect(cardRect.x + 44f, cardRect.y + 44f, cardRect.width - 88f, cardRect.height - 88f), 58f);
                        if (Mathf.Abs(inset) < 2.2f)
                        {
                            face = Color.Lerp(face, Color.white, 0.35f);
                        }

                        color = AlphaOver(WithAlpha(face, cardAlpha), color);

                        DrawSymbolLayer(definition, palette, outline, nx, ny, ref color);

                        if (definition.State != TileState.Complete && Mathf.Abs(nx) < 0.012f && Mathf.Abs(ny) < 0.58f)
                        {
                            color = AlphaOver(new Color(0.78f, 0.73f, 0.56f, cardAlpha * 0.68f), color);
                            color = AlphaOver(new Color(1f, 0.98f, 0.76f, cardAlpha * 0.28f), color);
                        }
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), TilePixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static void DrawSymbolLayer(TileDef definition, ShapeColors palette, Color outline, float nx, float ny, ref Color color)
        {
            var sx = nx * 1.32f;
            var sy = ny * 1.08f + 0.02f;
            var clipped = definition.State == TileState.Complete ||
                          definition.State == TileState.Left && nx <= 0.025f ||
                          definition.State == TileState.Right && nx >= -0.025f;
            if (!clipped)
            {
                return;
            }

            var outer = ShapeAlpha(definition.ShapeType, sx * 0.89f, sy * 0.89f);
            var fill = ShapeAlpha(definition.ShapeType, sx, sy);
            var outlineAlpha = Mathf.Clamp01((outer - fill * 0.5f) * 1.1f);
            if (outlineAlpha > 0f)
            {
                color = AlphaOver(WithAlpha(outline, outlineAlpha), color);
            }

            if (fill <= 0f)
            {
                return;
            }

            var accent = nx < 0f ? palette.Left : palette.Right;
            if (definition.State == TileState.Left)
            {
                accent = palette.Left;
            }
            else if (definition.State == TileState.Right)
            {
                accent = palette.Right;
            }

            var light = Mathf.Clamp01((ny + 0.35f) * 0.42f + 0.12f);
            var shaded = Color.Lerp(accent, Color.white, light * 0.15f);
            if (nx > 0.12f)
            {
                shaded = Color.Lerp(shaded, Color.black, 0.08f);
            }

            color = AlphaOver(WithAlpha(shaded, fill), color);

            var shine = ShapeAlpha(definition.ShapeType, sx + 0.10f, sy - 0.18f) * Mathf.Clamp01(0.48f - nx) * Mathf.Clamp01(ny + 0.55f);
            if (shine > 0f)
            {
                color = AlphaOver(new Color(1f, 1f, 1f, shine * 0.22f), color);
            }
        }

        private readonly struct ShapeColors
        {
            public ShapeColors(Color left, Color right)
            {
                Left = left;
                Right = right;
            }

            public Color Left { get; }
            public Color Right { get; }
        }

        private static ShapeColors ShapePalette(string shape)
        {
            switch (shape)
            {
                case "spade":
                    return new ShapeColors(new Color(0.48f, 0.75f, 1f, 1f), new Color(0.02f, 0.35f, 0.86f, 1f));
                case "club":
                    return new ShapeColors(new Color(0.56f, 0.86f, 0.55f, 1f), new Color(0.04f, 0.58f, 0.20f, 1f));
                case "heart":
                    return new ShapeColors(new Color(1f, 0.90f, 0.59f, 1f), new Color(0.88f, 0.05f, 0.10f, 1f));
                case "diamond":
                    return new ShapeColors(new Color(1f, 0.54f, 0.00f, 1f), new Color(0.94f, 0.28f, 0.00f, 1f));
                case "star":
                    return new ShapeColors(new Color(1f, 0.95f, 0.00f, 1f), new Color(0.96f, 0.72f, 0.00f, 1f));
                case "fleur":
                    return new ShapeColors(new Color(1f, 0.87f, 0.22f, 1f), new Color(0.46f, 0.20f, 0.82f, 1f));
                default:
                    return new ShapeColors(new Color(0.78f, 0.90f, 1f, 1f), new Color(0.10f, 0.32f, 0.72f, 1f));
            }
        }

        private static float ShapeAlpha(string shape, float x, float y)
        {
            var s = 0f;
            switch (shape)
            {
                case "heart":
                    s = HeartAlpha(x * 1.3f, y * 1.12f + 0.06f);
                    break;
                case "diamond":
                    s = Smooth01(0.72f - Mathf.Abs(x * 0.95f) - Mathf.Abs(y * 0.7f));
                    break;
                case "club":
                    s = Mathf.Max(CircleAlpha(x, y + 0.17f, 0.33f), Mathf.Max(CircleAlpha(x - 0.26f, y - 0.07f, 0.29f), CircleAlpha(x + 0.26f, y - 0.07f, 0.29f)));
                    s = Mathf.Max(s, Smooth01(0.15f - Mathf.Abs(x) - Mathf.Abs(y + 0.52f) * 0.32f));
                    break;
                case "star":
                    s = StarAlpha(x, y);
                    break;
                case "fleur":
                    s = Mathf.Max(CircleAlpha(x, y + 0.24f, 0.29f), Mathf.Max(CircleAlpha(x - 0.25f, y - 0.03f, 0.26f), CircleAlpha(x + 0.25f, y - 0.03f, 0.26f)));
                    s = Mathf.Max(s, Smooth01(0.32f - Mathf.Abs(x * 1.15f) - Mathf.Abs(y + 0.4f)));
                    break;
                default:
                    s = Mathf.Max(Smooth01(0.31f - Mathf.Abs(x * 1.05f) - Mathf.Abs(y - 0.18f)), Smooth01(0.36f - (x * x * 1.45f + (y + 0.08f) * (y + 0.08f))));
                    s = Mathf.Max(s, Smooth01(0.16f - Mathf.Abs(x) - Mathf.Abs(y + 0.52f) * 0.28f));
                    break;
            }

            return Mathf.Clamp01(s);
        }

        private static float HeartAlpha(float x, float y)
        {
            var a = x * x + y * y - 0.31f;
            var value = -(a * a * a - x * x * y * y * y);
            return Smooth01(value * 24f);
        }

        private static float StarAlpha(float x, float y)
        {
            var angle = Mathf.Atan2(y, x);
            var radius = Mathf.Sqrt(x * x + y * y);
            var edge = 0.45f + 0.19f * Mathf.Cos(5f * angle);
            return Smooth01(edge - radius);
        }

        private static float CircleAlpha(float x, float y, float radius)
        {
            return Smooth01(radius - Mathf.Sqrt(x * x + y * y));
        }

        private static float Smooth01(float value)
        {
            return Mathf.Clamp01(value * 55f + 0.5f);
        }

        private static float RoundedRectDistance(float x, float y, float width, float height, float radius)
        {
            var px = Mathf.Abs(x - width * 0.5f) - (width * 0.5f - radius);
            var py = Mathf.Abs(y - height * 0.5f) - (height * 0.5f - radius);
            var outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
            var inside = Mathf.Min(Mathf.Max(px, py), 0f);
            return outside + inside - radius;
        }

        private static float RoundedRectDistance(float x, float y, Rect rect, float radius)
        {
            var px = Mathf.Abs(x - rect.center.x) - (rect.width * 0.5f - radius);
            var py = Mathf.Abs(y - rect.center.y) - (rect.height * 0.5f - radius);
            var outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
            var inside = Mathf.Min(Mathf.Max(px, py), 0f);
            return outside + inside - radius;
        }

        private static float CircleDistance(float x, float y, Vector2 center, float radius)
        {
            return Vector2.Distance(new Vector2(x, y), center) - radius;
        }

        private static float SoftCoverage(float signedInside, float softness)
        {
            return Mathf.Clamp01(signedInside / Mathf.Max(softness, 0.001f) + 0.5f);
        }

        private static Color TransparentBleed(Color color)
        {
            color.a = 0f;
            return color;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= Mathf.Clamp01(alpha);
            return color;
        }

        private static Color AlphaOver(Color top, Color bottom)
        {
            var alpha = top.a + bottom.a * (1f - top.a);
            if (alpha <= 0.0001f)
            {
                return new Color(top.r, top.g, top.b, 0f);
            }

            var r = (top.r * top.a + bottom.r * bottom.a * (1f - top.a)) / alpha;
            var g = (top.g * top.a + bottom.g * bottom.a * (1f - top.a)) / alpha;
            var b = (top.b * top.a + bottom.b * bottom.a * (1f - top.a)) / alpha;
            return new Color(r, g, b, alpha);
        }

        private static Texture2D CreateFallbackTexture()
        {
            var texture = new Texture2D(64, 96, TextureFormat.RGBA32, false);
            var pixels = new Color[64 * 96];
            for (var y = 0; y < 96; y++)
            {
                for (var x = 0; x < 64; x++)
                {
                    var edge = x < 3 || y < 3 || x > 60 || y > 92;
                    pixels[y * 64 + x] = edge ? Color.magenta : new Color(1f, 0f, 1f, 0.25f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
