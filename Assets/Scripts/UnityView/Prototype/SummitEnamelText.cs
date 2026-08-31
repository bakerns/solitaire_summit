using TMPro;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public enum SummitEnamelTone
    {
        Gold,
        BrightGold,
        Ivory,
        Cream,
        Life,
        Felt,
        Ink,
        Navy
    }

    public sealed class SummitEnamelText : MonoBehaviour
    {
        public const int LayerCount = 1;

        public const string EnamelShaderName = "Solivere/Enamel SDF";
        public const string WorldClipYKeyword = "SOLIVERE_WORLD_CLIP_Y";
        private static readonly int WorldClipYId = Shader.PropertyToID("_SolivereWorldClipY");
        private const string EnamelShaderResource = "Solivere/enamel_sdf";

        private static readonly int BevelId = Shader.PropertyToID("_Bevel");
        private static readonly int SpecularColorId = Shader.PropertyToID("_SpecularColor");
        private static readonly int SpecularPowerId = Shader.PropertyToID("_SpecularPower");
        private static readonly int DiffuseId = Shader.PropertyToID("_Diffuse");
        private static readonly int AmbientId = Shader.PropertyToID("_Ambient");
        private static readonly int LightAngleId = Shader.PropertyToID("_LightAngle");
        private static readonly int LightDirId = Shader.PropertyToID("_LightDir");

        private static Shader _distanceFieldShader;

        private TextMeshPro[] _layers;
        private Transform _centerAnchor;
        private Vector3 _centerLocal;
        private bool _pinBottomCenter;

        public TextMeshPro Face { get; private set; }

        public static SummitEnamelText Create(
            Transform parent,
            TMP_FontAsset font,
            string text,
            Vector3 localPosition,
            float size,
            int sortingOrder,
            SummitEnamelTone tone = SummitEnamelTone.Cream,
            float characterSpacing = float.NaN)
        {
            var root = new GameObject(string.IsNullOrEmpty(text) ? "Enamel Text" : "Enamel Text " + text);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var enamel = root.AddComponent<SummitEnamelText>();
            enamel.Build(font, text, size, sortingOrder, tone, characterSpacing);
            return enamel;
        }

        public void SetText(string value)
        {
            if (_layers == null)
            {
                return;
            }

            var next = value ?? "";
            for (var i = 0; i < _layers.Length; i++)
            {
                if (_layers[i] != null)
                {
                    _layers[i].text = next;
                    _layers[i].ForceMeshUpdate();
                }
            }

            Recenter();
        }

        public void SetFontStyle(FontStyles style)
        {
            if (_layers == null)
            {
                return;
            }

            for (var i = 0; i < _layers.Length; i++)
            {
                if (_layers[i] != null)
                {
                    _layers[i].fontStyle = style;
                    _layers[i].ForceMeshUpdate();
                }
            }

            Recenter();
        }

        public static void SetWorldYClip(float yMin, float yMax)
        {
            Shader.SetGlobalVector(WorldClipYId, new Vector4(yMin, yMax, 0f, 0f));
        }

        public void EnableWorldYClip()
        {
            if (_layers == null)
            {
                return;
            }

            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer == null)
                {
                    continue;
                }

                var material = layer.fontMaterial;
                if (material != null)
                {
                    material.EnableKeyword(WorldClipYKeyword);
                }
            }
        }

        public void SetDropShadowEnabled(bool enabled)
        {
            SetNamedLayerActive("Extrusion", enabled);
            SetNamedLayerActive("Sheen", enabled);
            Recenter();
        }

        public void SetUnderlayEnabled(bool enabled)
        {
            if (_layers == null)
            {
                return;
            }

            ShaderUtilities.GetShaderPropertyIDs();
            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer == null)
                {
                    continue;
                }

                var material = layer.fontMaterial;
                if (material == null || !material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    continue;
                }

                if (enabled)
                {
                    material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                    material.EnableKeyword("UNDERLAY_ON");
                    continue;
                }

                material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                material.DisableKeyword("UNDERLAY_ON");
                material.SetColor(ShaderUtilities.ID_UnderlayColor, Color.clear);
            }
        }

        public void ApplyLayout(
            Vector2 sizeDelta,
            TextWrappingModes wrapping,
            TextOverflowModes overflow,
            TextAlignmentOptions alignment)
        {
            if (_layers == null)
            {
                return;
            }

            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer == null)
                {
                    continue;
                }

                layer.textWrappingMode = wrapping;
                layer.overflowMode = overflow;
                layer.alignment = alignment;
                layer.rectTransform.sizeDelta = sizeDelta;
                layer.ForceMeshUpdate();
            }

            Recenter();
        }

        private void SetNamedLayerActive(string layerName, bool enabled)
        {
            if (_layers == null)
            {
                return;
            }

            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer != null && layer.gameObject.name == layerName)
                {
                    layer.gameObject.SetActive(enabled);
                    return;
                }
            }
        }

        public void PinVisualCenterTo(Transform anchor, Vector3 localPosition)
        {
            _centerAnchor = anchor;
            _centerLocal = localPosition;
            _pinBottomCenter = false;
            Recenter();
        }

        public void PinVisualBottomCenterTo(Transform anchor, Vector3 localPosition)
        {
            _centerAnchor = anchor;
            _centerLocal = localPosition;
            _pinBottomCenter = true;
            Recenter();
        }

        public void FitAutoSize(Vector2 sizeDelta, float fontSizeMin, float fontSizeMax)
        {
            if (Face == null || _layers == null)
            {
                return;
            }

            Face.rectTransform.sizeDelta = sizeDelta;
            Face.enableAutoSizing = true;
            Face.fontSizeMin = fontSizeMin;
            Face.fontSizeMax = fontSizeMax;
            Face.ForceMeshUpdate();
            var fitted = Face.fontSize;
            Face.enableAutoSizing = false;
            Face.fontSize = fitted;

            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer == null)
                {
                    continue;
                }

                layer.rectTransform.sizeDelta = sizeDelta;
                layer.enableAutoSizing = false;
                layer.fontSize = fitted;
                layer.ForceMeshUpdate();
            }

            Recenter();
        }

        public void FitSingleLine(Vector2 sizeDelta, float fontSizeMin, float fontSizeMax)
        {
            ApplyLayout(sizeDelta, TextWrappingModes.NoWrap, TextOverflowModes.Overflow, TextAlignmentOptions.Center);
            FitAutoSize(sizeDelta, fontSizeMin, fontSizeMax);
        }

        public void Recenter()
        {
            if (_centerAnchor == null)
            {
                return;
            }

            var target = _centerAnchor.TransformPoint(_centerLocal);
            if (!TryGetVisualBounds(out var min, out var max))
            {
                transform.position = new Vector3(target.x, target.y, transform.position.z);
                return;
            }

            var visualX = (min.x + max.x) * 0.5f;
            var visualY = _pinBottomCenter ? min.y : (min.y + max.y) * 0.5f;
            transform.position += new Vector3(target.x - visualX, target.y - visualY, 0f);
        }

        private bool TryGetVisualCenter(out Vector3 worldCenter)
        {
            if (!TryGetVisualBounds(out var min, out var max))
            {
                worldCenter = transform.position;
                return false;
            }

            worldCenter = (min + max) * 0.5f;
            return true;
        }

        private bool TryGetVisualBounds(out Vector3 min, out Vector3 max)
        {
            min = transform.position;
            max = transform.position;
            if (_layers == null)
            {
                return false;
            }

            var has = false;
            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                if (layer == null)
                {
                    continue;
                }

                layer.ForceMeshUpdate();
                var local = layer.textBounds;
                if (local.size.sqrMagnitude < 1e-8f)
                {
                    continue;
                }

                var a = layer.transform.TransformPoint(local.min);
                var b = layer.transform.TransformPoint(local.max);
                var layerMin = Vector3.Min(a, b);
                var layerMax = Vector3.Max(a, b);
                if (!has)
                {
                    min = layerMin;
                    max = layerMax;
                    has = true;
                }
                else
                {
                    min = Vector3.Min(min, layerMin);
                    max = Vector3.Max(max, layerMax);
                }
            }

            return has;
        }

        public static void ApplySingleLayerFinish(TextMeshPro mesh, SummitEnamelTone tone)
        {
            if (mesh == null)
            {
                return;
            }

            ShaderUtilities.GetShaderPropertyIDs();
            var recipe = ToneRecipe.For(tone);
            ApplyLayerMaterial(mesh, Color.white, recipe, LayerKind.Face, singleLayer: true, mesh.font);
            mesh.ForceMeshUpdate();
        }

        public static Shader DistanceFieldShader()
        {
            if (_distanceFieldShader != null)
            {
                return _distanceFieldShader;
            }

            var template = Resources.Load<Material>(EnamelShaderResource);
            if (template != null && template.shader != null)
            {
                _distanceFieldShader = template.shader;
            }

            if (_distanceFieldShader == null)
            {
                _distanceFieldShader = Shader.Find(EnamelShaderName);
            }

            return _distanceFieldShader;
        }

        public static void UpgradeToDistanceField(Material material, TMP_FontAsset font = null)
        {
            if (material == null)
            {
                return;
            }

            ShaderUtilities.GetShaderPropertyIDs();
            var shader = DistanceFieldShader();
            Texture atlas = font != null ? font.atlasTexture : null;
            if (atlas == null && font != null && font.atlasTextures != null && font.atlasTextures.Length > 0)
            {
                atlas = font.atlasTextures[0];
            }

            if (atlas == null && material.HasProperty(ShaderUtilities.ID_MainTex))
            {
                atlas = material.GetTexture(ShaderUtilities.ID_MainTex);
            }

            var width = font != null && font.atlasWidth > 0
                ? font.atlasWidth
                : GetFloatOr(material, ShaderUtilities.ID_TextureWidth, 2048f);
            var height = font != null && font.atlasHeight > 0
                ? font.atlasHeight
                : GetFloatOr(material, ShaderUtilities.ID_TextureHeight, 2048f);
            var gradient = font != null
                ? font.atlasPadding + 1f
                : GetFloatOr(material, ShaderUtilities.ID_GradientScale, 13f);
            var weightNormal = GetFloatOr(material, ShaderUtilities.ID_WeightNormal, 0f);
            var weightBold = GetFloatOr(material, ShaderUtilities.ID_WeightBold, 0.5f);

            if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }

            if (atlas != null)
            {
                material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            }

            SetFloatIfPresent(material, ShaderUtilities.ID_TextureWidth, width);
            SetFloatIfPresent(material, ShaderUtilities.ID_TextureHeight, height);
            SetFloatIfPresent(material, ShaderUtilities.ID_GradientScale, gradient);
            SetFloatIfPresent(material, ShaderUtilities.ID_WeightNormal, weightNormal);
            SetFloatIfPresent(material, ShaderUtilities.ID_WeightBold, weightBold);
        }

        private void Build(
            TMP_FontAsset font,
            string text,
            float size,
            int sortingOrder,
            SummitEnamelTone tone,
            float characterSpacing)
        {
            ShaderUtilities.GetShaderPropertyIDs();
            var recipe = ToneRecipe.For(tone);
            var spacing = float.IsNaN(characterSpacing) ? recipe.CharacterSpacing : characterSpacing;
            var face = CreateFaceLayer(font, text, size, spacing, recipe, sortingOrder + 2);
            _layers = new[] { face };
            Face = face;
        }

        private TextMeshPro CreateFaceLayer(
            TMP_FontAsset font,
            string text,
            float size,
            float characterSpacing,
            ToneRecipe recipe,
            int sortingOrder)
        {
            var mesh = ConfigureMesh(gameObject, font, text, size, characterSpacing, Color.white);
            var rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.sizeDelta = new Vector2(4f, 1f);
            }

            mesh.enableVertexGradient = true;
            mesh.colorGradient = recipe.FaceGradient;
            ApplyLayerMaterial(mesh, Color.white, recipe, LayerKind.Face, singleLayer: false, font);
            mesh.ForceMeshUpdate();
            GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return mesh;
        }

        private static TextMeshPro ConfigureMesh(
            GameObject obj,
            TMP_FontAsset font,
            string text,
            float size,
            float characterSpacing,
            Color color)
        {
            var mesh = obj.GetComponent<TextMeshPro>();
            if (mesh == null)
            {
                mesh = obj.AddComponent<TextMeshPro>();
            }

            mesh.text = text ?? "";
            mesh.font = font;
            mesh.alignment = TextAlignmentOptions.Center;
            mesh.horizontalAlignment = HorizontalAlignmentOptions.Center;
            mesh.verticalAlignment = VerticalAlignmentOptions.Middle;
            mesh.fontStyle = FontStyles.Normal;
            mesh.textWrappingMode = TextWrappingModes.NoWrap;
            mesh.overflowMode = TextOverflowModes.Overflow;
            mesh.richText = false;
            mesh.characterSpacing = characterSpacing;
            mesh.fontSize = size * 10f;
            mesh.color = color;
            mesh.extraPadding = true;
            mesh.enableVertexGradient = false;
            return mesh;
        }

        private static void ApplyLayerMaterial(
            TextMeshPro mesh,
            Color faceColor,
            ToneRecipe recipe,
            LayerKind kind,
            bool singleLayer,
            TMP_FontAsset font)
        {
            var source = font != null && font.material != null ? font.material : mesh.fontSharedMaterial;
            if (source == null)
            {
                return;
            }

            var material = new Material(source);
            material.name = mesh.name + " Enamel " + recipe.Tone + " " + kind;
            UpgradeToDistanceField(material, font);
            SetFloatIfPresent(material, ShaderUtilities.ID_ScaleRatio_A, 1f);
            SetFloatIfPresent(material, ShaderUtilities.ID_ScaleRatio_C, 1f);
            SetFloatIfPresent(material, ShaderUtilities.ID_WeightNormal, SolivereType.EnamelWeight);

            material.SetColor(ShaderUtilities.ID_FaceColor, faceColor);
            SetFloatIfPresent(material, ShaderUtilities.ID_FaceDilate, recipe.FaceDilate);

            var outlineWidth = recipe.OutlineWidth;
            if (material.HasProperty(ShaderUtilities.ID_OutlineColor))
            {
                material.SetColor(ShaderUtilities.ID_OutlineColor, recipe.Rim);
            }

            if (material.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            }

            if (material.HasProperty(ShaderUtilities.ID_OutlineSoftness))
            {
                material.SetFloat(ShaderUtilities.ID_OutlineSoftness, recipe.OutlineSoftness);
            }

            if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                if (recipe.DropShadow)
                {
                    material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                    material.EnableKeyword("UNDERLAY_ON");
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, recipe.Extrusion);
                    SetFloatIfPresent(material, ShaderUtilities.ID_UnderlayOffsetX, SolivereType.EnamelShadowOffsetX);
                    SetFloatIfPresent(material, ShaderUtilities.ID_UnderlayOffsetY, SolivereType.EnamelShadowOffsetY);
                    SetFloatIfPresent(material, ShaderUtilities.ID_UnderlayDilate, SolivereType.EnamelShadowDilate);
                    SetFloatIfPresent(material, ShaderUtilities.ID_UnderlaySoftness, SolivereType.EnamelShadowSoftness);
                }
                else
                {
                    material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                    material.DisableKeyword("UNDERLAY_ON");
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, Color.clear);
                }
            }

            if (material.HasProperty(ShaderUtilities.ID_GlowColor))
            {
                material.DisableKeyword(ShaderUtilities.Keyword_Glow);
            }

            if (kind == LayerKind.Face || kind == LayerKind.Rim)
            {
                ApplyEnamelLighting(material, recipe);
            }
            else
            {
                material.DisableKeyword(ShaderUtilities.Keyword_Bevel);
                material.DisableKeyword("BEVEL_ON");
            }

            if (material.HasProperty(ShaderUtilities.ID_Sharpness))
            {
                material.SetFloat(ShaderUtilities.ID_Sharpness, 1f);
            }

            if (material.HasProperty(ShaderUtilities.ID_PerspectiveFilter))
            {
                material.SetFloat(ShaderUtilities.ID_PerspectiveFilter, 0f);
            }

            mesh.fontSharedMaterial = material;
            if (kind == LayerKind.Face)
            {
                mesh.enableVertexGradient = true;
                mesh.color = Color.white;
                mesh.colorGradient = recipe.FaceGradient;
            }
        }

        private static void ApplyEnamelLighting(Material material, ToneRecipe recipe)
        {
            var light = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            var lightDir = new Vector4(Mathf.Cos(light), Mathf.Sin(light), 0.85f, 0f);
            SetFloatIfPresent(material, BevelId, recipe.FaceBevel);
            SetFloatIfPresent(material, LightAngleId, light);
            if (material.HasProperty(LightDirId))
            {
                material.SetVector(LightDirId, lightDir);
            }

            SetColorIfPresent(material, SpecularColorId, recipe.Specular);
            SetFloatIfPresent(material, SpecularPowerId, 3.2f);
            SetFloatIfPresent(material, DiffuseId, 0.55f);
            SetFloatIfPresent(material, AmbientId, 0.48f);
        }

        private static float GetFloatOr(Material material, int id, float fallback)
        {
            return material.HasProperty(id) ? material.GetFloat(id) : fallback;
        }

        private static void SetFloatIfPresent(Material material, int id, float value)
        {
            if (material.HasProperty(id))
            {
                material.SetFloat(id, value);
            }
        }

        private static void SetColorIfPresent(Material material, int id, Color value)
        {
            if (material.HasProperty(id))
            {
                material.SetColor(id, value);
            }
        }

        private enum LayerKind
        {
            Extrusion,
            Rim,
            Face,
            Sheen
        }

        private readonly struct ToneRecipe
        {
            public readonly SolivereType.Recipe Source;

            public SummitEnamelTone Tone
            {
                get { return Source.Tone; }
            }

            public Color Extrusion
            {
                get { return Source.Shadow; }
            }

            public Color Rim
            {
                get { return Source.Outline; }
            }

            public Color InnerLip
            {
                get { return Source.FaceOutline; }
            }

            public Color Face
            {
                get { return Source.FaceTop; }
            }

            public Color Sheen
            {
                get { return Source.Sheen; }
            }

            public Color Specular
            {
                get { return Source.Specular; }
            }

            public VertexGradient FaceGradient
            {
                get { return Source.FaceGradient; }
            }

            public float FaceBevel
            {
                get { return Source.FaceBevel; }
            }

            public float CharacterSpacing
            {
                get { return Source.CharacterSpacing; }
            }

            public float FaceDilate
            {
                get { return Source.FaceDilate; }
            }

            public float OutlineWidth
            {
                get { return Source.OutlineWidth; }
            }

            public float OutlineSoftness
            {
                get { return Source.OutlineSoftness; }
            }

            public bool DropShadow
            {
                get { return Source.DropShadow; }
            }

            public bool SheenLayer
            {
                get { return Source.SheenLayer; }
            }

            private ToneRecipe(SolivereType.Recipe source)
            {
                Source = source;
            }

            public static ToneRecipe For(SummitEnamelTone tone)
            {
                return new ToneRecipe(SolivereType.For(tone));
            }
        }
    }
}
