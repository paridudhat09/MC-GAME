using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    public enum ScrapType
    {
        Plastic = 0,
        Paper = 1,
        Metal = 2,
        Glass = 3,
        EWaste = 4
    }

    public enum ProcessStage
    {
        Raw = 0,
        Sorted = 1,
        Shredded = 2,
        Pressed = 3,
        Packed = 4
    }

    public static class ScrapCatalog
    {
        public static double GetBaseRawPrice(ScrapType type) => type switch
        {
            ScrapType.Plastic => 5,
            ScrapType.Paper => 3,
            ScrapType.Metal => 15,
            ScrapType.Glass => 4,
            ScrapType.EWaste => 60,
            _ => 5
        };

        public static double GetProcessedPrice(ScrapType type) => type switch
        {
            ScrapType.Plastic => 30,
            ScrapType.Paper => 18,
            ScrapType.Metal => 90,
            ScrapType.Glass => 25,
            ScrapType.EWaste => 400,
            _ => 30
        };

        public static string GetProductName(ScrapType type) => type switch
        {
            ScrapType.Plastic => "Plastic Pellets",
            ScrapType.Paper => "Paper Rolls",
            ScrapType.Metal => "Metal Ingots",
            ScrapType.Glass => "Glass Bottles",
            ScrapType.EWaste => "Copper & Gold",
            _ => "Recycled Goods"
        };

        public static Color GetColor(ScrapType type) => type switch
        {
            ScrapType.Plastic => Palette.SorterBlue,
            ScrapType.Paper => Palette.PaperTan,
            ScrapType.Metal => Palette.SteelDark,
            ScrapType.Glass => Palette.GlassTeal,
            ScrapType.EWaste => Palette.EWastePurple,
            _ => Palette.EcoGreen
        };
    }
}
