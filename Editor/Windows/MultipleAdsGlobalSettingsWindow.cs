using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    public class MultipleAdsGlobalSettingsWindow : MultipleAdsEditorWindowBase
    {
        private void OnGUI()
        {
            if (mainConfig == null) LoadOrCreateConfig();

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            DrawSharedHeader("Global App", "Global App Settings & Privacy", 
                "Configure your application name, package identifier, COPPA child-directed compliance, and mock simulator.");

            if (mainConfig == null)
            {
                EditorGUILayout.HelpBox("MultipleAdsManager Config not found. Create or assign one to proceed.", MessageType.Warning);
                if (GUILayout.Button("Regenerate MultipleAdsManager Config", GUILayout.Height(26)))
                {
                    mainConfig = MultipleAdsConfigGenerator.RegenerateConfig(showDialog: true);
                    LoadOrCreateConfig();
                    Repaint();
                }
                EditorGUILayout.EndScrollView();
                return;
            }

            DrawAppInfoSection();

            EditorGUILayout.Space(8);
            DrawPrivacyAndComplianceSection();

            EditorGUILayout.Space(8);
            DrawTestDevicesSection();

            EditorGUILayout.Space(8);
            DrawPackageUpdatesSection();

            EditorGUILayout.Space(12);
            EditorGUILayout.EndScrollView();
        }

        private void DrawPackageUpdatesSection()
        {
            EditorGUILayout.LabelField("Package Updates & Maintenance", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Installed Version: v{MultipleAdsUpdateManager.CurrentVersion}", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();

            if (GUILayout.Button(new GUIContent("Check for Updates Now", "Query GitHub repository for newer package releases"), GUILayout.Width(170), GUILayout.Height(20)))
            {
                MultipleAdsUpdateManager.CheckForUpdates(silent: false);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);

            EditorGUI.BeginChangeCheck();
            bool autoCheck = EditorGUILayout.ToggleLeft(
                new GUIContent(" Automatically check for updates on opening MultipleAds windows", "Periodically checks GitHub for updates when opening setup windows in the background (max once per 10 minutes)."),
                MultipleAdsUpdateManager.AutoCheckEnabled
            );
            if (EditorGUI.EndChangeCheck())
            {
                MultipleAdsUpdateManager.AutoCheckEnabled = autoCheck;
            }

            if (MultipleAdsUpdateManager.IsUpdateAvailable)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.HelpBox($"A newer version (v{MultipleAdsUpdateManager.LatestVersion}) is available on GitHub!", MessageType.Info);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(new GUIContent("Update Package to Latest", "Download and update package to latest release"), GUILayout.Height(24)))
                {
                    MultipleAdsUpdateManager.UpdatePackage();
                }
                if (GUILayout.Button(new GUIContent("View Changelog", "Open changelog on GitHub"), GUILayout.Width(120), GUILayout.Height(24)))
                {
                    MultipleAdsUpdateManager.OpenChangelog();
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAppInfoSection()
        {
            EditorGUILayout.LabelField("Application Information (PlayerSettings & Providers)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 110f;

            EditorGUI.BeginChangeCheck();
            string newAppName = DrawTextFieldWithPlaceholder(
                "App Name",
                mainConfig.GlobalAppName,
                "Default Apps",
                "Product / App Name synchronized to PlayerSettings.productName and all individual provider configs."
            );
            string newPkg = DrawTextFieldWithPlaceholder(
                "Package Name",
                mainConfig.GlobalPackageName,
                "com.DefaultCompany.DefaultApps",
                "Bundle ID / Package Name (e.g. com.DefaultCompany.DefaultApps) synchronized to PlayerSettings and all individual provider configs."
            );

            EditorGUIUtility.labelWidth = prevLabelWidth;

            if (EditorGUI.EndChangeCheck())
            {
                mainConfig.GlobalAppName = newAppName;
                mainConfig.GlobalPackageName = newPkg;
                EditorUtility.SetDirty(mainConfig);
                MultipleAdsSdkConfigSynchronizer.SyncGlobalAppInfo(mainConfig);
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Sync from Player Settings", "Pull current Product Name and Application Identifier from Unity PlayerSettings."), GUILayout.Height(24)))
            {
                MultipleAdsSdkConfigSynchronizer.SyncFromPlayerSettings(mainConfig);
                GUIUtility.ExitGUI();
            }

            if (GUILayout.Button(new GUIContent("Push to Player Settings", "Push App Name and Package Name to Unity PlayerSettings and all provider configs."), GUILayout.Height(24)))
            {
                MultipleAdsSdkConfigSynchronizer.SyncGlobalAppInfo(mainConfig);
                EditorUtility.DisplayDialog("Global App Info Synchronized", 
                    $"Pushed:\n• App Name: '{mainConfig.GlobalAppName}'\n• Package Name: '{mainConfig.GlobalPackageName}'\n\nAcross PlayerSettings (Android, iOS, Standalone) and all Provider Configs.", "OK");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);
            if (GUILayout.Button(new GUIContent("Sync All External SDK Settings (AdMob / LevelPlay / AppLovin)", "Push credentials to third-party SDK configuration assets in Resources."), GUILayout.Height(22)))
            {
                int count = MultipleAdsSdkConfigSynchronizer.SyncAllSdkSettings(mainConfig);
                EditorUtility.DisplayDialog("External SDK Settings Synchronized", 
                    $"Synchronized provider credentials to {count} external SDK configuration asset(s) (GoogleMobileAdsSettings, LevelPlayMediationSettings, AppLovinSettings).", "OK");
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawPrivacyAndComplianceSection()
        {
            EditorGUILayout.LabelField("Privacy, COPPA & Mode Settings", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUI.BeginChangeCheck();
            bool targetChildren = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Target ads for children (COPPA)",
                    "Tags ad requests as child-directed across AdMob, LevelPlay, and other networks."
                ),
                mainConfig.TargetAdsForChildren,
                EditorStyles.boldLabel
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(mainConfig, "Toggle Target Ads for Children");
                mainConfig.TargetAdsForChildren = targetChildren;
                EditorUtility.SetDirty(mainConfig);
            }

            EditorGUILayout.Space(2);

            EditorGUI.BeginChangeCheck();
            bool enableMock = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Enable simulated Mock Ads in Editor",
                    "Allows seeing interactive mock banner, interstitial, and rewarded dialogues when playing in Editor."
                ),
                mainConfig.EnableMockInEditor
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(mainConfig, "Toggle Mock Ads in Editor");
                mainConfig.EnableMockInEditor = enableMock;
                EditorUtility.SetDirty(mainConfig);
            }

            EditorGUILayout.Space(2);

            EditorGUI.BeginChangeCheck();
            bool isTestAdsDefined = MultipleAdsBuildTargetCompat.HasDefine(BuildTargetGroup.Unknown, MultipleAdsBuildTargetCompat.TestAdsDefine);
            bool testAdsInEditor = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Use Test Ads On Editor (#TEST_ADS)",
                    "When enabled, defines the #TEST_ADS scripting symbol in PlayerSettings so selected ad units use test ad IDs inside the Unity Editor (#UNITY_EDITOR). When disabled, #TEST_ADS is removed and real production ad IDs are used in the Editor."
                ),
                isTestAdsDefined
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(mainConfig, "Toggle Test Ads in Editor");
                mainConfig.RawUseTestAdsOnEditor = testAdsInEditor;
                EditorUtility.SetDirty(mainConfig);
                MultipleAdsBuildTargetCompat.SetTestAdsDefine(testAdsInEditor);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawTestDevicesSection()
        {
            EditorGUILayout.LabelField("Test Device IDs", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (serializedConfig != null)
            {
                serializedConfig.Update();
                var testDeviceIdsProp = serializedConfig.FindProperty("testDeviceIds");
                if (testDeviceIdsProp != null)
                {
                    EditorGUILayout.PropertyField(testDeviceIdsProp, new GUIContent("Hashed Device IDs (GAID / IDFA)"), true);
                }
                serializedConfig.ApplyModifiedProperties();
            }

            EditorGUILayout.EndVertical();
        }
    }
}