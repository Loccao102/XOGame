#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using XOPlayable.Ads;

namespace XOPlayable.EditorTools
{
    /// <summary>
    /// Unified Android and iOS build configurator, procedural 1024x1024 app icon generator,
    /// Xcode PostProcess manifest patcher, and headless CI build entrypoints.
    /// Keeps all mobile-only assets outside Resources/ so WebGL stays under 5 MB.
    /// </summary>
    public static class XOMobileBuildEditor
    {
        public const string BundleId = "vn.myg.gomukutower";
        public const string AppDisplayName = "Gomoku Tower";
        public const string CompanyDisplayName = "MyGStudio";
        public const string AppVersion = "1.0.0";
        private const string MobileAssetsFolder = "Assets/MobileAssets";
        private const string AppIconPath = "Assets/MobileAssets/AppIcon_1024.png";
        private const string AndroidRoundedIconPath = "Assets/MobileAssets/AppIcon_AndroidRounded_1024.png";
        private const string AdaptiveBgIconPath = "Assets/MobileAssets/AppIcon_AdaptiveBg_1024.png";
        private const string AdaptiveFgIconPath = "Assets/MobileAssets/AppIcon_AdaptiveFg_1024.png";

        [MenuItem("XO Mobile/1. Configure Android & iOS Settings (vn.myg.gomukutower)", false, 10)]
        public static void ConfigureMobileSettingsMenu()
        {
            ConfigureMobileSettings(interactive: true);
        }

        [MenuItem("XO Mobile/2. Generate App Icon (Assets/MobileAssets)", false, 20)]
        public static void GenerateAndAssignAppIconMenu()
        {
            Texture2D icon = GenerateAndAssignAppIcon();
            if (icon != null)
            {
                Debug.Log($"[XO Mobile] Generated & assigned 1024x1024 app icon at {AppIconPath}");
            }
        }

        [MenuItem("XO Mobile/3. Build Android APK (Builds/Android/GomokuTower.apk)", false, 30)]
        public static void BuildAndroidApkMenu()
        {
            BuildAndroid(buildAppBundle: false, interactive: true);
        }

        [MenuItem("XO Mobile/4. Build Android AAB Release (Builds/Android/GomokuTower.aab)", false, 40)]
        public static void BuildAndroidAabMenu()
        {
            BuildAndroid(buildAppBundle: true, interactive: true);
        }

        [MenuItem("XO Mobile/5. Export iOS Xcode Project (Builds/iOS_Xcode)", false, 50)]
        public static void ExportIosXcodeMenu()
        {
            ExportIosXcode(interactive: true);
        }

        // Headless CI entrypoints
        public static void ConfigureMobileSettingsCI()
        {
            ConfigureMobileSettings(interactive: false);
            EditorApplication.Exit(0);
        }

        public static void BuildAndroidApkCI()
        {
            bool ok = BuildAndroid(buildAppBundle: false, interactive: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void BuildAndroidAabCI()
        {
            bool ok = BuildAndroid(buildAppBundle: true, interactive: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void ExportIosXcodeCI()
        {
            bool ok = ExportIosXcode(interactive: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void ConfigureMobileSettings(bool interactive)
        {
            PlayerSettings.companyName = CompanyDisplayName;
            PlayerSettings.productName = AppDisplayName;
            PlayerSettings.bundleVersion = AppVersion;

            // Common mobile orientation & splash rules (phones lock Portrait at runtime via XOMobileBootstrap).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = Color.white;
            PlayerSettings.stripEngineCode = true;

            // Android settings
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            string versionCodeEnv = Environment.GetEnvironmentVariable("XO_BUILD_NUMBER");
            if (int.TryParse(versionCodeEnv, out int buildNum) && buildNum > 0)
            {
                PlayerSettings.Android.bundleVersionCode = buildNum;
                PlayerSettings.iOS.buildNumber = buildNum.ToString();
            }

            if (!int.TryParse(PlayerSettings.iOS.buildNumber, out int existingIosBuild) || existingIosBuild < 1)
                PlayerSettings.iOS.buildNumber = "1";

            // iOS settings
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.iOS, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.requiresFullScreen = true;

            GenerateAndAssignAppIcon();
            ApplyAdMobSettings();
            AssetDatabase.SaveAssets();

            if (interactive)
            {
                EditorUtility.DisplayDialog(
                    "Mobile Settings Configured",
                    $"Configured Android & iOS settings for {AppDisplayName} ({BundleId}).\n" +
                    "- Android: IL2CPP, ARMv7 + ARM64, Min SDK 25, Target Auto\n" +
                    "- iOS: IL2CPP, iOS 15.0+, iPhone & iPad\n" +
                    $"- App Icon: {AppIconPath}",
                    "OK");
            }
        }

        /// <summary>Writes the AdMob App ID into plugin settings and the highest-priority Android manifest.</summary>
        private static void ApplyAdMobSettings()
        {
            WriteAndroidAdMobMainManifest(XOAdMobConfig.AndroidAppId);

            Type settingsType = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                settingsType = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (settingsType != null) break;
            }
            if (settingsType == null)
            {
                Debug.LogWarning("[XO Mobile] Google Mobile Ads package not found; AdMob App ID not applied.");
                return;
            }

            MethodInfo load = settingsType.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            UnityEngine.Object instance = load != null ? load.Invoke(null, null) as UnityEngine.Object : null;
            if (instance == null) return;

            var so = new SerializedObject(instance);
            SetStringProp(so, "adMobAndroidAppId", XOAdMobConfig.AndroidAppId);
            SetStringProp(so, "adMobIOSAppId", XOAdMobConfig.IosAppId);
            SerializedProperty tracking = so.FindProperty("userTrackingUsageDescription");
            if (tracking != null && string.IsNullOrEmpty(tracking.stringValue))
                tracking.stringValue = "Used to deliver relevant ads and support free updates in Gomoku Tower.";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(instance);
            AssetDatabase.SaveAssets();
            Debug.Log($"[XO Mobile] AdMob App IDs applied (testAds={XOAdMobConfig.UseTestAds}) Android={XOAdMobConfig.AndroidAppId}");
        }

        private static void WriteAndroidAdMobMainManifest(string androidAppId)
        {
            if (string.IsNullOrWhiteSpace(androidAppId)) return;
            const string androidPluginDir = "Assets/Plugins/Android";
            if (!Directory.Exists(androidPluginDir)) Directory.CreateDirectory(androidPluginDir);

            string escapedId = System.Security.SecurityElement.Escape(androidAppId.Trim()) ?? androidAppId.Trim();
            string launcherActivity = PlayerSettings.Android.applicationEntry == AndroidApplicationEntry.GameActivity
                ? "    <activity android:name=\"com.unity3d.player.UnityPlayerGameActivity\" android:theme=\"@style/BaseUnityGameActivityTheme\">\n" +
                  "      <intent-filter>\n" +
                  "        <action android:name=\"android.intent.action.MAIN\" />\n" +
                  "        <category android:name=\"android.intent.category.LAUNCHER\" />\n" +
                  "      </intent-filter>\n" +
                  "      <meta-data android:name=\"unityplayer.UnityActivity\" android:value=\"true\" />\n" +
                  "      <meta-data android:name=\"android.app.lib_name\" android:value=\"game\" />\n" +
                  "    </activity>\n"
                : "    <activity android:name=\"com.unity3d.player.UnityPlayerActivity\" android:theme=\"@style/UnityThemeSelector\">\n" +
                  "      <intent-filter>\n" +
                  "        <action android:name=\"android.intent.action.MAIN\" />\n" +
                  "        <category android:name=\"android.intent.category.LAUNCHER\" />\n" +
                  "      </intent-filter>\n" +
                  "      <meta-data android:name=\"unityplayer.UnityActivity\" android:value=\"true\" />\n" +
                  "    </activity>\n";
            string manifestPath = Path.Combine(androidPluginDir, "AndroidManifest.xml");
            string manifestContent =
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"\n" +
                "    xmlns:tools=\"http://schemas.android.com/tools\"\n" +
                "    package=\"vn.myg.gomukutower\">\n" +
                "  <application>\n" +
                launcherActivity +
                $"    <meta-data android:name=\"com.google.android.gms.ads.APPLICATION_ID\" android:value=\"{escapedId}\" tools:replace=\"android:value\" />\n" +
                "  </application>\n" +
                "</manifest>\n";
            if (!File.Exists(manifestPath) || File.ReadAllText(manifestPath) != manifestContent)
            {
                File.WriteAllText(manifestPath, manifestContent);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

        }

        private static void SetStringProp(SerializedObject so, string name, string value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.stringValue = value;
        }

        private static bool BuildAndroid(bool buildAppBundle, bool interactive)
        {
            if (!XOAdMobConfig.UseTestAds && !XOAdMobConfig.IsAndroidProductionReady)
            {
                Debug.LogError("[XO Mobile] Production Android AdMob IDs are missing, malformed, mismatched, or still use Google's sample IDs. Check XOAdMobConfig.cs before building.");
                return false;
            }

            ConfigureMobileSettings(interactive: false);
            if (interactive) EditorSceneManager.SaveOpenScenes();

            string outDir = "Builds/Android";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            ApplyOptionalAndroidKeystore(preferLocalReleaseKeystore: true);

            if (buildAppBundle && !HasAndroidReleaseSigningConfiguration())
            {
                const string message = "A release AAB needs a valid custom keystore, alias, and passwords. Configure these in the ignored Keystores/keystore.env file.";
                Debug.LogError("[XO Mobile] " + message);
                if (interactive) EditorUtility.DisplayDialog("Release Keystore Required", message, "OK");
                return false;
            }

            string outFile = Path.Combine(outDir, buildAppBundle ? "GomokuTower.aab" : "GomokuTower.apk");
            string scenePath = ResolveMainScenePath();

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outFile,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            AssetDatabase.SaveAssets();
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                long bytes = File.Exists(outFile) ? new FileInfo(outFile).Length : 0;
                Debug.Log($"[XO Mobile] Android build succeeded: {Path.GetFullPath(outFile)} ({bytes / (1024f * 1024f):F2} MB) [testAds={XOAdMobConfig.UseTestAds}, customKeystore={PlayerSettings.Android.useCustomKeystore}]");
                if (File.Exists(outFile))
                {
                    string handoffBuildDir = Path.Combine("Builds", "Handoff", "GomokuTower", "Build");
                    if (!Directory.Exists(handoffBuildDir)) Directory.CreateDirectory(handoffBuildDir);
                    string extension = buildAppBundle ? "aab" : "apk";
                    string handoffArtifact = Path.Combine(handoffBuildDir, $"GomokuTower_v{AppVersion}.{extension}");
                    File.Copy(outFile, handoffArtifact, overwrite: true);
                    Debug.Log($"[XO Mobile] Synced release handoff {extension.ToUpperInvariant()}: {Path.GetFullPath(handoffArtifact)}");
                }
                if (interactive) EditorUtility.RevealInFinder(outFile);
                return true;
            }

            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    Debug.Log($"[XO Mobile] Build step '{step.name}': {message.content}");
                }
            }
            Debug.LogError($"[XO Mobile] Android build failed: {report.summary.result} ({report.summary.totalErrors} error(s)).");
            return false;
        }

        private static bool ExportIosXcode(bool interactive)
        {
            if (!XOAdMobConfig.UseTestAds && !XOAdMobConfig.IsIosProductionReady)
            {
                Debug.LogError("[XO Mobile] Production iOS AdMob IDs are missing, malformed, mismatched, or still use Google's sample IDs. Check XOAdMobConfig.cs before exporting iOS.");
                return false;
            }

            ConfigureMobileSettings(interactive: false);
            if (interactive) EditorSceneManager.SaveOpenScenes();

            // Clean fresh export directory (never Append on top of a previous Xcode export)
            // and force Symlink Sources OFF so Windows zip archives keep real files for macOS.
            EditorUserBuildSettings.symlinkSources = false;
            string outDir = "Builds/iOS_Xcode";
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, recursive: true);
            }
            Directory.CreateDirectory(outDir);

            string scenePath = ResolveMainScenePath();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            AssetDatabase.SaveAssets();
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[XO Mobile] iOS Xcode project exported to: {Path.GetFullPath(outDir)} [testAds={XOAdMobConfig.UseTestAds}, iosAppId={XOAdMobConfig.IosAppId}, bundle={BundleId}, ver={AppVersion} ({PlayerSettings.iOS.buildNumber})]");
                if (interactive) EditorUtility.RevealInFinder(outDir);
                return true;
            }

            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    Debug.Log($"[XO Mobile] iOS step '{step.name}': {message.content}");
                }
            }
            Debug.LogError($"[XO Mobile] iOS export failed: {report.summary.result} ({report.summary.totalErrors} error(s)).");
            return false;
        }

        private static bool HasAndroidReleaseSigningConfiguration()
        {
            string keystorePath = PlayerSettings.Android.keystoreName;
            return PlayerSettings.Android.useCustomKeystore
                && !string.IsNullOrWhiteSpace(keystorePath)
                && File.Exists(keystorePath)
                && !string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName)
                && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
                && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
        }

        private static void ApplyOptionalAndroidKeystore(bool preferLocalReleaseKeystore)
        {
            string ksPath = Environment.GetEnvironmentVariable("XO_ANDROID_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("XO_ANDROID_KEYSTORE_PASS");
            string aliasName = Environment.GetEnvironmentVariable("XO_ANDROID_KEYALIAS_NAME");
            string aliasPass = Environment.GetEnvironmentVariable("XO_ANDROID_KEYALIAS_PASS");

            if (string.IsNullOrEmpty(ksPath) && preferLocalReleaseKeystore)
            {
                string localEnvPath = Path.GetFullPath(Path.Combine("Keystores", "keystore.env"));
                if (File.Exists(localEnvPath))
                {
                    foreach (string rawLine in File.ReadAllLines(localEnvPath))
                    {
                        string line = rawLine.Trim();
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        switch (key)
                        {
                            case "XO_ANDROID_KEYSTORE_PATH": ksPath = val; break;
                            case "XO_ANDROID_KEYSTORE_PASS": ksPass = val; break;
                            case "XO_ANDROID_KEYALIAS_NAME": aliasName = val; break;
                            case "XO_ANDROID_KEYALIAS_PASS": aliasPass = val; break;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(ksPath) && !Path.IsPathRooted(ksPath))
                ksPath = Path.GetFullPath(ksPath);

            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass ?? "";
                PlayerSettings.Android.keyaliasName = aliasName ?? "";
                PlayerSettings.Android.keyaliasPass = !string.IsNullOrEmpty(aliasPass) ? aliasPass : (ksPass ?? "");
                Debug.Log($"[XO Mobile] Using Android release keystore: {ksPath} (alias={aliasName})");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }
        }

        private static string ResolveMainScenePath()
        {
            string scenePath = EditorSceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(scenePath) && File.Exists(scenePath))
                return scenePath;

            if (File.Exists("Assets/Scenes/SampleScene.unity"))
                return "Assets/Scenes/SampleScene.unity";

            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path)) return s.path;
            }
            return "Assets/Scenes/SampleScene.unity";
        }

        public static Texture2D GenerateAndAssignAppIcon()
        {
            if (!Directory.Exists(MobileAssetsFolder))
                Directory.CreateDirectory(MobileAssetsFolder);

            WriteIconPng(AppIconPath, RenderIosOpaqueIconTexture);
            WriteIconPng(AndroidRoundedIconPath, RenderAndroidRoundedIconTexture);
            WriteIconPng(AdaptiveBgIconPath, RenderAdaptiveBgTexture);
            WriteIconPng(AdaptiveFgIconPath, RenderAdaptiveFgTexture);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Texture2D iosIconTex = ConfigureAndLoadIcon(AppIconPath, alphaIsTransparency: false);
            Texture2D androidRoundedTex = ConfigureAndLoadIcon(AndroidRoundedIconPath, alphaIsTransparency: true);
            Texture2D adaptiveBgTex = ConfigureAndLoadIcon(AdaptiveBgIconPath, alphaIsTransparency: false);
            Texture2D adaptiveFgTex = ConfigureAndLoadIcon(AdaptiveFgIconPath, alphaIsTransparency: true);

            if (iosIconTex != null)
            {
                AssignIconsForTarget(NamedBuildTarget.iOS, iosIconTex);
                PlatformIconKind[] iosKinds = PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.iOS);
                if (iosKinds != null)
                {
                    for (int k = 0; k < iosKinds.Length; k++)
                    {
                        PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, iosKinds[k]);
                        if (icons == null || icons.Length == 0) continue;
                        for (int i = 0; i < icons.Length; i++)
                            icons[i].SetTexture(iosIconTex);
                        PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, iosKinds[k], icons);
                    }
                }
            }

            Texture2D primaryAndroidTex = androidRoundedTex != null ? androidRoundedTex : iosIconTex;
            if (primaryAndroidTex != null)
            {
                AssignIconsForTarget(NamedBuildTarget.Android, primaryAndroidTex);
                PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android);
                if (kinds != null)
                {
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        PlatformIconKind kind = kinds[k];
                        PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                        if (icons == null || icons.Length == 0) continue;

                        if (icons[0].maxLayerCount >= 2 && adaptiveBgTex != null && adaptiveFgTex != null)
                        {
                            for (int i = 0; i < icons.Length; i++)
                                icons[i].SetTextures(adaptiveBgTex, adaptiveFgTex);
                        }
                        else
                        {
                            for (int i = 0; i < icons.Length; i++)
                                icons[i].SetTexture(primaryAndroidTex);
                        }
                        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                    }
                }
            }

            return primaryAndroidTex != null ? primaryAndroidTex : iosIconTex;
        }

        private static void WriteIconPng(string path, Func<int, Texture2D> renderer)
        {
            Texture2D generated = renderer(1024);
            byte[] png = generated.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(generated);
            File.WriteAllBytes(path, png);
        }

        private static Texture2D ConfigureAndLoadIcon(string path, bool alphaIsTransparency)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
                if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; changed = true; }
                if (changed) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void AssignIconsForTarget(NamedBuildTarget target, Texture2D iconTex)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes == null || sizes.Length == 0) return;

            Texture2D[] slots = new Texture2D[sizes.Length];
            for (int i = 0; i < slots.Length; i++) slots[i] = iconTex;
            PlayerSettings.SetIcons(target, slots, IconKind.Application);
        }

        private static Texture2D RenderIosOpaqueIconTexture(int size)
        {
            Texture2D rgba = RenderBoardIconTexture(size, boardScale: 1.0f, roundedMask: false, transparentBg: false);
            var rgb = new Texture2D(size, size, TextureFormat.RGB24, false);
            rgb.SetPixels32(rgba.GetPixels32());
            rgb.Apply(false, false);
            UnityEngine.Object.DestroyImmediate(rgba);
            return rgb;
        }

        private static Texture2D RenderAndroidRoundedIconTexture(int size)
            => RenderBoardIconTexture(size, boardScale: 0.96f, roundedMask: true, transparentBg: false);

        private static Texture2D RenderAdaptiveBgTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Color bgTop = new Color(0.996f, 0.980f, 0.925f, 1f);
            Color bgBot = new Color(0.863f, 0.933f, 1.0f, 1f);
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                Color bg = Color.Lerp(bgBot, bgTop, y * inv);
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = bg;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D RenderAdaptiveFgTexture(int size)
            => RenderBoardIconTexture(size, boardScale: 0.275f / 0.37f, roundedMask: false, transparentBg: true);

        private static Texture2D RenderBoardIconTexture(int size, float boardScale, bool roundedMask, bool transparentBg)
        {
            TextureFormat fmt = (!roundedMask && !transparentBg) ? TextureFormat.RGB24 : TextureFormat.RGBA32;
            var tex = new Texture2D(size, size, fmt, false);
            var pixels = new Color32[size * size];

            Color bgTop = new Color(0.996f, 0.980f, 0.925f, 1f);
            Color bgBot = new Color(0.863f, 0.933f, 1.0f, 1f);
            Color woodTop = new Color(0.902f, 0.718f, 0.522f, 1f);
            Color woodBot = new Color(0.722f, 0.518f, 0.314f, 1f);
            Color woodEdge = new Color(0.561f, 0.369f, 0.204f, 1f);
            Color boardCream = new Color(1.0f, 0.984f, 0.949f, 1f);
            Color gridCol = new Color(0.886f, 0.831f, 0.753f, 1f);
            Color xCol = new Color(0.145f, 0.659f, 0.988f, 1f);
            Color oCol = new Color(0.980f, 0.325f, 0.455f, 1f);

            float halfWood = 0.37f * boardScale;
            float radWood = 0.085f * boardScale;
            float halfInner = 0.31f * boardScale;
            float radInner = 0.055f * boardScale;
            float pieceOff = 0.145f * boardScale;
            float xArm = 0.090f * boardScale;
            float xThick = 0.028f * boardScale;
            float oRad = 0.072f * boardScale;
            float oThick = 0.026f * boardScale;
            float gridHalf = 0.008f * boardScale;
            float shadowDrop = 0.020f * boardScale;

            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv;
                Color bg = transparentBg ? new Color(0f, 0f, 0f, 0f) : Color.Lerp(bgBot, bgTop, ny);
                float woodGradT = Mathf.InverseLerp(0.50f - halfWood, 0.50f + halfWood, ny);
                Color woodGrad = Color.Lerp(woodBot, woodTop, woodGradT);

                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv;
                    Color c = bg;

                    float dShadow = SdfRoundedBox(nx - 0.5f, ny - (0.50f - shadowDrop), halfWood, halfWood, radWood);
                    float dWood = SdfRoundedBox(nx - 0.5f, ny - 0.50f, halfWood, halfWood, radWood);
                    float dInner = SdfRoundedBox(nx - 0.5f, ny - 0.50f, halfInner, halfInner, radInner);

                    if (transparentBg)
                    {
                        float dBoardUnion = Mathf.Min(dShadow, dWood);
                        float boardAlpha = 1f - Mathf.Clamp01((dBoardUnion + 0.004f) / 0.008f);
                        if (boardAlpha <= 0f)
                        {
                            pixels[y * size + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }
                        c = woodEdge;
                        c = BlendSdf(c, woodGrad, dWood, 0.004f);
                        c = BlendSdf(c, boardCream, dInner, 0.004f);
                        c.a = boardAlpha;
                    }
                    else
                    {
                        c = BlendSdf(c, woodEdge, dShadow, 0.004f);
                        c = BlendSdf(c, woodGrad, dWood, 0.004f);
                        c = BlendSdf(c, boardCream, dInner, 0.004f);
                    }

                    // 2x2 grid divider lines inside board
                    if (dInner < 0f)
                    {
                        float dV = Mathf.Abs(nx - 0.5f) - gridHalf;
                        float dH = Mathf.Abs(ny - 0.5f) - gridHalf;
                        c = BlendSdfKeepAlpha(c, gridCol, Mathf.Min(dV, dH), 0.004f);
                    }

                    // Diagonal Sky-Blue X pieces (top-left & bottom-right)
                    float dX1 = SdfCross(nx - (0.5f - pieceOff), ny - (0.5f + pieceOff), xArm, xThick);
                    float dX2 = SdfCross(nx - (0.5f + pieceOff), ny - (0.5f - pieceOff), xArm, xThick);
                    c = BlendSdfKeepAlpha(c, xCol, Mathf.Min(dX1, dX2), 0.004f);

                    // Coral-Pink O pieces (top-right & bottom-left)
                    float dO1 = Mathf.Abs(Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f + pieceOff, 0.5f + pieceOff)) - oRad) - oThick;
                    float dO2 = Mathf.Abs(Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f - pieceOff, 0.5f - pieceOff)) - oRad) - oThick;
                    c = BlendSdfKeepAlpha(c, oCol, Mathf.Min(dO1, dO2), 0.004f);

                    if (roundedMask)
                    {
                        float dMask = SdfRoundedBox(nx - 0.5f, ny - 0.5f, 0.485f, 0.485f, 0.22f);
                        c.a *= 1f - Mathf.Clamp01((dMask + 0.003f) / 0.006f);
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Color BlendSdf(Color dst, Color src, float sdf, float aa)
        {
            float alpha = 1f - Mathf.Clamp01((sdf + aa) / (2f * aa));
            return Color.Lerp(dst, src, alpha);
        }

        private static Color BlendSdfKeepAlpha(Color dst, Color src, float sdf, float aa)
        {
            float t = 1f - Mathf.Clamp01((sdf + aa) / (2f * aa));
            Color mixed = Color.Lerp(new Color(dst.r, dst.g, dst.b, 1f), new Color(src.r, src.g, src.b, 1f), t);
            mixed.a = dst.a;
            return mixed;
        }

        private static float SdfRoundedBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx + r;
            float qy = Mathf.Abs(py) - by + r;
            float lenOut = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return lenOut + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float SdfCapsule(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float pax = px - ax;
            float pay = py - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float denom = Mathf.Max(0.00001f, bax * bax + bay * bay);
            float h = Mathf.Clamp01((pax * bax + pay * bay) / denom);
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float SdfCross(float px, float py, float arm, float r)
        {
            float d1 = SdfCapsule(px, py, -arm, -arm, arm, arm, r);
            float d2 = SdfCapsule(px, py, -arm, arm, arm, -arm, r);
            return Mathf.Min(d1, d2);
        }

        [PostProcessBuild(90)]
        public static void OnPostProcessIosBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS || string.IsNullOrEmpty(pathToBuiltProject)) return;

            string srcPrivacy = "Assets/Plugins/iOS/PrivacyInfo.xcprivacy";
            string dstPrivacy = Path.Combine(pathToBuiltProject, "PrivacyInfo.xcprivacy");
            if (File.Exists(srcPrivacy) && !File.Exists(dstPrivacy))
            {
                File.Copy(srcPrivacy, dstPrivacy, overwrite: true);
            }

            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            if (File.Exists(plistPath))
            {
                string plist = File.ReadAllText(plistPath);
                plist = UpsertPlistBoolean(plist, "ITSAppUsesNonExemptEncryption", false);
                plist = UpsertPlistString(plist, "NSUserTrackingUsageDescription", "Used to deliver relevant rewards and support free updates in Gomoku Tower.");
                if (!string.IsNullOrWhiteSpace(XOAdMobConfig.IosAppId))
                    plist = UpsertPlistString(plist, "GADApplicationIdentifier", XOAdMobConfig.IosAppId.Trim());
                plist = EnsureSkAdNetworkGoogleId(plist);
                File.WriteAllText(plistPath, plist);
            }

            EnsureIosMarketingAppIcon(pathToBuiltProject);
        }

        private static void EnsureIosMarketingAppIcon(string pathToBuiltProject)
        {
            string iconSetDir = Path.Combine(pathToBuiltProject, "Unity-iPhone", "Images.xcassets", "AppIcon.appiconset");
            string contentsPath = Path.Combine(iconSetDir, "Contents.json");
            if (!Directory.Exists(iconSetDir) || !File.Exists(contentsPath) || !File.Exists(AppIconPath)) return;

            string json = File.ReadAllText(contentsPath);
            if (json.Contains("ios-marketing")) return;

            const string marketingFile = "Icon-AppStore-1024.png";
            File.Copy(AppIconPath, Path.Combine(iconSetDir, marketingFile), overwrite: true);

            int imagesIdx = json.IndexOf("\"images\"", StringComparison.Ordinal);
            int arrayEndIdx = imagesIdx >= 0 ? json.IndexOf(']', imagesIdx) : -1;
            if (arrayEndIdx > 0)
            {
                string entry =
                    ",\n\t\t{\n" +
                    $"\t\t\t\"filename\" : \"{marketingFile}\",\n" +
                    "\t\t\t\"idiom\" : \"ios-marketing\",\n" +
                    "\t\t\t\"scale\" : \"1x\",\n" +
                    "\t\t\t\"size\" : \"1024x1024\"\n" +
                    "\t\t}\n\t";
                json = json.Insert(arrayEndIdx, entry);
                File.WriteAllText(contentsPath, json);
            }
        }

        private static string EnsureSkAdNetworkGoogleId(string plist)
        {
            const string googleSkId = "cstr6suwn9.skadnetwork";
            if (plist.Contains(googleSkId)) return plist;

            if (plist.Contains("<key>SKAdNetworkItems</key>"))
            {
                int keyIdx = plist.IndexOf("<key>SKAdNetworkItems</key>", StringComparison.Ordinal);
                int arrIdx = plist.IndexOf("<array>", keyIdx, StringComparison.Ordinal);
                if (arrIdx >= 0)
                {
                    string item = $"\n\t\t<dict>\n\t\t\t<key>SKAdNetworkIdentifier</key>\n\t\t\t<string>{googleSkId}</string>\n\t\t</dict>";
                    return plist.Insert(arrIdx + "<array>".Length, item);
                }
            }

            string block =
                "\t<key>SKAdNetworkItems</key>\n" +
                "\t<array>\n" +
                "\t\t<dict>\n" +
                "\t\t\t<key>SKAdNetworkIdentifier</key>\n" +
                $"\t\t\t<string>{googleSkId}</string>\n" +
                "\t\t</dict>\n" +
                "\t</array>\n";
            return InsertBeforeLastDictClose(plist, block);
        }

        private static string UpsertPlistBoolean(string plist, string key, bool value)
        {
            string valTag = value ? "<true/>" : "<false/>";
            string pattern = $@"<key>{Regex.Escape(key)}</key>\s*<(true|false)/>";
            if (Regex.IsMatch(plist, pattern))
            {
                return Regex.Replace(plist, pattern, $"<key>{key}</key>\n\t{valTag}");
            }
            return InsertBeforeLastDictClose(plist, $"\t<key>{key}</key>\n\t{valTag}\n");
        }

        private static string UpsertPlistString(string plist, string key, string value)
        {
            string escaped = System.Security.SecurityElement.Escape(value) ?? value;
            string pattern = $@"<key>{Regex.Escape(key)}</key>\s*<string>[\s\S]*?</string>";
            if (Regex.IsMatch(plist, pattern))
            {
                return Regex.Replace(plist, pattern, $"<key>{key}</key>\n\t<string>{escaped}</string>");
            }
            return InsertBeforeLastDictClose(plist, $"\t<key>{key}</key>\n\t<string>{escaped}</string>\n");
        }

        private static string InsertBeforeLastDictClose(string plist, string block)
        {
            int idx = plist.LastIndexOf("</dict>", StringComparison.Ordinal);
            return idx >= 0 ? plist.Insert(idx, block) : plist;
        }
    }
}
#endif
