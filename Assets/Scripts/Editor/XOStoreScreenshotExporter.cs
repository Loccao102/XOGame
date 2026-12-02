#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.UI;

namespace XOPlayable.EditorTools
{
    /// <summary>
    /// Captures crisp, opaque 1080x1920 vertical Google Play Store screenshots directly from the live Unity UI.
    /// Run without -nographics so the GPU renders all procedural sprites, fonts, and shadows cleanly.
    /// </summary>
    public static class XOStoreScreenshotExporter
    {
        private const int CaptureWidth = 1080;
        private const int CaptureHeight = 1920;

        [MenuItem("XO Mobile/6. Export Google Play Screenshots (1080x1920)", false, 60)]
        public static void ExportStoreScreenshotsMenu()
        {
            ExportStoreScreenshots(Path.Combine("Builds", "Handoff", "GomokuTower", "StoreAssets"), CaptureWidth, CaptureHeight);
        }

        [MenuItem("XO Mobile/7. Export iOS App Store Screenshots (iPhone + iPad)", false, 61)]
        public static void ExportIosStoreScreenshotsMenu()
        {
            ExportAllIosStoreScreenshots();
        }

        public static void ExportStoreScreenshotsCI()
        {
            bool ok = ExportStoreScreenshots(Path.Combine("Builds", "Handoff", "GomokuTower", "StoreAssets"), CaptureWidth, CaptureHeight);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void ExportIosStoreScreenshotsCI()
        {
            bool ok = ExportAllIosStoreScreenshots();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool ExportAllIosStoreScreenshots()
        {
            string baseDir = Path.Combine("Builds", "Handoff", "GomokuTower_iOS", "StoreAssets");
            bool ok1 = ExportStoreScreenshots(Path.Combine(baseDir, "iPhone"), 1320, 2868);
            bool ok2 = ExportStoreScreenshots(Path.Combine(baseDir, "iPhone_1206x2622"), 1206, 2622);
            bool ok3 = ExportStoreScreenshots(Path.Combine(baseDir, "iPad"), 2064, 2752);
            return ok1 && ok2 && ok3;
        }

        private static bool ExportStoreScreenshots(string outDir, int captureWidth, int captureHeight)
        {
            XOUIIconImporter.EnsureAllXOUIIconsImportedAsSprites();

            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            XOGameController prevInstance = XOGameController.Instance;
            Camera prevMainCam = Camera.main;
            EventSystem prevEventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();

            bool savedTower2Mode = XORoguelikeRunManager.IsTower2Mode;
            bool savedRunActive = XORoguelikeRunManager.DefaultRun.IsRunActive;
            int savedFloor = XORoguelikeRunManager.DefaultRun.CurrentFloor;
            int savedLives = XORoguelikeRunManager.DefaultRun.Lives;
            var savedRelics = new List<CaroRelicType>(XORoguelikeRunManager.DefaultRun.EquippedRelics);
            int savedPuzzleStage = XOProgressionSystem.CurrentPuzzleStage;

            GameObject host = null;
            GameObject camObj = null;
            Transform canvasTransform = null;
            RenderTexture rt = null;
            Texture2D tex = null;

            try
            {
                SetStaticProperty(typeof(XOGameController), "Instance", null);

                host = new GameObject("StoreScreenshotHost");
                XOGameController ctrl = host.AddComponent<XOGameController>();
                ctrl.enableAmbientBgm = false;
                ctrl.enableHaptics = false;

                MethodInfo awakeMethod = typeof(XOGameController).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
                awakeMethod?.Invoke(ctrl, null);

                canvasTransform = GetPrivateField<Transform>(ctrl, "_canvasTransform");
                XOResponsiveLayoutService layout = GetPrivateField<XOResponsiveLayoutService>(ctrl, "_layout");
                XOCaroEngine engine = GetPrivateField<XOCaroEngine>(ctrl, "_engine");
                XOBattlePresenter battle = GetPrivateField<XOBattlePresenter>(ctrl, "_battle");
                XOBattleEffectsPresenter effects = GetPrivateField<XOBattleEffectsPresenter>(ctrl, "_effects");
                XOLobbyPresenter lobby = GetPrivateField<XOLobbyPresenter>(ctrl, "_lobby");
                XOModeSelectModal modeModal = GetPrivateField<XOModeSelectModal>(ctrl, "_modeModal");
                XOSettingsModal settingsModal = GetPrivateField<XOSettingsModal>(ctrl, "_settingsModal");
                XORelicLibraryModal relicLibraryModal = GetPrivateField<XORelicLibraryModal>(ctrl, "_relicLibraryModal");
                XOTowerModal towerModal = GetPrivateField<XOTowerModal>(ctrl, "_towerModal");
                XOCaravanModal caravanModal = GetPrivateField<XOCaravanModal>(ctrl, "_caravanModal");
                XORelicInfoPopup relicInfoPopup = GetPrivateField<XORelicInfoPopup>(ctrl, "_relicInfoPopup");
                XOThemeShopModal themeShopModal = GetPrivateField<XOThemeShopModal>(ctrl, "_themeShopModal");
                XOLeaderboardModal leaderboardModal = GetPrivateField<XOLeaderboardModal>(ctrl, "_leaderboardModal");
                XOLuckyWheelModal luckyWheelModal = GetPrivateField<XOLuckyWheelModal>(ctrl, "_luckyWheelModal");
                XOGuideModal guideModal = GetPrivateField<XOGuideModal>(ctrl, "_guideModal");
                XOResultModalsPresenter resultModals = GetPrivateField<XOResultModalsPresenter>(ctrl, "_resultModals");

                if (canvasTransform == null || layout == null)
                {
                    Debug.LogError("[XO StoreScreenshots] Failed to initialize UI hierarchy.");
                    return false;
                }

                Canvas rootCanvas = canvasTransform.GetComponent<Canvas>();
                RectTransform canvasRT = canvasTransform.GetComponent<RectTransform>();
                if (rootCanvas != null)
                {
                    rootCanvas.renderMode = RenderMode.WorldSpace;
                }

                // Hide any mobile splash overlay and the WebGL-only "GET" CTA button so screenshots match the real Android app.
                Transform splash = canvasTransform.Find("XOLoadingSplashOverlay");
                if (splash != null) splash.gameObject.SetActive(false);
                Button installBtn = lobby != null ? GetPrivateField<Button>(lobby, "_installBtn") : null;
                if (installBtn != null) installBtn.gameObject.SetActive(false);

                void AdvanceLobbyDemoToWinPose()
                {
                    XOLobbyBoardDemo demo = lobby != null ? GetPrivateField<XOLobbyBoardDemo>(lobby, "_demo") : null;
                    if (demo == null) return;
                    FieldInfo timeField = typeof(XOLobbyBoardDemo).GetField("_time", BindingFlags.NonPublic | BindingFlags.Instance);
                    MethodInfo updateMethod = typeof(XOLobbyBoardDemo).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
                    timeField?.SetValue(demo, 4.6f);
                    updateMethod?.Invoke(demo, null);
                }

                camObj = new GameObject("StoreScreenshotCamera");
                Camera captureCam = camObj.AddComponent<Camera>();
                captureCam.orthographic = true;
                captureCam.clearFlags = CameraClearFlags.SolidColor;
                captureCam.backgroundColor = new Color(0.99f, 0.97f, 0.92f, 1f);
                captureCam.nearClipPlane = 1f;
                captureCam.farClipPlane = 2000f;
                captureCam.cullingMask = ~0;
                captureCam.allowHDR = false;
                captureCam.allowMSAA = true;
                if (rootCanvas != null) rootCanvas.worldCamera = captureCam;

                rt = new RenderTexture(captureWidth, captureHeight, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 4;
                rt.Create();
                captureCam.targetTexture = rt;

                tex = new Texture2D(captureWidth, captureHeight, TextureFormat.RGB24, false);

                GameObject[] allModalRoots =
                {
                    modeModal?.RootObj,
                    settingsModal?.RootObj,
                    relicLibraryModal?.RootObj,
                    towerModal?.RootObj,
                    caravanModal?.RootObj,
                    relicInfoPopup?.RootObj,
                    themeShopModal?.RootObj,
                    leaderboardModal?.RootObj,
                    luckyWheelModal?.RootObj,
                    guideModal?.RootObj,
                    resultModals?.ReviveModalRoot,
                    resultModals?.ResultModalRoot
                };

                void CloseAllModals()
                {
                    for (int i = 0; i < allModalRoots.Length; i++)
                        if (allModalRoots[i] != null && allModalRoots[i].activeSelf)
                            allModalRoots[i].SetActive(false);
                }

                void SetupTower4Relics()
                {
                    XORoguelikeRunManager.IsTower2Mode = false;
                    XORoguelikeRunManager.DefaultRun.StartNewRun(12345);
                    XORoguelikeRunManager.DefaultRun.EquippedRelics.Clear();
                    XORoguelikeRunManager.DefaultRun.EquipRelic(CaroRelicType.ChronoPocket);
                    XORoguelikeRunManager.DefaultRun.EquipRelic(CaroRelicType.MirrorPrism);
                    XORoguelikeRunManager.DefaultRun.EquipRelic(CaroRelicType.EmberBrand);
                    XORoguelikeRunManager.DefaultRun.EquipRelic(CaroRelicType.AlchemistStone);
                }

                void SeedMoves(params (int r, int c)[] moves)
                {
                    if (engine == null || battle == null) return;
                    for (int i = 0; i < moves.Length; i++)
                    {
                        if (engine.State != MatchState.Playing) break;
                        engine.PlacePiece(moves[i].r, moves[i].c);
                    }
                    battle.RefreshAllCells(animateLastMove: false);
                }

                Vector2Int res = new Vector2Int(captureWidth, captureHeight);
                ctrl.DebugScreenSizeOverride = res;

                var shots = new List<(string fileName, Action setup)>
                {
                    ("Screenshot_01.png", () =>
                    {
                        CloseAllModals();
                        ctrl.ReturnToLobby();
                    }),
                    ("Screenshot_02.png", () =>
                    {
                        CloseAllModals();
                        ctrl.currentGameMode = GameMode.VsAI;
                        ctrl.currentVariant = XOVariantRule.ClassicCaro;
                        ctrl.currentBoardSize = 15;
                        ctrl.winLength = 5;
                        ctrl.SetScreenState(ScreenState.Battle);
                        ctrl.StartNewMatch(15);
                        SeedMoves(
                            (7, 7), (7, 8),
                            (6, 7), (8, 7),
                            (5, 7), (4, 7),
                            (6, 6), (6, 8),
                            (5, 5), (4, 4),
                            (7, 6), (8, 6),
                            (8, 8), (5, 8));
                    }),
                    ("Screenshot_03.png", () =>
                    {
                        CloseAllModals();
                        SetupTower4Relics();
                        ctrl.StartTowerMatch(1);
                        ctrl.RefreshBattleRelicBarUI();
                        SeedMoves(
                            (4, 4), (4, 5),
                            (3, 4), (5, 4),
                            (3, 5), (3, 3),
                            (2, 5), (5, 5),
                            (4, 3), (4, 6));
                    }),
                    ("Screenshot_04.png", () =>
                    {
                        CloseAllModals();
                        SetupTower4Relics();
                        ctrl.ReturnToLobby();
                        ctrl.OpenTowerModal();
                    }),
                    ("Screenshot_05.png", () =>
                    {
                        CloseAllModals();
                        XOProgressionSystem.CurrentPuzzleStage = 0;
                        ctrl.currentGameMode = GameMode.PuzzleStage;
                        ctrl.currentVariant = XOVariantRule.ClassicCaro;
                        ctrl.SetScreenState(ScreenState.Battle);
                        ctrl.StartNewMatch(9);
                    }),
                    ("Screenshot_06.png", () =>
                    {
                        CloseAllModals();
                        ctrl.ReturnToLobby();
                        themeShopModal?.Open();
                    })
                };

                RectTransform fxOverlayRT = effects != null ? GetPrivateField<RectTransform>(effects, "_fxOverlayRT") : null;
                void ClearFxOverlayImmediate()
                {
                    effects?.ClearTransientEffects();
                    if (fxOverlayRT == null) return;
                    for (int c = fxOverlayRT.childCount - 1; c >= 0; c--)
                    {
                        Transform child = fxOverlayRT.GetChild(c);
                        if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }

                for (int i = 0; i < shots.Count; i++)
                {
                    ClearFxOverlayImmediate();
                    shots[i].setup();
                    ClearFxOverlayImmediate();
                    if (installBtn != null) installBtn.gameObject.SetActive(false);
                    if (i == 0) AdvanceLobbyDemoToWinPose();

                    foreach (XOModalTracker tracker in canvasTransform.GetComponentsInChildren<XOModalTracker>(true))
                        tracker.enabled = false;
                    foreach (XOPopOnEnable pop in canvasTransform.GetComponentsInChildren<XOPopOnEnable>(true))
                    {
                        pop.enabled = false;
                        pop.transform.localScale = Vector3.one;
                    }

                    layout.UpdateLayout(ctrl.CurrentScreen, res, ctrl.currentBoardSize, force: true);
                    float refW = GetPrivateField<float>(layout, "_cachedRefW");
                    float refH = GetPrivateField<float>(layout, "_cachedRefH");
                    if (refW < 10f) refW = captureWidth;
                    if (refH < 10f) refH = captureHeight;

                    canvasRT.anchorMin = new Vector2(0.5f, 0.5f);
                    canvasRT.anchorMax = new Vector2(0.5f, 0.5f);
                    canvasRT.pivot = new Vector2(0.5f, 0.5f);
                    canvasRT.anchoredPosition = Vector2.zero;
                    canvasRT.localPosition = Vector3.zero;
                    canvasRT.localScale = Vector3.one;
                    canvasRT.sizeDelta = new Vector2(refW, refH);

                    Canvas.ForceUpdateCanvases();
                    RebuildLayoutRecursive(canvasRT);
                    Canvas.ForceUpdateCanvases();

                    camObj.transform.position = new Vector3(0f, 0f, -500f);
                    camObj.transform.rotation = Quaternion.identity;
                    captureCam.orthographicSize = refH * 0.5f;
                    captureCam.aspect = refW / refH;

                    RenderTexture prevActive = RenderTexture.active;
                    captureCam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, captureWidth, captureHeight), 0, 0, false);
                    tex.Apply(false, false);
                    RenderTexture.active = prevActive;

                    string fullPath = Path.Combine(outDir, shots[i].fileName);
                    byte[] png = tex.EncodeToPNG();
                    File.WriteAllBytes(fullPath, png);
                    Debug.Log($"[XO StoreScreenshots] Saved {Path.GetFileName(outDir)}/{shots[i].fileName} ({captureWidth}x{captureHeight}, {png.Length / 1024f:F1} KB)");
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[XO StoreScreenshots] Exception: {ex}");
                return false;
            }
            finally
            {
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (camObj != null) UnityEngine.Object.DestroyImmediate(camObj);
                if (canvasTransform != null) UnityEngine.Object.DestroyImmediate(canvasTransform.gameObject);
                if (host != null) UnityEngine.Object.DestroyImmediate(host);

                Camera afterMainCam = Camera.main;
                if (afterMainCam != null && afterMainCam != prevMainCam && afterMainCam.name == "Main Camera")
                    UnityEngine.Object.DestroyImmediate(afterMainCam.gameObject);
                EventSystem afterEs = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
                if (afterEs != null && afterEs != prevEventSystem && afterEs.name == "EventSystem")
                    UnityEngine.Object.DestroyImmediate(afterEs.gameObject);

                SetStaticProperty(typeof(XOGameController), "Instance", prevInstance);

                XORoguelikeRunManager.IsTower2Mode = savedTower2Mode;
                XORoguelikeRunManager.DefaultRun.IsRunActive = savedRunActive;
                XORoguelikeRunManager.DefaultRun.CurrentFloor = savedFloor;
                XORoguelikeRunManager.DefaultRun.Lives = savedLives;
                XORoguelikeRunManager.DefaultRun.EquippedRelics.Clear();
                XORoguelikeRunManager.DefaultRun.EquippedRelics.AddRange(savedRelics);
                XOProgressionSystem.CurrentPuzzleStage = savedPuzzleStage;
            }
        }

        private static void RebuildLayoutRecursive(RectTransform rt)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return;
            for (int i = 0; i < rt.childCount; i++)
                RebuildLayoutRecursive(rt.GetChild(i) as RectTransform);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            if (target == null) return default;
            FieldInfo fi = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return fi != null ? (T)fi.GetValue(target) : default;
        }

        private static void SetStaticProperty(Type type, string name, object value)
        {
            PropertyInfo pi = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (pi != null && pi.SetMethod != null) pi.SetValue(null, value);
        }
    }
}
#endif
