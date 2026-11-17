using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Shared modal card showing full details for any Caro Relic (icon, rarity, description, floor status),
    /// with an optional Sell action when inspected from the Caravan.
    /// </summary>
    public sealed class XORelicInfoPopup
    {
        private readonly Font _font;
        private readonly Action<string> _playSfx;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private Image _headerPlateImg;
        private Image _iconImg;
        private Text _nameText;
        private Image _rarityPillImg;
        private Text _rarityText;
        private Text _descText;
        private Text _statusText;
        private Button _sellBtn;
        private Text _sellBtnText;
        private Button _closeActionBtn;
        private Action _onSellCallback;

        public XORelicInfoPopup(Font font, Action<string> playSfx)
        {
            _font = font;
            _playSfx = playSfx;
        }

        /// <summary>Builds the reusable Relic Info overlay near the top of the UI hierarchy.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("RelicInfoPopup", canvasTransform, out RectTransform rt, Hide);
            CardRT = rt;
            rt.sizeDelta = new Vector2(560f, 430f);

            GameObject plate = XOUIBuilder.CreateUIObject("HeaderPlate", rt);
            RectTransform plateRT = plate.GetComponent<RectTransform>();
            plateRT.anchorMin = new Vector2(0f, 1f);
            plateRT.anchorMax = new Vector2(1f, 1f);
            plateRT.pivot = new Vector2(0.5f, 1f);
            plateRT.offsetMin = new Vector2(14f, -112f);
            plateRT.offsetMax = new Vector2(-14f, -14f);
            _headerPlateImg = plate.AddComponent<Image>();
            _headerPlateImg.sprite = XOProceduralAssets.CardPanelSprite;
            _headerPlateImg.type = Image.Type.Sliced;
            _headerPlateImg.color = XOUIColors.Violet100;
            _headerPlateImg.raycastTarget = false;

            _iconImg = XOUIBuilder.CreateIconImage(rt, XOProceduralAssets.IconRelic, new Vector2(0f, 1f), new Vector2(60f, -63f), new Vector2(64f, 64f));

            _nameText = XOUIBuilder.CreateText(rt, _font, "Relic", 24, FontStyle.Bold, TextAnchor.UpperLeft);
            _nameText.rectTransform.offsetMin = new Vector2(110f, 0f);
            _nameText.rectTransform.offsetMax = new Vector2(-78f, -26f);
            _nameText.resizeTextForBestFit = true;
            _nameText.resizeTextMinSize = 16;
            _nameText.resizeTextMaxSize = 24;

            GameObject rarityObj = XOUIBuilder.CreateUIObject("RarityPill", rt);
            RectTransform rRT = rarityObj.GetComponent<RectTransform>();
            rRT.SetAnchor(new Vector2(0f, 1f), new Vector2(0f, 1f));
            rRT.anchoredPosition = new Vector2(110f, -66f);
            rRT.sizeDelta = new Vector2(196f, 30f);
            _rarityPillImg = rarityObj.AddComponent<Image>();
            _rarityPillImg.sprite = XOProceduralAssets.PillSprite;
            _rarityPillImg.type = Image.Type.Sliced;
            _rarityPillImg.raycastTarget = false;

            _rarityText = XOUIBuilder.CreateText(rRT, _font, "Common", 14, FontStyle.Bold, TextAnchor.MiddleCenter);

            Button xBtn = XOUIBuilder.Create3DButton(rt, _font, "×", new Vector2(48f, 48f), Color.white, XOProceduralAssets.ColInk, 28);
            xBtn.GetComponent<RectTransform>().SetAnchor(new Vector2(1f, 1f)).anchoredPosition = new Vector2(-46f, -50f);
            xBtn.onClick.AddListener(() => { _playSfx?.Invoke("click"); Hide(); });

            _descText = XOUIBuilder.CreateText(rt, _font, "", 19, FontStyle.Normal, TextAnchor.UpperLeft);
            _descText.color = XOProceduralAssets.ColInk;
            _descText.rectTransform.offsetMin = new Vector2(28f, 128f);
            _descText.rectTransform.offsetMax = new Vector2(-28f, -132f);

            _statusText = XOUIBuilder.CreateText(rt, _font, "", 15, FontStyle.Bold, TextAnchor.LowerLeft);
            _statusText.rectTransform.offsetMin = new Vector2(28f, 88f);
            _statusText.rectTransform.offsetMax = new Vector2(-28f, 0f);

            _sellBtn = XOUIBuilder.CreateIcon3DButton(rt, _font, XOProceduralAssets.IconCoin, "Sell", new Vector2(250f, 52f), XOProceduralAssets.ColCoral, Color.white, 17);
            _sellBtnText = _sellBtn.GetComponentInChildren<Text>();
            RectTransform sRT = _sellBtn.GetComponent<RectTransform>();
            sRT.SetAnchor(new Vector2(0f, 0f), new Vector2(0f, 0f));
            sRT.anchoredPosition = new Vector2(24f, 22f);
            _sellBtn.onClick.AddListener(() =>
            {
                Action cb = _onSellCallback;
                Hide();
                cb?.Invoke();
            });

            _closeActionBtn = XOUIBuilder.Create3DButton(rt, _font, "Close", new Vector2(240f, 52f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColInk, 18);
            _closeActionBtn.onClick.AddListener(() => { _playSfx?.Invoke("click"); Hide(); });

            RootObj.SetActive(false);
        }

        /// <summary>Opens the info card for a relic with optional status note and Sell button callback.</summary>
        public void Show(CaroRelic relic, string statusNote = null, Color? statusColor = null, int sellRefundCoins = 0, Action onSell = null)
        {
            if (RootObj == null || relic == null) return;
            _playSfx?.Invoke("click");

            Color rarityCol = relic.GetRarityColor();
            _headerPlateImg.color = Color.Lerp(rarityCol, Color.white, 0.78f);
            _iconImg.sprite = relic.GetIcon();
            _nameText.text = relic.name;
            _rarityPillImg.color = Color.Lerp(rarityCol, Color.white, 0.45f);
            RelicArchetype arch = XORelicArchetypes.Of(relic.type);
            _rarityText.text = arch != RelicArchetype.None
                ? $"{relic.rarity} · {XORelicArchetypes.Name(arch)}"
                : relic.rarity.ToString();
            _rarityText.color = XOProceduralAssets.ColInk;
            string setBonus = XORelicArchetypes.SetBonusText(arch);
            _descText.text = !string.IsNullOrEmpty(setBonus)
                ? $"{relic.description}\n\n<size=15><color=#64748B><b>{XORelicArchetypes.Name(arch)} Set ({XORelicArchetypes.SetSize}):</b> {setBonus}</color></size>"
                : relic.description;

            bool hasStatus = !string.IsNullOrEmpty(statusNote);
            _statusText.gameObject.SetActive(hasStatus);
            if (hasStatus)
            {
                _statusText.text = statusNote;
                _statusText.color = statusColor ?? XOProceduralAssets.ColMuted;
            }

            _onSellCallback = onSell;
            bool canSell = onSell != null && sellRefundCoins > 0;
            _sellBtn.gameObject.SetActive(canSell);
            RectTransform closeRT = _closeActionBtn.GetComponent<RectTransform>();
            if (canSell)
            {
                if (_sellBtnText != null) _sellBtnText.text = $"Sell (+{sellRefundCoins}c)";
                closeRT.SetAnchor(new Vector2(1f, 0f), new Vector2(1f, 0f));
                closeRT.anchoredPosition = new Vector2(-24f, 22f);
                closeRT.sizeDelta = new Vector2(240f, 52f);
            }
            else
            {
                closeRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
                closeRT.anchoredPosition = new Vector2(0f, 22f);
                closeRT.sizeDelta = new Vector2(280f, 52f);
            }

            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        public void Hide()
        {
            _onSellCallback = null;
            if (RootObj != null) RootObj.SetActive(false);
        }
    }
}

