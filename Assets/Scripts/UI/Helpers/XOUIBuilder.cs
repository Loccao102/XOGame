using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Shared UGUI factory helpers for creating modern floating modals, hero dialogs, centered CTA buttons,
    /// ghost secondary actions, info chips, scroll trays, and theme-aware surfaces.
    /// </summary>
    public static class XOUIBuilder
    {
        public static readonly Color ModalSurfaceIvory = new Color(1.0f, 0.996f, 0.988f, 1.0f);
        public static readonly Color ModalTrayMist     = new Color(0.953f, 0.962f, 0.982f, 1.0f);
        public static readonly Color GhostBtnFill      = new Color(0.925f, 0.942f, 0.968f, 1.0f);

        /// <summary>Loads the default rounded UI font (Fredoka) with built-in and OS fallbacks.</summary>
        public static Font LoadDefaultFont()
        {
            Font custom = Resources.Load<Font>("Fonts/Fredoka");
            if (custom != null) return custom;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            return font;
        }

        /// <summary>Creates a child UI GameObject with a full-stretch <see cref="RectTransform"/>.</summary>
        public static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        /// <summary>Creates a non-raycasting <see cref="Text"/> element styled with high-contrast ink.</summary>
        public static Text CreateText(RectTransform parent, Font font, string content, int fontSize, FontStyle style, TextAnchor align)
        {
            GameObject go = CreateUIObject("Text", parent);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            // Fredoka SemiBold (600) is pre-weighted; avoid Unity FreeType synthetic faux-bold emboldening which distorts rounded curves.
            FontStyle cleanStyle = style == FontStyle.Bold
                ? FontStyle.Normal
                : (style == FontStyle.BoldAndItalic ? FontStyle.Italic : style);
            txt.fontStyle = cleanStyle;
            txt.alignment = align;
            txt.color = XOProceduralAssets.ColInk;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            return txt;
        }

        /// <summary>Creates an anchored icon <see cref="Image"/> with preserved aspect ratio.</summary>
        public static Image CreateIconImage(RectTransform parent, Sprite sprite, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = CreateUIObject("Icon", parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Creates a tactile 3D rounded button with label text and press feedback.</summary>
        public static Button Create3DButton(RectTransform parent, Font font, string label, Vector2 size, Color bgColor, Color textColor, int fontSize)
        {
            GameObject btnObj = CreateUIObject("Btn_" + SanitizeName(label), parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = XOProceduralAssets.Button3DSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btnObj.AddComponent<XOButtonFeedback>();

            Text txt = CreateText(rt, font, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.color = textColor;
            txt.rectTransform.offsetMin = new Vector2(12f, 6f);
            txt.rectTransform.offsetMax = new Vector2(-12f, -2f);
            return btn;
        }

        /// <summary>
        /// Creates a tactile 3D button with a leading icon. For wide CTA buttons (or when <paramref name="centerContent"/> is true),
        /// groups the icon and label together cleanly in the horizontal center instead of pinning the icon awkwardly to the far-left wall.
        /// </summary>
        public static Button CreateIcon3DButton(RectTransform parent, Font font, Sprite icon, string label, Vector2 size, Color bgColor, Color textColor, int fontSize, bool? centerContent = null)
        {
            bool useCentered = centerContent ?? (size.x >= 280f);
            if (useCentered)
            {
                return CreateModernIconButton(parent, font, icon, label, size, bgColor, textColor, fontSize);
            }

            Button btn = Create3DButton(parent, font, label, size, bgColor, textColor, fontSize);
            RectTransform rt = btn.GetComponent<RectTransform>();

            float iconSize = Mathf.Clamp(size.y * 0.56f, 26f, 64f);
            float leftMargin = Mathf.Max(16f, size.y * 0.24f);
            Image ico = CreateIconImage(rt, icon, new Vector2(0f, 0.5f), new Vector2(leftMargin + iconSize * 0.5f, 1f), new Vector2(iconSize, iconSize));
            ico.name = "BtnIcon";

            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.alignment = TextAnchor.MiddleCenter;
                txt.rectTransform.offsetMin = new Vector2(leftMargin + iconSize + 6f, 4f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -2f);
            }
            return btn;
        }

        /// <summary>
        /// Creates a modern CTA button whose icon and label stay tightly grouped and optically centered at any width (Mobile or PC).
        /// </summary>
        public static Button CreateModernIconButton(RectTransform parent, Font font, Sprite icon, string label, Vector2 size, Color bgColor, Color textColor, int fontSize, bool softSurface = false)
        {
            GameObject btnObj = CreateUIObject("Btn_" + SanitizeName(label), parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = softSurface ? XOProceduralAssets.ModalSoftCardSprite : XOProceduralAssets.Button3DSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btnObj.AddComponent<XOButtonFeedback>();

            GameObject row = CreateUIObject("ContentRow", rt);
            RectTransform rowRT = row.GetComponent<RectTransform>();
            rowRT.offsetMin = new Vector2(18f, softSurface ? 6f : 10f);
            rowRT.offsetMax = new Vector2(-18f, -4f);

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            float iconSize = Mathf.Clamp(size.y * 0.52f, 28f, 54f);
            GameObject icoObj = CreateUIObject("BtnIcon", rowRT);
            LayoutElement icoLE = icoObj.AddComponent<LayoutElement>();
            icoLE.minWidth = iconSize;
            icoLE.preferredWidth = iconSize;
            icoLE.minHeight = iconSize;
            icoLE.preferredHeight = iconSize;
            Image ico = icoObj.AddComponent<Image>();
            ico.sprite = icon;
            ico.preserveAspect = true;
            ico.raycastTarget = false;

            Text txt = CreateText(rowRT, font, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.color = textColor;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(18, fontSize - 10);
            txt.resizeTextMaxSize = fontSize;
            LayoutElement txtLE = txt.gameObject.AddComponent<LayoutElement>();
            txtLE.minWidth = 40f;
            txtLE.flexibleWidth = 0f;
            txtLE.preferredHeight = Mathf.Max(36f, size.y - 20f);

            return btn;
        }

        /// <summary>
        /// Creates a subtle modern secondary/dismiss button (soft flat surface, clean slate label) that never competes visually with the Primary CTA.
        /// </summary>
        public static Button CreateModernGhostButton(RectTransform parent, Font font, string label, Vector2 size, int fontSize = 28, Color? bgColor = null, Color? textColor = null)
        {
            GameObject btnObj = CreateUIObject("GhostBtn_" + SanitizeName(label), parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = XOProceduralAssets.ModalSoftCardSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor ?? GhostBtnFill;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btnObj.AddComponent<XOButtonFeedback>();

            Text txt = CreateText(rt, font, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.color = textColor ?? XOUIColors.Slate700;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(18, fontSize - 8);
            txt.resizeTextMaxSize = fontSize;
            txt.rectTransform.offsetMin = new Vector2(16f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-16f, -2f);
            return btn;
        }

        /// <summary>Finds the icon transform inside either a legacy or modern centered icon button and attaches a gentle pulse.</summary>
        public static XOPulseAnim AttachButtonIconPulse(Button btn, float tiltDegrees = 6f)
        {
            if (btn == null) return null;
            Transform ico = btn.transform.Find("ContentRow/BtnIcon");
            if (ico == null) ico = btn.transform.Find("BtnIcon");
            if (ico == null) return null;
            XOPulseAnim pulse = ico.GetComponent<XOPulseAnim>();
            if (pulse == null) pulse = ico.gameObject.AddComponent<XOPulseAnim>();
            pulse.tiltDegrees = tiltDegrees;
            return pulse;
        }

        /// <summary>Creates a clean modern pastel chip with a crisp leading icon and short label (for reward/perk highlights inside dialogs).</summary>
        public static GameObject CreateInfoChip(RectTransform parent, Font font, Sprite icon, string label, Color bgColor, Color textColor, float height = 56f, int fontSize = 24)
        {
            GameObject chip = CreateUIObject("InfoChip_" + SanitizeName(label), parent);
            LayoutElement chipLE = chip.AddComponent<LayoutElement>();
            chipLE.minHeight = height;
            chipLE.preferredHeight = height;

            Image bg = chip.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.PillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = false;

            HorizontalLayoutGroup hlg = chip.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 20, 6, 6);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (icon != null)
            {
                float icoDim = Mathf.Clamp(height * 0.58f, 24f, 38f);
                GameObject icoObj = CreateUIObject("ChipIcon", chip.transform);
                LayoutElement icoLE = icoObj.AddComponent<LayoutElement>();
                icoLE.minWidth = icoDim;
                icoLE.preferredWidth = icoDim;
                icoLE.minHeight = icoDim;
                icoLE.preferredHeight = icoDim;
                Image icoImg = icoObj.AddComponent<Image>();
                icoImg.sprite = icon;
                icoImg.preserveAspect = true;
                icoImg.raycastTarget = false;
            }

            Text txt = CreateText(chip.GetComponent<RectTransform>(), font, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.color = textColor;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(17, fontSize - 7);
            txt.resizeTextMaxSize = fontSize;
            LayoutElement txtLE = txt.gameObject.AddComponent<LayoutElement>();
            txtLE.minWidth = 36f;
            txtLE.preferredHeight = height - 12f;

            return chip;
        }

        /// <summary>Creates a compact status pill badge (e.g., Cleared / Locked) anchored on the right side of a row.</summary>
        public static GameObject CreatePillBadge(RectTransform parent, Font font, string label, Color bgColor, Color textColor, Vector2? anchoredPos = null, Vector2? size = null)
        {
            GameObject badge = CreateUIObject("StatusBadge", parent);
            RectTransform rt = badge.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            rt.anchoredPosition = anchoredPos ?? new Vector2(-16f, 0f);
            rt.sizeDelta = size ?? new Vector2(156f, 54f);

            Image bg = badge.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.PillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = false;

            Text txt = CreateText(rt, font, label, 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 19;
            txt.resizeTextMaxSize = 26;
            txt.color = textColor;
            return badge;
        }

        /// <summary>
        /// Creates a modern floating modal shell: translucent twilight scrim, soft ambient drop shadow,
        /// and a silky warm-ivory elevated card surface (zero clunky double-box outer rim).
        /// </summary>
        public static GameObject CreateModalBackdrop(string name, Transform canvasTransform, out RectTransform cardRT, Action onBackdropDismiss = null)
        {
            GameObject root = CreateUIObject(name, canvasTransform);
            Image backdrop = root.AddComponent<Image>();
            backdrop.color = new Color(0.05f, 0.08f, 0.16f, 0.74f);

            if (onBackdropDismiss != null)
            {
                GameObject dismissArea = CreateUIObject("BackdropDismiss", root.transform);
                Image hitImg = dismissArea.AddComponent<Image>();
                hitImg.color = Color.clear;
                Button dismissBtn = dismissArea.AddComponent<Button>();
                dismissBtn.transition = Selectable.Transition.None;
                dismissBtn.targetGraphic = hitImg;
                dismissBtn.onClick.AddListener(() => onBackdropDismiss.Invoke());
            }

            // Card container animated as one cohesive unit by XOModalTracker (shadow + surface + content move together).
            GameObject cardObj = CreateUIObject("Card", root.transform);
            cardRT = cardObj.GetComponent<RectTransform>();
            cardRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            cardRT.sizeDelta = new Vector2(880f, 820f);

            // 1. Soft ambient elevation drop shadow behind the card
            GameObject shadowObj = CreateUIObject("ModalShadow", cardRT);
            RectTransform shRT = shadowObj.GetComponent<RectTransform>();
            shRT.offsetMin = new Vector2(-28f, -36f);
            shRT.offsetMax = new Vector2(28f, 18f);
            Image shImg = shadowObj.AddComponent<Image>();
            shImg.sprite = XOProceduralAssets.ModalShadowSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = Color.white;
            shImg.raycastTarget = false;

            // 2. Silky elevated warm-ivory card surface (catches pointer raycasts so clicks inside the card don't dismiss)
            GameObject surfaceObj = CreateUIObject("ModalSurface", cardRT);
            Image surfImg = surfaceObj.AddComponent<Image>();
            surfImg.sprite = XOProceduralAssets.ModalCardSprite;
            surfImg.type = Image.Type.Sliced;
            surfImg.color = ModalSurfaceIvory;

            // 3. Whisper-soft puzzle graph-paper texture
            GameObject patternObj = CreateUIObject("PuzzleGridPattern", surfaceObj.transform);
            RectTransform patRT = patternObj.GetComponent<RectTransform>();
            patRT.offsetMin = new Vector2(10f, 10f);
            patRT.offsetMax = new Vector2(-10f, -10f);
            Image patternImg = patternObj.AddComponent<Image>();
            patternImg.sprite = XOProceduralAssets.GridTileSprite;
            patternImg.type = Image.Type.Tiled;
            patternImg.color = new Color(0.52f, 0.58f, 0.78f, 0.032f);
            patternImg.raycastTarget = false;

            XOModalTracker tracker = root.GetComponent<XOModalTracker>();
            if (tracker == null) tracker = root.AddComponent<XOModalTracker>();
            tracker.SetCard(cardRT);

            return root;
        }

        /// <summary>
        /// Builds the modern flush edge-to-edge top header cap for Hub / List modals:
        /// seamlessly curved upper header band, clean white sticker badge, crisp bold white title,
        /// and a frosted circular close button in the top-right corner.
        /// </summary>
        public static Text CreateModalHeader(RectTransform card, Font font, Sprite icon, string title, int fontSize, Action onClose, Color? bannerColor = null)
        {
            Color themeBanner = bannerColor ?? XOProceduralAssets.ColLilac;

            GameObject plate = CreateUIObject("HeaderPlate", card);
            RectTransform plateRT = plate.GetComponent<RectTransform>();
            plateRT.anchorMin = new Vector2(0f, 1f);
            plateRT.anchorMax = new Vector2(1f, 1f);
            plateRT.pivot = new Vector2(0.5f, 1f);
            plateRT.offsetMin = new Vector2(0f, -106f);
            plateRT.offsetMax = new Vector2(0f, 0f);
            Image plateImg = plate.AddComponent<Image>();
            plateImg.sprite = XOProceduralAssets.ModalHeaderCapSprite;
            plateImg.type = Image.Type.Sliced;
            plateImg.color = themeBanner;
            plateImg.raycastTarget = false;

            GameObject header = CreateUIObject("ModalHeader", card);
            RectTransform headerRT = header.GetComponent<RectTransform>();
            headerRT.anchorMin = new Vector2(0f, 1f);
            headerRT.anchorMax = new Vector2(1f, 1f);
            headerRT.pivot = new Vector2(0.5f, 1f);
            headerRT.anchoredPosition = new Vector2(0f, -17f);
            headerRT.sizeDelta = new Vector2(-180f, 70f);

            HorizontalLayoutGroup row = header.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 14f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            GameObject iconBadge = CreateUIObject("HeaderIconBadge", headerRT);
            LayoutElement badgeLE = iconBadge.AddComponent<LayoutElement>();
            badgeLE.preferredWidth = 60f;
            badgeLE.preferredHeight = 60f;
            Image badgeBg = iconBadge.AddComponent<Image>();
            badgeBg.sprite = XOProceduralAssets.CircleSprite;
            badgeBg.color = Color.white;
            badgeBg.raycastTarget = false;
            CreateIconImage(iconBadge.GetComponent<RectTransform>(), icon, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f));

            int titleSize = Mathf.Max(fontSize, 38);
            Text titleText = CreateText(headerRT, font, title, titleSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            titleText.color = Color.white;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 24;
            titleText.resizeTextMaxSize = titleSize;
            Shadow titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.06f, 0.10f, 0.22f, 0.36f);
            titleShadow.effectDistance = new Vector2(0f, -2.5f);

            CreateModalCloseCircle(card, font, onClose, new Vector2(-48f, -52f));
            return titleText;
        }

        /// <summary>
        /// Builds the modern Floating-Crest Hero Header for focused Dialog modals (Revive, Match Result, Relic Info, Rewarded Ad):
        /// an edge-to-edge curved colored hero cap crowned by a floating circular 3D emblem medallion straddling the top edge.
        /// </summary>
        public static Text CreateHeroDialogHeader(
            RectTransform card,
            Font font,
            Sprite icon,
            string title,
            Color accentColor,
            out Image capImg,
            out Image crestInnerBg,
            out Image crestIconImg,
            Action onClose = null)
        {
            GameObject plate = CreateUIObject("HeaderPlate", card);
            RectTransform plateRT = plate.GetComponent<RectTransform>();
            plateRT.anchorMin = new Vector2(0f, 1f);
            plateRT.anchorMax = new Vector2(1f, 1f);
            plateRT.pivot = new Vector2(0.5f, 1f);
            plateRT.offsetMin = new Vector2(0f, -142f);
            plateRT.offsetMax = new Vector2(0f, 0f);
            capImg = plate.AddComponent<Image>();
            capImg.sprite = XOProceduralAssets.ModalHeaderCapSprite;
            capImg.type = Image.Type.Sliced;
            capImg.color = accentColor;
            capImg.raycastTarget = false;

            // Floating 3D Crest Medallion straddling the top edge of the card (animates via XOModalTracker)
            GameObject crestRoot = CreateUIObject("HeroCrestBadge", card);
            RectTransform crestRT = crestRoot.GetComponent<RectTransform>();
            crestRT.anchorMin = new Vector2(0.5f, 1f);
            crestRT.anchorMax = new Vector2(0.5f, 1f);
            crestRT.pivot = new Vector2(0.5f, 0.5f);
            crestRT.anchoredPosition = new Vector2(0f, 2f);
            crestRT.sizeDelta = new Vector2(128f, 128f);

            GameObject crestShadow = CreateUIObject("CrestShadow", crestRT);
            RectTransform csRT = crestShadow.GetComponent<RectTransform>();
            csRT.offsetMin = new Vector2(-8f, -14f);
            csRT.offsetMax = new Vector2(8f, 4f);
            Image csImg = crestShadow.AddComponent<Image>();
            csImg.sprite = XOProceduralAssets.CircleSprite;
            csImg.color = new Color(0.06f, 0.10f, 0.22f, 0.24f);
            csImg.raycastTarget = false;

            GameObject outerRing = CreateUIObject("CrestRing", crestRT);
            Image ringImg = outerRing.AddComponent<Image>();
            ringImg.sprite = XOProceduralAssets.CircleSprite;
            ringImg.color = Color.white;
            ringImg.raycastTarget = false;

            GameObject innerDisc = CreateUIObject("CrestDisc", crestRT);
            RectTransform idRT = innerDisc.GetComponent<RectTransform>();
            idRT.offsetMin = new Vector2(10f, 10f);
            idRT.offsetMax = new Vector2(-10f, -10f);
            crestInnerBg = innerDisc.AddComponent<Image>();
            crestInnerBg.sprite = XOProceduralAssets.CircleSprite;
            crestInnerBg.color = Color.Lerp(accentColor, Color.white, 0.80f);
            crestInnerBg.raycastTarget = false;

            crestIconImg = CreateIconImage(crestRT, icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(72f, 72f));

            Text titleText = CreateText(plateRT, font, title, 40, FontStyle.Bold, TextAnchor.MiddleCenter);
            titleText.color = Color.white;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 25;
            titleText.resizeTextMaxSize = 40;
            titleText.rectTransform.offsetMin = new Vector2(84f, 12f);
            titleText.rectTransform.offsetMax = new Vector2(-84f, -66f);
            Shadow titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.06f, 0.10f, 0.22f, 0.36f);
            titleShadow.effectDistance = new Vector2(0f, -2.5f);

            if (onClose != null)
            {
                CreateModalCloseCircle(card, font, onClose, new Vector2(-46f, -48f));
            }

            return titleText;
        }

        /// <summary>Creates a sleek frosted translucent circular × close button pinned to a modal header.</summary>
        public static Button CreateModalCloseCircle(RectTransform card, Font font, Action onClose, Vector2 anchoredPos)
        {
            GameObject btnObj = CreateUIObject("CloseButton", card);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(64f, 64f);

            Image bg = btnObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.CircleSprite;
            bg.color = new Color(1f, 1f, 1f, 0.24f);

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = bg;
            btnObj.AddComponent<XOButtonFeedback>();

            Text txt = CreateText(rt, font, "×", 42, FontStyle.Bold, TextAnchor.MiddleCenter);
            txt.color = Color.white;
            txt.rectTransform.offsetMin = new Vector2(0f, 2f);
            txt.rectTransform.offsetMax = new Vector2(0f, 0f);
            Shadow sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.10f, 0.22f, 0.32f);
            sh.effectDistance = new Vector2(0f, -2f);

            btn.onClick.AddListener(() => onClose?.Invoke());
            return btn;
        }

        /// <summary>Creates a clean airy modern vertical ScrollRect inside a modal card and outputs its LayoutGroup container.</summary>
        public static void CreateModalScrollView(string name, RectTransform cardParent, out RectTransform contentRT, out GameObject scrollViewObj)
        {
            scrollViewObj = CreateUIObject(name, cardParent);
            RectTransform scrollRT = scrollViewObj.GetComponent<RectTransform>();
            scrollRT.anchorMin = Vector2.zero;
            scrollRT.anchorMax = Vector2.one;
            scrollRT.offsetMin = new Vector2(22f, 24f);
            scrollRT.offsetMax = new Vector2(-22f, -158f);

            Image trayBg = scrollViewObj.AddComponent<Image>();
            trayBg.sprite = XOProceduralAssets.ModalTraySprite;
            trayBg.type = Image.Type.Sliced;
            trayBg.color = ModalTrayMist;
            trayBg.raycastTarget = false;

            ScrollRect sr = scrollViewObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 36f;
            sr.movementType = ScrollRect.MovementType.Elastic;

            GameObject viewport = CreateUIObject("Viewport", scrollRT);
            RectTransform vpRT = viewport.GetComponent<RectTransform>();
            vpRT.offsetMin = new Vector2(10f, 10f);
            vpRT.offsetMax = new Vector2(-10f, -10f);
            Image vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.01f);
            viewport.AddComponent<RectMask2D>();
            sr.viewport = vpRT;

            GameObject content = CreateUIObject("Content", vpRT);
            contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.offsetMin = Vector2.zero;
            contentRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(4, 4, 4, 14);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content = contentRT;
        }

        /// <summary>
        /// Walks the entire UI Canvas hierarchy (including inactive modals) and live-swaps every themed surface
        /// and classic X/O sprite to the currently active theme style while preserving static theme preview swatches in the Shop.
        /// </summary>
        public static void RefreshThemeSpritesOnHierarchy(Transform root)
        {
            if (root == null) return;
            Image[] images = root.GetComponentsInChildren<Image>(includeInactive: true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null || img.sprite == null) continue;
                if (img.gameObject.name.StartsWith("ShopThemePreview")) continue;

                switch (img.sprite.name)
                {
                    case "ui_btn_3d":           img.sprite = XOProceduralAssets.Button3DSprite; break;
                    case "ui_pill_3d":          img.sprite = XOProceduralAssets.Pill3DSprite; break;
                    case "ui_card_panel":       img.sprite = XOProceduralAssets.CardPanelSprite; break;
                    case "ui_recessed_slot":    img.sprite = XOProceduralAssets.RecessedSlotSprite; break;
                    case "ui_soft_cell":        img.sprite = XOProceduralAssets.SoftCellSprite; break;
                    case "ui_modal_card":       img.sprite = XOProceduralAssets.ModalCardSprite; break;
                    case "ui_modal_header_cap": img.sprite = XOProceduralAssets.ModalHeaderCapSprite; break;
                    case "ui_modal_soft_card":  img.sprite = XOProceduralAssets.ModalSoftCardSprite; break;
                    case "ui_modal_tray":       img.sprite = XOProceduralAssets.ModalTraySprite; break;
                    case "piece_x_neon":        img.sprite = XOProceduralAssets.XPieceSprite; break;
                    case "piece_o_neon":        img.sprite = XOProceduralAssets.OPieceSprite; break;
                }
            }
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Action";
            return raw.Length > 18 ? raw.Substring(0, 18) : raw;
        }
    }
}
