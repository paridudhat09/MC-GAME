using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Shared color tokens, abbreviations, tier labels, and procedural anti-aliased
    /// India geographic map rasterizer for the M13 India Map UI.
    /// </summary>
    public static class IndiaMapBuilder
    {
        // Shared UI color palette tokens (follows ui-visual-design single-token guidance)
        public static readonly Color OceanDeepColor = new Color(0.035f, 0.095f, 0.165f, 1f);
        public static readonly Color OceanGridColor = new Color(0.085f, 0.210f, 0.320f, 0.55f);
        public static readonly Color LandBaseColor = new Color(0.160f, 0.270f, 0.365f, 1f);
        public static readonly Color LandHighColor = new Color(0.220f, 0.355f, 0.455f, 1f);
        public static readonly Color CoastGlowColor = new Color(0.32f, 0.78f, 0.96f, 0.90f);

        public static readonly Color GreenLandBase = new Color(0.105f, 0.435f, 0.245f, 1f);
        public static readonly Color GreenLandHigh = new Color(0.185f, 0.655f, 0.340f, 1f);
        public static readonly Color GreenCoastColor = new Color(0.35f, 0.95f, 0.55f, 0.95f);

        public static readonly Color NodeCompleteColor = new Color(0.13f, 0.77f, 0.37f, 1f);
        public static readonly Color NodeActiveColor = new Color(0.22f, 0.74f, 0.97f, 1f);
        public static readonly Color NodeUnlockedColor = new Color(0.96f, 0.74f, 0.16f, 1f);
        public static readonly Color NodeLockedColor = new Color(0.32f, 0.38f, 0.47f, 1f);

        private static readonly Dictionary<string, string> ShortCodes = new Dictionary<string, string>
        {
            { "gujarat", "GJ" }, { "maharashtra", "MH" }, { "rajasthan", "RJ" },
            { "tamil_nadu", "TN" }, { "karnataka", "KA" }, { "telangana", "TG" },
            { "andhra_pradesh", "AP" }, { "kerala", "KL" }, { "puducherry", "PY" },
            { "west_bengal", "WB" }, { "uttar_pradesh", "UP" }, { "madhya_pradesh", "MP" },
            { "bihar", "BR" }, { "odisha", "OD" }, { "punjab", "PB" },
            { "haryana", "HR" }, { "chandigarh", "CH" }, { "lakshadweep", "LD" },
            { "dnhdd", "DN" }, { "jharkhand", "JH" }, { "chhattisgarh", "CT" },
            { "assam", "AS" }, { "uttarakhand", "UK" }, { "himachal_pradesh", "HP" },
            { "goa", "GA" }, { "tripura", "TR" }, { "delhi", "DL" },
            { "jk", "JK" }, { "andaman_nicobar", "AN" }, { "meghalaya", "ML" },
            { "manipur", "MN" }, { "nagaland", "NL" }, { "arunachal_pradesh", "AR" },
            { "mizoram", "MZ" }, { "ladakh", "LA" }, { "sikkim", "SK" }
        };

        /// <summary>Normalized (0..1) mainland India boundary polygon aligned to State mapPositions.</summary>
        private static readonly Vector2[] MainlandOutline =
        {
            new Vector2(0.07f, 0.51f), new Vector2(0.10f, 0.54f), new Vector2(0.14f, 0.53f),
            new Vector2(0.14f, 0.61f), new Vector2(0.19f, 0.68f), new Vector2(0.21f, 0.78f),
            new Vector2(0.20f, 0.86f), new Vector2(0.22f, 0.91f), new Vector2(0.30f, 0.95f),
            new Vector2(0.39f, 0.93f), new Vector2(0.42f, 0.86f), new Vector2(0.37f, 0.80f),
            new Vector2(0.43f, 0.74f), new Vector2(0.44f, 0.68f), new Vector2(0.55f, 0.62f),
            new Vector2(0.67f, 0.60f), new Vector2(0.68f, 0.63f), new Vector2(0.72f, 0.63f),
            new Vector2(0.73f, 0.59f), new Vector2(0.79f, 0.61f), new Vector2(0.84f, 0.70f),
            new Vector2(0.91f, 0.72f), new Vector2(0.96f, 0.66f), new Vector2(0.95f, 0.57f),
            new Vector2(0.93f, 0.50f), new Vector2(0.89f, 0.40f), new Vector2(0.84f, 0.43f),
            new Vector2(0.82f, 0.50f), new Vector2(0.78f, 0.49f), new Vector2(0.74f, 0.54f),
            new Vector2(0.72f, 0.48f), new Vector2(0.69f, 0.44f), new Vector2(0.61f, 0.40f),
            new Vector2(0.57f, 0.34f), new Vector2(0.50f, 0.26f), new Vector2(0.48f, 0.17f),
            new Vector2(0.47f, 0.11f), new Vector2(0.42f, 0.07f), new Vector2(0.37f, 0.04f),
            new Vector2(0.31f, 0.09f), new Vector2(0.27f, 0.18f), new Vector2(0.20f, 0.28f),
            new Vector2(0.18f, 0.36f), new Vector2(0.17f, 0.43f), new Vector2(0.14f, 0.45f),
            new Vector2(0.10f, 0.43f), new Vector2(0.07f, 0.47f)
        };

        /// <summary>Subtle internal regional dividers drawn cleanly inside mainland India.</summary>
        private static readonly (Vector2 a, Vector2 b)[] RegionLines =
        {
            (new Vector2(0.21f, 0.76f), new Vector2(0.39f, 0.72f)), // North foothills
            (new Vector2(0.14f, 0.53f), new Vector2(0.31f, 0.58f)), // RJ-GJ line
            (new Vector2(0.31f, 0.58f), new Vector2(0.54f, 0.56f)), // Central Gangetic divider
            (new Vector2(0.18f, 0.43f), new Vector2(0.45f, 0.46f)), // Satpura MH-MP line
            (new Vector2(0.45f, 0.46f), new Vector2(0.69f, 0.47f)), // East belt
            (new Vector2(0.22f, 0.30f), new Vector2(0.49f, 0.28f)), // Deccan divider
            (new Vector2(0.33f, 0.08f), new Vector2(0.36f, 0.26f)), // KL-TN-KA divider
            (new Vector2(0.73f, 0.58f), new Vector2(0.88f, 0.61f)), // NE Assam spine
        };

        /// <summary>Island dots for Lakshadweep (west) and Andaman & Nicobar (east).</summary>
        private static readonly (Vector2 center, float radius)[] IslandDots =
        {
            (new Vector2(0.185f, 0.145f), 0.011f),
            (new Vector2(0.195f, 0.120f), 0.012f),
            (new Vector2(0.188f, 0.095f), 0.010f),

            (new Vector2(0.795f, 0.225f), 0.013f),
            (new Vector2(0.802f, 0.185f), 0.015f),
            (new Vector2(0.800f, 0.145f), 0.013f),
            (new Vector2(0.808f, 0.105f), 0.011f),
        };

        /// <summary>Returns uppercase 2-letter map pin code for an Indian state ID.</summary>
        public static string GetShortCode(string stateId)
        {
            if (string.IsNullOrEmpty(stateId)) return "IN";
            if (ShortCodes.TryGetValue(stateId, out string code)) return code;
            return stateId.Length >= 2 ? stateId.Substring(0, 2).ToUpperInvariant() : stateId.ToUpperInvariant();
        }

        /// <summary>Formats small passive income rates accurately (e.g. $0.50, $1.60) while scaling large values cleanly.</summary>
        public static string FormatSmallCurrency(double value)
        {
            if (value <= 0.0) return "$0/s";
            if (value < 10.0) return $"${value:0.00}/s";
            if (value < 1000.0) return $"${value:0.#}/s";
            return ScrapRecyclingFactoryTycoon.Utils.NumberFormatter.FormatCurrency(value) + "/s";
        }

        /// <summary>
        /// Renders a crisp pure-white glossy circular badge texture for status tinting
        /// (avoids dark tint multiplication from pre-colored sprites).
        /// </summary>
        public static Texture2D GenerateWhiteGlossCircleTexture(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            float rOuter = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / rOuter;
                    float dy = (y + 0.5f - half) / rOuter;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1.0f)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float aa = Mathf.Clamp01((1.0f - dist) * rOuter * 0.65f);
                    // Subtle top specular + crisp inner rim shading in neutral white-gray so tinting stays vibrant
                    float shade = Mathf.Lerp(0.98f, 0.78f, Mathf.Clamp01((-dy + 0.6f) * 0.6f));
                    float highlight = Mathf.Exp(-((dx + 0.15f) * (dx + 0.15f) + (dy - 0.35f) * (dy - 0.35f)) * 4.5f) * 0.18f;
                    float rim = dist > 0.86f ? Mathf.Lerp(1f, 0.76f, (dist - 0.86f) / 0.14f) : 1f;
                    float lum = Mathf.Clamp01((shade + highlight) * rim);
                    byte v = (byte)Mathf.RoundToInt(lum * 255f);
                    byte a = (byte)Mathf.RoundToInt(aa * 255f);
                    pixels[y * size + x] = new Color32(v, v, v, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>Returns clean ASCII tier name for UI pills (safe with LiberationSans SDF).</summary>
        public static string GetTierLabel(int tier)
        {
            switch (tier)
            {
                case 1: return "TIER 1 - STARTER";
                case 2: return "TIER 2 - MEDIUM";
                case 3: return "TIER 3 - HARD";
                case 4: return "TIER 4 - EXPERT";
                case 5: return "TIER 5 - MASTER";
                default: return $"TIER {tier}";
            }
        }

        /// <summary>
        /// Renders a crisp, anti-aliased India map RGBA Texture2D (ocean, subtle grid,
        /// mainland & island polygons, coastal glow rim, and soft internal region dividers).
        /// </summary>
        public static Texture2D GenerateIndiaMapTexture(int width = 768, int height = 768, bool greenMode = false)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[width * height];
            Color landLow = greenMode ? GreenLandBase : LandBaseColor;
            Color landHigh = greenMode ? GreenLandHigh : LandHighColor;
            Color rimColor = greenMode ? GreenCoastColor : CoastGlowColor;

            float borderHalfWidth = 0.0055f;
            float outerGlowWidth = 0.018f;
            float regionHalfWidth = 0.0020f;
            int n = MainlandOutline.Length;

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height;
                float grad = Mathf.SmoothStep(0f, 1f, ny);

                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f) / width;
                    var p = new Vector2(nx, ny);

                    // Subtle ocean grid lines
                    Color px = Color.Lerp(OceanDeepColor, OceanDeepColor * 1.18f, ny);
                    float gx = Mathf.Abs(Mathf.Repeat(nx * 10f, 1f) - 0.5f);
                    float gy = Mathf.Abs(Mathf.Repeat(ny * 10f, 1f) - 0.5f);
                    if (gx > 0.488f || gy > 0.488f)
                        px = Color.Lerp(px, OceanGridColor, 0.30f);

                    // Signed-like distance to mainland polygon
                    bool inside = IsPointInPolygon(p, MainlandOutline);
                    float edgeDist = DistanceToPolygonEdges(p, MainlandOutline, n);

                    // Islands check
                    bool inIsland = false;
                    float islandEdgeDist = 1f;
                    for (int k = 0; k < IslandDots.Length; k++)
                    {
                        float d = Vector2.Distance(p, IslandDots[k].center);
                        float diff = Mathf.Abs(d - IslandDots[k].radius);
                        if (diff < islandEdgeDist) islandEdgeDist = diff;
                        if (d <= IslandDots[k].radius) inIsland = true;
                    }

                    bool isLand = inside || inIsland;
                    float coastDist = Mathf.Min(edgeDist, islandEdgeDist);

                    if (isLand)
                    {
                        Color land = Color.Lerp(landLow, landHigh, grad * 0.85f);
                        if (inside && coastDist > borderHalfWidth)
                        {
                            float regDist = DistanceToSegments(p, RegionLines);
                            if (regDist < regionHalfWidth)
                            {
                                float rt = 1f - (regDist / regionHalfWidth);
                                land = Color.Lerp(land, rimColor, rt * 0.25f);
                            }
                        }

                        // Soft coast inner bevel
                        if (coastDist < borderHalfWidth * 2.2f)
                        {
                            float bt = 1f - Mathf.Clamp01(coastDist / (borderHalfWidth * 2.2f));
                            land = Color.Lerp(land, rimColor, bt * 0.65f);
                        }
                        px = land;
                    }
                    else if (coastDist < outerGlowWidth)
                    {
                        float gt = 1f - Mathf.Clamp01(coastDist / outerGlowWidth);
                        px = Color.Lerp(px, rimColor, gt * gt * 0.55f);
                    }

                    pixels[y * width + x] = (Color32)px;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static bool IsPointInPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            int n = poly.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[j];
                bool intersect = ((a.y > p.y) != (b.y > p.y)) &&
                                 (p.x < (b.x - a.x) * (p.y - a.y) / ((b.y - a.y) + 1e-6f) + a.x);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        private static float DistanceToPolygonEdges(Vector2 p, Vector2[] poly, int n)
        {
            float minSq = float.MaxValue;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float dSq = DistanceToSegmentSq(p, poly[j], poly[i]);
                if (dSq < minSq) minSq = dSq;
            }
            return Mathf.Sqrt(minSq);
        }

        private static float DistanceToSegments(Vector2 p, (Vector2 a, Vector2 b)[] segs)
        {
            float minSq = float.MaxValue;
            for (int i = 0; i < segs.Length; i++)
            {
                float dSq = DistanceToSegmentSq(p, segs[i].a, segs[i].b);
                if (dSq < minSq) minSq = dSq;
            }
            return Mathf.Sqrt(minSq);
        }

        private static float DistanceToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-8f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }
    }
}
