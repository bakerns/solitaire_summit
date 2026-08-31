using System.IO;
using SolitaireSummit.Core;
using SolitaireSummit.UnityView.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SolitaireSummit.Editor
{
    public static class StoreCoinPileBaker
    {
        public const int TextureSize = 1024;
        public const string FaceResource = "Solivere/ui/kit/table-v2/coin";
        public const string OutputFolder = "Assets/Resources/Solivere/ui/store";
        private const int Segments = 48;
        private const float LayoutUnit = 0.0039f;
        private const float Thickness = 0.40f;
        private const float SharedOrthoSize = 1.92f;

        private struct SettledCoin
        {
            public Vector3 Position;
            public float Radius;
            public float HalfHeight;
        }

        [MenuItem("Solivere/Bake Store Coin Piles")]
        public static void BakeFromMenu()
        {
            var count = BakeAll();
            EditorUtility.DisplayDialog(
                "Store coin piles",
                "Wrote " + count + " piles to " + OutputFolder + ".",
                "OK");
        }

        public static void BakeFromCommandLine()
        {
            var count = BakeAll();
            Debug.Log("StoreCoinPileBaker wrote " + count + " piles.");
        }

        public static int BakeAll()
        {
            var face = Resources.Load<Texture2D>(FaceResource);
            if (face == null)
            {
                throw new FileNotFoundException("Missing HUD coin at " + FaceResource);
            }

            Directory.CreateDirectory(OutputToAbsolute(OutputFolder));
            var count = 0;
            for (var i = 0; i < CoinPileLayouts.StackOrder.Length; i++)
            {
                var id = CoinPileLayouts.StackOrder[i];
                var png = RenderPile(id, face);
                var assetPath = OutputFolder + "/" + id + ".png";
                File.WriteAllBytes(OutputToAbsolute(assetPath), png.EncodeToPNG());
                Object.DestroyImmediate(png);
                count++;
            }

            AssetDatabase.Refresh();
            return count;
        }

        public static Texture2D RenderPile(string stackId, Texture2D face)
        {
            var coins = CoinPileLayouts.Coins(stackId);
            if (coins.Length == 0)
            {
                throw new System.ArgumentException("Unknown pile " + stackId);
            }

            var root = new GameObject("CoinPileBake");
            root.hideFlags = HideFlags.HideAndDontSave;
            var previousAmbient = RenderSettings.ambientMode;
            var previousAmbientColor = RenderSettings.ambientLight;
            Texture2D result = null;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SolivereTheme.GoldDeep * 0.18f;

                var mesh = BuildCoinMesh();
                var shadowMesh = BuildShadowMesh();
                var faceMat = CreateFaceMaterial(face);
                var rimMat = CreateRimMaterial(face);
                var shadowMat = CreateShadowMaterial();
                PlaceCoins(root.transform, mesh, faceMat, rimMat, coins);
                PlaceShadow(root.transform, shadowMesh, shadowMat);
                var light = CreateLight(root.transform);
                var camera = CreateCamera(root.transform);

                var rt = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
                {
                    antiAliasing = 4,
                    hideFlags = HideFlags.HideAndDontSave
                };
                camera.targetTexture = rt;
                camera.Render();

                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                result = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0, 0, TextureSize, TextureSize), 0, 0);
                result.Apply();
                RenderTexture.active = previous;

                camera.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(shadowMesh);
                Object.DestroyImmediate(faceMat);
                Object.DestroyImmediate(rimMat);
                Object.DestroyImmediate(shadowMat);
                Object.DestroyImmediate(light.gameObject);
                Object.DestroyImmediate(camera.gameObject);
            }
            finally
            {
                RenderSettings.ambientMode = previousAmbient;
                RenderSettings.ambientLight = previousAmbientColor;
                Object.DestroyImmediate(root);
            }

            return result;
        }

        private static void PlaceCoins(
            Transform root,
            Mesh mesh,
            Material faceMat,
            Material rimMat,
            CoinPileCoin[] coins)
        {
            var order = new int[coins.Length];
            for (var i = 0; i < coins.Length; i++)
            {
                order[i] = i;
            }

            System.Array.Sort(order, (a, b) =>
            {
                var da = OffsetFromCenter(coins[a]);
                var db = OffsetFromCenter(coins[b]);
                return db.CompareTo(da);
            });

            var settled = new SettledCoin[coins.Length];
            var placedOrder = new int[coins.Length];
            var placedCount = 0;

            for (var step = 0; step < order.Length; step++)
            {
                var i = order[step];
                var coin = coins[i];
                var diameter = coin.Rx * 2f * LayoutUnit;
                var radius = diameter * 0.5f;
                var halfHeight = diameter * Thickness * 0.5f;
                var x = (coin.Cx - CoinPileLayouts.Canvas * 0.5f) * LayoutUnit;
                var z = (coin.Cy - 655f) * LayoutUnit * 0.78f;
                var y = halfHeight;
                for (var p = 0; p < placedCount; p++)
                {
                    var other = settled[placedOrder[p]];
                    var dx = x - other.Position.x;
                    var dz = z - other.Position.z;
                    var dist = Mathf.Sqrt(dx * dx + dz * dz);
                    var minSep = (radius + other.Radius) * 0.9f;
                    if (dist < minSep)
                    {
                        var overlap = 1f - dist / minSep;
                        var rest = other.Position.y + other.HalfHeight + halfHeight * (0.36f + overlap * 0.24f);
                        if (rest > y)
                        {
                            y = rest;
                        }
                    }
                }

                settled[i] = new SettledCoin
                {
                    Position = new Vector3(x, y, z),
                    Radius = radius,
                    HalfHeight = halfHeight
                };
                placedOrder[placedCount++] = i;
            }

            for (var i = 0; i < coins.Length; i++)
            {
                var coin = coins[i];
                var go = new GameObject("Coin " + i);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.transform.SetParent(root, false);
                var diameter = coin.Rx * 2f * LayoutUnit;
                go.transform.localScale = new Vector3(diameter, diameter * Thickness, diameter);
                go.transform.position = settled[i].Position;
                go.transform.rotation = PoseFor(coin, i);

                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { faceMat, rimMat };
            }
        }

        private static Quaternion PoseFor(CoinPileCoin coin, int index)
        {
            var h1 = Hash01(index * 17 + (int)coin.Cx);
            var h2 = Hash01(index * 31 + (int)coin.Cy);
            var h3 = Hash01(index * 47 + (int)coin.Rx);
            float tilt;
            float yaw;
            float roll;
            switch (coin.Role)
            {
                case CoinPileRole.Face:
                    tilt = 11f + h1 * 15f;
                    yaw = (h2 - 0.5f) * 38f;
                    roll = (h3 - 0.5f) * 12f;
                    break;
                case CoinPileRole.Rim:
                    tilt = 48f + h1 * 14f;
                    yaw = (h2 - 0.5f) * 52f;
                    roll = (coin.Cx < 512f ? 1f : -1f) * (15f + h3 * 14f);
                    break;
                default:
                    tilt = 24f + h1 * 22f;
                    yaw = (h2 - 0.5f) * 46f;
                    roll = (h3 - 0.5f) * 20f;
                    break;
            }

            roll += Mathf.Clamp((512f - coin.Cx) * 0.02f, -16f, 16f);
            return Quaternion.Euler(tilt, yaw, roll);
        }

        private static void PlaceShadow(Transform root, Mesh mesh, Material material)
        {
            var bounds = EncapsulateCoins(root);
            var go = new GameObject("ContactShadow");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(bounds.center.x, bounds.min.y - 0.012f, bounds.center.z + 0.04f);
            go.transform.localScale = new Vector3(bounds.size.x * 1.22f, 1f, bounds.size.z * 1.05f + 0.18f);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        private static Light CreateLight(Transform root)
        {
            var go = new GameObject("Key");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(root, false);
            var radians = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            var dir = new Vector3(-Mathf.Cos(radians), Mathf.Sin(radians) * 0.72f + 0.28f, 0.55f);
            go.transform.rotation = Quaternion.LookRotation(-dir.normalized);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = Color.white;
            light.shadows = LightShadows.Soft;
            return light;
        }

        private static Camera CreateCamera(Transform root)
        {
            var go = new GameObject("BakeCamera");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(root, false);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.orthographic = true;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.cullingMask = ~0;

            var bounds = EncapsulateCoins(root);
            camera.orthographicSize = SharedOrthoSize;
            var look = bounds.center + new Vector3(0f, 0.02f, 0.04f);
            go.transform.position = look + new Vector3(0.06f, 0.62f, -3.7f);
            go.transform.LookAt(look, Vector3.up);
            return camera;
        }

        private static Bounds EncapsulateCoins(Transform root)
        {
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            var first = true;
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].sharedMaterial != null &&
                    renderers[i].sharedMaterial.shader != null &&
                    renderers[i].sharedMaterial.shader.name == "Solivere/Contact Shadow")
                {
                    continue;
                }

                if (first)
                {
                    bounds = renderers[i].bounds;
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            return bounds;
        }

        private static Material CreateFaceMaterial(Texture2D face)
        {
            var shader = Shader.Find("Solivere/Coin Enamel");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Missing Solivere/Coin Enamel shader.");
            }

            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture("_FaceTex", face);
            mat.SetColor("_Gold", SolivereTheme.Gold);
            mat.SetColor("_GoldDeep", SolivereTheme.GoldDeep);
            mat.SetColor("_GoldHighlight", SolivereTheme.GoldHighlight);
            mat.SetVector("_LightDirection", LightVector());
            mat.SetFloat("_FaceBlend", 1f);
            return mat;
        }

        private static Material CreateRimMaterial(Texture2D face)
        {
            var shader = Shader.Find("Solivere/Coin Enamel");
            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture("_FaceTex", face);
            mat.SetColor("_Gold", SolivereTheme.Gold);
            mat.SetColor("_GoldDeep", SolivereTheme.GoldDeep);
            mat.SetColor("_GoldHighlight", SolivereTheme.GoldHighlight);
            mat.SetVector("_LightDirection", LightVector());
            mat.SetFloat("_FaceBlend", 0.65f);
            return mat;
        }

        private static Material CreateShadowMaterial()
        {
            var shader = Shader.Find("Solivere/Contact Shadow");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Missing Solivere/Contact Shadow shader.");
            }

            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_Color", new Color(0.10f, 0.07f, 0.04f, 0.42f));
            return mat;
        }

        private static Vector4 LightVector()
        {
            var radians = SolivereTheme.LightAngleDegrees * Mathf.Deg2Rad;
            var dir = new Vector3(-Mathf.Cos(radians), Mathf.Sin(radians) * 0.72f + 0.28f, 0.55f);
            return dir.normalized;
        }

        private static Mesh BuildCoinMesh()
        {
            var mesh = new Mesh { name = "StoreCoin", hideFlags = HideFlags.HideAndDontSave };
            var ring = Segments;
            var verts = new Vector3[ring * 4 + 2];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var top = ring * 4;
            var bottom = top + 1;
            verts[top] = new Vector3(0f, 0.5f, 0f);
            norms[top] = Vector3.up;
            uvs[top] = new Vector2(0.5f, 0.5f);
            verts[bottom] = new Vector3(0f, -0.5f, 0f);
            norms[bottom] = Vector3.down;
            uvs[bottom] = new Vector2(0.5f, 0.5f);

            const float uvRadius = 0.385f;
            const float rimOuter = 0.358f;
            const float rimInner = 0.328f;
            for (var i = 0; i < ring; i++)
            {
                var t = i / (float)ring * Mathf.PI * 2f;
                var x = Mathf.Cos(t);
                var z = Mathf.Sin(t);
                var uv = new Vector2(0.5f + x * uvRadius, 0.5f + z * uvRadius);
                verts[i] = new Vector3(x * 0.5f, 0.5f, z * 0.5f);
                norms[i] = Vector3.up;
                uvs[i] = uv;
                verts[ring + i] = new Vector3(x * 0.5f, -0.5f, z * 0.5f);
                norms[ring + i] = Vector3.down;
                uvs[ring + i] = uv;
                verts[ring * 2 + i] = verts[i];
                norms[ring * 2 + i] = new Vector3(x, 0f, z);
                uvs[ring * 2 + i] = new Vector2(0.5f + x * rimOuter, 0.5f + z * rimOuter);
                verts[ring * 3 + i] = verts[ring + i];
                norms[ring * 3 + i] = new Vector3(x, 0f, z);
                uvs[ring * 3 + i] = new Vector2(0.5f + x * rimInner, 0.5f + z * rimInner);
            }

            var faceTris = new int[ring * 6];
            var rimTris = new int[ring * 6];
            var f = 0;
            var r = 0;
            for (var i = 0; i < ring; i++)
            {
                var n = (i + 1) % ring;
                faceTris[f++] = top;
                faceTris[f++] = n;
                faceTris[f++] = i;
                faceTris[f++] = bottom;
                faceTris[f++] = ring + i;
                faceTris[f++] = ring + n;
                var a = ring * 2 + i;
                var b = ring * 2 + n;
                var c = ring * 3 + n;
                var d = ring * 3 + i;
                rimTris[r++] = a;
                rimTris[r++] = b;
                rimTris[r++] = c;
                rimTris[r++] = a;
                rimTris[r++] = c;
                rimTris[r++] = d;
            }

            mesh.subMeshCount = 2;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.SetTriangles(faceTris, 0);
            mesh.SetTriangles(rimTris, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildShadowMesh()
        {
            var mesh = new Mesh { name = "ContactShadow", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f)
            };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float OffsetFromCenter(CoinPileCoin coin)
        {
            var dx = coin.Cx - 512f;
            var dy = coin.Cy - 655f;
            return dx * dx + dy * dy;
        }

        private static float Hash01(int seed)
        {
            var n = (uint)(seed * 747796405);
            n = (n ^ (n >> 16)) * 0x85ebca6bu;
            n ^= n >> 13;
            return (n & 0xffff) / 65535f;
        }

        private static string OutputToAbsolute(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }
    }
}
