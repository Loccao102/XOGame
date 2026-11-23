using UnityEngine;
using XOPlayable.Core;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Shared palette constants, SDF/texture math helpers, and 4 full-skinned tactile 9-sliced UI surface families
    /// (Jelly Pop, Marshmallow Clay, Wooden Toybox, Cartoon Sticker).
    /// </summary>
    internal static class XOTexturePrimitives
    {
        public static readonly Color ColInk       = Hex("#0F172A"); // High contrast dark slate (9.5+:1 WCAG AAA)
        public static readonly Color ColMuted     = Hex("#334155"); // Sharp, clear Slate-700 secondary text (7+:1 WCAG AAA)
        public static readonly Color ColMint      = Hex("#4ED6A4");
        public static readonly Color ColMintEdge  = Hex("#2EA375");
        public static readonly Color ColSky       = Hex("#4FB0FF");
        public static readonly Color ColSkyEdge   = Hex("#258FDE");
        public static readonly Color ColLilac     = Hex("#A998FF");
        public static readonly Color ColLilacEdge = Hex("#8570E3");
        public static readonly Color ColPeach     = Hex("#FFA96B");
        public static readonly Color ColPeachEdge = Hex("#DE8240");
        public static readonly Color ColSun       = Hex("#FFCF5C");
        public static readonly Color ColSunEdge   = Hex("#DBA02E");
        public static readonly Color ColCoral     = Hex("#FF6F85");
        public static readonly Color ColCoralEdge = Hex("#E04B62");
        public static readonly Color ColTileEdge  = Hex("#D6DEEF");
        public static readonly Color ColCardBg    = new Color(1f, 1f, 1f, 0.94f);

        private static readonly Color ComicInkTint = new Color(0.16f, 0.19f, 0.34f, 1f);
        private static readonly Color WoodRimTint  = new Color(0.56f, 0.44f, 0.34f, 1f);

        /// <summary>
        /// Synthesizes a plump, ultra-round 3D button/pill surface matching the active <see cref="XOUIThemeStyle"/>.
        /// Neutral-bright face preserves Image.color tinting while delivering distinct gloss, clay, wood, or comic ink character.
        /// </summary>
        internal static Sprite CreateTactile3DButtonSprite(int width, int height, float baseRadius, int baseSlice, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(width, height);
            Color[] px = new Color[width * height];
            Vector2 half = new Vector2(width * 0.5f, height * 0.5f);
            bool isPill = height < width;

            float radius = style switch
            {
                XOUIThemeStyle.JellyPop        => isPill ? 36f : 38f,
                XOUIThemeStyle.MarshmallowClay => isPill ? 37f : 44f,
                XOUIThemeStyle.WoodenToybox    => isPill ? 32f : 32f,
                XOUIThemeStyle.CartoonSticker  => isPill ? 36f : 38f,
                _                              => baseRadius
            };
            radius = Mathf.Min(radius, Mathf.Min(half.x, half.y) - 3f);

            float lipHeight = style switch
            {
                XOUIThemeStyle.JellyPop        => isPill ? 9.5f : 11.5f,
                XOUIThemeStyle.MarshmallowClay => isPill ? 8.5f : 10.5f,
                XOUIThemeStyle.WoodenToybox    => isPill ? 10.0f : 12.5f,
                XOUIThemeStyle.CartoonSticker  => isPill ? 9.5f : 11.5f,
                _                              => 9.5f
            };

            float outlineW = (style == XOUIThemeStyle.CartoonSticker) ? 4.2f : (style == XOUIThemeStyle.WoodenToybox ? 2.4f : 1.6f);
            int slice = Mathf.Clamp(Mathf.CeilToInt(radius) + 4, baseSlice, Mathf.Min(width, height) / 2 - 2);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float dOuter = SdfRoundedBox(p, half - new Vector2(2f, 2f), radius);
                    if (dOuter > 0.9f)
                    {
                        px[y * width + x] = Color.clear;
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(0.75f - dOuter);
                    Vector2 pFace = new Vector2(p.x, p.y - lipHeight * 0.5f);
                    Vector2 halfFace = new Vector2(half.x - 2f - outlineW, half.y - 2f - outlineW - lipHeight * 0.5f);
                    float faceRadius = Mathf.Max(6f, radius - outlineW);
                    float dFace = SdfRoundedBox(pFace, halfFace, faceRadius);

                    Color col;
                    if (style == XOUIThemeStyle.CartoonSticker)
                    {
                        if (dOuter > -outlineW)
                        {
                            col = ComicInkTint;
                        }
                        else if (dFace <= 0f)
                        {
                            float normY = Mathf.Clamp01((pFace.y + halfFace.y) / (halfFace.y * 2f));
                            float shade = Mathf.Lerp(0.92f, 0.98f, normY);
                            // Crisp comic bubble gloss streak along upper arc
                            float gloss = EvaluateTopGlossCapsule(pFace, halfFace, faceRadius, 0.78f, 0.93f, 6.0f);
                            // Cute little top-left cartoon sparkle dot
                            Vector2 dotPos = new Vector2(-halfFace.x + faceRadius * 0.65f, halfFace.y - 13f);
                            float dot = Mathf.Clamp01((4.2f - Vector2.Distance(pFace, dotPos)) * 0.65f);
                            float shine = Mathf.Max(gloss * 0.9f, dot);
                            shade = Mathf.Lerp(shade, 1.0f, shine);
                            col = new Color(shade, shade, shade, 1f);
                        }
                        else
                        {
                            // Hard cel-shaded chunky 3D lip
                            col = new Color(0.68f, 0.70f, 0.76f, 1f);
                        }
                    }
                    else if (style == XOUIThemeStyle.MarshmallowClay)
                    {
                        if (dFace <= 0f)
                        {
                            float normY = Mathf.Clamp01((pFace.y + halfFace.y) / (halfFace.y * 2f));
                            // Soft pillowy radial dome — bright plush center-top, velvety cushioned rim
                            float edgeSoft = Mathf.Clamp01(-dFace / 18f);
                            float pillow = Mathf.Lerp(0.89f, 0.99f, Mathf.SmoothStep(0f, 1f, edgeSoft));
                            float vertical = Mathf.Lerp(0.93f, 1.01f, normY);
                            float s = Mathf.Clamp01(pillow * vertical);
                            col = new Color(s, s, Mathf.Clamp01(s + 0.008f), 1f);
                        }
                        else
                        {
                            // Soft diffused marshmallow underside shadow
                            float lipBlend = Mathf.Clamp01(dFace / lipHeight);
                            float s = Mathf.Lerp(0.84f, 0.76f, lipBlend);
                            col = new Color(s, s, Mathf.Clamp01(s + 0.02f), 1f);
                        }
                    }
                    else if (style == XOUIThemeStyle.WoodenToybox)
                    {
                        if (dOuter > -outlineW)
                        {
                            col = WoodRimTint;
                        }
                        else if (dFace <= 0f)
                        {
                            float normY = Mathf.Clamp01((pFace.y + halfFace.y) / (halfFace.y * 2f));
                            float bevel = Mathf.Clamp01(-dFace / 8f);
                            float grain = 0.018f * Mathf.Sin(y * 0.55f + Mathf.Sin(x * 0.09f) * 1.4f);
                            float s = Mathf.Lerp(0.88f, 0.98f, normY) * Mathf.Lerp(0.93f, 1.0f, bevel) + grain;
                            float gloss = EvaluateTopGlossCapsule(pFace, halfFace, faceRadius, 0.80f, 0.94f, 5.0f);
                            s = Mathf.Clamp01(Mathf.Lerp(s, 1.0f, gloss * 0.72f));
                            col = new Color(s, Mathf.Clamp01(s - 0.006f), Mathf.Clamp01(s - 0.018f), 1f);
                        }
                        else
                        {
                            // Chunky carved wooden / glazed bottom lip
                            col = new Color(0.65f, 0.61f, 0.58f, 1f);
                        }
                    }
                    else
                    {
                        // JELLY POP (Default Free Theme): Plump glossy candy toy with top specular sheen & rich 3D cushion lip
                        if (dOuter > -1.5f)
                        {
                            col = new Color(0.75f, 0.75f, 0.80f, 1f);
                        }
                        else if (dFace <= 0f)
                        {
                            float normY = Mathf.Clamp01((pFace.y + halfFace.y) / (halfFace.y * 2f));
                            float innerRim = Mathf.Clamp01(-dFace / 12f);
                            // Rich juicy dome gradient so colored jelly buttons have deep saturated bottom & glowing top
                            float body = Mathf.Lerp(0.85f, 0.97f, normY) * Mathf.Lerp(0.92f, 1.0f, innerRim);
                            // Top-rim crisp candy bounce highlight
                            if (normY > 0.76f && dFace > -5.5f)
                                body = Mathf.Max(body, 0.99f);
                            // Juicy glossy specular pill bar near top
                            float gloss = EvaluateTopGlossCapsule(pFace, halfFace, faceRadius, 0.72f, 0.91f, 7.0f);
                            // Soft bottom bounced glow along the lower curve (gives genuine translucent jelly feel!)
                            float bottomBounce = (normY < 0.16f && dFace < -4f) ? (1f - normY / 0.16f) * 0.055f : 0f;
                            float s = Mathf.Clamp01(Mathf.Lerp(body + bottomBounce, 1.0f, gloss * 0.88f));
                            col = new Color(s, s, s, 1f);
                        }
                        else
                        {
                            // Juicy darker 3D jelly cushion lip with subtle highlight strip right at the seam
                            float seam = Mathf.Clamp01(1f - dFace / 2.5f) * 0.08f;
                            float s = Mathf.Clamp01(0.66f + seam);
                            col = new Color(s, s, Mathf.Clamp01(s + 0.03f), 1f);
                        }
                    }

                    col.a = outerAlpha;
                    px[y * width + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Plump rounded card panel container matching the active <see cref="XOUIThemeStyle"/>.
        /// </summary>
        internal static Sprite CreateBeveledCardSprite(int width, int height, float baseRadius, int baseSlice, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(width, height);
            Color[] px = new Color[width * height];
            Vector2 half = new Vector2(width * 0.5f, height * 0.5f);

            float radius = style switch
            {
                XOUIThemeStyle.JellyPop        => 34f,
                XOUIThemeStyle.MarshmallowClay => 38f,
                XOUIThemeStyle.WoodenToybox    => 28f,
                XOUIThemeStyle.CartoonSticker  => 34f,
                _                              => baseRadius
            };
            int slice = Mathf.Clamp(Mathf.CeilToInt(radius) + 4, baseSlice, width / 2 - 2);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(2f, 2f), radius);
                    if (d > 0.9f)
                    {
                        px[y * width + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    float normY = (float)y / height;
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker)
                    {
                        col = (d > -3.6f) ? ComicInkTint : new Color(0.99f, 0.99f, 1.0f, 1f);
                    }
                    else if (style == XOUIThemeStyle.WoodenToybox)
                    {
                        if (d > -2.4f)
                        {
                            col = WoodRimTint;
                        }
                        else
                        {
                            float grain = 0.014f * Mathf.Sin(y * 0.45f + Mathf.Sin(x * 0.08f));
                            float s = Mathf.Clamp01(Mathf.Lerp(0.95f, 1.0f, normY) + grain);
                            col = new Color(s, Mathf.Clamp01(s - 0.004f), Mathf.Clamp01(s - 0.012f), 1f);
                        }
                    }
                    else if (style == XOUIThemeStyle.MarshmallowClay)
                    {
                        float cushion = Mathf.Clamp01(-d / 14f);
                        float s = Mathf.Lerp(0.93f, 1.0f, cushion) * Mathf.Lerp(0.97f, 1.0f, normY);
                        col = new Color(s, s, s, 1f);
                    }
                    else
                    {
                        // JellyPop plump glossy card
                        float body = Mathf.Lerp(0.94f, 1.0f, normY);
                        if (d > -2.5f && normY > 0.70f) body = 1.0f;
                        else if (d > -2.0f) body *= 0.90f;
                        col = new Color(body, body, body, 1f);
                    }

                    col.a = alpha;
                    px[y * width + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Soft recessed tray / slot matching the active <see cref="XOUIThemeStyle"/>.
        /// </summary>
        internal static Sprite CreateRecessedSlotSprite(int width, int height, float baseRadius, int baseSlice, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(width, height);
            Color[] px = new Color[width * height];
            Vector2 half = new Vector2(width * 0.5f, height * 0.5f);

            float radius = style switch
            {
                XOUIThemeStyle.MarshmallowClay => 26f,
                XOUIThemeStyle.WoodenToybox    => 20f,
                _                              => 24f
            };
            int slice = Mathf.Clamp(Mathf.CeilToInt(radius) + 3, baseSlice, width / 2 - 2);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(2f, 2f), radius);
                    if (d > 0.9f)
                    {
                        px[y * width + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    float normY = (float)y / height;
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker && d > -3.0f)
                    {
                        col = ComicInkTint;
                    }
                    else
                    {
                        float innerShadow = (normY > 0.80f) ? 0.84f : Mathf.Lerp(1.0f, 0.92f, normY);
                        if (d > -4f && normY > 0.5f) innerShadow *= 0.93f;
                        col = new Color(innerShadow, innerShadow, innerShadow, 1f);
                    }

                    col.a = alpha;
                    px[y * width + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Plump rounded Caro board cell tailored per <see cref="XOUIThemeStyle"/>:
        /// JellyPop (puffy pillowy tile), MarshmallowClay (indented concave clay slot),
        /// WoodenToybox (carved beveled ceramic-biscuit tile), CartoonSticker (bold comic-inked bubble tile).
        /// </summary>
        internal static Sprite CreateBeveledCellSprite(int size, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);

            float radius = style switch
            {
                XOUIThemeStyle.JellyPop        => 22f,
                XOUIThemeStyle.MarshmallowClay => 24f,
                XOUIThemeStyle.WoodenToybox    => 17f,
                XOUIThemeStyle.CartoonSticker  => 20f,
                _                              => 20f
            };
            int slice = Mathf.Clamp(Mathf.CeilToInt(radius) + 3, 18, size / 2 - 2);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(2f, 2f), radius);
                    if (d > 0.9f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    float normY = (float)y / size;
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker)
                    {
                        if (d > -3.2f)
                        {
                            col = ComicInkTint;
                        }
                        else
                        {
                            float lip = (normY < 0.12f) ? 0.87f : 0.99f;
                            if (normY > 0.80f && d > -9f) lip = 1.0f;
                            col = new Color(lip, lip, lip, 1f);
                        }
                    }
                    else if (style == XOUIThemeStyle.MarshmallowClay)
                    {
                        // Soft indented concave marshmallow dimple: top inner edge slightly shadowed, bottom catches light!
                        float topIndent = (normY > 0.72f) ? Mathf.Lerp(1.0f, 0.86f, (normY - 0.72f) / 0.28f) : 1.0f;
                        float edgeShadow = (d > -7f && normY > 0.45f) ? Mathf.Lerp(0.89f, 1.0f, -d / 7f) : 1.0f;
                        float bottomRim = (normY < 0.16f && d > -6f) ? 1.04f : 1.0f;
                        float s = Mathf.Clamp01(0.97f * topIndent * edgeShadow * bottomRim);
                        col = new Color(s, s, s, 1f);
                    }
                    else if (style == XOUIThemeStyle.WoodenToybox)
                    {
                        // Warm carved wooden-edge ceramic biscuit tile
                        if (d > -2.5f)
                        {
                            col = new Color(0.76f, 0.68f, 0.58f, 1f);
                        }
                        else
                        {
                            float bevel = Mathf.Clamp01(-d / 8f);
                            float lip = (normY < 0.11f) ? 0.87f : Mathf.Lerp(0.95f, 1.0f, normY);
                            float s = Mathf.Clamp01(lip * Mathf.Lerp(0.94f, 1.0f, bevel));
                            col = new Color(s, s, Mathf.Clamp01(s - 0.008f), 1f);
                        }
                    }
                    else
                    {
                        // JellyPop plump pillowy tile with soft bottom cushion lip & creamy highlight dome
                        float lip = (normY < 0.13f) ? Mathf.Lerp(0.84f, 0.95f, normY / 0.13f) : Mathf.Lerp(0.95f, 1.0f, normY);
                        float edgeSoft = Mathf.Clamp01(-d / 8f);
                        float s = Mathf.Clamp01(lip * Mathf.Lerp(0.94f, 1.0f, edgeSoft));
                        if (normY > 0.78f && d > -7f) s = 1.0f;
                        col = new Color(s, s, s, 1f);
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Smooth 9-sliced ambient drop shadow placed behind floating modern modal cards.
        /// </summary>
        internal static Sprite CreateModalShadowSprite(int size = 128)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);
            const float inset = 28f;
            const float radius = 34f;
            const int slice = 52;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(inset, inset), radius);
                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, d) / inset);
                    float alpha = t * t * t * 0.34f;
                    px[y * size + x] = new Color(0.05f, 0.08f, 0.16f, alpha);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Modern elevated floating modal card surface (silky clean body + delicate rim, zero thick muddy outer border).
        /// </summary>
        internal static Sprite CreateModalCardSprite(int size = 128, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);
            float radius = style == XOUIThemeStyle.WoodenToybox ? 30f : 38f;
            int slice = Mathf.CeilToInt(radius) + 6;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(1.5f, 1.5f), radius);
                    if (d > 0.85f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    float normY = (float)y / size;
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker && d > -3.4f)
                    {
                        col = ComicInkTint;
                    }
                    else if (style == XOUIThemeStyle.WoodenToybox && d > -2.4f)
                    {
                        col = Color.Lerp(WoodRimTint, Color.white, 0.35f);
                    }
                    else if (d > -2.0f)
                    {
                        // Subtle modern hairline border (crisp light top rim, gentle cool-neutral bottom rim)
                        float rim = Mathf.Lerp(0.89f, 0.99f, normY);
                        col = new Color(rim, rim, Mathf.Clamp01(rim + 0.01f), 1f);
                    }
                    else
                    {
                        float body = Mathf.Lerp(0.985f, 1.0f, normY);
                        col = new Color(body, body, body, 1f);
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Edge-to-edge flush modal top header cap: rounded upper corners matching <see cref="CreateModalCardSprite"/>,
        /// crisp straight bottom seam, and a refined subtle top sheen gradient.
        /// </summary>
        internal static Sprite CreateModalHeaderCapSprite(int size = 128, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);
            float radius = style == XOUIThemeStyle.WoodenToybox ? 30f : 38f;
            int topSlice = Mathf.CeilToInt(radius) + 6;
            const int bottomSlice = 8;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Extend SDF far downward so bottom corners stay perfectly crisp 90-degree edges while top corners curve seamlessly.
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    Vector2 extHalf = new Vector2(half.x - 1.5f, half.y + radius);
                    Vector2 pShift = new Vector2(p.x, p.y + radius + 1.5f);
                    float d = SdfRoundedBox(pShift, extHalf, radius);
                    if (d > 0.85f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    float normY = (float)y / size;
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker && (d > -3.4f || y < 3))
                    {
                        col = ComicInkTint;
                    }
                    else if (y < 3)
                    {
                        // Crisp refined bottom divider line
                        col = new Color(0.84f, 0.84f, 0.87f, 1f);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.90f, 1.03f, normY);
                        if (d > -3.5f && normY > 0.65f) grad = Mathf.Min(1.0f, grad + 0.04f);
                        float s = Mathf.Clamp01(grad);
                        col = new Color(s, s, s, 1f);
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(topSlice, bottomSlice, topSlice, topSlice));
        }

        /// <summary>
        /// Clean modern list-row / detail-card surface: crisp flat face, subtle hairline border, and delicate 3px bottom elevation.
        /// Replaces bulky thick 3D button slabs inside scrollable lists.
        /// </summary>
        internal static Sprite CreateModalSoftCardSprite(int size = 96, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);
            float radius = style == XOUIThemeStyle.WoodenToybox ? 20f : 26f;
            int slice = Mathf.CeilToInt(radius) + 4;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float dOuter = SdfRoundedBox(p, half - new Vector2(1.5f, 1.5f), radius);
                    if (dOuter > 0.85f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - dOuter);
                    float normY = (float)y / size;
                    Vector2 pFace = new Vector2(p.x, p.y - 2.0f);
                    Vector2 halfFace = new Vector2(half.x - 3.2f, half.y - 4.0f);
                    float dFace = SdfRoundedBox(pFace, halfFace, Mathf.Max(6f, radius - 2f));
                    Color col;

                    if (style == XOUIThemeStyle.CartoonSticker && dOuter > -3.0f)
                    {
                        col = ComicInkTint;
                    }
                    else if (dFace <= 0f)
                    {
                        float s = Mathf.Lerp(0.975f, 1.0f, normY);
                        col = new Color(s, s, s, 1f);
                    }
                    else
                    {
                        // Subtle hairline edge + refined 3px bottom elevation shadow
                        float edge = (normY < 0.25f) ? 0.85f : 0.90f;
                        col = new Color(edge, edge, Mathf.Clamp01(edge + 0.015f), 1f);
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>
        /// Airy flat-tinted scroll canvas / tray with a delicate hairline rim (zero heavy 2010 inset bevel shadow).
        /// </summary>
        internal static Sprite CreateModalTraySprite(int size = 96, XOUIThemeStyle style = XOUIThemeStyle.JellyPop)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            Vector2 half = new Vector2(size * 0.5f, size * 0.5f);
            float radius = style == XOUIThemeStyle.WoodenToybox ? 20f : 26f;
            int slice = Mathf.CeilToInt(radius) + 4;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float d = SdfRoundedBox(p, half - new Vector2(1.5f, 1.5f), radius);
                    if (d > 0.85f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.75f - d);
                    Color col;
                    if (style == XOUIThemeStyle.CartoonSticker && d > -2.6f)
                        col = Color.Lerp(ComicInkTint, Color.white, 0.55f);
                    else if (d > -2.0f)
                        col = new Color(0.91f, 0.92f, 0.95f, 1f);
                    else
                        col = Color.white;

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        private static float EvaluateTopGlossCapsule(Vector2 pFace, Vector2 halfFace, float faceRadius, float yMinFrac, float yMaxFrac, float glossRadius)
        {
            float yCenter = Mathf.Lerp(-halfFace.y, halfFace.y, (yMinFrac + yMaxFrac) * 0.5f);
            float halfH = Mathf.Max(2f, halfFace.y * (yMaxFrac - yMinFrac));
            float halfW = Mathf.Max(8f, halfFace.x - Mathf.Max(faceRadius * 0.55f, 16f));
            Vector2 gp = new Vector2(pFace.x, pFace.y - yCenter);
            float d = SdfRoundedBox(gp, new Vector2(halfW, halfH), Mathf.Min(glossRadius, halfH));
            return Mathf.Clamp01(0.8f - d * 0.55f);
        }

        internal static Sprite CreateRoundedRectSprite(int width, int height, float radius, int borderSlice)
        {
            Texture2D tex = NewTex(width, height);
            Color[] pixels = new Color[width * height];
            Vector2 halfSize = new Vector2(width * 0.5f, height * 0.5f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - halfSize.x, y + 0.5f - halfSize.y);
                    float dist = SdfRoundedBox(p, halfSize - new Vector2(1f, 1f), radius);
                    float alpha = Mathf.Clamp01(0.6f - dist);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(borderSlice, borderSlice, borderSlice, borderSlice));
        }

        internal static Sprite CreateVerticalFadeSprite(int height)
        {
            Texture2D tex = NewTex(1, height);
            Color[] pixels = new Color[height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                pixels[y] = new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>White tile with a 2px line along its left and bottom edges, meant to be tiled (Image.Type.Tiled) as a faint graph-paper backdrop.</summary>
        internal static Sprite CreateGridTileSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool line = x < 2 || y < 2;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, line ? 1f : 0f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        internal static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] pixels = new Color[size * size];
            float center = size * 0.5f;
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - d + 0.75f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateHintTargetSprite(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] pixels = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.42f;
            float thickness = size * 0.065f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dist = Vector2.Distance(p, c);
                    float ring = Mathf.Abs(dist - radius) - thickness;
                    float centerDot = dist - (size * 0.10f);
                    float d = Mathf.Min(ring, centerDot);

                    float alpha = Mathf.Clamp01(0.8f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            return FinalizeIcon(tex, pixels, size);
        }

        internal static Texture2D NewTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        internal static Sprite FinalizeIcon(Texture2D tex, Color[] px, int size)
        {
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static float SdfRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (b - new Vector2(r, r));
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        internal static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        internal static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (hex.StartsWith("#")) hex = hex.Substring(1);
            if (hex.Length == 6 &&
                uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out uint rgb))
            {
                float r = ((rgb >> 16) & 0xFF) / 255f;
                float g = ((rgb >> 8) & 0xFF) / 255f;
                float b = (rgb & 0xFF) / 255f;
                return new Color(r, g, b, 1f);
            }
            if (hex.Length == 8 &&
                uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out uint rgba))
            {
                float r = ((rgba >> 24) & 0xFF) / 255f;
                float g = ((rgba >> 16) & 0xFF) / 255f;
                float b = ((rgba >> 8) & 0xFF) / 255f;
                float a = (rgba & 0xFF) / 255f;
                return new Color(r, g, b, a);
            }
            return Color.white;
        }

        internal static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
