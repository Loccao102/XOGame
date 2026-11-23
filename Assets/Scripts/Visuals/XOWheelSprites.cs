using UnityEngine;
using static XOPlayable.Visuals.XOTexturePrimitives;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Procedural high-resolution 3D cartoon-glossy circular Lucky Wheel sprites (0 KB disk footprint):
    /// 6-slice prize disc, golden bulb-studded outer rim, center SPIN medallion hub, and top ruby pointer arrow.
    /// </summary>
    internal static class XOWheelSprites
    {
        private static readonly Color[] SliceColors =
        {
            Hex("#FFD354"), // 0 (12 o'clock): Sunny Gold (+15 Coins)
            Hex("#67C5FF"), // 1 (2 o'clock):  Sky Blue (+1 Hint)
            Hex("#FF7FA8"), // 2 (4 o'clock):  Candy Pink (+1 Bomb)
            Hex("#5DE09E"), // 3 (6 o'clock):  Mint Green (+30 Coins)
            Hex("#B69DFF"), // 4 (8 o'clock):  Soft Lilac (+1 Swap & Freeze)
            Hex("#FFA454")  // 5 (10 o'clock): Royal Peach-Gold (Jackpot +100!)
        };

        private static readonly Color CreamSpoke = Hex("#FFF9EC");
        private static readonly Color GoldRimBright = Hex("#FFE887");
        private static readonly Color GoldRimMid = Hex("#F5B128");
        private static readonly Color GoldRimDark = Hex("#B86E08");
        private static readonly Color OutlineInk = Hex("#3A2414");
        private static readonly Color BulbGlow = Hex("#FFFDF0");

        /// <summary>
        /// 6 equal 60-degree wedges starting with Slice 0 centered straight UP (12 o'clock)
        /// and going clockwise (0 -> 1 -> 2 -> 3 -> 4 -> 5).
        /// </summary>
        internal static Sprite CreateWheelDiscSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float outerR = size * 0.445f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float dOuter = r - outerR;
                    if (dOuter > 1.0f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - dOuter);
                    // Clockwise angle in degrees from 12 o'clock (0 = up, 90 = right, 180 = down, 270 = left)
                    float cwDeg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (cwDeg < 0f) cwDeg += 360f;

                    float shifted = (cwDeg + 30f) % 360f;
                    int sliceIdx = Mathf.Clamp(Mathf.FloorToInt(shifted / 60f), 0, 5);
                    float localDeg = shifted - sliceIdx * 60f; // 0..60 within wedge
                    float degToBoundary = Mathf.Min(localDeg, 60f - localDeg);
                    float arcDistPx = degToBoundary * Mathf.Deg2Rad * r;

                    float rn = r / outerR;
                    Color baseCol = SliceColors[sliceIdx];
                    Color lightCol = Color.Lerp(baseCol, Color.white, 0.30f);
                    Color shadeCol = Color.Lerp(baseCol, OutlineInk, 0.18f);

                    // Juicy radial dome shading (brighter playful candy center band, gentle bevel under outer rim)
                    Color col = Color.Lerp(lightCol, baseCol, Mathf.SmoothStep(0.18f, 0.88f, rn));
                    if (rn > 0.86f)
                    {
                        float edgeShadow = Mathf.SmoothStep(0.86f, 1.0f, rn);
                        col = Color.Lerp(col, shadeCol, edgeShadow * 0.55f);
                    }
                    // Soft subtle lighter wedge stripe along the middle of each slice
                    float centerBeam = Mathf.Clamp01(1f - Mathf.Abs(localDeg - 30f) / 16f) * Mathf.SmoothStep(0.22f, 0.72f, rn);
                    col = Color.Lerp(col, Color.white, centerBeam * 0.14f);

                    // Crisp cream spoke dividers between wedges
                    if (arcDistPx < 3.6f && r > size * 0.12f)
                    {
                        float spokeBlend = Mathf.Clamp01((3.6f - arcDistPx) * 0.65f);
                        col = Color.Lerp(col, CreamSpoke, spokeBlend);
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            return FinalizeIcon(tex, px, size);
        }

        /// <summary>
        /// Sculpted glossy golden outer wheel ring with 18 glowing fairy bulbs (overlaid statically over rotating disc).
        /// </summary>
        internal static Sprite CreateWheelRimSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float outerR = size * 0.490f;
            float innerR = size * 0.422f;
            float midR = (outerR + innerR) * 0.5f;
            float halfThick = (outerR - innerR) * 0.5f;
            float bulbR = size * 0.0175f;
            const int bulbCount = 18;

            Vector2[] bulbCenters = new Vector2[bulbCount];
            for (int i = 0; i < bulbCount; i++)
            {
                float rad = (i * (360f / bulbCount)) * Mathf.Deg2Rad;
                bulbCenters[i] = new Vector2(Mathf.Sin(rad) * midR, Mathf.Cos(rad) * midR);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Subtle soft drop shadow directly inside the rim over the disc
                    if (r < innerR - 0.5f && r > innerR - 12f)
                    {
                        float sh = Mathf.SmoothStep(innerR - 12f, innerR, r) * 0.24f;
                        px[y * size + x] = new Color(0.16f, 0.08f, 0.02f, sh);
                        continue;
                    }

                    float dRing = Mathf.Abs(r - midR) - halfThick;
                    if (dRing > 1.0f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - dRing);
                    float edgeDist = halfThick - Mathf.Abs(r - midR); // 0 at edge -> halfThick at center of ring
                    float dome = Mathf.Clamp01(edgeDist / halfThick);
                    float lightBias = Mathf.Clamp01(0.55f + (dy / outerR) * 0.35f - (dx / outerR) * 0.15f);

                    Color col;
                    if (edgeDist < 2.6f)
                    {
                        col = OutlineInk;
                    }
                    else
                    {
                        col = Color.Lerp(GoldRimDark, GoldRimMid, Mathf.SmoothStep(0f, 0.6f, dome));
                        col = Color.Lerp(col, GoldRimBright, Mathf.Pow(dome, 1.3f) * lightBias * 0.85f);
                    }

                    // Glowing carnival fairy light bulbs spaced evenly around the golden bezel
                    Vector2 rel = new Vector2(dx, dy);
                    for (int i = 0; i < bulbCount; i++)
                    {
                        float bd = Vector2.Distance(rel, bulbCenters[i]);
                        if (bd < bulbR * 1.95f)
                        {
                            float halo = Mathf.Clamp01(1f - bd / (bulbR * 1.95f));
                            col = Color.Lerp(col, GoldRimBright, halo * 0.45f);
                            if (bd < bulbR)
                            {
                                float bulbT = Mathf.Clamp01(1f - bd / bulbR);
                                Color bulbCol = Color.Lerp(GoldRimBright, BulbGlow, Mathf.SmoothStep(0f, 0.65f, bulbT));
                                col = Color.Lerp(col, bulbCol, Mathf.Clamp01((bulbR - bd) * 0.9f));
                            }
                            break;
                        }
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            return FinalizeIcon(tex, px, size);
        }

        /// <summary>
        /// Plump 3D glossy golden center medallion hub for the SPIN button.
        /// </summary>
        internal static Sprite CreateWheelHubSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float outerR = size * 0.46f;
            float innerR = size * 0.37f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float d = r - outerR;
                    if (d > 1.0f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - d);
                    Color col;
                    if (d > -3.2f)
                    {
                        col = OutlineInk;
                    }
                    else if (r > innerR)
                    {
                        float t = Mathf.Clamp01((dy / outerR) * 0.5f + 0.5f);
                        col = Color.Lerp(GoldRimDark, GoldRimBright, t);
                    }
                    else
                    {
                        float rn = r / innerR;
                        float normY = Mathf.Clamp01((dy / innerR) * 0.5f + 0.5f);
                        col = Color.Lerp(GoldRimMid, GoldRimBright, normY * 0.65f + (1f - rn) * 0.25f);
                        // Glossy upper specular crescent
                        Vector2 specPos = new Vector2(dx, dy - innerR * 0.34f);
                        float specD = (specPos.x * specPos.x) / (innerR * innerR * 0.38f) + (specPos.y * specPos.y) / (innerR * innerR * 0.14f);
                        if (specD < 1f)
                            col = Color.Lerp(col, Color.white, Mathf.Clamp01((1f - specD) * 0.85f));
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            return FinalizeIcon(tex, px, size);
        }

        /// <summary>
        /// Chunky 3D glossy coral-ruby pointer arrow pointing straight DOWN into the 12 o'clock winning slice.
        /// </summary>
        internal static Sprite CreateWheelPointerSprite(int width, int height)
        {
            Texture2D tex = NewTex(width, height);
            Color[] px = new Color[width * height];
            Color rubyLight = Hex("#FF6E88");
            Color rubyMid = Hex("#F03E5E");
            Color rubyDark = Hex("#A81A38");

            Vector2 topL = new Vector2(width * 0.20f, height * 0.78f);
            Vector2 topR = new Vector2(width * 0.80f, height * 0.78f);
            Vector2 tip = new Vector2(width * 0.50f, height * 0.14f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Rounded triangle SDF (smooth downward pointer)
                    float dTri = SdfTriangle(p, topL, topR, tip) - width * 0.12f;
                    if (dTri > 1.0f)
                    {
                        px[y * width + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - dTri);
                    Color col;
                    if (dTri > -4.0f)
                    {
                        col = OutlineInk;
                    }
                    else
                    {
                        float normY = Mathf.Clamp01(y / (float)height);
                        float leftShade = Mathf.Clamp01(1f - (x / (float)width));
                        col = Color.Lerp(rubyDark, rubyMid, normY * 0.7f + 0.3f);
                        col = Color.Lerp(col, rubyLight, leftShade * normY * 0.7f);
                        // Glossy top-left shine dot
                        float shine = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(width * 0.36f, height * 0.74f)) / (width * 0.14f));
                        col = Color.Lerp(col, Color.white, shine * 0.85f);
                    }

                    col.a = alpha;
                    px[y * width + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.82f), 100f);
        }

        private static float SdfTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
