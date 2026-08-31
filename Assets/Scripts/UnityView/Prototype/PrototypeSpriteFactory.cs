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
        public const string ButtonTemplateResource = "Solivere/ui/buttons/button_template";
        public const string GearButtonResource = "Solivere/ui/home_screen/gear_button";
        private const string KitResourceRoot = "Solivere/ui/kit/table-v2";
        private const string FeltPlateResource = KitResourceRoot + "/felt";
        private const string CoinIconResource = KitResourceRoot + "/coin";
        private const string HeartLifeIconResource = KitResourceRoot + "/heart_life";
        private const string ChromePillResource = KitResourceRoot + "/pill";
        private const string TanRibbonResource = KitResourceRoot + "/ribbon";
        private const string NavBarResource = KitResourceRoot + "/nav";
        private const string CalendarIconResource = KitResourceRoot + "/calendar";
        private const string RocketIconResource = KitResourceRoot + "/rocket";
        private const string WheelIconResource = KitResourceRoot + "/wheel";
        private const string TrophyIconResource = KitResourceRoot + "/trophy";
        private const string StoreIconResource = KitResourceRoot + "/store";
        private const string HomePlaqueResource = KitResourceRoot + "/plaque";
        private const string StoreSkuResourceRoot = "Solivere/ui/store";
        private const string StoreBundleRowResource = StoreSkuResourceRoot + "/bundle_row";
        private const string OverlayDialogResource = KitResourceRoot + "/dialog";
        private const string OverlaySettingsResource = KitResourceRoot + "/settings";
        private const string OverlayResultsResource = KitResourceRoot + "/results";
        private const string MissionRowResource = KitResourceRoot + "/mission_row";
        private const string MissionHeroResource = KitResourceRoot + "/mission_hero";
        private const string MissionNodeResource = KitResourceRoot + "/mission_node";
        public const string ShapeCompleteResourceRoot = "Solivere/shape_assets_use";
        public const string ProgressBarResource = "Solivere/ui/gameplay/progress_bar";
        public const string TileBackResource = "Solivere/tiles/tile_back";
        public const string TileBaseResource = "Solivere/tile_body/summit_ivory_tile_base";
        public const float TileSpritePixelsPerUnit = 128f;
        public const int NavPanelCount = 4;
        private const float KitIconPixelsPerUnit = 128f;
        private static Sprite _rocketBodySprite;
        private static Sprite _rocketFlameSprite;
        private static Vector3 _rocketNozzleLocal;
        private static bool _rocketFlameSplitReady;
        private static string _rocketFlameSplitVersion;
        private const string RocketExhaustArtVersion = "original-flame-v3";
        public const int RocketBodySpeckMaxPixels = 8192;
        private const int RocketHairlineRadius = 48;
        private const float ButtonTemplatePixelsPerUnit = 200f;
        private const string ButtonTemplateArtVersion = "candy-v1";
        private const string ProgressBarArtVersion = "kit-track-felt-fill-v1";
        // Approved progress_bar.png channel as fractions of the opaque content rect (Unity y-up).
        private const float ProgressBarChannelX0 = 0.067f;
        private const float ProgressBarChannelY0 = 0.214f;
        private const float ProgressBarChannelWidthFrac = 0.874f;
        private const float ProgressBarChannelHeightFrac = 0.520f;
        public const int ProgressBarTextureWidth = 1280;
        public const int ProgressBarTextureHeight = 176;
        private const string EnamelUiArtVersion = "gold-button-v2";
        private const string NavEnamelArtVersion = "nav-bar-v5";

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
            return LoadSprite(resourcePath, pixelsPerUnit, FilterMode.Bilinear, 0f);
        }

        public static Sprite LoadTileSprite(string resourcePath)
        {
            var illustrated = TryLoadKitSprite(resourcePath, TileSpritePixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            return LoadSprite(resourcePath, TileSpritePixelsPerUnit);
        }

        public static Sprite LoadContainedSprite(string resourcePath, float worldSize)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return LoadSprite(resourcePath, 120f);
            }

            var pixelsPerUnit = Mathf.Max(texture.width, texture.height) / Mathf.Max(worldSize, 0.001f);
            return LoadSprite(resourcePath, pixelsPerUnit, FilterMode.Trilinear, -0.5f);
        }

        public static Sprite LoadButtonTemplate()
        {
            var cacheKey = ButtonTemplateResource + "@sliced:" + ButtonTemplateArtVersion;
            if (Cache.TryGetValue(cacheKey, out var sprite))
            {
                return sprite;
            }

            var texture = Resources.Load<Texture2D>(ButtonTemplateResource);
            if (texture == null)
            {
                return LoadSprite(ButtonTemplateResource, ButtonTemplatePixelsPerUnit);
            }

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                ButtonTemplatePixelsPerUnit,
                0,
                SpriteMeshType.FullRect,
                CapsuleButtonBorder(texture.width, texture.height));
            Cache[cacheKey] = sprite;
            return sprite;
        }

        public static Vector4 CapsuleButtonBorder(int width, int height)
        {
            var cap = Mathf.Min(Mathf.Floor(height * 0.5f), Mathf.Floor((width - 2f) * 0.5f));
            return new Vector4(cap, 2f, cap, 2f);
        }

        public static Vector4 OverlayDialogBorder(int width, int height)
        {
            var shortSide = Mathf.Min(width, height);
            var pad = Mathf.Floor(shortSide * SolivereTheme.CornerRadiusFraction);
            pad = Mathf.Max(8f, pad);
            pad = Mathf.Min(pad, Mathf.Floor((width - 8f) * 0.45f), Mathf.Floor((height - 8f) * 0.45f));
            return new Vector4(pad, pad, pad, pad);
        }

        public static Vector4 SlicedRibbonBorder(int width, int height)
        {
            var cap = Mathf.Min(Mathf.Floor(height * 0.5f), Mathf.Floor((width - 2f) * 0.5f));
            var rim = Mathf.Max(8f, Mathf.Floor(height * 0.12f));
            return new Vector4(cap, rim, cap, rim);
        }

        public static Sprite LoadSprite(string resourcePath, float pixelsPerUnit, FilterMode filterMode, float mipBias)
        {
            var cacheKey = resourcePath + "@" + pixelsPerUnit.ToString("0.###") + ":" + filterMode + ":" + mipBias.ToString("0.##");
            if (Cache.TryGetValue(cacheKey, out var sprite))
            {
                return sprite;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                texture = CreateFallbackTexture();
            }

            texture.filterMode = filterMode;
            texture.anisoLevel = filterMode == FilterMode.Trilinear ? 2 : 1;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.mipMapBias = mipBias;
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
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
        }

        public static Sprite CreateRoundedSprite(Color fill, Color border, float borderWidth, int width = 256, int height = 256, float pixelsPerUnit = 128f, float radiusFraction = 0.18f)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var radius = Mathf.Min(width, height) * Mathf.Max(0f, radiusFraction);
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

        public static Sprite CreateFeltSprite(int width = 512, int height = 1024, float pixelsPerUnit = 64f)
        {
            var cacheKey = "enamel-field-v1:" + SolivereTheme.KitVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var well = Color.Lerp(SolivereTheme.FeltDeep, SolivereTheme.Felt, 0.42f);
            PaintEnamelField(
                pixels,
                width,
                height,
                well,
                SolivereTheme.Felt,
                SolivereTheme.FeltLift);
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "enamel_field";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        private static Sprite CreateNappedFeltSprite(Sprite source, float pixelsPerUnit)
        {
            var rect = source.rect;
            var width = Mathf.RoundToInt(rect.width);
            var height = Mathf.RoundToInt(rect.height);
            var cacheKey = "felt:nap-v3:" + SolivereTheme.KitVersion + ":" + source.texture.width + "x" + source.texture.height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var pixels = source.texture.GetPixels(
                Mathf.RoundToInt(rect.x),
                Mathf.RoundToInt(rect.y),
                width,
                height);
            SoftenFeltHatch(pixels, width, height);
            ApplyFeltNap(pixels, width, height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "felt";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateHeaderFeltSprite(int width = 512, int height = 1024, float pixelsPerUnit = 64f)
        {
            var cacheKey = "enamel-header-v1:" + SolivereTheme.KitVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var well = Color.Lerp(SolivereTheme.HeaderFelt, Color.black, 0.18f);
            var lift = Color.Lerp(SolivereTheme.HeaderFelt, SolivereTheme.Ivory, 0.22f);
            PaintEnamelField(pixels, width, height, well, SolivereTheme.HeaderFelt, lift);
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "enamel_header";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            cached.name = "enamel_header";
            Cache[cacheKey] = cached;
            return cached;
        }

        private static void PaintEnamelField(
            Color[] pixels,
            int width,
            int height,
            Color well,
            Color mid,
            Color lift)
        {
            var centerX = width * 0.5f;
            var centerY = height * 0.5f;
            var maxDist = Mathf.Sqrt(centerX * centerX + centerY * centerY);
            var light = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            var lx = Mathf.Cos(light);
            var ly = Mathf.Sin(light);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var nx = (x + 0.5f) / width * 2f - 1f;
                    var ny = (y + 0.5f) / height;
                    var dx = (x + 0.5f - centerX) / maxDist;
                    var dy = (y + 0.5f - centerY) / maxDist;
                    var vignette = Mathf.Clamp01(dx * dx * 0.16f + dy * dy * 0.18f);
                    var lit = Mathf.Clamp01(0.58f + 0.16f * (nx * lx + (ny * 2f - 1f) * ly));
                    var enamel = Color.Lerp(well, mid, Mathf.SmoothStep(0.04f, 0.55f, ny));
                    enamel = Color.Lerp(enamel, lift, Mathf.SmoothStep(0.55f, 1f, ny) * 0.36f);
                    enamel = Color.Lerp(enamel, lift, lit * 0.07f);
                    enamel = Color.Lerp(enamel, well, vignette * 0.10f);
                    pixels[y * width + x] = enamel;
                }
            }
        }

        public static Sprite CreateFeltLampPoolSprite(int size = 256, float pixelsPerUnit = 32f)
        {
            var cacheKey = "felt-lamp:hot-v1:" + SolivereTheme.KitVersion + ":" + size + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = size * 0.5f;
            var radius = size * 0.48f;
            var hot = Color.Lerp(SolivereTheme.FeltLift, SolivereTheme.Ivory, 0.48f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - center) / radius;
                    var dy = (y + 0.5f - center) / radius;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var falloff = Mathf.Clamp01(1f - r);
                    falloff = falloff * falloff * (3f - 2f * falloff);
                    var color = TransparentBleed(hot);
                    if (falloff > 0f)
                    {
                        color = Color.Lerp(SolivereTheme.FeltLift, hot, falloff);
                        color.a = falloff;
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "felt_lamp";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateHeaderFeltLampPoolSprite(int size = 256, float pixelsPerUnit = 32f)
        {
            var cacheKey = "felt-lamp:header-v1:" + SolivereTheme.KitVersion + ":" + size + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = size * 0.5f;
            var radius = size * 0.48f;
            var lift = Color.Lerp(SolivereTheme.HeaderFelt, SolivereTheme.Ivory, 0.28f);
            var hot = Color.Lerp(lift, SolivereTheme.Ivory, 0.52f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - center) / radius;
                    var dy = (y + 0.5f - center) / radius;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var falloff = Mathf.Clamp01(1f - r);
                    falloff = falloff * falloff * (3f - 2f * falloff);
                    var color = TransparentBleed(hot);
                    if (falloff > 0f)
                    {
                        color = Color.Lerp(lift, hot, falloff);
                        color.a = falloff;
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "felt_lamp_header";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateFeltSheenBandSprite(int width = 512, int height = 128, float pixelsPerUnit = 32f)
        {
            var cacheKey = "felt-sheen:hot-v1:" + SolivereTheme.KitVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var tint = Color.Lerp(SolivereTheme.FeltLift, SolivereTheme.Ivory, 0.42f);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var nx = (x + 0.5f) / width;
                    var ny = (y + 0.5f) / height * 2f - 1f;
                    var along = Mathf.SmoothStep(0f, 0.10f, nx) * Mathf.SmoothStep(0f, 0.10f, 1f - nx);
                    var across = Mathf.Exp(-ny * ny * 2.8f);
                    var alpha = along * across;
                    var color = TransparentBleed(tint);
                    if (alpha > 0.002f)
                    {
                        color = tint;
                        color.a = alpha;
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "felt_sheen";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateFeltRippleSprite(int size = 256, float pixelsPerUnit = 32f)
        {
            var cacheKey = "felt-ripple:hot-v1:" + SolivereTheme.KitVersion + ":" + size + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = size * 0.5f;
            var radius = size * 0.48f;
            var tint = Color.Lerp(SolivereTheme.FeltLift, SolivereTheme.Ivory, 0.38f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - center) / radius;
                    var dy = (y + 0.5f - center) / radius;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var ring = Mathf.Exp(-Mathf.Pow((r - 0.62f) / 0.18f, 2f));
                    var clip = Mathf.Clamp01(1f - r);
                    var alpha = ring * clip;
                    var color = TransparentBleed(tint);
                    if (alpha > 0.002f)
                    {
                        color = tint;
                        color.a = alpha;
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "felt_ripple";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateChromePillSprite(int width = 256, int height = 96, float pixelsPerUnit = 128f)
        {
            var illustrated = TryLoadSlicedKitSprite(ChromePillResource, pixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            return CreateRoundedSprite(
                SolivereTheme.Chrome,
                SolivereTheme.ChromeRim,
                SolivereTheme.ChromeRimPixels,
                width,
                height,
                pixelsPerUnit,
                SolivereTheme.CornerRadiusFraction);
        }

        public static Sprite CreateTanRibbonSprite(int width = 512, int height = 96, float pixelsPerUnit = 128f)
        {
            var illustrated = TryLoadSlicedKitSprite(TanRibbonResource, pixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            var rim = Color.Lerp(SolivereTheme.Ivory, SolivereTheme.Ink, 0.28f);
            return CreateRoundedSprite(
                SolivereTheme.Ivory,
                rim,
                4f,
                width,
                height,
                pixelsPerUnit,
                0.5f);
        }

        public static Sprite CreateNavSheetSprite(int width = 1536, int height = 320, float pixelsPerUnit = 128f)
        {
            var illustrated = TryLoadKitSprite(NavBarResource, pixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            var cacheKey = "nav-bar:" + NavEnamelArtVersion + ":" + SolivereTheme.KitVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var goldHeight = height * 0.10f;
            var goldBottom = height - goldHeight;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var distance = RoundedBoxDistance(px, py, width, height, 1.1f, 1.1f, 1.1f, 1.1f);
                    var alpha = SoftCoverage(-distance, 1.05f);
                    var ny = py / height;
                    var face = Color.Lerp(SolivereTheme.FeltDeep, SolivereTheme.Chrome, 0.38f);
                    face = Color.Lerp(face, SolivereTheme.Felt, Mathf.SmoothStep(0.18f, 0.86f, ny) * 0.42f);
                    var color = TransparentBleed(face);
                    if (alpha > 0f)
                    {
                        if (py >= goldBottom)
                        {
                            var t = Mathf.InverseLerp(goldBottom, height, py);
                            var gold = Color.Lerp(SolivereTheme.GoldDeep, SolivereTheme.Gold, Mathf.SmoothStep(0f, 0.42f, t));
                            gold = Color.Lerp(gold, SolivereTheme.GoldHighlight, Mathf.SmoothStep(0.52f, 1f, t) * 0.55f);
                            color = gold;
                        }
                        else
                        {
                            color = face;
                        }

                        color.a *= alpha;
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "nav_bar";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateNavPanelSprite(int panelIndex, int width = 1536, int height = 320, float pixelsPerUnit = 128f)
        {
            panelIndex = Mathf.Clamp(panelIndex, 0, NavPanelCount - 1);
            var sheet = CreateNavSheetSprite(width, height, pixelsPerUnit);
            NavSheetSlices(sheet, out _, out var body);
            var cacheKey = "nav-panel:" + SolivereTheme.KitVersion + ":" + panelIndex + ":" +
                width + "x" + height + ":" + body + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            cached = Sprite.Create(
                sheet.texture,
                NavPanelRect(body, panelIndex),
                new Vector2(0.5f, 1f),
                sheet.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            cached.name = "nav_panel_" + panelIndex;
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateNavRailSprite(int width = 1536, int height = 320, float pixelsPerUnit = 128f)
        {
            var sheet = CreateNavSheetSprite(width, height, pixelsPerUnit);
            NavSheetSlices(sheet, out var rail, out _);
            var cacheKey = "nav-rail:" + SolivereTheme.KitVersion + ":" +
                width + "x" + height + ":" + rail + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            cached = Sprite.Create(
                sheet.texture,
                rail,
                new Vector2(0.5f, 0.5f),
                sheet.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            cached.name = "nav_rail";
            Cache[cacheKey] = cached;
            return cached;
        }

        public static float NavRailHeightFraction(int width = 1536, int height = 320, float pixelsPerUnit = 128f)
        {
            var sheet = CreateNavSheetSprite(width, height, pixelsPerUnit);
            NavSheetSlices(sheet, out var rail, out var body);
            var total = rail.height + body.height;
            return total <= 1f ? 0.12f : rail.height / total;
        }

        private static void NavSheetSlices(Sprite sheet, out Rect rail, out Rect body)
        {
            var content = sheet.rect;
            var x0 = Mathf.RoundToInt(content.x);
            var y0 = Mathf.RoundToInt(content.y);
            var x1 = Mathf.RoundToInt(content.xMax);
            var y1 = Mathf.RoundToInt(content.yMax);
            var splitY = Mathf.Clamp(NavRailBottomY(sheet.texture, content), y0 + 8, y1 - 8);
            rail = new Rect(x0, splitY, x1 - x0, y1 - splitY);
            body = new Rect(x0, y0, x1 - x0, splitY - y0);
        }

        private static int NavRailBottomY(Texture2D texture, Rect content)
        {
            var fallback = Mathf.RoundToInt(content.y + content.height * 0.88f);
            if (texture == null || !texture.isReadable)
            {
                return fallback;
            }

            var x = Mathf.Clamp(Mathf.RoundToInt(content.x + content.width * 0.125f), 0, texture.width - 1);
            var yTop = Mathf.Clamp(Mathf.RoundToInt(content.yMax) - 1, 0, texture.height - 1);
            var yBottom = Mathf.Clamp(Mathf.RoundToInt(content.y), 0, texture.height - 1);
            var seenGold = false;
            var feltRun = 0;
            for (var y = yTop; y >= yBottom; y--)
            {
                var color = texture.GetPixel(x, y);
                if (color.a < 0.35f)
                {
                    continue;
                }

                var gold = color.r > color.b + 0.04f && color.r > 0.32f && color.r + 0.08f >= color.g;
                var felt = color.g > color.r + 0.04f && color.g > color.b;
                if (gold)
                {
                    seenGold = true;
                    feltRun = 0;
                    continue;
                }

                if (seenGold && felt)
                {
                    feltRun++;
                    if (feltRun >= 3)
                    {
                        return y + 2;
                    }
                }
                else
                {
                    feltRun = 0;
                }
            }

            return fallback;
        }

        private static Rect NavPanelRect(Rect body, int panelIndex)
        {
            var x0 = Mathf.RoundToInt(body.x);
            var y0 = Mathf.RoundToInt(body.y);
            var x1 = Mathf.RoundToInt(body.xMax);
            var y1 = Mathf.RoundToInt(body.yMax);
            var start = x0 + Mathf.RoundToInt((x1 - x0) * (panelIndex / (float)NavPanelCount));
            var end = x0 + Mathf.RoundToInt((x1 - x0) * ((panelIndex + 1) / (float)NavPanelCount));
            return new Rect(start, y0, end - start, y1 - y0);
        }

        public static Sprite CreateCoinDiscSprite()
        {
            var illustrated = TryLoadKitSprite(CoinIconResource, KitIconPixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            return CreateCircleSprite(SolivereTheme.Gold, SolivereTheme.GoldHighlight, 5f, 64, 64f);
        }

        public static Sprite CreateLifeDiscSprite()
        {
            var illustrated = TryLoadKitSprite(HeartLifeIconResource, KitIconPixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            return CreateCircleSprite(SolivereTheme.Life, SolivereTheme.LifeHighlight, 5f, 64, 64f);
        }

        public static Sprite CreateCalendarIconSprite()
        {
            return TryLoadKitSprite(CalendarIconResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateRocketIconSprite()
        {
            return TryLoadKitSprite(RocketIconResource, KitIconPixelsPerUnit);
        }

        public static bool TrySplitRocketFlame(Sprite rocket, out Sprite body, out Sprite flame, out Vector3 nozzleLocal)
        {
            body = null;
            flame = null;
            nozzleLocal = Vector3.zero;
            if (rocket == null || rocket.texture == null || !rocket.texture.isReadable)
            {
                return false;
            }

            if (_rocketFlameSplitReady && _rocketFlameSplitVersion == RocketExhaustArtVersion)
            {
                body = _rocketBodySprite;
                flame = _rocketFlameSprite;
                nozzleLocal = _rocketNozzleLocal;
                return body != null && flame != null;
            }

            var source = rocket.texture;
            var pixels = source.GetPixels32();
            var width = source.width;
            var height = source.height;
            var rect = rocket.rect;
            var x0 = Mathf.Clamp(Mathf.RoundToInt(rect.x), 0, width - 1);
            var y0 = Mathf.Clamp(Mathf.RoundToInt(rect.y), 0, height - 1);
            var x1 = Mathf.Clamp(Mathf.RoundToInt(rect.xMax), 0, width);
            var y1 = Mathf.Clamp(Mathf.RoundToInt(rect.yMax), 0, height);
            if (!TryMaskRocketFlame(pixels, width, x0, y0, x1, y1, out var mask, out var flameMinX, out var flameMinY, out var flameMaxX, out var flameMaxY, out var nozzleX, out var nozzleY))
            {
                return false;
            }

            var bodyPixels = (Color32[])pixels.Clone();
            KnockOutRocketFlame(bodyPixels, mask, width, x0, y0, x1, y1);
            ScrubRocketHairlines(bodyPixels, mask, width, height, x0, y0, x1, y1);
            ScrubRocketBodySpecks(bodyPixels, width, x0, y0, x1, y1);
            var bodyTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            bodyTexture.SetPixels32(bodyPixels);
            bodyTexture.Apply(false, false);
            bodyTexture.filterMode = FilterMode.Bilinear;
            bodyTexture.wrapMode = TextureWrapMode.Clamp;
            bodyTexture.name = "rocket_body";

            const int pad = 64;
            var cropX = Mathf.Max(0, flameMinX - pad);
            var cropY = Mathf.Max(0, flameMinY - pad);
            var cropW = Mathf.Min(width - cropX, flameMaxX - cropX + 1 + pad);
            var cropH = Mathf.Min(height - cropY, flameMaxY - cropY + 1 + pad);
            var flamePixels = new Color32[cropW * cropH];
            for (var y = 0; y < cropH; y++)
            {
                var srcY = cropY + y;
                var srcRow = srcY * width;
                var dstRow = y * cropW;
                for (var x = 0; x < cropW; x++)
                {
                    var srcX = cropX + x;
                    var src = srcRow + srcX;
                    if (mask[src] || IsRocketFlameFringe(pixels, mask, width, height, srcX, srcY))
                    {
                        flamePixels[dstRow + x] = pixels[src];
                    }
                }
            }

            var flameTexture = new Texture2D(cropW, cropH, TextureFormat.RGBA32, false);
            flameTexture.SetPixels32(flamePixels);
            flameTexture.Apply(false, false);
            flameTexture.filterMode = FilterMode.Bilinear;
            flameTexture.wrapMode = TextureWrapMode.Clamp;
            flameTexture.name = "rocket_flame";

            body = Sprite.Create(bodyTexture, rect, new Vector2(0.5f, 0.5f), rocket.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            flame = Sprite.Create(
                flameTexture,
                new Rect(0f, 0f, cropW, cropH),
                new Vector2((nozzleX - cropX) / (float)cropW, (nozzleY - cropY) / (float)cropH),
                rocket.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            nozzleLocal = new Vector3(
                (nozzleX - rect.center.x) / rocket.pixelsPerUnit,
                (nozzleY - rect.center.y) / rocket.pixelsPerUnit,
                0.01f);

            Cache["rocket-body:" + RocketExhaustArtVersion + ":" + SolivereTheme.KitVersion] = body;
            Cache["rocket-flame:" + RocketExhaustArtVersion + ":" + SolivereTheme.KitVersion] = flame;
            _rocketBodySprite = body;
            _rocketFlameSprite = flame;
            _rocketNozzleLocal = nozzleLocal;
            _rocketFlameSplitReady = true;
            _rocketFlameSplitVersion = RocketExhaustArtVersion;
            return true;
        }

        private static bool TryMaskRocketFlame(
            Color32[] pixels,
            int width,
            int x0,
            int y0,
            int x1,
            int y1,
            out bool[] mask,
            out int minX,
            out int minY,
            out int maxX,
            out int maxY,
            out int nozzleX,
            out int nozzleY)
        {
            mask = new bool[pixels.Length];
            minX = width;
            minY = int.MaxValue;
            maxX = 0;
            maxY = 0;
            nozzleX = 0;
            nozzleY = 0;
            var seed = -1;
            var seedProj = int.MaxValue;
            for (var y = y0; y < y1; y++)
            {
                var row = y * width;
                for (var x = x0; x < x1; x++)
                {
                    if (!IsRocketFlamePaint(pixels[row + x]))
                    {
                        continue;
                    }

                    var proj = x + y;
                    if (proj < seedProj)
                    {
                        seedProj = proj;
                        seed = row + x;
                    }
                }
            }

            if (seed < 0)
            {
                return false;
            }

            var queue = new Queue<int>();
            mask[seed] = true;
            queue.Enqueue(seed);
            var nozzleProj = int.MinValue;
            var found = false;
            while (queue.Count > 0)
            {
                var index = queue.Dequeue();
                var x = index % width;
                var y = index / width;
                found = true;
                if (x < minX)
                {
                    minX = x;
                }

                if (y < minY)
                {
                    minY = y;
                }

                if (x > maxX)
                {
                    maxX = x;
                }

                if (y > maxY)
                {
                    maxY = y;
                }

                var proj = x + y;
                if (proj >= nozzleProj)
                {
                    nozzleProj = proj;
                    nozzleX = x;
                    nozzleY = y;
                }

                TryEnqueueFlameNeighbor(pixels, mask, queue, width, x0, y0, x1, y1, x - 1, y);
                TryEnqueueFlameNeighbor(pixels, mask, queue, width, x0, y0, x1, y1, x + 1, y);
                TryEnqueueFlameNeighbor(pixels, mask, queue, width, x0, y0, x1, y1, x, y - 1);
                TryEnqueueFlameNeighbor(pixels, mask, queue, width, x0, y0, x1, y1, x, y + 1);
            }

            return found && maxX >= minX && maxY >= minY;
        }

        private static void TryEnqueueFlameNeighbor(
            Color32[] pixels,
            bool[] mask,
            Queue<int> queue,
            int width,
            int x0,
            int y0,
            int x1,
            int y1,
            int x,
            int y)
        {
            if (x < x0 || y < y0 || x >= x1 || y >= y1)
            {
                return;
            }

            var index = y * width + x;
            if (mask[index] || !IsRocketFlamePaint(pixels[index]))
            {
                return;
            }

            mask[index] = true;
            queue.Enqueue(index);
        }

        private static void KnockOutRocketFlame(Color32[] bodyPixels, bool[] mask, int width, int x0, int y0, int x1, int y1)
        {
            for (var y = y0; y < y1; y++)
            {
                var row = y * width;
                for (var x = x0; x < x1; x++)
                {
                    if (!TouchesRocketFlame(mask, width, x0, y0, x1, y1, x, y, 2))
                    {
                        continue;
                    }

                    var color = bodyPixels[row + x];
                    bodyPixels[row + x] = new Color32(color.r, color.g, color.b, 0);
                }
            }
        }

        private static void ScrubRocketHairlines(
            Color32[] bodyPixels,
            bool[] mask,
            int width,
            int height,
            int x0,
            int y0,
            int x1,
            int y1)
        {
            var near = DilateRocketMask(mask, width, height, x0, y0, x1, y1, RocketHairlineRadius);
            for (var pass = 0; pass < 3; pass++)
            {
                var cut = 0;
                for (var y = y0; y < y1; y++)
                {
                    var row = y * width;
                    for (var x = x0; x < x1; x++)
                    {
                        var index = row + x;
                        if (!near[index] || bodyPixels[index].a < 12)
                        {
                            continue;
                        }

                        if (CountOpaqueEightNeighbors(bodyPixels, width, height, x, y) > 2)
                        {
                            continue;
                        }

                        var color = bodyPixels[index];
                        bodyPixels[index] = new Color32(color.r, color.g, color.b, 0);
                        cut++;
                    }
                }

                if (cut == 0)
                {
                    break;
                }
            }
        }

        private static bool[] DilateRocketMask(
            bool[] mask,
            int width,
            int height,
            int x0,
            int y0,
            int x1,
            int y1,
            int radius)
        {
            var near = new bool[mask.Length];
            var dist = new int[mask.Length];
            var queue = new Queue<int>();
            for (var i = 0; i < dist.Length; i++)
            {
                dist[i] = -1;
            }

            for (var y = y0; y < y1; y++)
            {
                var row = y * width;
                for (var x = x0; x < x1; x++)
                {
                    var index = row + x;
                    if (!mask[index])
                    {
                        continue;
                    }

                    dist[index] = 0;
                    near[index] = true;
                    queue.Enqueue(index);
                }
            }

            while (queue.Count > 0)
            {
                var index = queue.Dequeue();
                var d = dist[index];
                if (d >= radius)
                {
                    continue;
                }

                var x = index % width;
                var y = index / width;
                TryEnqueueMaskNeighbor(near, dist, queue, width, height, x0, y0, x1, y1, x - 1, y, d, radius);
                TryEnqueueMaskNeighbor(near, dist, queue, width, height, x0, y0, x1, y1, x + 1, y, d, radius);
                TryEnqueueMaskNeighbor(near, dist, queue, width, height, x0, y0, x1, y1, x, y - 1, d, radius);
                TryEnqueueMaskNeighbor(near, dist, queue, width, height, x0, y0, x1, y1, x, y + 1, d, radius);
            }

            return near;
        }

        private static void TryEnqueueMaskNeighbor(
            bool[] near,
            int[] dist,
            Queue<int> queue,
            int width,
            int height,
            int x0,
            int y0,
            int x1,
            int y1,
            int x,
            int y,
            int parentDist,
            int radius)
        {
            if (x < x0 || y < y0 || x >= x1 || y >= y1 || x < 0 || y < 0 || x >= width || y >= height)
            {
                return;
            }

            var index = y * width + x;
            if (dist[index] >= 0)
            {
                return;
            }

            var next = parentDist + 1;
            dist[index] = next;
            if (next <= radius)
            {
                near[index] = true;
            }

            queue.Enqueue(index);
        }

        private static int CountOpaqueEightNeighbors(Color32[] bodyPixels, int width, int height, int x, int y)
        {
            var count = 0;
            for (var dy = -1; dy <= 1; dy++)
            {
                var ny = y + dy;
                if (ny < 0 || ny >= height)
                {
                    continue;
                }

                var row = ny * width;
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    var nx = x + dx;
                    if (nx < 0 || nx >= width)
                    {
                        continue;
                    }

                    if (bodyPixels[row + nx].a >= 12)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static void ScrubRocketBodySpecks(Color32[] bodyPixels, int width, int x0, int y0, int x1, int y1)
        {
            var height = bodyPixels.Length / width;
            var visited = new bool[bodyPixels.Length];
            var island = new List<int>(RocketBodySpeckMaxPixels + 8);
            var queue = new Queue<int>();
            for (var y = y0; y < y1; y++)
            {
                var row = y * width;
                for (var x = x0; x < x1; x++)
                {
                    var start = row + x;
                    if (visited[start] || bodyPixels[start].a < 12)
                    {
                        continue;
                    }

                    island.Clear();
                    queue.Clear();
                    visited[start] = true;
                    queue.Enqueue(start);
                    while (queue.Count > 0)
                    {
                        var index = queue.Dequeue();
                        if (island.Count <= RocketBodySpeckMaxPixels)
                        {
                            island.Add(index);
                        }

                        var cx = index % width;
                        var cy = index / width;
                        TryEnqueueBodyNeighbor(bodyPixels, visited, queue, width, height, cx - 1, cy);
                        TryEnqueueBodyNeighbor(bodyPixels, visited, queue, width, height, cx + 1, cy);
                        TryEnqueueBodyNeighbor(bodyPixels, visited, queue, width, height, cx, cy - 1);
                        TryEnqueueBodyNeighbor(bodyPixels, visited, queue, width, height, cx, cy + 1);
                    }

                    if (island.Count > RocketBodySpeckMaxPixels)
                    {
                        continue;
                    }

                    for (var i = 0; i < island.Count; i++)
                    {
                        var color = bodyPixels[island[i]];
                        bodyPixels[island[i]] = new Color32(color.r, color.g, color.b, 0);
                    }
                }
            }
        }

        private static void TryEnqueueBodyNeighbor(
            Color32[] bodyPixels,
            bool[] visited,
            Queue<int> queue,
            int width,
            int height,
            int x,
            int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return;
            }

            var index = y * width + x;
            if (visited[index] || bodyPixels[index].a < 12)
            {
                return;
            }

            visited[index] = true;
            queue.Enqueue(index);
        }

        private static bool TouchesRocketFlame(bool[] mask, int width, int x0, int y0, int x1, int y1, int x, int y, int radius)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                var ny = y + dy;
                if (ny < y0 || ny >= y1)
                {
                    continue;
                }

                var row = ny * width;
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var nx = x + dx;
                    if (nx < x0 || nx >= x1)
                    {
                        continue;
                    }

                    if (mask[row + nx])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsRocketFlameFringe(Color32[] pixels, bool[] mask, int width, int height, int x, int y)
        {
            var color = pixels[y * width + x];
            if (color.a < 12 || color.r > 180 && color.g > 170 && color.b > 130)
            {
                return false;
            }

            if (color.g > color.r + 12 && color.g > color.b + 12 && color.g > 60)
            {
                return false;
            }

            if (color.b > 150 && color.b > color.r + 20)
            {
                return false;
            }

            return TouchesRocketFlame(mask, width, 0, 0, width, height, x, y, 1);
        }

        private static bool IsRocketFlamePaint(Color32 color)
        {
            if (color.a < 30)
            {
                return false;
            }

            if (color.r > 180 && color.g > 170 && color.b > 130 && color.b > color.g * 0.55f)
            {
                return false;
            }

            if (color.b > 150 && color.b > color.r + 20 && color.b > color.g - 10)
            {
                return false;
            }

            return color.r > 140 && color.b < 120 && color.r + 20 >= color.g && color.g > 20;
        }

        public static Sprite CreateWheelIconSprite()
        {
            return TryLoadKitSprite(WheelIconResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateTrophyIconSprite()
        {
            return TryLoadKitSprite(TrophyIconResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateStoreIconSprite()
        {
            return TryLoadKitSprite(StoreIconResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateStoreSkuIconSprite(string offerId)
        {
            var path = StoreSkuResourcePath(offerId);
            if (!string.IsNullOrEmpty(path))
            {
                var illustrated = TryLoadKitSprite(path, KitIconPixelsPerUnit);
                if (illustrated != null)
                {
                    return illustrated;
                }
            }

            return StoreSkuFallbackSprite(offerId);
        }

        public static string StoreSkuResourcePath(string offerId)
        {
            switch (offerId)
            {
                case StoreHub.CoinPouchId:
                    return StoreSkuResourceRoot + "/pouch";
                case StoreHub.CoinBagId:
                    return StoreSkuResourceRoot + "/bag";
                case StoreHub.CoinChestId:
                    return StoreSkuResourceRoot + "/chest";
                case StoreHub.CoinVaultId:
                case StoreHub.CoinReserveId:
                    return StoreSkuResourceRoot + "/vault";
                case StoreHub.StarterPackId:
                    return StoreSkuResourceRoot + "/coin_stack_1";
                case StoreHub.BundleSatchelId:
                    return StoreSkuResourceRoot + "/coin_stack_2";
                case StoreHub.BundleCaseId:
                    return StoreSkuResourceRoot + "/coin_stack_3";
                case StoreHub.BundleTrunkId:
                    return StoreSkuResourceRoot + "/coin_stack_4";
                case StoreHub.BundleStrongboxId:
                    return StoreSkuResourceRoot + "/coin_stack_5";
                case StoreHub.TrailKitId:
                    return StoreSkuResourceRoot + "/booster_bundle";
                case StoreHub.WeeklyPassId:
                    return StoreSkuResourceRoot + "/coin_stack_1";
                case StoreHub.WeeklyClubId:
                    return StoreSkuResourceRoot + "/coin_stack_2";
                case "booster.auto_complete":
                    return StoreSkuResourceRoot + "/booster_auto";
                case "booster.streak_boost":
                    return StoreSkuResourceRoot + "/booster_streak";
                case "booster.pyramid_shuffle":
                    return StoreSkuResourceRoot + "/booster_shuffle";
                case "booster.time_boost":
                    return StoreSkuResourceRoot + "/booster_time";
                default:
                    return null;
            }
        }

        private static Sprite StoreSkuFallbackSprite(string offerId)
        {
            switch (offerId)
            {
                case StoreHub.StarterPackId:
                case StoreHub.TrailKitId:
                case StoreHub.BundleSatchelId:
                case StoreHub.BundleCaseId:
                case StoreHub.BundleTrunkId:
                case StoreHub.BundleStrongboxId:
                case StoreHub.WeeklyPassId:
                case StoreHub.WeeklyClubId:
                    return CreateStoreIconSprite() ?? CreateCoinDiscSprite();
                case "life_pack":
                    return CreateLifeDiscSprite();
                case "booster.auto_complete":
                    return CreateShapeCompleteSprite("star") ?? CreateCoinDiscSprite();
                case "booster.streak_boost":
                    return CreateLifeDiscSprite();
                case "booster.pyramid_shuffle":
                    return CreateShapeCompleteSprite("club") ?? CreateCoinDiscSprite();
                case "booster.time_boost":
                    return CreateShapeCompleteSprite("diamond") ?? CreateCoinDiscSprite();
                default:
                    return CreateCoinDiscSprite();
            }
        }

        public static Sprite CreateOverlayDialogSprite()
        {
            return TryLoadSlicedKitSprite(OverlayDialogResource, KitIconPixelsPerUnit, OverlayDialogBorder);
        }

        public static Sprite CreateOverlaySettingsSprite()
        {
            return TryLoadKitSprite(OverlaySettingsResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateOverlayResultsSprite()
        {
            return TryLoadKitSprite(OverlayResultsResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateStoreBundleRowSprite()
        {
            var illustrated = TryLoadKitSprite(StoreBundleRowResource, KitIconPixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            return CreateHomeTileSprite();
        }

        public static Sprite CreateMissionRowSprite()
        {
            var illustrated = TryLoadSlicedKitSprite(
                MissionRowResource,
                KitIconPixelsPerUnit,
                OverlayDialogBorder);
            if (illustrated != null)
            {
                return illustrated;
            }

            return CreateHomeTileSprite();
        }

        public static Sprite CreateMissionHeroSprite()
        {
            var illustrated = TryLoadSlicedKitSprite(
                MissionHeroResource,
                KitIconPixelsPerUnit,
                OverlayDialogBorder);
            if (illustrated != null)
            {
                return illustrated;
            }

            const string cacheKey = "mission-hero-fallback";
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            cached = CreateRoundedSprite(
                SolivereTheme.FeltDeep,
                SolivereTheme.Gold,
                12f,
                512,
                288,
                128f,
                SolivereTheme.CornerRadiusFraction);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateMissionNodeSprite()
        {
            var illustrated = TryLoadKitSprite(MissionNodeResource, KitIconPixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            const string cacheKey = "mission-node-fallback";
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            cached = CreateCircleSprite(SolivereTheme.Ivory, SolivereTheme.Gold, 16f, 256, 128f);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateMissionProgressFillSprite()
        {
            return CreateProgressFillSprite(
                "mission-amber",
                SolivereTheme.Amber,
                SolivereTheme.AmberHighlight,
                SolivereTheme.GoldHighlight);
        }

        public static Sprite CreateScoreProgressFillSprite()
        {
            return CreateProgressFillSprite(
                "felt-enamel",
                SolivereTheme.Felt,
                SolivereTheme.FeltLift,
                SolivereTheme.ClubHighlight);
        }

        public static Sprite CreateMissionsBadgeSprite()
        {
            return CreateCircleSprite(SolivereTheme.Gold, SolivereTheme.GoldHighlight, 5f, 64, 64f);
        }

        public static Sprite CreateMissionsRewardSprite(MissionReward reward)
        {
            if (reward.Lives > 0)
            {
                return CreateLifeDiscSprite();
            }

            if (reward.HasBooster)
            {
                switch (reward.Booster)
                {
                    case BoosterKind.AutoComplete:
                        return CreateStoreSkuIconSprite("booster.auto_complete");
                    case BoosterKind.StreakBoost:
                        return CreateStoreSkuIconSprite("booster.streak_boost");
                    case BoosterKind.PyramidShuffle:
                        return CreateStoreSkuIconSprite("booster.pyramid_shuffle");
                    case BoosterKind.TimeBoost:
                        return CreateStoreSkuIconSprite("booster.time_boost");
                }
            }

            return CreateCoinDiscSprite();
        }

        public static readonly string[] ShapeCompleteCycle =
        {
            "spade",
            "club",
            "diamond",
            "heart",
            "fleur",
            "star"
        };

        public static Sprite CreateShapeCompleteSprite(string shapeType)
        {
            return TryLoadKitSprite(ShapeCompleteResourceRoot + "/" + shapeType + "_complete", KitIconPixelsPerUnit);
        }

        public static Sprite[] CreateShapeCompleteCycleSprites()
        {
            var sprites = new Sprite[ShapeCompleteCycle.Length];
            var count = 0;
            for (var i = 0; i < ShapeCompleteCycle.Length; i++)
            {
                var sprite = CreateShapeCompleteSprite(ShapeCompleteCycle[i]);
                if (sprite == null)
                {
                    continue;
                }

                sprites[count++] = sprite;
            }

            if (count == sprites.Length)
            {
                return sprites;
            }

            var packed = new Sprite[count];
            System.Array.Copy(sprites, packed, count);
            return packed;
        }

        public static Sprite CreateGearButtonSprite()
        {
            return TryLoadKitSprite(GearButtonResource, KitIconPixelsPerUnit);
        }

        public static Sprite CreateHomeTileSprite(int size = 384, float pixelsPerUnit = 128f)
        {
            var illustrated = TryLoadKitSprite(HomePlaqueResource, KitIconPixelsPerUnit);
            if (illustrated != null)
            {
                return illustrated;
            }

            var cacheKey = "home-tile:enamel-v3:" + SolivereTheme.KitVersion + ":" + size + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var radius = size * SolivereTheme.CornerRadiusFraction;
            var rim = size * 0.026f;
            var catchWidth = size * 0.022f;
            var light = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            var lx = Mathf.Cos(light);
            var ly = Mathf.Sin(light);
            var shade = Color.Lerp(SolivereTheme.Ivory, SolivereTheme.Ink, 0.16f);
            var rimShade = Color.Lerp(SolivereTheme.HeaderFelt, SolivereTheme.Ink, 0.22f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var distance = RoundedRectDistance(px, py, size, size, radius);
                    var alpha = SoftCoverage(-distance, 1.15f);
                    var nx = (px / size - 0.5f) * 2f;
                    var ny = (py / size - 0.5f) * 2f;
                    var lit = Mathf.Clamp01(0.50f + 0.50f * (nx * lx + ny * ly));
                    var radial = Mathf.Clamp01(nx * nx * 0.55f + ny * ny * 0.55f);
                    var color = TransparentBleed(SolivereTheme.Ivory);
                    if (alpha > 0f)
                    {
                        if (distance > -rim)
                        {
                            var rimT = Mathf.InverseLerp(-rim, 0f, distance);
                            var rimColor = Color.Lerp(SolivereTheme.HeaderFelt, rimShade, (1f - lit) * 0.40f);
                            rimColor = Color.Lerp(rimColor, Color.white, lit * 0.16f * (1f - rimT));
                            color = rimColor;
                        }
                        else if (distance > -(rim + catchWidth))
                        {
                            var catchT = Mathf.InverseLerp(-(rim + catchWidth), -rim, distance);
                            var inner = Color.Lerp(SolivereTheme.Ivory, Color.white, 0.18f + lit * 0.16f);
                            color = Color.Lerp(inner, SolivereTheme.Ivory, catchT);
                        }
                        else
                        {
                            var face = Color.Lerp(SolivereTheme.Ivory, Color.white, lit * 0.14f * (1f - radial * 0.45f));
                            face = Color.Lerp(face, shade, (1f - lit) * 0.26f + radial * 0.10f);
                            color = face;
                        }

                        color.a *= alpha;
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "home_tile";
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        private static Sprite TryLoadKitSprite(string resourcePath, float pixelsPerUnit)
        {
            var cacheKey = "kit:" + SolivereTheme.KitVersion + ":" + resourcePath + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(
                texture,
                ContentRect(texture),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        private static Sprite TryLoadSlicedKitSprite(string resourcePath, float pixelsPerUnit)
        {
            return TryLoadSlicedKitSprite(resourcePath, pixelsPerUnit, SlicedRibbonBorder);
        }

        private static Sprite TryLoadSlicedKitSprite(
            string resourcePath,
            float pixelsPerUnit,
            System.Func<int, int, Vector4> borderFor)
        {
            var cacheKey = "kit-sliced-tight:" + SolivereTheme.KitVersion + ":" + resourcePath + ":" + borderFor.Method.Name + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var rect = ContentRect(texture);
            var width = Mathf.RoundToInt(rect.width);
            var height = Mathf.RoundToInt(rect.height);
            cached = Sprite.Create(
                texture,
                rect,
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.Tight,
                borderFor(width, height));
            Cache[cacheKey] = cached;
            return cached;
        }

        private static Rect ContentRect(Texture2D texture)
        {
            var full = new Rect(0f, 0f, texture.width, texture.height);
            if (!texture.isReadable)
            {
                return full;
            }

            var pixels = texture.GetPixels32();
            var width = texture.width;
            var height = texture.height;
            var minX = width;
            var minY = height;
            var maxX = 0;
            var maxY = 0;
            for (var y = 0; y < height; y++)
            {
                var row = y * width;
                for (var x = 0; x < width; x++)
                {
                    if (IsEmptyOrTableFeltFringe(pixels[row + x]))
                    {
                        continue;
                    }

                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return full;
            }

            const int pad = 1;
            minX = Mathf.Max(0, minX - pad);
            minY = Mathf.Max(0, minY - pad);
            maxX = Mathf.Min(width - 1, maxX + pad);
            maxY = Mathf.Min(height - 1, maxY + pad);
            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static bool IsEmptyOrTableFeltFringe(Color32 pixel)
        {
            if (pixel.a <= 16)
            {
                return true;
            }

            return pixel.g > 80 && pixel.g > pixel.r + 30 && pixel.g > pixel.b + 15 && pixel.r < 100;
        }

        public static Vector2 SpriteAlphaCentroidLocal(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null || !sprite.texture.isReadable)
            {
                return Vector2.zero;
            }

            var rect = sprite.rect;
            var x0 = Mathf.RoundToInt(rect.x);
            var y0 = Mathf.RoundToInt(rect.y);
            var width = Mathf.RoundToInt(rect.width);
            var height = Mathf.RoundToInt(rect.height);
            if (width <= 0 || height <= 0)
            {
                return Vector2.zero;
            }

            var pixels = sprite.texture.GetPixels32();
            var texW = sprite.texture.width;
            var sumX = 0d;
            var sumY = 0d;
            var weight = 0d;
            for (var y = 0; y < height; y++)
            {
                var row = (y0 + y) * texW + x0;
                for (var x = 0; x < width; x++)
                {
                    var a = pixels[row + x].a;
                    if (a < 16)
                    {
                        continue;
                    }

                    sumX += (x + 0.5d) * a;
                    sumY += (y + 0.5d) * a;
                    weight += a;
                }
            }

            if (weight < 1d)
            {
                return Vector2.zero;
            }

            var centroid = new Vector2((float)(sumX / weight), (float)(sumY / weight));
            var pivot = sprite.pivot;
            return (centroid - pivot) / sprite.pixelsPerUnit;
        }

        public static void PinSpriteVisualCenter(Transform art, Sprite sprite)
        {
            if (art == null || sprite == null)
            {
                return;
            }

            var offset = SpriteAlphaCentroidLocal(sprite);
            var scale = art.localScale;
            art.localPosition = new Vector3(
                -offset.x * scale.x,
                -offset.y * scale.y,
                art.localPosition.z);
        }

        private static float FeltGrain(int x, int y)
        {
            var n = (x * 374761393) ^ (y * 668265263) ^ (x * 17 + y * 31);
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n & 255) / 255f) * 2f - 1f;
        }

        private static void SoftenFeltHatch(Color[] pixels, int width, int height)
        {
            var source = (Color[])pixels.Clone();
            const int radius = 2;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var r = 0f;
                    var g = 0f;
                    var b = 0f;
                    var a = 0f;
                    var count = 0;
                    for (var dy = -radius; dy <= radius; dy++)
                    {
                        var sy = y + dy;
                        if (sy < 0 || sy >= height)
                        {
                            continue;
                        }

                        var row = sy * width;
                        for (var dx = -radius; dx <= radius; dx++)
                        {
                            var sx = x + dx;
                            if (sx < 0 || sx >= width)
                            {
                                continue;
                            }

                            var color = source[row + sx];
                            r += color.r;
                            g += color.g;
                            b += color.b;
                            a += color.a;
                            count++;
                        }
                    }

                    var inv = 1f / Mathf.Max(1, count);
                    pixels[y * width + x] = new Color(r * inv, g * inv, b * inv, a * inv);
                }
            }
        }

        private static void ApplyFeltNap(Color[] pixels, int width, int height)
        {
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var flock = FeltGrain(x >> 2, y >> 2);
                    var grit = FeltGrain(x, y);
                    var nap = Mathf.Clamp(flock * 0.62f + grit * 0.38f, -1f, 1f);
                    var color = pixels[y * width + x];
                    color = nap >= 0f
                        ? Color.Lerp(color, SolivereTheme.FeltLift, nap * 0.16f)
                        : Color.Lerp(color, SolivereTheme.FeltDeep, -nap * 0.12f);
                    pixels[y * width + x] = color;
                }
            }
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

        public static Sprite CreateTileRimSprite(float pixelsPerUnit = 256f)
        {
            const string cacheKey = "tile-rim:hairline-v1";
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            const int width = 320;
            const int height = 476;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var pad = Mathf.Min(width, height) * 0.030f;
            var rim = Mathf.Min(width, height) * 0.031f;
            var shell = new Rect(pad, pad, width - pad * 2f, height - pad * 2f);
            var radius = Mathf.Min(shell.width, shell.height) * 0.22f;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var distance = RoundedRectDistance(px, py, shell, radius);
                    var outer = SoftCoverage(-distance, 1.05f);
                    var inner = SoftCoverage(-distance - rim, 1.05f);
                    var alpha = outer * (1f - inner);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    var ny = Mathf.InverseLerp(shell.yMin, shell.yMax, py);
                    var edgeT = Mathf.InverseLerp(-rim, 0f, distance);
                    var color = Color.Lerp(Enamel.GoldDark, Enamel.GoldMid, Mathf.SmoothStep(0.08f, 0.62f, ny));
                    color = Color.Lerp(color, Enamel.GoldHot, Mathf.SmoothStep(0.55f, 1f, ny) * 0.55f);
                    color = Color.Lerp(color, Enamel.GoldDark, (1f - edgeT) * 0.42f);
                    color = Color.Lerp(color, Enamel.GoldHighlight, edgeT * Mathf.SmoothStep(0.62f, 1f, ny) * 0.38f);
                    color.a = alpha;
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static Sprite CreateProgressTrackSprite(int width = 1280, int height = 176, float pixelsPerUnit = 256f)
        {
            var illustrated = TryLoadSlicedKitSprite(ProgressBarResource, 128f, CapsuleButtonBorder);
            if (illustrated != null)
            {
                return illustrated;
            }

            var cacheKey = "progress-track:" + ProgressBarArtVersion + ":" + width + "x" + height + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            GetProgressBarGeometry(width, height, out var shellRect, out var shadowRect, out var lipRect, out var channelRect, out var glossRect);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            var radius = shellRect.height * 0.5f;
            var channelRadius = channelRect.height * 0.5f;
            var lipRadius = lipRect.height * 0.5f;
            var extrudeRect = new Rect(shellRect.x, shellRect.y - height * 0.058f, shellRect.width, shellRect.height);
            var shadow = Enamel.ContactShadow;
            var rimBright = new Color(1f, 0.985f, 0.52f, 1f);
            var goldBelly = new Color(0.68f, 0.22f, 0.000f, 1f);
            var goldExtrude = new Color(1f, 0.43f, 0.018f, 1f);
            var innerLine = new Color(0.68f, 0.30f, 0.000f, 1f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var color = TransparentBleed(shadow);

                    var shadowDistance = RoundedRectDistance(px, py, shadowRect, radius);
                    var shadowAlpha = SoftCoverage(-shadowDistance, 12f) * 0.58f;
                    if (shadowAlpha > 0f)
                    {
                        color = AlphaOver(WithAlpha(shadow, shadowAlpha), color);
                    }

                    var extrudeDistance = RoundedRectDistance(px, py, extrudeRect, radius);
                    var extrudeAlpha = SoftCoverage(-extrudeDistance, 1.4f);
                    if (extrudeAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(extrudeRect.yMin, extrudeRect.yMax, py);
                        var extrude = Color.Lerp(goldBelly, goldExtrude, Mathf.Clamp01(ny * 1.22f));
                        extrude = Color.Lerp(extrude, shadow, Mathf.SmoothStep(0f, 0.25f, 1f - ny) * 0.36f);
                        color = AlphaOver(WithAlpha(extrude, extrudeAlpha), color);
                    }

                    var faceDistance = RoundedRectDistance(px, py, shellRect, radius);
                    var faceAlpha = SoftCoverage(-faceDistance, 1.3f);
                    if (faceAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(shellRect.yMin, shellRect.yMax, py);
                        var nx = Mathf.InverseLerp(shellRect.xMin, shellRect.xMax, px);
                        var face = Color.Lerp(goldBelly, Enamel.GoldMid, Mathf.SmoothStep(0.0f, 0.38f, ny));
                        face = Color.Lerp(face, Enamel.GoldHot, Mathf.SmoothStep(0.28f, 0.72f, ny));
                        face = Color.Lerp(face, Enamel.GoldHighlight, Mathf.SmoothStep(0.62f, 1f, ny) * 0.72f);
                        face = Color.Lerp(face, Color.white, Mathf.Clamp01((0.55f - Mathf.Abs(nx - 0.22f)) * 0.16f) * Mathf.SmoothStep(0.52f, 1f, ny));

                        var bevel = Mathf.SmoothStep(0f, height * 0.085f, -faceDistance);
                        face = Color.Lerp(rimBright, face, bevel);
                        face = Color.Lerp(face, goldExtrude, Mathf.SmoothStep(0.00f, 0.30f, 1f - ny) * 0.46f);
                        face = Color.Lerp(face, shadow, Mathf.SmoothStep(0.0f, 0.13f, 1f - ny) * 0.20f);

                        var glossDistance = RoundedRectDistance(px, py, glossRect, glossRect.height * 0.5f);
                        var glossAlpha = SoftCoverage(-glossDistance, 2.8f) * Mathf.SmoothStep(0.55f, 1f, ny) * 0.42f;
                        face = Color.Lerp(face, Color.white, glossAlpha);

                        color = AlphaOver(WithAlpha(face, faceAlpha), color);
                    }

                    var lipDistance = RoundedRectDistance(px, py, lipRect, lipRadius);
                    var lipAlpha = SoftCoverage(-lipDistance, 1.05f);
                    if (lipAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(lipRect.yMin, lipRect.yMax, py);
                        var lip = Color.Lerp(goldBelly, Enamel.GoldDark, Mathf.SmoothStep(0.0f, 0.36f, ny));
                        lip = Color.Lerp(lip, Enamel.GoldHot, Mathf.SmoothStep(0.42f, 0.82f, ny));
                        lip = Color.Lerp(lip, rimBright, Mathf.SmoothStep(0.78f, 1f, ny) * 0.48f);
                        var innerEdge = 1f - Mathf.SmoothStep(0f, height * 0.028f, -lipDistance);
                        lip = Color.Lerp(lip, innerLine, innerEdge * 0.42f);
                        lip = Color.Lerp(lip, Enamel.ContactShadow, innerEdge * 0.22f);
                        color = AlphaOver(WithAlpha(lip, lipAlpha), color);
                    }

                    var channelDistance = RoundedRectDistance(px, py, channelRect, channelRadius);
                    var channelAlpha = SoftCoverage(-channelDistance, 1.0f);
                    if (channelAlpha > 0f)
                    {
                        var ny = Mathf.InverseLerp(channelRect.yMin, channelRect.yMax, py);
                        var tanDeep = new Color(0.88f, 0.78f, 0.56f, 1f);
                        var tanMid = new Color(0.95f, 0.89f, 0.72f, 1f);
                        var tanLight = new Color(0.99f, 0.96f, 0.86f, 1f);
                        var channel = Color.Lerp(tanDeep, tanMid, Mathf.SmoothStep(0.0f, 0.48f, ny));
                        channel = Color.Lerp(channel, tanLight, Mathf.SmoothStep(0.42f, 0.92f, ny));
                        var wellShade = Mathf.Clamp01((-channelDistance) / (channelRect.height * 0.22f));
                        channel = Color.Lerp(tanDeep, channel, 0.78f + wellShade * 0.22f);
                        channel = Color.Lerp(channel, tanDeep, Mathf.SmoothStep(0.78f, 1f, ny) * 0.12f);
                        var recess = 1f - Mathf.SmoothStep(0f, height * 0.022f, -channelDistance);
                        channel = Color.Lerp(channel, Enamel.GoldDark, recess * 0.28f);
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

        public static Sprite CreateProgressFillSprite(string key, Color baseColor, Color stripeColor, Color edgeColor, float pixelsPerUnit = 256f)
        {
            var cacheKey = "progress-fill:" + ProgressBarArtVersion + ":" + key + "@" + pixelsPerUnit.ToString("0.###");
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            const int width = 192;
            const int height = 128;
            var pad = 4f;
            var fillRect = new Rect(pad, pad, width - pad * 2f, height - pad * 2f);
            var radius = fillRect.height * 0.5f;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = TransparentBleed(baseColor);
            }

            PaintCapsuleFill(pixels, width, height, fillRect, baseColor, stripeColor, edgeColor);
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var border = new Vector4(pad + radius, pad, pad + radius, pad);
            cached = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect,
                border);
            Cache[cacheKey] = cached;
            return cached;
        }

        public static void GetProgressBarChannelWorld(
            Vector3 trackCenter,
            float trackWidth,
            float trackHeight,
            out Vector3 leftCenter,
            out float channelWidth,
            out float channelHeight)
        {
            var track = CreateProgressTrackSprite();
            if (TryGetIllustratedProgressChannel(
                    track,
                    trackCenter,
                    trackWidth,
                    trackHeight,
                    out leftCenter,
                    out channelWidth,
                    out channelHeight))
            {
                return;
            }

            GetProgressBarGeometry(
                ProgressBarTextureWidth,
                ProgressBarTextureHeight,
                out _,
                out _,
                out _,
                out var channelRect,
                out _);
            channelWidth = channelRect.width / ProgressBarTextureWidth * trackWidth;
            channelHeight = channelRect.height / ProgressBarTextureHeight * trackHeight;
            leftCenter = new Vector3(
                trackCenter.x + (channelRect.xMin / ProgressBarTextureWidth - 0.5f) * trackWidth,
                trackCenter.y + (channelRect.center.y / ProgressBarTextureHeight - 0.5f) * trackHeight,
                trackCenter.z);
        }

        private static bool TryGetIllustratedProgressChannel(
            Sprite track,
            Vector3 trackCenter,
            float trackWidth,
            float trackHeight,
            out Vector3 leftCenter,
            out float channelWidth,
            out float channelHeight)
        {
            leftCenter = trackCenter;
            channelWidth = 0f;
            channelHeight = 0f;
            if (track == null || track.texture == null)
            {
                return false;
            }

            if (track.texture.width == ProgressBarTextureWidth && track.texture.height == ProgressBarTextureHeight)
            {
                return false;
            }

            var nativeHeight = track.rect.height / Mathf.Max(track.pixelsPerUnit, 0.001f);
            var scale = trackHeight / Mathf.Max(nativeHeight, 0.001f);
            var leftGoldPx = ProgressBarChannelX0 * track.rect.width;
            var rightGoldPx = (1f - ProgressBarChannelX0 - ProgressBarChannelWidthFrac) * track.rect.width;
            var leftInset = leftGoldPx / track.pixelsPerUnit * scale;
            var rightInset = rightGoldPx / track.pixelsPerUnit * scale;
            channelWidth = Mathf.Max(0.01f, trackWidth - leftInset - rightInset);
            channelHeight = Mathf.Max(0.01f, ProgressBarChannelHeightFrac * trackHeight);
            leftCenter = new Vector3(
                trackCenter.x - trackWidth * 0.5f + leftInset,
                trackCenter.y + (ProgressBarChannelY0 + ProgressBarChannelHeightFrac * 0.5f - 0.5f) * trackHeight,
                trackCenter.z);
            return true;
        }

        private static void PaintCapsuleFill(
            Color[] pixels,
            int width,
            int height,
            Rect fillRect,
            Color baseColor,
            Color stripeColor,
            Color edgeColor)
        {
            var radius = Mathf.Min(fillRect.width, fillRect.height) * 0.5f;
            var lowerShade = Color.Lerp(baseColor, new Color(baseColor.r * 0.42f, baseColor.g * 0.42f, baseColor.b * 0.42f, 1f), 0.38f);
            var topSheen = Color.Lerp(edgeColor, Color.white, 0.42f);
            var innerLine = Color.Lerp(edgeColor, Color.white, 0.22f);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var d = RoundedRectDistance(px, py, fillRect, radius);
                    var alpha = SoftCoverage(-d, 1.05f);
                    if (alpha <= 0.001f)
                    {
                        continue;
                    }

                    var ny = Mathf.InverseLerp(fillRect.yMin, fillRect.yMax, py);
                    var nx = Mathf.InverseLerp(fillRect.xMin, fillRect.xMax, px);
                    var color = Color.Lerp(lowerShade, baseColor, Mathf.SmoothStep(0.0f, 0.42f, ny));
                    color = Color.Lerp(color, stripeColor, Mathf.SmoothStep(0.36f, 0.82f, ny));
                    color = Color.Lerp(color, edgeColor, Mathf.SmoothStep(0.74f, 1f, ny) * 0.34f);

                    var sheen = Mathf.SmoothStep(0.58f, 0.90f, ny) * Mathf.SmoothStep(1f, 0.76f, ny);
                    color = Color.Lerp(color, topSheen, sheen * 0.42f);

                    var specularX = (nx - 0.22f) * 1.45f;
                    var specularY = (ny - 0.80f) * 2.2f;
                    var specular = Mathf.Clamp01(1f - (specularX * specularX + specularY * specularY));
                    color = Color.Lerp(color, Color.white, specular * 0.20f);

                    var capHighlight = Mathf.SmoothStep(0.82f, 1f, nx) * (0.35f + 0.65f * ny);
                    color = Color.Lerp(color, topSheen, capHighlight * 0.10f);

                    var inside = Mathf.Max(0f, -d);
                    var rim = 1f - Mathf.SmoothStep(0f, 3.4f, inside);
                    color = Color.Lerp(color, lowerShade, rim * 0.28f);
                    var hairline = Mathf.SmoothStep(1.1f, 2.3f, inside) * (1f - Mathf.SmoothStep(2.3f, 3.8f, inside));
                    color = Color.Lerp(color, innerLine, hairline * (0.16f + 0.18f * ny));

                    color.a *= alpha;
                    pixels[y * width + x] = AlphaOver(color, pixels[y * width + x]);
                }
            }
        }

        private static void GetProgressBarGeometry(
            int width,
            int height,
            out Rect shellRect,
            out Rect shadowRect,
            out Rect lipRect,
            out Rect channelRect,
            out Rect glossRect)
        {
            var padX = height * 0.040f;
            var padY = height * 0.070f;
            shellRect = new Rect(padX, padY + height * 0.028f, width - padX * 2f, height - padY * 2.28f);
            shadowRect = new Rect(shellRect.x + height * 0.022f, shellRect.y - height * 0.052f, shellRect.width, shellRect.height);
            var rim = height * 0.255f;
            channelRect = new Rect(
                shellRect.x + rim,
                shellRect.y + rim * 0.92f,
                shellRect.width - rim * 2f,
                shellRect.height - rim * 1.88f);
            lipRect = new Rect(
                channelRect.x - height * 0.036f,
                channelRect.y - height * 0.034f,
                channelRect.width + height * 0.072f,
                channelRect.height + height * 0.068f);
            glossRect = new Rect(
                shellRect.x + height * 0.12f,
                shellRect.y + shellRect.height * 0.58f,
                shellRect.width - height * 0.24f,
                shellRect.height * 0.30f);
        }

        public static Sprite CreateTileBackSprite()
        {
            return LoadTileSprite(TileBackResource);
        }

        private static float RoundedRectDistance(float x, float y, float width, float height, float radius)
        {
            return RoundedBoxDistance(x, y, width, height, radius, radius, radius, radius);
        }

        private static float RoundedBoxDistance(
            float x,
            float y,
            float width,
            float height,
            float radiusTopLeft,
            float radiusTopRight,
            float radiusBottomLeft,
            float radiusBottomRight)
        {
            var px = x - width * 0.5f;
            var py = y - height * 0.5f;
            var radius = px > 0f
                ? (py > 0f ? radiusTopRight : radiusBottomRight)
                : (py > 0f ? radiusTopLeft : radiusBottomLeft);
            radius = Mathf.Max(0f, radius);
            var qx = Mathf.Abs(px) - (width * 0.5f - radius);
            var qy = Mathf.Abs(py) - (height * 0.5f - radius);
            var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            var inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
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
