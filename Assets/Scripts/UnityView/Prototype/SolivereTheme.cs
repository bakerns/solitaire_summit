using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    /// <summary>
    /// Locked Solivere visual system. Every manufactured UI color, radius, and light
    /// direction comes from here. Do not introduce a one-off hex in a screen.
    /// Illustrated kit assets must sit on this palette and lighting.
    /// </summary>
    public static class SolivereTheme
    {
        public const string ProductName = "Solivere";
        public const string KitVersion = "table-v2";

        public static readonly Color Felt = Rgb(22, 176, 82);
        public static readonly Color FeltDeep = Rgb(8, 92, 46);
        public static readonly Color FeltLift = Rgb(86, 232, 118);
        public static readonly Color Ivory = Rgb(255, 250, 238);
        public static readonly Color Ink = Rgb(28, 21, 12);
        public static readonly Color Navy = Rgb(36, 48, 124);
        public static readonly Color Gold = Rgb(255, 198, 48);
        public static readonly Color GoldDeep = Rgb(201, 112, 8);
        public static readonly Color GoldHighlight = Rgb(255, 238, 168);
        public static readonly Color Life = Rgb(226, 59, 74);
        public static readonly Color LifeDeep = Rgb(140, 28, 38);
        public static readonly Color LifeHighlight = Rgb(255, 138, 150);
        public static readonly Color Chrome = Rgb(20, 51, 31);
        public static readonly Color ChromeRim = Rgb(255, 178, 52);
        public static readonly Color Amber = Rgb(254, 154, 20);
        public static readonly Color AmberHighlight = Rgb(255, 200, 92);
        public static readonly Color Sapphire = Rgb(81, 200, 252);
        public static readonly Color SapphireHighlight = Rgb(99, 223, 254);
        public static readonly Color HeaderFelt = Rgb(0, 0, 255);
        public static readonly Color Amethyst = Rgb(176, 82, 230);
        public static readonly Color AmethystHighlight = Rgb(214, 150, 255);
        public static readonly Color Spade = Rgb(48, 156, 252);
        public static readonly Color SpadeDeep = Rgb(0, 60, 132);
        public static readonly Color SpadeHighlight = Rgb(96, 216, 252);
        public static readonly Color Club = Rgb(84, 204, 60);
        public static readonly Color ClubDeep = Rgb(12, 72, 12);
        public static readonly Color ClubHighlight = Rgb(168, 240, 120);
        public static readonly Color Diamond = Rgb(252, 120, 12);
        public static readonly Color DiamondDeep = Rgb(120, 36, 0);
        public static readonly Color DiamondHighlight = Rgb(252, 168, 36);
        public static readonly Color Heart = Rgb(252, 60, 72);
        public static readonly Color HeartDeep = Rgb(96, 0, 0);
        public static readonly Color HeartHighlight = Rgb(252, 120, 144);
        public static readonly Color Fleur = Rgb(144, 84, 240);
        public static readonly Color FleurDeep = Rgb(36, 0, 84);
        public static readonly Color FleurHighlight = Rgb(192, 144, 252);
        public static readonly Color Star = Rgb(252, 204, 36);
        public static readonly Color StarDeep = Rgb(108, 72, 0);
        public static readonly Color StarHighlight = Rgb(252, 252, 60);

        public const float CornerRadiusFraction = 0.22f;
        public const float ChromeRimPixels = 8f;
        public const float LightAngleDegrees = 125f;

        public static readonly Color NavIdleTint = Color.white;
        public static readonly Color NavSelectedTint = Gold;

        public static Color RecolorFeltAsHeader(Color felt)
        {
            Color.RGBToHSV(Felt, out _, out var feltSat, out var feltValue);
            Color.RGBToHSV(HeaderFelt, out var headerHue, out var headerSat, out var headerValue);
            Color.RGBToHSV(felt, out _, out var saturation, out var value);
            saturation = Mathf.Clamp01(headerSat + (saturation - feltSat));
            value = Mathf.Clamp01(headerValue + (value - feltValue));
            var recolored = Color.HSVToRGB(headerHue, saturation, value);
            recolored.a = felt.a;
            return recolored;
        }

        public static Color Rgb(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
