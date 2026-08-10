using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class PrototypeVectorSpadeTileVisual : MonoBehaviour
    {
        private Renderer[] _renderers;
        private int[] _sortingOffsets;
        private Color[] _baseColors;
        private Color[] _lightingColors;
        private MaterialPropertyBlock _propertyBlock;
        private const int TileCornerSegments = 32;
        private const string TileBodyResourcePath = "SolitaireSummit/tile_body/summit_ivory_tile_base";
        private static Sprite _tileBodySprite;
        private int _lastSortingOrder = int.MinValue;
        private Color _lastTint = new Color(float.NaN, float.NaN, float.NaN, float.NaN);
        private bool _lastBlocked;
        private bool _lastSelected;
        private bool _lastDragging;
        private bool _lastMatchTarget;
        private bool _lightingStateDirty = true;

        public void Build(Sprite symbolSprite, Texture2D normalMap, string shapeType, TileState state, float tileWidth, float tileHeight)
        {
            Clear();
            var tileBodySprite = TileBodySprite();
            if (tileBodySprite != null)
            {
                CreateSpriteLayer("Premium Tile Body", tileBodySprite, Color.white, Vector3.zero, tileWidth, tileHeight, 0, SpriteMaterial());
            }
            else
            {
                CreateRoundedLayer("Vector Domino Soft Shadow", tileWidth * 0.982f, tileHeight * 0.990f, 0.082f, new Color32(0, 14, 28, 86), new Vector3(0.030f, -0.058f, 0f), 0);
                CreateRoundedLayerGradient("Vector Domino Thick Side", tileWidth * 0.998f, tileHeight * 1.006f, 0.086f, new Color32(215, 203, 173, 255), new Color32(124, 113, 88, 255), new Vector3(0.018f, -0.038f, 0f), 1);
                CreateRoundedLayerGradient("Vector Domino Clean Face", tileWidth * 0.948f, tileHeight * 0.950f, 0.076f, new Color32(255, 255, 245, 255), new Color32(230, 224, 204, 255), new Vector3(-0.012f, 0.024f, 0f), 2);
                CreateRoundedLayerGradient("Vector Domino Soft Highlight", tileWidth * 0.760f, tileHeight * 0.170f, 0.048f, new Color32(255, 255, 255, 94), new Color32(255, 255, 255, 0), new Vector3(-0.050f, tileHeight * 0.330f, 0f), 3);
            }

            if (symbolSprite != null && symbolSprite.bounds.size.x > 0f)
            {
                var layout = SymbolLayoutFor(shapeType, state);
                var targetWidth = tileWidth * layout.WidthFill;
                var targetHeight = tileHeight * layout.HeightFill;
                var scale = Mathf.Min(targetWidth / symbolSprite.bounds.size.x, targetHeight / symbolSprite.bounds.size.y) * layout.Scale;
                var offset = new Vector3(tileWidth * layout.OffsetX, tileHeight * layout.OffsetY, -0.01f);
                CreateSymbolLayer("Vector Symbol Main", symbolSprite, Color.white, offset, scale, 5, SpriteMaterial());
            }

            CacheSortingOffsets();
            SetTint(Color.white);
            SetLightingState(blocked: false, selected: false, dragging: false, matchTarget: false);
        }

        public void SetSortingOrder(int baseOrder)
        {
            if (_lastSortingOrder == baseOrder)
            {
                return;
            }

            if (_renderers == null || _sortingOffsets == null)
            {
                CacheSortingOffsets();
            }

            for (var i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].sortingOrder = baseOrder + _sortingOffsets[i];
            }

            _lastSortingOrder = baseOrder;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetTint(Color color)
        {
            if (_lastTint == color)
            {
                return;
            }

            if (_renderers == null || _baseColors == null || _lightingColors == null)
            {
                CacheSortingOffsets();
            }

            _propertyBlock ??= new MaterialPropertyBlock();
            for (var i = 0; i < _renderers.Length; i++)
            {
                var renderer = _renderers[i];
                renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor("_Color", MultiplyColor(MultiplyColor(_baseColors[i], color), _lightingColors[i]));
                renderer.SetPropertyBlock(_propertyBlock);
            }

            _lastTint = color;
        }

        public void SetLightingState(bool blocked, bool selected, bool dragging, bool matchTarget)
        {
            if (!_lightingStateDirty &&
                _lightingColors != null &&
                _lastBlocked == blocked &&
                _lastSelected == selected &&
                _lastDragging == dragging &&
                _lastMatchTarget == matchTarget)
            {
                return;
            }

            if (_renderers == null || _lightingColors == null)
            {
                CacheSortingOffsets();
            }

            var global = blocked
                ? new Color(0.72f, 0.74f, 0.78f, 1f)
                : selected || dragging || matchTarget
                    ? new Color(1.12f, 1.10f, 1.02f, 1f)
                    : Color.white;

            for (var i = 0; i < _renderers.Length; i++)
            {
                var name = _renderers[i].gameObject.name;
                var light = global;
                if (blocked)
                {
                    if (name.Contains("Highlight"))
                    {
                        light = new Color(0.70f, 0.72f, 0.78f, 0.34f);
                    }
                    else if (name.Contains("Symbol"))
                    {
                        light = new Color(0.76f, 0.78f, 0.82f, 1f);
                    }
                    else if (name.Contains("Face"))
                    {
                        light = new Color(0.68f, 0.70f, 0.75f, 1f);
                    }
                    else if (name.Contains("Side"))
                    {
                        light = new Color(0.60f, 0.62f, 0.68f, 1f);
                    }
                }
                else if (selected || dragging || matchTarget)
                {
                    if (name.Contains("Highlight"))
                    {
                        light = dragging ? new Color(1.48f, 1.42f, 1.18f, 1f) : new Color(1.30f, 1.24f, 1.10f, 1f);
                    }
                    else if (name.Contains("Side"))
                    {
                        light = new Color(1.10f, 1.08f, 0.98f, 1f);
                    }
                    else if (name.Contains("Face"))
                    {
                        light = new Color(1.08f, 1.07f, 1.02f, 1f);
                    }
                }
                else if (name.Contains("Highlight"))
                {
                    light = new Color(1.08f, 1.07f, 1.00f, 0.92f);
                }

                _lightingColors[i] = light;
            }

            var previousTint = float.IsNaN(_lastTint.a) ? Color.white : _lastTint;
            _lastBlocked = blocked;
            _lastSelected = selected;
            _lastDragging = dragging;
            _lastMatchTarget = matchTarget;
            _lightingStateDirty = false;
            _lastTint = new Color(float.NaN, float.NaN, float.NaN, float.NaN);
            SetTint(previousTint);
        }

        private void Clear()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _renderers = null;
            _sortingOffsets = null;
            _baseColors = null;
            _lightingColors = null;
            _lastSortingOrder = int.MinValue;
            _lastTint = new Color(float.NaN, float.NaN, float.NaN, float.NaN);
            _lastBlocked = false;
            _lastSelected = false;
            _lastDragging = false;
            _lastMatchTarget = false;
            _lightingStateDirty = true;
        }

        private void CacheSortingOffsets()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _sortingOffsets = new int[_renderers.Length];
            _baseColors = new Color[_renderers.Length];
            _lightingColors = new Color[_renderers.Length];
            for (var i = 0; i < _renderers.Length; i++)
            {
                _sortingOffsets[i] = _renderers[i].sortingOrder;
                _baseColors[i] = _renderers[i] is SpriteRenderer spriteRenderer
                    ? spriteRenderer.color
                    : _renderers[i].sharedMaterial.color;
                _lightingColors[i] = Color.white;
            }

            _lightingStateDirty = true;
        }

        private void CreateRoundedLayer(string name, float width, float height, float radius, Color color, Vector3 offset, int sortingOrder)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            layer.transform.localPosition = offset;
            var filter = layer.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateRoundedRectMesh(width, height, radius, TileCornerSegments);
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(color);
            renderer.sortingOrder = sortingOrder;
        }

        private void CreateRoundedLayerGradient(string name, float width, float height, float radius, Color topColor, Color bottomColor, Vector3 offset, int sortingOrder)
        {
            CreateRoundedLayerGradient(name, width, height, radius, topColor, bottomColor, offset, sortingOrder, 0f);
        }

        private void CreateRoundedLayerGradient(string name, float width, float height, float radius, Color topColor, Color bottomColor, Vector3 offset, int sortingOrder, float rotationZ)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            layer.transform.localPosition = offset;
            layer.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            var filter = layer.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateRoundedRectMesh(width, height, radius, TileCornerSegments, topColor, bottomColor);
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(Color.white);
            renderer.sortingOrder = sortingOrder;
        }

        private void CreateSymbolLayer(string name, Sprite sprite, Color color, Vector3 offset, float scale, int sortingOrder, Material material)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            layer.transform.localPosition = offset;
            layer.transform.localScale = Vector3.one * scale;
            var renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
        }

        private void CreateSpriteLayer(string name, Sprite sprite, Color color, Vector3 offset, float width, float height, int sortingOrder, Material material)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            layer.transform.localPosition = offset;
            var renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            layer.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        }

        private void CreateRoundedStroke(string name, float width, float height, float radius, float strokeWidth, Color color, int sortingOrder)
        {
            var stroke = new GameObject(name);
            stroke.transform.SetParent(transform, false);
            var line = stroke.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.numCapVertices = 6;
            line.numCornerVertices = 8;
            line.widthMultiplier = strokeWidth;
            line.sharedMaterial = MaterialFor(color);
            line.sortingOrder = sortingOrder;

            var points = RoundedRectPoints(width, height, radius, 10);
            line.positionCount = points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                line.SetPosition(i, points[i]);
            }
        }

        private static Material MaterialFor(Color color)
        {
            var material = new Material(SpriteShader());
            material.color = color;
            return material;
        }

        private static Shader SpriteShader()
        {
            return Shader.Find("Sprites/Default");
        }

        private static Material SpriteMaterial()
        {
            return new Material(SpriteShader())
            {
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static Material ShapeBevelMaterial(Texture2D normalMap)
        {
            var shader = Shader.Find("SolitaireSummit/Shape Bevel");
            var material = shader == null
                ? new Material(Shader.Find("Sprites/Default"))
                : new Material(shader)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };

            if (shader != null)
            {
                material.SetFloat("_BevelStrength", 0.98f);
                material.SetFloat("_GlossStrength", 0.94f);
                material.SetFloat("_EdgeDarkness", 0.82f);
                material.SetFloat("_SurfaceStrength", 0.94f);
                material.SetFloat("_SpecularStrength", 0.96f);
                material.SetFloat("_SampleScale", 4.65f);
                material.SetVector("_LightDirection", new Vector4(-0.82f, 0.92f, 0f, 0f));
                if (normalMap != null)
                {
                    material.SetTexture("_NormalMap", normalMap);
                }
            }

            return material;
        }

        private static Sprite TileBodySprite()
        {
            if (_tileBodySprite != null)
            {
                return _tileBodySprite;
            }

            var texture = Resources.Load<Texture2D>(TileBodyResourcePath);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            _tileBodySprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                256f,
                0,
                SpriteMeshType.FullRect);
            return _tileBodySprite;
        }

        private static Color MultiplyColor(Color baseColor, Color tint)
        {
            return new Color(
                baseColor.r * tint.r,
                baseColor.g * tint.g,
                baseColor.b * tint.b,
                baseColor.a * tint.a);
        }

        private static SymbolLayout SymbolLayoutFor(string shapeType, TileState state)
        {
            return new SymbolLayout(1.00f, 0.000f, 0.000f, 0.900f, 0.820f);
        }

        private readonly struct SymbolLayout
        {
            public SymbolLayout(float scale, float offsetX, float offsetY)
            {
                Scale = scale;
                OffsetX = offsetX;
                OffsetY = offsetY;
                WidthFill = 1.08f;
                HeightFill = 0.82f;
            }

            public SymbolLayout(float scale, float offsetX, float offsetY, float widthFill, float heightFill)
            {
                Scale = scale;
                OffsetX = offsetX;
                OffsetY = offsetY;
                WidthFill = widthFill;
                HeightFill = heightFill;
            }

            public float Scale { get; }
            public float OffsetX { get; }
            public float OffsetY { get; }
            public float WidthFill { get; }
            public float HeightFill { get; }

            public SymbolLayout WithOffset(float offsetX, float offsetY)
            {
                return new SymbolLayout(Scale, offsetX, offsetY, WidthFill, HeightFill);
            }
        }

        private static Mesh CreateRoundedRectMesh(float width, float height, float radius, int segmentsPerCorner)
        {
            return CreateRoundedRectMesh(width, height, radius, segmentsPerCorner, Color.white, Color.white);
        }

        private static Mesh CreateRoundedRectMesh(float width, float height, float radius, int segmentsPerCorner, Color topColor, Color bottomColor)
        {
            var points = RoundedRectPoints(width, height, radius, segmentsPerCorner);
            var vertices = new Vector3[points.Length + 1];
            var colors = new Color[vertices.Length];
            var triangles = new int[points.Length * 3];
            vertices[0] = Vector3.zero;
            colors[0] = Color.Lerp(bottomColor, topColor, 0.5f);
            for (var i = 0; i < points.Length; i++)
            {
                vertices[i + 1] = points[i];
                var vertical = Mathf.InverseLerp(-height * 0.5f, height * 0.5f, points[i].y);
                var horizontalLight = Mathf.InverseLerp(width * 0.5f, -width * 0.5f, points[i].x) * 0.08f;
                colors[i + 1] = Color.Lerp(bottomColor, topColor, Mathf.Clamp01(vertical + horizontalLight));
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i == points.Length - 1 ? 1 : i + 2;
            }

            var mesh = new Mesh
            {
                name = "Runtime Rounded Rectangle",
                vertices = vertices,
                colors = colors,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Vector3[] RoundedRectPoints(float width, float height, float radius, int segmentsPerCorner)
        {
            var halfWidth = width * 0.5f;
            var halfHeight = height * 0.5f;
            var points = new Vector3[segmentsPerCorner * 4 + 4];
            var index = 0;
            AppendCorner(points, ref index, halfWidth - radius, halfHeight - radius, radius, 0f, 90f, segmentsPerCorner);
            AppendCorner(points, ref index, -halfWidth + radius, halfHeight - radius, radius, 90f, 180f, segmentsPerCorner);
            AppendCorner(points, ref index, -halfWidth + radius, -halfHeight + radius, radius, 180f, 270f, segmentsPerCorner);
            AppendCorner(points, ref index, halfWidth - radius, -halfHeight + radius, radius, 270f, 360f, segmentsPerCorner);
            return points;
        }

        private static void AppendCorner(Vector3[] points, ref int index, float centerX, float centerY, float radius, float startDegrees, float endDegrees, int segments)
        {
            for (var i = 0; i <= segments; i++)
            {
                var t = i / (float)segments;
                var angle = Mathf.Lerp(startDegrees, endDegrees, t) * Mathf.Deg2Rad;
                points[index++] = new Vector3(centerX + Mathf.Cos(angle) * radius, centerY + Mathf.Sin(angle) * radius, 0f);
            }
        }
    }
}
