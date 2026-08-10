using System.IO;
using SolitaireSummit.UnityView.Prototype;
using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.Editor
{
    public static class SolitaireSummitProgressBarPreviewExporter
    {
        private const string OutputPath = "Docs/progress-bar-green-preview.png";

        public static void ExportGreenProgressBarPreview()
        {
            const int width = 1280;
            const int height = 128;
            var track = PrototypeSpriteFactory.CreateProgressTrackSprite(width, height);
            var fill = PrototypeSpriteFactory.CreateProgressFillSprite(
                "green-preview",
                new Color(0.12f, 0.72f, 0.16f, 1f),
                new Color(0.42f, 0.96f, 0.24f, 1f),
                new Color(0.78f, 1f, 0.38f, 1f),
                0.62f);

            var trackPixels = track.texture.GetPixels();
            var fillPixels = fill.texture.GetPixels();
            var composed = new Color[trackPixels.Length];
            for (var index = 0; index < composed.Length; index++)
            {
                composed[index] = AlphaOver(fillPixels[index], trackPixels[index]);
            }

            var output = new Texture2D(width, height, TextureFormat.RGBA32, false);
            output.SetPixels(composed);
            output.Apply();

            var fullPath = Path.Combine(Application.dataPath, "..", OutputPath);
            File.WriteAllBytes(fullPath, output.EncodeToPNG());
            Debug.Log("Exported green progress bar preview: " + fullPath);
            AssetDatabase.Refresh();
        }

        private static Color AlphaOver(Color top, Color bottom)
        {
            var alpha = top.a + bottom.a * (1f - top.a);
            if (alpha <= 0.0001f)
            {
                return Color.clear;
            }

            return new Color(
                (top.r * top.a + bottom.r * bottom.a * (1f - top.a)) / alpha,
                (top.g * top.a + bottom.g * bottom.a * (1f - top.a)) / alpha,
                (top.b * top.a + bottom.b * bottom.a * (1f - top.a)) / alpha,
                alpha);
        }
    }
}
