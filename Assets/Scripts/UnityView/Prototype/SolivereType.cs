using TMPro;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    /// <summary>
    /// Playrix-style display type: rounded extra-bold SDF, fat dark stroke,
    /// candy fill, contact shadow. Gold on dark surfaces, ink on ivory.
    /// </summary>
    public static class SolivereType
    {
        public const string FontResource = "Solivere/fonts/Fredoka-Bold";

        public const float EnamelDilate = -0.14f;
        public const float EnamelRimSpread = 0.16f;
        public const float EnamelRimWidth = 0.155f;
        public const float EnamelRimSoftness = 0.028f;
        public const float EnamelBevel = 0.10f;
        public const float EnamelSpacing = 0.8f;
        public const float EnamelWeight = -0.20f;
        public const float EnamelShadowOffsetX = 0.12f;
        public const float EnamelShadowOffsetY = -0.24f;
        public const float EnamelShadowDilate = 0.14f;
        public const float EnamelShadowSoftness = 0.10f;

        public readonly struct Recipe
        {
            public readonly SummitEnamelTone Tone;
            public readonly Color FaceTop;
            public readonly Color FaceBottom;
            public readonly Color Outline;
            public readonly Color FaceOutline;
            public readonly Color Shadow;
            public readonly Color Sheen;
            public readonly Color Specular;
            public readonly float FaceDilate;
            public readonly float OutlineWidth;
            public readonly float OutlineSoftness;
            public readonly float FaceBevel;
            public readonly float CharacterSpacing;
            public readonly bool DropShadow;
            public readonly bool SheenLayer;

            public Recipe(
                SummitEnamelTone tone,
                Color faceTop,
                Color faceBottom,
                Color rim,
                Color specular,
                float faceDilate,
                float outlineWidth,
                float outlineSoftness,
                float faceBevel,
                float characterSpacing)
            {
                Tone = tone;
                FaceTop = faceTop;
                FaceBottom = faceBottom;
                Outline = rim;
                FaceOutline = rim;
                Shadow = A(SolivereTheme.Ink, 0.55f);
                Sheen = Color.clear;
                Specular = specular;
                FaceDilate = faceDilate;
                OutlineWidth = outlineWidth;
                OutlineSoftness = outlineSoftness;
                FaceBevel = faceBevel;
                CharacterSpacing = characterSpacing;
                DropShadow = true;
                SheenLayer = false;
            }

            public VertexGradient FaceGradient
            {
                get { return new VertexGradient(FaceTop, FaceTop, FaceBottom, FaceBottom); }
            }
        }

        public static Recipe For(SummitEnamelTone tone)
        {
            switch (tone)
            {
                case SummitEnamelTone.BrightGold:
                    return BrightGold();
                case SummitEnamelTone.Ivory:
                    return Ivory();
                case SummitEnamelTone.Cream:
                    return Cream();
                case SummitEnamelTone.Life:
                    return Life();
                case SummitEnamelTone.Felt:
                    return Felt();
                case SummitEnamelTone.Ink:
                    return Ink();
                case SummitEnamelTone.Navy:
                    return Navy();
                default:
                    return Gold();
            }
        }

        public static Recipe Gold()
        {
            return Pair(
                SummitEnamelTone.Gold,
                Color.Lerp(SolivereTheme.Gold, SolivereTheme.GoldHighlight, 0.28f),
                SolivereTheme.Gold,
                SolivereTheme.Ink);
        }

        public static Recipe BrightGold()
        {
            return Pair(
                SummitEnamelTone.BrightGold,
                SolivereTheme.GoldHighlight,
                SolivereTheme.Gold,
                SolivereTheme.Ink);
        }

        public static Recipe Ivory()
        {
            return Pair(
                SummitEnamelTone.Ivory,
                Color.white,
                SolivereTheme.Ivory,
                SolivereTheme.Ink);
        }

        public static Recipe Cream()
        {
            return Pair(
                SummitEnamelTone.Cream,
                SolivereTheme.Ivory,
                Color.Lerp(SolivereTheme.Ivory, SolivereTheme.Gold, 0.10f),
                SolivereTheme.Ink);
        }

        public static Recipe Ink()
        {
            return Pair(
                SummitEnamelTone.Ink,
                Color.Lerp(SolivereTheme.Ink, SolivereTheme.Ivory, 0.16f),
                SolivereTheme.Ink,
                Color.Lerp(SolivereTheme.Ink, Color.black, 0.55f));
        }

        public static Recipe Navy()
        {
            return Pair(
                SummitEnamelTone.Navy,
                Color.Lerp(SolivereTheme.Navy, SolivereTheme.Ivory, 0.18f),
                SolivereTheme.Navy,
                Color.Lerp(SolivereTheme.Navy, SolivereTheme.Ink, 0.45f));
        }

        public static Recipe Life()
        {
            return Pair(
                SummitEnamelTone.Life,
                SolivereTheme.LifeHighlight,
                SolivereTheme.Life,
                Color.Lerp(SolivereTheme.Life, SolivereTheme.Ink, 0.55f));
        }

        public static Recipe Felt()
        {
            return Pair(
                SummitEnamelTone.Felt,
                SolivereTheme.FeltLift,
                SolivereTheme.Felt,
                SolivereTheme.FeltDeep);
        }

        private static Recipe Pair(SummitEnamelTone tone, Color fillTop, Color fillBottom, Color rim)
        {
            return new Recipe(
                tone,
                fillTop,
                fillBottom,
                rim,
                A(Color.Lerp(fillTop, Color.white, 0.45f), 0.78f),
                EnamelDilate,
                EnamelRimWidth,
                EnamelRimSoftness,
                EnamelBevel,
                EnamelSpacing);
        }

        private static Color A(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}
