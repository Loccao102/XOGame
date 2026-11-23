using System;
using System.Collections.Generic;
using UnityEngine;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Procedural high-DPI collectible card, ribbon scroll, gem badge, golden medallion,
    /// illustrated biome backdrop, and dashed mini-card sprites for the Option B "Boss Trading Card"
    /// Tower of Champions modal. Cached lazily at runtime with zero PNG payload cost.
    /// </summary>
    public static class XOTowerCardAssets
    {
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(16);
        private static readonly Dictionary<int, Sprite> _biomeCache = new Dictionary<int, Sprite>(10);

        public static Sprite TradingCardFrameSprite => GetOrBuild("tc_frame", () => BuildTradingCardFrame(128, 128));
        public static Sprite RibbonBannerSprite     => GetOrBuild("tc_ribbon", () => BuildRibbonBanner(256, 76));
        public static Sprite EloGemBadgeSprite      => GetOrBuild("tc_elo_gem", () => BuildEloGemBadge(112));
        public static Sprite FloorMedallionSprite   => GetOrBuild("tc_floor_medal", () => BuildFloorMedallion(104));
        public static Sprite DashedRelicCardSprite  => GetOrBuild("tc_dashed_relic", () => BuildDashedRelicCard(128, 160));
        public static Sprite FiveDotRuleIconSprite  => GetOrBuild("tc_five_dots", () => BuildFiveDotRuleIcon(72, 52));
        public static Sprite AvatarRingGlowSprite   => GetOrBuild("tc_avatar_glow", () => BuildAvatarRingGlow(112));
        public static Sprite CheckmarkBadgeSprite   => GetOrBuild("tc_check_badge", () => BuildCheckmarkBadge(48));

        /// <summary>
        /// Returns the collectible trading-card border tint for a 1-based Tower floor tier:
        /// F1-3 Mint, F4-6 Sky, F7-9 Violet, F10 Imperial Gold.
        /// </summary>
        public static Color GetTierBorderColor(int floorNumber)
        {
            if (floorNumber >= 10) return Hex("#FBBF24"); // Gold Summit
            if (floorNumber >= 7)  return Hex("#A78BFA"); // Royal Violet
            if (floorNumber >= 4)  return Hex("#38BDF8"); // Radiant Sky
            return Hex("#4ED6A4");                        // Verdant Mint
        }

        /// <summary>
        /// Builds and caches a bespoke pastel storybook biome landscape sprite (sky, fluffy clouds,
        /// layered rolling hills, sparkles) tailored to each of the 10 Tower floors.
        /// </summary>
        public static Sprite GetBiomeBackdropSprite(Color biomeAccent, int floorNumber)
        {
            int key = Mathf.Clamp(floorNumber, 1, 10);
            if (_biomeCache.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }

            Sprite built = BuildBiomeBackdrop(256, 176, biomeAccent, key);
            built.name = $"tc_biome_f{key:00}";
            _biomeCache[key] = built;
            return built;
        }

        private static Sprite GetOrBuild(string key, Func<Sprite> builder)
        {
            if (_cache.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }
            Sprite created = builder();
            created.name = key;
            _cache[key] = created;
            return created;
        }

        private static Sprite BuildTradingCardFrame(int w, int h)
        {
            Texture2D tex = NewTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            float outerR = 26f;
            float innerR = 16f;
            float frameThick = 14f;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float dOuter = SdfRoundedBox(p, half - new Vector2(2f, 2f), outerR);
                    if (dOuter > 1f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - dOuter);
                    float dBorder = SdfRoundedBox(p, half - new Vector2(5f, 5f), outerR - 3f);
                    float dInner = SdfRoundedBox(p, half - new Vector2(frameThick, frameThick), innerR);

                    // Neutral bright white/silver shading so Image.color cleanly tints the tier frame.
                    Color col = Color.Lerp(new Color(0.84f, 0.87f, 0.90f, 1f), Color.white, Mathf.Clamp01(ny * 0.95f + 0.12f));

                    // Glossy upper bevel & subtle bottom edge lip
                    if (ny > 0.86f && dBorder < 0f)
                    {
                        col = Color.Lerp(col, Color.white, 0.45f);
                    }
                    else if (ny < 0.10f)
                    {
                        col = Color.Lerp(col, new Color(0.68f, 0.72f, 0.76f, 1f), 0.42f);
                    }

                    // Crisp dark outer rim
                    if (dBorder > -0.6f)
                    {
                        float rimT = Mathf.Clamp01((dBorder + 0.6f) / 1.4f);
                        col = Color.Lerp(col, new Color(0.54f, 0.58f, 0.64f, 1f), rimT * 0.85f);
                    }

                    // Inner recessed highlight ring right where inner card face sits
                    if (dInner < 1.5f && dInner > -2.5f)
                    {
                        float innerEdge = 1f - Mathf.Clamp01(Mathf.Abs(dInner + 0.5f) / 2f);
                        col = Color.Lerp(col, new Color(0.70f, 0.74f, 0.78f, 1f), innerEdge * 0.55f);
                    }

                    col.a = alpha;
                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(36f, 36f, 36f, 36f));
        }

        private static Sprite BuildBiomeBackdrop(int w, int h, Color accent, int floorNumber)
        {
            Texture2D tex = NewTex(w, h);
            Color[] px = new Color[w * h];

            Color skyTop = Color.Lerp(accent, Color.white, 0.72f);
            Color skyBot = Color.Lerp(accent, new Color(1f, 0.99f, 0.92f, 1f), 0.86f);
            Color farHill = Color.Lerp(accent, Color.white, 0.45f);
            Color nearHill = Color.Lerp(accent, new Color(0.95f, 1f, 0.92f, 1f), 0.16f);
            Color outlineHill = Color.Lerp(accent, new Color(0.18f, 0.25f, 0.30f, 1f), 0.32f);

            float phase = floorNumber * 1.17f;

            Vector3[] clouds =
            {
                new Vector3(w * 0.22f, h * 0.78f, 24f),
                new Vector3(w * 0.31f, h * 0.81f, 18f),
                new Vector3(w * 0.78f, h * 0.74f, 22f),
                new Vector3(w * 0.86f, h * 0.72f, 16f)
            };

            Vector2[] sparks =
            {
                new Vector2(w * 0.12f, h * 0.22f),
                new Vector2(w * 0.24f, h * 0.14f),
                new Vector2(w * 0.34f, h * 0.28f),
                new Vector2(w * 0.68f, h * 0.20f),
                new Vector2(w * 0.82f, h * 0.26f),
                new Vector2(w * 0.90f, h * 0.14f),
                new Vector2(w * 0.16f, h * 0.60f),
                new Vector2(w * 0.85f, h * 0.56f)
            };

            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            float cornerR = 16f;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float dBox = SdfRoundedBox(p, half - new Vector2(1.5f, 1.5f), cornerR);
                    if (dBox > 1f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float alpha = Mathf.Clamp01(0.6f - dBox);

                    Color col = Color.Lerp(skyBot, skyTop, Mathf.Pow(ny, 0.85f));

                    float sunDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.50f, 0.64f));
                    float sunHalo = Mathf.Clamp01(1f - sunDist / 0.55f);
                    col = Color.Lerp(col, new Color(1f, 1f, 0.96f, 1f), sunHalo * sunHalo * 0.42f);

                    for (int c = 0; c < clouds.Length; c++)
                    {
                        float cd = Vector2.Distance(new Vector2(x, y), new Vector2(clouds[c].x, clouds[c].y)) - clouds[c].z;
                        if (cd < 2f)
                        {
                            float ca = Mathf.Clamp01((1.5f - cd) / 3.5f) * 0.68f;
                            col = Color.Lerp(col, Color.white, ca);
                        }
                    }

                    float farY = 0.36f + 0.09f * Mathf.Sin(nx * 5.2f + phase) + 0.04f * Mathf.Cos(nx * 9.5f - phase);
                    float dFar = (ny - farY) * h;
                    if (dFar < 2f)
                    {
                        float tFar = Mathf.Clamp01((1.5f - dFar) / 2.5f);
                        Color fhCol = Color.Lerp(farHill, skyBot, Mathf.Clamp01(ny * 0.5f));
                        col = Color.Lerp(col, fhCol, tFar);
                    }

                    float nearY = 0.25f + 0.08f * Mathf.Cos(nx * 4.4f - phase * 0.8f) + 0.03f * Mathf.Sin(nx * 11f + phase);
                    float dNear = (ny - nearY) * h;
                    if (dNear < 2f)
                    {
                        float tNear = Mathf.Clamp01((1.5f - dNear) / 2.5f);
                        Color nhCol = Color.Lerp(Color.Lerp(nearHill, outlineHill, 0.14f), nearHill, Mathf.Clamp01(ny / Mathf.Max(0.01f, nearY)));
                        col = Color.Lerp(col, nhCol, tNear);
                    }

                    for (int s = 0; s < sparks.Length; s++)
                    {
                        float sd = Vector2.Distance(new Vector2(x, y), sparks[s]);
                        if (sd < 4.5f)
                        {
                            float petal = Mathf.Clamp01((4.2f - sd) / 1.8f);
                            Color sparkCol = sd < 1.8f ? Hex("#FCD34D") : Color.white;
                            col = Color.Lerp(col, sparkCol, petal * 0.88f);
                        }
                    }

                    if (dBox > -2.6f)
                    {
                        float rim = Mathf.Clamp01((dBox + 2.6f) / 1.8f);
                        col = Color.Lerp(col, Hex("#D9B878"), rim * 0.65f);
                    }

                    col.a = alpha;
                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRibbonBanner(int w, int h)
        {
            Texture2D tex = NewTex(w, h);
            Color[] px = new Color[w * h];
            Color creamTop = Hex("#FFFDF2");
            Color creamBot = Hex("#F8E9C2");
            Color tailCol  = Hex("#EDD398");
            Color rimCol   = Hex("#C59A45");
            Color foldShadow = Hex("#B88B38");

            float centerHalfW = w * 0.39f;
            float centerHalfH = h * 0.40f;
            float cx = w * 0.5f;
            float cy = h * 0.54f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float pxX = x + 0.5f;
                    float pxY = y + 0.5f;
                    float ax = Mathf.Abs(pxX - cx);
                    float ay = pxY - cy;

                    float arch = (1f - Mathf.Clamp01((ax / centerHalfW) * (ax / centerHalfW))) * 5.5f;
                    float dMain = SdfRoundedBox(new Vector2(ax, ay - arch), new Vector2(centerHalfW, centerHalfH), 10f);

                    Color col = Color.clear;

                    float tailInnerX = centerHalfW - 12f;
                    float tailOuterX = w * 0.485f;
                    float tailCy = cy - 7f;
                    float tailHalfH = h * 0.30f;
                    if (ax >= tailInnerX && ax <= tailOuterX && Mathf.Abs(pxY - tailCy) <= tailHalfH + 2f)
                    {
                        float notchDepth = 15f * (1f - Mathf.Clamp01(Mathf.Abs(pxY - tailCy) / tailHalfH));
                        float dTailX = ax - (tailOuterX - notchDepth);
                        float dTailY = Mathf.Abs(pxY - tailCy) - tailHalfH;
                        float dTail = Mathf.Max(dTailX, dTailY);
                        if (dTail < 1f)
                        {
                            float ta = Mathf.Clamp01(0.6f - dTail);
                            Color tc = tailCol;
                            if (ax < tailInnerX + 14f)
                            {
                                tc = Color.Lerp(tc, foldShadow, 0.38f);
                            }
                            if (dTail > -2.4f)
                            {
                                tc = Color.Lerp(tc, rimCol, Mathf.Clamp01((dTail + 2.4f) / 1.5f));
                            }
                            tc.a = ta;
                            col = tc;
                        }
                    }

                    if (dMain < 1f)
                    {
                        float ma = Mathf.Clamp01(0.6f - dMain);
                        float gradT = Mathf.Clamp01((ay - arch + centerHalfH) / (2f * centerHalfH));
                        Color mc = Color.Lerp(creamBot, creamTop, gradT);
                        if (dMain > -2.8f)
                        {
                            mc = Color.Lerp(mc, rimCol, Mathf.Clamp01((dMain + 2.8f) / 1.6f));
                        }
                        else if (dMain > -5.0f && gradT > 0.5f)
                        {
                            mc = Color.Lerp(mc, Color.white, 0.35f);
                        }
                        mc.a = ma;
                        col = AlphaBlend(col, mc);
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(62f, 14f, 62f, 14f));
        }

        private static Sprite BuildEloGemBadge(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float r = size * 0.44f;

            Color topLight = Hex("#BAE6FD");
            Color midSky   = Hex("#38BDF8");
            Color deepBlue = Hex("#2563EB");
            Color rimDark  = Hex("#1E3A8A");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / r;
                    float dy = (y + 0.5f - half) / r;

                    float dDiamond = (Mathf.Abs(dx) * 1.05f + Mathf.Abs(dy) * 0.96f - 0.96f) * r;
                    float dCircle = (Mathf.Sqrt(dx * dx + dy * dy) - 1.02f) * r;
                    float d = Mathf.Max(dDiamond, dCircle * 0.35f);

                    if (d > 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.7f - d);
                    Color col;
                    if (dy > 0.12f)
                    {
                        col = dx < 0f ? Color.Lerp(midSky, topLight, 0.72f) : Color.Lerp(midSky, topLight, 0.38f);
                    }
                    else
                    {
                        col = dx < 0f ? Color.Lerp(deepBlue, midSky, 0.45f) : deepBlue;
                    }

                    float dInner = (Mathf.Abs(dx) * 1.05f + Mathf.Abs(dy) * 0.96f - 0.68f) * r;
                    if (dInner < 0f)
                    {
                        col = Color.Lerp(deepBlue, midSky, Mathf.Clamp01((dy + 0.7f) * 0.75f));
                    }
                    else if (Mathf.Abs(dInner) < 1.6f)
                    {
                        col = Color.Lerp(col, Color.white, 0.38f);
                    }

                    if (d > -3.2f)
                    {
                        col = Color.Lerp(col, rimDark, Mathf.Clamp01((d + 3.2f) / 1.8f));
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildFloorMedallion(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float rOuter = size * 0.45f;
            float rInner = size * 0.35f;

            Color goldTop = Hex("#FEF08A");
            Color goldMid = Hex("#FACC15");
            Color goldBot = Hex("#EA9B10");
            Color rimDark = Hex("#92400E");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float dOuter = dist - rOuter;
                    if (dOuter > 1f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - dOuter);
                    float ny = Mathf.Clamp01((dy + rOuter) / (2f * rOuter));
                    Color col = Color.Lerp(goldBot, goldTop, ny);

                    if (dist > rInner)
                    {
                        col = Color.Lerp(goldMid, Color.white, ny * 0.45f);
                    }
                    else
                    {
                        col = Color.Lerp(goldBot, goldTop, Mathf.Clamp01(ny * 0.85f + 0.08f));
                    }

                    float dRing = Mathf.Abs(dist - rInner);
                    if (dRing < 2.2f)
                    {
                        col = Color.Lerp(col, Hex("#B45309"), (1f - dRing / 2.2f) * 0.65f);
                    }

                    if (dOuter > -3.0f)
                    {
                        col = Color.Lerp(col, rimDark, Mathf.Clamp01((dOuter + 3.0f) / 1.8f));
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildDashedRelicCard(int w, int h)
        {
            Texture2D tex = NewTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            float outerR = 20f;
            float dashInset = 10f;
            float dashR = 13f;

            Color cardFill = Hex("#F5EBD6");
            Color cardRim  = Hex("#E3D4B7");
            Color dashCol  = Hex("#C5B18B");

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half.x, y + 0.5f - half.y);
                    float dOuter = SdfRoundedBox(p, half - new Vector2(2f, 2f), outerR);
                    if (dOuter > 1f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - dOuter);
                    Color col = cardFill;

                    if (dOuter > -2.2f)
                    {
                        col = Color.Lerp(col, cardRim, Mathf.Clamp01((dOuter + 2.2f) / 1.6f));
                    }

                    float dDash = Mathf.Abs(SdfRoundedBox(p, half - new Vector2(dashInset, dashInset), dashR));
                    if (dDash < 1.9f)
                    {
                        float perimCoord = (Mathf.Abs(p.x) > half.x - dashInset - dashR) ? p.y : p.x;
                        float pattern = Mathf.Sin(perimCoord * 0.42f);
                        if (pattern > -0.15f)
                        {
                            float dt = Mathf.Clamp01((1.9f - dDash) / 1.1f);
                            col = Color.Lerp(col, dashCol, dt * 0.92f);
                        }
                    }

                    col.a = alpha;
                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(26f, 26f, 26f, 26f));
        }

        private static Sprite BuildFiveDotRuleIcon(int w, int h)
        {
            Texture2D tex = NewTex(w, h);
            Color[] px = new Color[w * h];
            Color dotCol = Hex("#7C5A2B");
            Color lineCol = Hex("#B88E4A");

            Vector2[] dots =
            {
                new Vector2(12f, 36f),
                new Vector2(24f, 36f),
                new Vector2(36f, 36f),
                new Vector2(48f, 26f),
                new Vector2(60f, 16f),
                new Vector2(12f, 16f),
                new Vector2(24f, 16f),
                new Vector2(36f, 16f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Color col = Color.clear;

                    float dLine1 = DistToSegment(p, new Vector2(12f, 36f), new Vector2(36f, 36f));
                    float dLine2 = DistToSegment(p, new Vector2(36f, 36f), new Vector2(60f, 16f));
                    float dLine3 = DistToSegment(p, new Vector2(12f, 16f), new Vector2(36f, 16f));
                    float dLine = Mathf.Min(dLine1, Mathf.Min(dLine2, dLine3));
                    if (dLine < 2.2f)
                    {
                        float la = Mathf.Clamp01((2.2f - dLine) / 1.2f);
                        col = new Color(lineCol.r, lineCol.g, lineCol.b, la);
                    }

                    for (int i = 0; i < dots.Length; i++)
                    {
                        float dd = Vector2.Distance(p, dots[i]) - 4.4f;
                        if (dd < 1f)
                        {
                            float da = Mathf.Clamp01(0.6f - dd);
                            Color dc = new Color(dotCol.r, dotCol.g, dotCol.b, da);
                            col = AlphaBlend(col, dc);
                        }
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildAvatarRingGlow(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float maxR = size * 0.49f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / maxR;
                    float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 1.8f) * 0.92f;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCheckmarkBadge(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float r = size * 0.44f;

            Color emerald = Hex("#10B981");
            Vector2 pA = new Vector2(size * 0.28f, size * 0.49f);
            Vector2 pB = new Vector2(size * 0.44f, size * 0.33f);
            Vector2 pC = new Vector2(size * 0.72f, size * 0.66f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dCircle = Vector2.Distance(p, new Vector2(half, half)) - r;
                    if (dCircle > 1f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - dCircle);
                    Color col = emerald;
                    if (dCircle > -3.0f)
                    {
                        col = Color.Lerp(col, Color.white, Mathf.Clamp01((dCircle + 3.0f) / 1.5f));
                    }

                    float dCheck = Mathf.Min(DistToSegment(p, pA, pB), DistToSegment(p, pB, pC)) - 2.6f;
                    if (dCheck < 1f)
                    {
                        col = Color.Lerp(col, Color.white, Mathf.Clamp01(0.6f - dCheck));
                    }

                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            return tex;
        }

        private static float SdfRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (b - new Vector2(r, r));
            Vector2 maxQ = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return maxQ.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float h = denom > 0.0001f ? Mathf.Clamp01(Vector2.Dot(pa, ba) / denom) : 0f;
            return (pa - ba * h).magnitude;
        }

        private static Color AlphaBlend(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
