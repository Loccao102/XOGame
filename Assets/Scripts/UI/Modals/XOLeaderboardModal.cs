using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// 2-Tab Arena Campaign &amp; Lifetime Achievements modal showing Top 10 rankings,
    /// playable AI Bot rivals, and claimable achievement milestones.
    /// </summary>
    public sealed class XOLeaderboardModal
    {
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action<int> _onChallengeBot;
        private readonly Action _onEconomyUpdated;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private int _activeTab;
        private Button _tabArenaBtn;
        private Button _tabAchievementsBtn;
        private Text _summaryText;
        private RectTransform _arenaRowsContainer;
        private RectTransform _achievementsRowsContainer;
        private GameObject _arenaScrollObj;
        private GameObject _achievementsScrollObj;

        public XOLeaderboardModal(
            Font font,
            XOGameStateStore store,
            Action<string> playSfx,
            Action<int> onChallengeBot,
            Action onEconomyUpdated)
        {
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _onChallengeBot = onChallengeBot;
            _onEconomyUpdated = onEconomyUpdated;
        }

        /// <summary>Builds the Arena Campaign &amp; Achievements modal UI.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("LeaderboardModal", canvasTransform, out RectTransform cardRT, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); });
            CardRT = cardRT;
            cardRT.sizeDelta = new Vector2(960f, 940f);

            XOUIBuilder.CreateModalHeader(cardRT, _font, XOProceduralAssets.IconLeaderboard, "Rivals & achievements", 36, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); }, XOUIColors.Orange500);

            GameObject tabRow = XOUIBuilder.CreateUIObject("LeaderboardTabsRow", cardRT);
            RectTransform tabRT = tabRow.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0f, 1f);
            tabRT.anchorMax = new Vector2(1f, 1f);
            tabRT.pivot = new Vector2(0.5f, 1f);
            tabRT.offsetMin = new Vector2(26f, -218f);
            tabRT.offsetMax = new Vector2(-26f, -122f);

            HorizontalLayoutGroup tabLayout = tabRow.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 16f;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;

            _tabArenaBtn = XOUIBuilder.CreateIcon3DButton(tabRT, _font, XOProceduralAssets.IconSwords, "Rivals", new Vector2(460f, 96f), XOProceduralAssets.ColSky, Color.white, 34, centerContent: true);
            _tabArenaBtn.onClick.AddListener(() => SwitchTab(0, currentMode: GameMode.VsAI));

            _tabAchievementsBtn = XOUIBuilder.CreateIcon3DButton(tabRT, _font, XOProceduralAssets.IconTrophy, "Achievements", new Vector2(460f, 96f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColInk, 34, centerContent: true);
            _tabAchievementsBtn.onClick.AddListener(() => SwitchTab(1, currentMode: GameMode.VsAI));

            GameObject summaryBar = XOUIBuilder.CreateUIObject("LeaderboardSummaryBar", cardRT);
            RectTransform sbRT = summaryBar.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0f, 1f);
            sbRT.anchorMax = new Vector2(1f, 1f);
            sbRT.pivot = new Vector2(0.5f, 1f);
            sbRT.offsetMin = new Vector2(26f, -302f);
            sbRT.offsetMax = new Vector2(-26f, -228f);
            Image sbImg = summaryBar.AddComponent<Image>();
            sbImg.sprite = XOProceduralAssets.PillSprite;
            sbImg.type = Image.Type.Sliced;
            sbImg.color = XOUIColors.Amber100;
            sbImg.raycastTarget = false;

            _summaryText = XOUIBuilder.CreateText(sbRT, _font, "", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            _summaryText.resizeTextForBestFit = true;
            _summaryText.resizeTextMinSize = 22;
            _summaryText.resizeTextMaxSize = 30;
            _summaryText.rectTransform.offsetMin = new Vector2(20f, 4f);
            _summaryText.rectTransform.offsetMax = new Vector2(-20f, -4f);

            XOUIBuilder.CreateModalScrollView("ArenaScroll", cardRT, out _arenaRowsContainer, out _arenaScrollObj);
            _arenaScrollObj.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -314f);

            XOUIBuilder.CreateModalScrollView("AchScroll", cardRT, out _achievementsRowsContainer, out _achievementsScrollObj);
            _achievementsScrollObj.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -314f);

            _achievementsScrollObj.SetActive(false);
            RootObj.SetActive(false);
        }

        public void Open(GameMode currentMode)
        {
            _playSfx?.Invoke("click");
            SwitchTab(0, currentMode, playClickSfx: false);
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        private void SwitchTab(int tabIdx, GameMode currentMode, bool playClickSfx = true)
        {
            if (playClickSfx) _playSfx?.Invoke("click");
            _activeTab = tabIdx;
            if (_arenaScrollObj != null) _arenaScrollObj.SetActive(tabIdx == 0);
            if (_achievementsScrollObj != null) _achievementsScrollObj.SetActive(tabIdx == 1);

            ApplyTabVisual(_tabArenaBtn, tabIdx == 0);
            ApplyTabVisual(_tabAchievementsBtn, tabIdx == 1);

            if (tabIdx == 0) RefreshArenaRows(currentMode);
            else RefreshAchievementRows();

            if (playClickSfx && RootObj != null && RootObj.activeInHierarchy)
            {
                RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
            }
        }

        private static void ApplyTabVisual(Button btn, bool active)
        {
            if (btn == null) return;
            btn.GetComponent<Image>().color = active ? XOProceduralAssets.ColSky : XOProceduralAssets.ColTileEdge;
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null) t.color = active ? Color.white : XOProceduralAssets.ColInk;
        }

        private void RefreshArenaRows(GameMode currentMode)
        {
            if (_arenaRowsContainer == null) return;
            ClearChildren(_arenaRowsContainer);

            List<XOLeaderboardEntry> entries = XOProgressionSystem.GetTop10Leaderboard(out int myRankPos);
            int conqueredCount = XOProgressionSystem.GetConqueredBotsCount();
            if (_summaryText != null)
            {
                _summaryText.text = $"Rank #{myRankPos} · {XOProgressionSystem.PlayerELO} ELO · {conqueredCount}/6 rivals beaten";
            }

            int activeBotIdx = XOProgressionSystem.SelectedBotIndex;
            foreach (XOLeaderboardEntry entry in entries)
            {
                GameObject rowObj = XOUIBuilder.CreateUIObject("RankRow_" + entry.rankPosition, _arenaRowsContainer);
                LayoutElement le = rowObj.AddComponent<LayoutElement>();
                le.minHeight = 176f;
                le.preferredHeight = 176f;

                Image rowBg = rowObj.AddComponent<Image>();
                rowBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
                rowBg.type = Image.Type.Sliced;

                bool isHuman = entry.isHumanPlayer;
                bool isCurrentRival = entry.botIndexIfRival == activeBotIdx && currentMode == GameMode.VsAI;
                rowBg.color = isHuman ? XOUIColors.Emerald50 : (isCurrentRival ? XOUIColors.Yellow50 : Color.white);

                RectTransform rowRT = rowObj.GetComponent<RectTransform>();

                GameObject medalObj = XOUIBuilder.CreateUIObject("RankMedal", rowRT);
                RectTransform mRT = medalObj.GetComponent<RectTransform>();
                mRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                mRT.anchoredPosition = new Vector2(20f, 4f);
                mRT.sizeDelta = new Vector2(96f, 96f);
                Image mImg = medalObj.AddComponent<Image>();
                mImg.sprite = XOProceduralAssets.Button3DSprite;
                mImg.type = Image.Type.Sliced;
                mImg.color = entry.rankPosition == 1 ? XOUIColors.Amber400
                    : entry.rankPosition == 2 ? XOUIColors.Slate200
                    : entry.rankPosition == 3 ? XOProceduralAssets.ColPeach
                    : XOProceduralAssets.ColTileEdge;
                mImg.raycastTarget = false;

                Text rankTxt = XOUIBuilder.CreateText(mRT, _font, $"#{entry.rankPosition}", 36, FontStyle.Bold, TextAnchor.MiddleCenter);
                rankTxt.color = entry.rankPosition == 1 ? Color.white : XOProceduralAssets.ColInk;
                if (entry.rankPosition == 1)
                {
                    Shadow rOutline = rankTxt.gameObject.AddComponent<Shadow>();
                    rOutline.effectColor = new Color(0.55f, 0.28f, 0.02f, 0.55f);
                    rOutline.effectDistance = new Vector2(0f, -2f);
                }

                string conquestBadge = string.Empty;
                if (!isHuman && entry.botIndexIfRival >= 0)
                {
                    bool conquered = XOProgressionSystem.IsBotConquered(entry.botIndexIfRival);
                    conquestBadge = conquered ? " · Beaten" : " · First win: +80c";
                }

                // Height = 176px. Name: -14..-80 (66px), Sub: -88..-160 (72px) -> 8px guaranteed gap!
                Text nameTxt = XOUIBuilder.CreateText(rowRT, _font, $"{entry.playerName}  <color=#D97706>· ELO {entry.eloRating}</color>", 36, FontStyle.Bold, TextAnchor.MiddleLeft);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 25;
                nameTxt.resizeTextMaxSize = 36;
                nameTxt.rectTransform.offsetMin = new Vector2(134f, 96f);
                nameTxt.rectTransform.offsetMax = new Vector2(-254f, -14f);
                nameTxt.color = isHuman ? XOUIColors.Emerald600 : XOProceduralAssets.ColInk;

                Text subTxt = XOUIBuilder.CreateText(rowRT, _font, $"{entry.titleTag}{conquestBadge}", 29, FontStyle.Bold, TextAnchor.MiddleLeft);
                subTxt.resizeTextForBestFit = true;
                subTxt.resizeTextMinSize = 21;
                subTxt.resizeTextMaxSize = 29;
                subTxt.rectTransform.offsetMin = new Vector2(134f, 16f);
                subTxt.rectTransform.offsetMax = new Vector2(-254f, -88f);
                subTxt.color = XOUIColors.Slate700;

                if (!isHuman && entry.botIndexIfRival >= 0)
                {
                    int targetBotIdx = entry.botIndexIfRival;
                    string btnLabel = isCurrentRival ? "Active" : "Challenge";
                    Color btnCol = isCurrentRival ? XOProceduralAssets.ColMint : XOProceduralAssets.ColSky;
                    Color txtCol = isCurrentRival ? XOProceduralAssets.ColInk : Color.white;

                    Button challengeBtn = XOUIBuilder.Create3DButton(rowRT, _font, btnLabel, new Vector2(226f, 88f), btnCol, txtCol, 31);
                    RectTransform cbRT = challengeBtn.GetComponent<RectTransform>();
                    cbRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
                    cbRT.anchoredPosition = new Vector2(-16f, 0f);
                    challengeBtn.onClick.AddListener(() =>
                    {
                        _playSfx?.Invoke("click");
                        RootObj.SetActive(false);
                        _onChallengeBot?.Invoke(targetBotIdx);
                    });
                }
            }
        }

        private void RefreshAchievementRows()
        {
            if (_achievementsRowsContainer == null) return;
            ClearChildren(_achievementsRowsContainer);

            List<XOAchievementState> list = XOProgressionSystem.GetAchievementsList();
            int claimedCount = 0;
            foreach (var item in list) if (item.isClaimed) claimedCount++;

            if (_summaryText != null)
            {
                _summaryText.text = $"{claimedCount}/{list.Count} achievements claimed · finish milestones for coins & skills";
            }

            foreach (XOAchievementState ach in list)
            {
                GameObject rowObj = XOUIBuilder.CreateUIObject("AchRow_" + ach.id, _achievementsRowsContainer);
                LayoutElement le = rowObj.AddComponent<LayoutElement>();
                le.minHeight = 192f;
                le.preferredHeight = 192f;

                Image rowBg = rowObj.AddComponent<Image>();
                rowBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
                rowBg.type = Image.Type.Sliced;
                rowBg.color = ach.IsReadyToClaim
                    ? XOUIColors.Emerald50
                    : (ach.isClaimed ? XOUIColors.Slate100 : Color.white);

                RectTransform rowRT = rowObj.GetComponent<RectTransform>();

                GameObject trophyTile = XOUIBuilder.CreateUIObject("TrophyTile", rowRT);
                RectTransform tRT = trophyTile.GetComponent<RectTransform>();
                tRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                tRT.anchoredPosition = new Vector2(20f, 4f);
                tRT.sizeDelta = new Vector2(98f, 98f);
                Image tBg = trophyTile.AddComponent<Image>();
                tBg.sprite = XOProceduralAssets.Button3DSprite;
                tBg.type = Image.Type.Sliced;
                tBg.color = ach.IsReadyToClaim ? XOProceduralAssets.ColMint : (ach.isClaimed ? XOProceduralAssets.ColSun : XOUIColors.Amber100);
                tBg.raycastTarget = false;
                Image trophyIco = XOUIBuilder.CreateIconImage(tRT, XOProceduralAssets.IconTrophy, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(64f, 64f));
                if (ach.IsReadyToClaim)
                {
                    XOPulseAnim pulse = trophyIco.gameObject.AddComponent<XOPulseAnim>();
                    pulse.scaleAmount = 0.10f;
                    pulse.tiltDegrees = 9f;
                }

                // Height = 192px. Title: -14..-86 (72px), Desc: -94..-176 (82px) -> 8px guaranteed gap!
                Text titleTxt = XOUIBuilder.CreateText(rowRT, _font, $"{ach.title}  ({ach.currentValue}/{ach.targetValue})", 35, FontStyle.Bold, TextAnchor.MiddleLeft);
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 24;
                titleTxt.resizeTextMaxSize = 35;
                titleTxt.rectTransform.offsetMin = new Vector2(134f, 106f);
                titleTxt.rectTransform.offsetMax = new Vector2(-400f, -14f);
                titleTxt.color = ach.IsReadyToClaim ? XOUIColors.Emerald600 : (ach.isClaimed ? XOProceduralAssets.ColMuted : XOProceduralAssets.ColInk);

                Text descTxt = XOUIBuilder.CreateText(rowRT, _font, ach.description, 29, FontStyle.Normal, TextAnchor.MiddleLeft);
                descTxt.color = XOUIColors.Slate700;
                descTxt.resizeTextForBestFit = true;
                descTxt.resizeTextMinSize = 21;
                descTxt.resizeTextMaxSize = 29;
                descTxt.rectTransform.offsetMin = new Vector2(134f, 16f);
                descTxt.rectTransform.offsetMax = new Vector2(-400f, -94f);

                Text rewTxt = XOUIBuilder.CreateText(rowRT, _font, $"+{ach.rewardCoins}c\n{ach.bonusItemLabel}", 26, FontStyle.Bold, TextAnchor.MiddleRight);
                rewTxt.color = XOUIColors.Amber600;
                rewTxt.resizeTextForBestFit = true;
                rewTxt.resizeTextMinSize = 18;
                rewTxt.resizeTextMaxSize = 26;
                rewTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
                rewTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                rewTxt.rectTransform.offsetMin = new Vector2(-392f, 8f);
                rewTxt.rectTransform.offsetMax = new Vector2(-244f, -8f);

                string btnLabel = ach.isClaimed ? "Claimed" : (ach.IsReadyToClaim ? "Claim" : $"{ach.currentValue}/{ach.targetValue}");
                Color btnCol = ach.IsReadyToClaim ? XOProceduralAssets.ColMint : XOProceduralAssets.ColTileEdge;
                Color txtCol = ach.IsReadyToClaim ? XOProceduralAssets.ColInk : XOProceduralAssets.ColMuted;

                Button claimBtn = XOUIBuilder.Create3DButton(rowRT, _font, btnLabel, new Vector2(222f, 88f), btnCol, txtCol, 30);
                RectTransform cbRT = claimBtn.GetComponent<RectTransform>();
                cbRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
                cbRT.anchoredPosition = new Vector2(-14f, 0f);
                claimBtn.interactable = ach.IsReadyToClaim;

                string achId = ach.id;
                int rewardCoins = ach.rewardCoins;
                string bonusItem = ach.bonusItemLabel;
                claimBtn.onClick.AddListener(() =>
                {
                    XOProgressionSystem.MarkAchievementClaimed(achId);
                    _playSfx?.Invoke("chest");
                    _store.Coins += rewardCoins;
                    GrantBonusSkillLabel(bonusItem);
                    _onEconomyUpdated?.Invoke();
                    RefreshAchievementRows();
                });
            }
        }

        private void GrantBonusSkillLabel(string bonusItem)
        {
            if (bonusItem.Contains("Hint")) _store.HintStock += 1;
            else if (bonusItem.Contains("Swap")) _store.SwapStock += 1;
            else if (bonusItem.Contains("Bomb")) _store.BombStock += 1;
            else if (bonusItem.Contains("Freeze")) _store.FreezeStock += 1;
            else if (bonusItem.Contains("Undo")) _store.UndoStock += 1;
            else if (bonusItem.Contains("All"))
            {
                _store.HintStock += 2;
                _store.UndoStock += 2;
                _store.BombStock += 2;
                _store.FreezeStock += 2;
                _store.SwapStock += 2;
            }
        }

        private static void ClearChildren(Transform container)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform ch = container.GetChild(i);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }
        }
    }
}

