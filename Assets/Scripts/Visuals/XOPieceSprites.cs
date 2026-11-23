using UnityEngine;
using XOPlayable.Core;
using static XOPlayable.Visuals.XOTexturePrimitives;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Plump, 3D-shaded theme-matched X/O board tokens (Jelly Pop, Marshmallow Clay, Wooden Toybox, Cartoon Sticker)
    /// plus procedural fallbacks for collectible piece skins (Ruby Gem, Crescent Moon).
    /// Rendered with <c>Color.white</c> tint so specular highlights &amp; crisp comic outlines never get muddied.
    /// </summary>
    internal static class XOPieceSprites
    {
        private static readonly Color ComicInk = Hex("#1B1F3B");

        internal static Sprite CreateXPieceSprite(int size)
            => CreateXPieceSprite(size, XOUIThemeStyle.JellyPop, Hex("#38B2FF"), Hex("#1585D6"));

        internal static Sprite CreateOPieceSprite(int size)
            => CreateOPieceSprite(size, XOUIThemeStyle.JellyPop, Hex("#FF5E7E"), Hex("#D9385A"));

        /// <summary>
        /// Plump 3D X token tailored to <paramref name="style"/> with volumetric depth, 3D underside shadow,
        /// glossy specular shine (JellyPop), pillow clay shading (MarshmallowClay), carved wood bevel (WoodenToybox),
        /// or bold comic ink outline + bubble shine (CartoonSticker).
        /// </summary>
        internal static Sprite CreateXPieceSprite(int size, XOUIThemeStyle style, Color baseColor, Color shadeColor)
        {
            Texture2D tex = NewTex(size, size);
            Color[] pixels = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.52f);
            float armLen = size * 0.30f;
            float thickness = style switch
            {
                XOUIThemeStyle.MarshmallowClay => size * 0.165f,
                XOUIThemeStyle.CartoonSticker  => size * 0.155f,
                XOUIThemeStyle.WoodenToybox    => size * 0.145f,
                _                              => size * 0.160f
            };
            float lipOffsetY = style == XOUIThemeStyle.MarshmallowClay ? size * 0.048f : size * 0.058f;
            float outlineW = style switch
            {
                XOUIThemeStyle.CartoonSticker  => size * 0.045f,
                XOUIThemeStyle.WoodenToybox    => size * 0.028f,
                XOUIThemeStyle.JellyPop        => size * 0.022f,
                _                              => 0f
            };

            Vector2 a1 = c + new Vector2(-armLen, -armLen);
            Vector2 b1 = c + new Vector2(armLen, armLen);
            Vector2 a2 = c + new Vector2(-armLen, armLen);
            Vector2 b2 = c + new Vector2(armLen, -armLen);

            Vector2 lipShift = new Vector2(0f, -lipOffsetY);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dFace = SdfCross(p, a1, b1, a2, b2, thickness);
                    float dLip = SdfCross(p - lipShift, a1, b1, a2, b2, thickness);
                    float dShape = Mathf.Min(dFace, dLip);
                    float dOuter = dShape - outlineW;

                    if (dOuter > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - dOuter);
                    Color col = ShadePiecePixel(p, c, dFace, dShape, thickness, outlineW, style, baseColor, shadeColor, isX: true, size);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }
            return FinalizeIcon(tex, pixels, size);
        }

        /// <summary>
        /// Plump 3D O donut token tailored to <paramref name="style"/>.
        /// </summary>
        internal static Sprite CreateOPieceSprite(int size, XOUIThemeStyle style, Color baseColor, Color shadeColor)
        {
            Texture2D tex = NewTex(size, size);
            Color[] pixels = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.52f);
            float radius = size * 0.31f;
            float thickness = style switch
            {
                XOUIThemeStyle.MarshmallowClay => size * 0.155f,
                XOUIThemeStyle.CartoonSticker  => size * 0.145f,
                XOUIThemeStyle.WoodenToybox    => size * 0.140f,
                _                              => size * 0.150f
            };
            float lipOffsetY = style == XOUIThemeStyle.MarshmallowClay ? size * 0.048f : size * 0.058f;
            float outlineW = style switch
            {
                XOUIThemeStyle.CartoonSticker  => size * 0.045f,
                XOUIThemeStyle.WoodenToybox    => size * 0.028f,
                XOUIThemeStyle.JellyPop        => size * 0.022f,
                _                              => 0f
            };
            Vector2 lipCenter = c + new Vector2(0f, -lipOffsetY);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dFace = Mathf.Abs(Vector2.Distance(p, c) - radius) - thickness;
                    float dLip = Mathf.Abs(Vector2.Distance(p, lipCenter) - radius) - thickness;
                    float dShape = Mathf.Min(dFace, dLip);
                    float dOuter = dShape - outlineW;

                    if (dOuter > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.8f - dOuter);
                    Color col = ShadePiecePixel(p, c, dFace, dShape, thickness, outlineW, style, baseColor, shadeColor, isX: false, size);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }
            return FinalizeIcon(tex, pixels, size);
        }

        private static float SdfCross(Vector2 p, Vector2 a1, Vector2 b1, Vector2 a2, Vector2 b2, float thickness)
        {
            float d1 = DistanceToSegment(p, a1, b1) - thickness;
            float d2 = DistanceToSegment(p, a2, b2) - thickness;
            // Smooth min slightly at intersection for plump toy-like rounding
            float k = thickness * 0.35f;
            float h = Mathf.Clamp01(0.5f + 0.5f * (d2 - d1) / k);
            return Mathf.Lerp(d2, d1, h) - k * h * (1f - h);
        }

        private static Color ShadePiecePixel(
            Vector2 p,
            Vector2 center,
            float dFace,
            float dShape,
            float thickness,
            float outlineW,
            XOUIThemeStyle style,
            Color baseColor,
            Color shadeColor,
            bool isX,
            int size)
        {
            Color deepColor = Color.Lerp(shadeColor, Color.black, 0.25f);
            Color lightColor = Color.Lerp(baseColor, Color.white, 0.38f);

            // Outer outline ring
            if (outlineW > 0.1f && dShape > -0.35f)
            {
                if (style == XOUIThemeStyle.CartoonSticker) return ComicInk;
                if (style == XOUIThemeStyle.WoodenToybox) return Color.Lerp(deepColor, Hex("#3A2010"), 0.55f);
                return Color.Lerp(shadeColor, deepColor, 0.55f);
            }

            // 3D underside depth extrusion lip
            if (dFace > 0f)
            {
                if (style == XOUIThemeStyle.CartoonSticker) return Color.Lerp(shadeColor, deepColor, 0.35f);
                if (style == XOUIThemeStyle.MarshmallowClay) return Color.Lerp(baseColor, shadeColor, 0.72f);
                return Color.Lerp(shadeColor, deepColor, 0.28f);
            }

            // Inside plump top face: compute normalized dome height (0 at edge -> 1 at spine/center)
            float depth = Mathf.Clamp01(-dFace / thickness);
            float dome = Mathf.Sqrt(Mathf.Clamp01(depth * (2f - depth)));
            float normY = Mathf.Clamp01((p.y - (center.y - size * 0.42f)) / (size * 0.84f));
            float normX = Mathf.Clamp01((p.x - (center.x - size * 0.42f)) / (size * 0.84f));

            if (style == XOUIThemeStyle.CartoonSticker)
            {
                // Crisp 2-tone cel shading + bright comic white specular bubbles
                Color body = (normY < 0.28f || depth < 0.18f)
                    ? Color.Lerp(baseColor, shadeColor, 0.28f)
                    : Color.Lerp(baseColor, lightColor, normY * 0.35f);

                float spec = EvaluatePieceSpecular(p, center, size, isX, sharp: true);
                return Color.Lerp(body, Color.white, spec * 0.92f);
            }

            if (style == XOUIThemeStyle.MarshmallowClay)
            {
                // Velvety matte-satin pillowy 3D clay - soft top-left warm light, soft bottom-right shadow
                float lightDir = Mathf.Clamp01(0.45f + (normY - 0.5f) * 0.7f - (normX - 0.5f) * 0.45f);
                Color body = Color.Lerp(shadeColor, baseColor, Mathf.SmoothStep(0f, 1f, dome * 0.8f + 0.2f));
                body = Color.Lerp(body, lightColor, dome * lightDir * 0.58f);
                return body;
            }

            if (style == XOUIThemeStyle.WoodenToybox)
            {
                // Chunky carved beveled toy block with crisp top chamfer and subtle painted sheen
                float flatTop = Mathf.SmoothStep(0.18f, 0.50f, depth);
                Color body = Color.Lerp(shadeColor, baseColor, flatTop);
                body = Color.Lerp(body, lightColor, flatTop * normY * 0.34f);
                // Subtle wood grain micro-texture
                float grain = 0.025f * Mathf.Sin(p.y * 0.42f + p.x * 0.12f);
                body = new Color(
                    Mathf.Clamp01(body.r + grain),
                    Mathf.Clamp01(body.g + grain),
                    Mathf.Clamp01(body.b + grain), 1f);
                float rimSpec = (depth > 0.22f && depth < 0.44f && normY > 0.58f) ? 0.36f : 0f;
                return Color.Lerp(body, Color.white, rimSpec);
            }

            // JELLY POP (Default Free Theme): Juicy translucent gummy-candy dome + bright pure-white specular shine!
            Color jelly = Color.Lerp(shadeColor, baseColor, Mathf.SmoothStep(0f, 1f, dome * 0.72f + normY * 0.28f));
            jelly = Color.Lerp(jelly, lightColor, Mathf.Pow(dome, 1.5f) * (0.28f + 0.36f * normY));
            // Subtle bottom inner candy glow (subsurface bounce)
            if (normY < 0.25f && depth > 0.35f)
            {
                jelly = Color.Lerp(jelly, lightColor, (1f - normY / 0.25f) * 0.22f);
            }
            float jellySpec = EvaluatePieceSpecular(p, center, size, isX, sharp: false);
            return Color.Lerp(jelly, Color.white, jellySpec * 0.90f);
        }

        private static float EvaluatePieceSpecular(Vector2 p, Vector2 c, int size, bool isX, bool sharp)
        {
            if (isX)
            {
                // Upper-left arm glossy highlight pill + upper-right tip shine dot
                Vector2 s1a = c + new Vector2(-size * 0.29f, size * 0.29f);
                Vector2 s1b = c + new Vector2(-size * 0.14f, size * 0.16f);
                float d1 = DistanceToSegment(p, s1a, s1b) - size * (sharp ? 0.036f : 0.042f);

                Vector2 s2 = c + new Vector2(size * 0.24f, size * 0.26f);
                float d2 = Vector2.Distance(p, s2) - size * (sharp ? 0.042f : 0.048f);

                float d = Mathf.Min(d1, d2);
                return sharp ? Mathf.Clamp01(0.7f - d * 0.8f) : Mathf.Clamp01(0.9f - d * 0.35f);
            }
            else
            {
                // Upper-left crescent specular highlight + tiny upper sparkle dot on O donut
                Vector2 rel = p - c;
                float r = rel.magnitude;
                float angle = Mathf.Atan2(rel.y, rel.x); // radians: PI*0.5 is top, PI*0.75 is top-left
                float targetR = size * 0.34f;
                float radDist = Mathf.Abs(r - targetR);
                float angDist = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 128f));

                float arc = Mathf.Clamp01(1f - radDist / (size * (sharp ? 0.042f : 0.052f)))
                          * Mathf.Clamp01(1f - Mathf.Max(0f, angDist - 22f) / (sharp ? 7f : 14f));

                Vector2 dotPos = c + new Vector2(size * 0.16f, size * 0.31f);
                float dot = Mathf.Clamp01((size * 0.042f - Vector2.Distance(p, dotPos)) * (sharp ? 0.85f : 0.45f));
                return Mathf.Max(arc, dot);
            }
        }

        internal static Sprite CreateRubyGemIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float strokeW = size * 0.085f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 rel = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float d = (Mathf.Abs(rel.x) * 1.1f + Mathf.Abs(rel.y)) - size * 0.44f;

                    if (d > 0.8f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.7f - d);
                    px[y * size + x] = WithAlpha((d > -strokeW) ? ColInk : ColCoral, alpha);
                }
            }
            return FinalizeIcon(tex, px, size);
        }

        internal static Sprite CreateCrescentMoonIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float strokeW = size * 0.085f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dOuter = Vector2.Distance(p, c) - size * 0.43f;
                    float dCut = Vector2.Distance(p, c + new Vector2(size * 0.20f, size * 0.12f)) - size * 0.35f;
                    float d = Mathf.Max(dOuter, -dCut);

                    if (d > 0.8f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.7f - d);
                    px[y * size + x] = WithAlpha((d > -strokeW) ? ColInk : ColLilac, alpha);
                }
            }
            return FinalizeIcon(tex, px, size);
        }

        internal static Sprite CreateNoelTreeIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#22C55E"), Hex("#FACC15"), isDiamond: true);

        internal static Sprite CreateNoelGiftIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#EF4444"), Hex("#FACC15"), isDiamond: false);

        internal static Sprite CreateLunarLanternIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#E11D48"), Hex("#F59E0B"), isDiamond: false);

        internal static Sprite CreateLunarCoinIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#F59E0B"), Hex("#FEF08A"), isDiamond: false);

        internal static Sprite CreateSpookyPumpkinIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#F97316"), Hex("#FDE047"), isDiamond: false);

        internal static Sprite CreateSpookyGhostIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#E0F2FE"), Hex("#38BDF8"), isDiamond: false);

        internal static Sprite CreateSakuraBlossomIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#F472B6"), Hex("#FEF08A"), isDiamond: true);

        internal static Sprite CreateSakuraFanIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#E11D48"), Hex("#FBCFE8"), isDiamond: true);

        internal static Sprite CreateOceanAnchorIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#2563EB"), Hex("#FACC15"), isDiamond: true);

        internal static Sprite CreateOceanShellIcon(int size)
            => CreateHolidayBadgeFallback(size, Hex("#FB7185"), Hex("#F8FAFC"), isDiamond: false);

        private static Sprite CreateHolidayBadgeFallback(int size, Color bodyCol, Color accentCol, bool isDiamond)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float strokeW = size * 0.085f;
            float coreR = size * 0.16f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 rel = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float dist = rel.magnitude;
                    float d = isDiamond
                        ? (Mathf.Abs(rel.x) + Mathf.Abs(rel.y)) - size * 0.44f
                        : dist - size * 0.42f;

                    if (d > 0.8f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.7f - d);
                    Color fill = (d > -strokeW) ? ColInk : ((dist < coreR) ? accentCol : bodyCol);
                    px[y * size + x] = WithAlpha(fill, alpha);
                }
            }
            return FinalizeIcon(tex, px, size);
        }
    }
}
