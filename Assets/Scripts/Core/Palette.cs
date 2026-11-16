using UnityEngine;

namespace ScrapTycoon.Core
{
    /// <summary>
    /// Single source of truth for all colors and materials in Scrap & Recycling Factory Tycoon.
    /// </summary>
    public static class Palette
    {
        public static readonly Color FloorConcrete = Hex("#8D99AE");
        public static readonly Color YardDirt = Hex("#6C757D");
        public static readonly Color FactoryWall = Hex("#EDF2F4");
        public static readonly Color SteelDark = Hex("#2B2D42");
        public static readonly Color ConveyorBelt = Hex("#343A40");

        public static readonly Color EcoGreen = Hex("#2ECC71");
        public static readonly Color EcoDarkGreen = Hex("#1B9C54");
        public static readonly Color SorterBlue = Hex("#3A86FF");
        public static readonly Color ShredderRed = Hex("#EF476F");
        public static readonly Color PressAmber = Hex("#FFB703");
        public static readonly Color PaperTan = Hex("#E09F3E");
        public static readonly Color GlassTeal = Hex("#06D6A0");
        public static readonly Color EWastePurple = Hex("#8338EC");

        public static readonly Color SkyClean = Hex("#8ECAE6");
        public static readonly Color SkySmog = Hex("#7D8597");
        public static readonly Color SunWarm = Hex("#FFF4E0");
        public static readonly Color ShadowCool = Hex("#6B7A8F");

        public static readonly Color UiNavy = Hex("#1D243B");
        public static readonly Color UiPanel = Hex("#252E4A");
        public static readonly Color UiCard = Hex("#303B5E");
        public static readonly Color UiTextWhite = Hex("#F8F9FA");
        public static readonly Color UiMuted = Hex("#ADB5BD");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }

        public static Material CreateLitMaterial(string name, Color color, float smoothness = 0.25f, float metallic = 0.05f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }
    }
}
