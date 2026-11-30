using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Streamlined Match Settings modal with 7 crisp controls:
    /// 1. Board Size (10x10 / 15x15)
    /// 2. Mode (Vs AI / 2 Players)
    /// 3. AI Difficulty (Easy / Normal / Hard)
    /// 4. First Move (You / AI - whoever moves first always plays X)
    /// 5. Sound (On / Off - live toggle)
    /// 6. Vibration (On / Off - live toggle)
    /// 7. Tap Mode (Auto / Confirm / 1-Tap - live toggle)
    /// </summary>
    public sealed class XOSettingsModal
    {
        private static readonly Color SelectedToggleColor = XOProceduralAssets.ColCoral;
        private static readonly Color UnselectedToggleColor = new Color(0.79f, 0.82f, 0.87f, 1f);

        private readonly Font _font;
        private readonly XOAudioManager _audio;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action<GameMode, int, AIDifficulty, bool, bool> _onApply;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private int _boardSize = 10;
        private GameMode _mode = GameMode.VsAI;
        private AIDifficulty _difficulty = AIDifficulty.Normal;
        private bool _playerGoesFirst = true;

        private int _origBoardSize;
        private GameMode _origMode;
        private AIDifficulty _origDifficulty;
        private bool _origPlayerGoesFirst;

        private Button _size10Btn;
        private Button _size15Btn;
        private Button _modeAiBtn;
        private Button _mode2PBtn;
        private Button _diffEasyBtn;
        private Button _diffNormalBtn;
        private Button _diffHardBtn;
        private Button _firstYouBtn;
        private Button _firstOppBtn;
        private Text _firstYouText;
        private Text _firstOppText;
        private Button _soundOnBtn;
        private Button _soundOffBtn;
        private Button _hapticsOnBtn;
        private Button _hapticsOffBtn;
        private Button _tapAutoBtn;
        private Button _tapConfirmBtn;
        private Button _tapInstantBtn;
        private GameObject _diffRowObj;
        private Text _applyBtnText;

        public XOSettingsModal(
            Font font,
            XOAudioManager audio,
            XOGameStateStore store,
            Action<string> playSfx,
            Action<GameMode, int, AIDifficulty, bool, bool> onApply)
        {
            _font = font;
            _audio = audio;
            _store = store;
            _playSfx = playSfx;
            _onApply = onApply;
        }

        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("SettingsModal", canvasTransform, out RectTransform rt, CloseWithoutRestart);
            CardRT = rt;
            rt.sizeDelta = new Vector2(1000f, 1080f);

            XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconSettings, "Match Settings", 42, CloseWithoutRestart, XOUIColors.Sky600);

            GameObject body = XOUIBuilder.CreateUIObject("SettingsBody", rt);
            RectTransform bodyRT = body.GetComponent<RectTransform>();
            bodyRT.anchorMin = new Vector2(0f, 0f);
            bodyRT.anchorMax = new Vector2(1f, 1f);
            bodyRT.offsetMin = new Vector2(28f, 140f);
            bodyRT.offsetMax = new Vector2(-28f, -124f);

            VerticalLayoutGroup vlg = body.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            // Row 1: Board Size (10x10 / 15x15)
            BuildTwoOptionRow(bodyRT, "Board Size", "10×10", "15×15",
                out _size10Btn, out _size15Btn, out _, out _,
                () => { _playSfx?.Invoke("click"); _boardSize = 10; RefreshSelectionVisuals(); },
                () => { _playSfx?.Invoke("click"); _boardSize = 15; RefreshSelectionVisuals(); });

            // Row 2: Opponent Mode (Vs AI / 2 Players)
            BuildTwoOptionRow(bodyRT, "Mode", "Vs AI", "2 Players",
                out _modeAiBtn, out _mode2PBtn, out _, out _,
                () => { _playSfx?.Invoke("click"); _mode = GameMode.VsAI; RefreshSelectionVisuals(); },
                () => { _playSfx?.Invoke("click"); _mode = GameMode.TwoPlayerLocal; RefreshSelectionVisuals(); });

            // Row 3: AI Difficulty (Easy / Normal / Hard)
            _diffRowObj = BuildThreeOptionRow(bodyRT, "AI Difficulty", "Easy", "Normal", "Hard",
                out _diffEasyBtn, out _diffNormalBtn, out _diffHardBtn,
                () => { _playSfx?.Invoke("click"); _difficulty = AIDifficulty.Easy; RefreshSelectionVisuals(); },
                () => { _playSfx?.Invoke("click"); _difficulty = AIDifficulty.Normal; RefreshSelectionVisuals(); },
                () => { _playSfx?.Invoke("click"); _difficulty = AIDifficulty.Hard; RefreshSelectionVisuals(); });

            // Row 4: First Move (whoever moves first always plays X)
            BuildTwoOptionRow(bodyRT, "First Move", "You", "AI",
                out _firstYouBtn, out _firstOppBtn, out _firstYouText, out _firstOppText,
                () => { _playSfx?.Invoke("click"); _playerGoesFirst = true; RefreshSelectionVisuals(); },
                () => { _playSfx?.Invoke("click"); _playerGoesFirst = false; RefreshSelectionVisuals(); });

            // Row 5: Sound (On / Off)
            BuildTwoOptionRow(bodyRT, "Sound", "On", "Off",
                out _soundOnBtn, out _soundOffBtn, out _, out _,
                () =>
                {
                    if (_audio != null && _audio.IsMuted) _audio.ToggleMute();
                    _playSfx?.Invoke("click");
                    RefreshSelectionVisuals();
                },
                () =>
                {
                    if (_audio != null && !_audio.IsMuted) _audio.ToggleMute();
                    RefreshSelectionVisuals();
                });

            // Row 6: Vibration (On / Off - live toggle)
            BuildTwoOptionRow(bodyRT, "Vibration", "On", "Off",
                out _hapticsOnBtn, out _hapticsOffBtn, out _, out _,
                () =>
                {
                    if (_store != null) _store.HapticsEnabled = true;
                    _playSfx?.Invoke("click");
                    XOPlayableAdsBridge.Instance?.TriggerHaptic(18);
                    RefreshSelectionVisuals();
                },
                () =>
                {
                    if (_store != null) _store.HapticsEnabled = false;
                    _playSfx?.Invoke("click");
                    RefreshSelectionVisuals();
                });

            // Row 7: Tap Mode (Auto / Confirm / 1-Tap - live toggle)
            BuildThreeOptionRow(bodyRT, "Tap Mode", "Auto", "Confirm", "1-Tap",
                out _tapAutoBtn, out _tapConfirmBtn, out _tapInstantBtn,
                () =>
                {
                    if (_store != null) _store.MoveInputMode = MoveInputMode.Auto15x15;
                    _playSfx?.Invoke("click");
                    RefreshSelectionVisuals();
                },
                () =>
                {
                    if (_store != null) _store.MoveInputMode = MoveInputMode.AlwaysConfirm;
                    _playSfx?.Invoke("click");
                    RefreshSelectionVisuals();
                },
                () =>
                {
                    if (_store != null) _store.MoveInputMode = MoveInputMode.OneTap;
                    _playSfx?.Invoke("click");
                    RefreshSelectionVisuals();
                });

            // Bottom Primary CTA
            Button applyBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconNewGame, "Apply & Play", new Vector2(944f, 102f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 40);
            XOUIBuilder.AttachButtonIconPulse(applyBtn, 6f);
            RectTransform aRT = applyBtn.GetComponent<RectTransform>();
            aRT.anchorMin = new Vector2(0f, 0f);
            aRT.anchorMax = new Vector2(1f, 0f);
            aRT.pivot = new Vector2(0.5f, 0f);
            aRT.offsetMin = new Vector2(28f, 22f);
            aRT.offsetMax = new Vector2(-28f, 124f);
            _applyBtnText = applyBtn.GetComponentInChildren<Text>();
            applyBtn.onClick.AddListener(OnApplyClicked);

            RootObj.SetActive(false);
        }

        public void Open(GameMode mode, int boardSize, AIDifficulty difficulty, bool inBattle)
        {
            _playSfx?.Invoke("click");
            _mode = (mode == GameMode.TwoPlayerLocal) ? GameMode.TwoPlayerLocal : GameMode.VsAI;
            _boardSize = (boardSize >= 15) ? 15 : 10;
            _difficulty = difficulty == AIDifficulty.Boss ? AIDifficulty.Hard : difficulty;
            _playerGoesFirst = _store == null || _store.PlayerGoesFirst;

            _origMode = _mode;
            _origBoardSize = _boardSize;
            _origDifficulty = _difficulty;
            _origPlayerGoesFirst = _playerGoesFirst;

            if (_applyBtnText != null)
                _applyBtnText.text = inBattle ? "Apply & Restart" : "Save Settings";

            RefreshSelectionVisuals();
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        private void CloseWithoutRestart()
        {
            _playSfx?.Invoke("click");
            RootObj.SetActive(false);
        }

        private void OnApplyClicked()
        {
            _playSfx?.Invoke("click");
            if (_store != null) _store.PlayerGoesFirst = _playerGoesFirst;
            bool matchConfigChanged = _mode != _origMode
                || _boardSize != _origBoardSize
                || _difficulty != _origDifficulty
                || _playerGoesFirst != _origPlayerGoesFirst;
            RootObj.SetActive(false);
            _onApply?.Invoke(_mode, _boardSize, _difficulty, _playerGoesFirst, matchConfigChanged);
        }

        private void RefreshSelectionVisuals()
        {
            bool isVsAi = _mode == GameMode.VsAI;
            bool soundOn = _audio == null || !_audio.IsMuted;

            StyleToggle(_size10Btn, _boardSize == 10);
            StyleToggle(_size15Btn, _boardSize == 15);

            StyleToggle(_modeAiBtn, isVsAi);
            StyleToggle(_mode2PBtn, !isVsAi);

            StyleToggle(_diffEasyBtn, _difficulty == AIDifficulty.Easy);
            StyleToggle(_diffNormalBtn, _difficulty == AIDifficulty.Normal);
            StyleToggle(_diffHardBtn, _difficulty == AIDifficulty.Hard);

            if (_diffRowObj != null)
            {
                CanvasGroup cg = _diffRowObj.GetComponent<CanvasGroup>();
                if (cg == null) cg = _diffRowObj.AddComponent<CanvasGroup>();
                cg.alpha = isVsAi ? 1f : 0.45f;
                cg.interactable = isVsAi;
            }

            if (_firstYouText != null) _firstYouText.text = isVsAi ? "You" : "Player 1";
            if (_firstOppText != null) _firstOppText.text = isVsAi ? "AI" : "Player 2";
            StyleToggle(_firstYouBtn, _playerGoesFirst);
            StyleToggle(_firstOppBtn, !_playerGoesFirst);

            StyleToggle(_soundOnBtn, soundOn);
            StyleToggle(_soundOffBtn, !soundOn);

            bool hapticsOn = _store == null || _store.HapticsEnabled;
            StyleToggle(_hapticsOnBtn, hapticsOn);
            StyleToggle(_hapticsOffBtn, !hapticsOn);

            MoveInputMode tapMode = _store != null ? _store.MoveInputMode : MoveInputMode.Auto15x15;
            StyleToggle(_tapAutoBtn, tapMode == MoveInputMode.Auto15x15);
            StyleToggle(_tapConfirmBtn, tapMode == MoveInputMode.AlwaysConfirm);
            StyleToggle(_tapInstantBtn, tapMode == MoveInputMode.OneTap);
        }

        private static void StyleToggle(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            Text txt = btn.GetComponentInChildren<Text>();
            if (img != null) img.color = active ? SelectedToggleColor : UnselectedToggleColor;
            if (txt != null) txt.color = active ? Color.white : XOUIColors.Slate700;
        }

        private GameObject BuildRowShell(RectTransform parent, string label, out RectTransform rightRT)
        {
            GameObject row = XOUIBuilder.CreateUIObject("SettingRow_" + label, parent);
            Image bg = row.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            RectTransform rowRT = row.GetComponent<RectTransform>();
            Text lbl = XOUIBuilder.CreateText(rowRT, _font, label, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            lbl.color = XOProceduralAssets.ColInk;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 22;
            lbl.resizeTextMaxSize = 34;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.35f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(22f, 6f);
            lbl.rectTransform.offsetMax = new Vector2(-8f, -6f);

            GameObject right = XOUIBuilder.CreateUIObject("Options", rowRT);
            rightRT = right.GetComponent<RectTransform>();
            rightRT.anchorMin = new Vector2(0.35f, 0f);
            rightRT.anchorMax = new Vector2(1f, 1f);
            rightRT.offsetMin = new Vector2(6f, 8f);
            rightRT.offsetMax = new Vector2(-14f, -8f);

            HorizontalLayoutGroup hlg = right.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return row;
        }

        private void BuildTwoOptionRow(
            RectTransform parent,
            string label,
            string optA,
            string optB,
            out Button btnA,
            out Button btnB,
            out Text txtA,
            out Text txtB,
            Action onA,
            Action onB)
        {
            BuildRowShell(parent, label, out RectTransform rightRT);
            btnA = CreateOptionButton(rightRT, optA, out txtA, onA);
            btnB = CreateOptionButton(rightRT, optB, out txtB, onB);
        }

        private GameObject BuildThreeOptionRow(
            RectTransform parent,
            string label,
            string optA,
            string optB,
            string optC,
            out Button btnA,
            out Button btnB,
            out Button btnC,
            Action onA,
            Action onB,
            Action onC)
        {
            GameObject row = BuildRowShell(parent, label, out RectTransform rightRT);
            btnA = CreateOptionButton(rightRT, optA, out _, onA);
            btnB = CreateOptionButton(rightRT, optB, out _, onB);
            btnC = CreateOptionButton(rightRT, optC, out _, onC);
            return row;
        }

        private Button CreateOptionButton(RectTransform parent, string label, out Text txt, Action onClick)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(160f, 84f), UnselectedToggleColor, XOUIColors.Slate700, 32);
            txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 20;
                txt.resizeTextMaxSize = 32;
            }
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }
    }
}
