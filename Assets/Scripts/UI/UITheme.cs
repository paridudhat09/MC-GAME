using System;
using UnityEngine;

namespace ScrapTycoon.UI
{
    /// <summary>
    /// Centralized color tokens, spacing scale, and UI sound hook for Kabaad Kingdom.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color NavyDeep = Hex("#0D1526");
        public static readonly Color NavyPanel = Hex("#15223B");
        public static readonly Color CardDark = Hex("#203252");
        public static readonly Color PillDark = Hex("#0D1626");

        public static readonly Color GreenPrimary = Hex("#2ECC71");
        public static readonly Color GreenDark = Hex("#1B9C54");
        public static readonly Color BluePrimary = Hex("#3A86FF");
        public static readonly Color OrangePrimary = Hex("#FFA62B");
        public static readonly Color PurplePrimary = Hex("#9B5DE5");
        public static readonly Color RedPrimary = Hex("#EF476F");
        public static readonly Color GrayMuted = Hex("#64748B");

        public static readonly Color GoldText = Hex("#FFD166");
        public static readonly Color CyanText = Hex("#7DD3FC");
        public static readonly Color GreenText = Hex("#4ADE80");
        public static readonly Color WhiteText = Hex("#F8FAFC");
        public static readonly Color MutedText = Hex("#94A3B8");
        public static readonly Color OutlineDark = Hex("#0B1320");

        /// <summary>
        /// Hook for UI audio cues ("click", "upgrade", "collect", "rebirth", "tab").
        /// Attach your AudioSource handler here.
        /// </summary>
        public static event Action<string> OnUiSound;

        public static void EmitSound(string cue) => OnUiSound?.Invoke(cue);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
