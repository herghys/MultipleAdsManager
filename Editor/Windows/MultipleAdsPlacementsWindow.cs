using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    public class MultipleAdsPlacementsWindow : MultipleAdsEditorWindowBase
    {
        private const string PrefSubTab = "MultipleAds_IdsWindow_SubTab";
        private string newPlacementName = "";
        private string pastedJsonBuffer = "";
        private bool replaceEntriesOnImport = false;
        private bool autoSyncSdkAfterImport = true;
        private AdNetworkType exportNetworkType = AdNetworkType.GoogleAds;
        private Vector2 jsonPasteScroll;

        private int ActiveSubTab
        {
            get => Mathf.Clamp(EditorPrefs.GetInt(PrefSubTab, 0), 0, 3);
            set => EditorPrefs.SetInt(PrefSubTab, Mathf.Clamp(value, 0, 3));
        }

        private void OnGUI()
        {
            if (mainConfig == null) LoadOrCreateConfig();

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            DrawSharedHeader(
                "Ads Units & Placements",
                "Ads Units & Placements",
                "Add, edit, and validate ad unit IDs per placement, configure provider App IDs / SDK keys, and manage placement names."
            );

            if (mainConfig == null)
            {
                EditorGUILayout.HelpBox("MultipleAdsManager Config not found.", MessageType.Warning);
                if (GUILayout.Button("Regenerate MultipleAdsManager Config", GUILayout.Height(26)))
                {
                    mainConfig = MultipleAdsConfigGenerator.RegenerateConfig(showDialog: true);
                    LoadOrCreateConfig();
                    Repaint();
                }
                EditorGUILayout.EndScrollView();
                return;
            }

            DrawSubTabSelector();
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);

            switch (ActiveSubTab)
            {
                case 0:
                    MultipleAdsAdUnitsUI.DrawAdUnits(mainConfig, serializedConfig);
                    break;
                case 1:
                    MultipleAdsUIStyles.DrawProviderAppIdsPanel(mainConfig, this, showSyncAllButton: true);
                    break;
                case 2:
                    DrawPlacementCatalogSection();
                    break;
                case 3:
                    DrawJsonSyncSection();
                    break;
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceMD);
            EditorGUILayout.EndScrollView();
        }

        private void DrawSubTabSelector()
        {
            string[] subTabs = new[]
            {
                "Ad Unit IDs",
                "App IDs",
                "Placement Catalog",
                "JSON Import / Export"
            };

            int current = ActiveSubTab;
            int nextTab = current;
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < subTabs.Length; i++)
            {
                GUIStyle style = i == 0
                    ? EditorStyles.miniButtonLeft
                    : (i == subTabs.Length - 1 ? EditorStyles.miniButtonRight : EditorStyles.miniButtonMid);

                bool isSelected = i == current;
                if (GUILayout.Toggle(isSelected, subTabs[i], style, GUILayout.Height(24f)) && !isSelected)
                {
                    nextTab = i;
                }
            }
            EditorGUILayout.EndHorizontal();

            if (nextTab != current)
            {
                ActiveSubTab = nextTab;
                GUI.FocusControl(null);
            }
        }

        private void DrawPlacementCatalogSection()
        {
            var catalog = mainConfig.AdPlacementsCatalog;
            int count = catalog?.Count ?? 0;

            MultipleAdsUIStyles.DrawSectionHeader(
                "Placement Catalog",
                "Reusable placement names available in the Placement dropdown when creating or editing ad units."
            );
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Add new placement bar
            MultipleAdsUIStyles.BeginCard(elevated: true);
            EditorGUILayout.BeginHorizontal();
            GUI.SetNextControlName("NewPlacementField");
            Rect inputRect = EditorGUILayout.GetControlRect(false, 22f, GUILayout.MinWidth(120f), GUILayout.ExpandWidth(true));
            newPlacementName = EditorGUI.TextField(inputRect, newPlacementName);

            if (string.IsNullOrEmpty(newPlacementName) && GUI.GetNameOfFocusedControl() != "NewPlacementField" && Event.current.type == EventType.Repaint)
            {
                var phStyle = new GUIStyle(EditorStyles.label)
                {
                    fontStyle = FontStyle.Italic,
                    alignment = TextAnchor.MiddleLeft,
                    contentOffset = new Vector2(4, 0),
                    normal = { textColor = MultipleAdsUIStyles.PlaceholderColor }
                };
                phStyle.Draw(inputRect, new GUIContent("Enter new placement name (e.g. LevelComplete, ShopReward)..."), false, false, false, false);
            }

            bool enterPressed = Event.current.type == EventType.KeyDown
                && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == "NewPlacementField";

            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(newPlacementName)))
            {
                if ((GUILayout.Button("+ Add Placement", GUILayout.Width(124f), GUILayout.Height(22f)) || enterPressed)
                    && !string.IsNullOrWhiteSpace(newPlacementName))
                {
                    Undo.RecordObject(mainConfig, "Add Ad Placement");
                    if (catalog == null)
                    {
                        var catalogField = typeof(MultipleAdsConfig).GetField("adPlacementsCatalog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        catalogField?.SetValue(mainConfig, new List<string>());
                        catalog = mainConfig.AdPlacementsCatalog;
                    }

                    string trimmed = newPlacementName.Trim();
                    if (!catalog.Contains(trimmed))
                    {
                        catalog.Add(trimmed);
                        EditorUtility.SetDirty(mainConfig);
                    }
                    newPlacementName = "";
                    GUI.FocusControl(null);
                    if (enterPressed) Event.current.Use();
                }
            }
            EditorGUILayout.EndHorizontal();
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Catalog list
            if (catalog == null || count == 0)
            {
                MultipleAdsUIStyles.BeginCard();
                EditorGUILayout.LabelField("No placements in catalog yet.", MultipleAdsUIStyles.CardTitleStyle);
                EditorGUILayout.LabelField("Add placement names above (e.g. Banner, Interstitial, Rewarded) to prevent typos across your ad units.", MultipleAdsUIStyles.SubtitleStyle);
                MultipleAdsUIStyles.EndCard();
                return;
            }

            MultipleAdsUIStyles.BeginCard();
            for (int i = 0; i < catalog.Count; i++)
            {
                if (i > 0) MultipleAdsUIStyles.DrawDivider(3f);

                string placementName = catalog[i];
                int usageCount = mainConfig.AdEntries != null
                    ? mainConfig.AdEntries.Count(e => e != null && string.Equals(e.AdPlacement, placementName, StringComparison.OrdinalIgnoreCase))
                    : 0;

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(placementName, MultipleAdsUIStyles.CardTitleStyle);
                GUILayout.FlexibleSpace();
                MultipleAdsUIStyles.DrawPill(
                    usageCount > 0 ? $"Used by {usageCount}" : "Unused",
                    usageCount > 0 ? MultipleAdsUIStyles.SuccessColor : MultipleAdsUIStyles.NeutralColor
                );
                GUILayout.Space(6f);
                if (GUILayout.Button(new GUIContent("×", "Remove placement from catalog"), EditorStyles.miniButton, GUILayout.Width(22f), GUILayout.Height(18f)))
                {
                    Undo.RecordObject(mainConfig, "Remove Ad Placement");
                    catalog.RemoveAt(i);
                    EditorUtility.SetDirty(mainConfig);
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
            }
            MultipleAdsUIStyles.EndCard();
        }

        private void DrawJsonSyncSection()
        {
            MultipleAdsUIStyles.DrawSectionHeader(
                "Per-App JSON Import & Export",
                "Import App IDs, COPPA settings, and Ad Units exported from the AdMob Batch Creator userscript, or export your current setup to JSON."
            );
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Card 1: Assigned JSON TextAsset (Optional Runtime / Quick Apply)
            MultipleAdsUIStyles.BeginCard(elevated: true);
            EditorGUILayout.LabelField("Assigned JSON Config (Optional)", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.LabelField(
                "Link a per-App .json TextAsset in your project to apply it with one click or load it automatically on MultipleAdsManager.Initialize().",
                MultipleAdsUIStyles.SubtitleStyle
            );
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            EditorGUI.BeginChangeCheck();
            TextAsset newJsonAsset = (TextAsset)EditorGUILayout.ObjectField(
                new GUIContent("App JSON Asset", "Optional TextAsset containing per-App MultipleAds JSON."),
                mainConfig.AppJsonConfig,
                typeof(TextAsset),
                false
            );
            bool newAutoApply = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Apply JSON automatically on Initialize (Runtime Clone)",
                    "Applies the assigned JSON on MultipleAdsManager.Initialize() onto a runtime clone without modifying your ScriptableObject assets during Play Mode."
                ),
                mainConfig.ApplyJsonOnInitialize
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(mainConfig, "Update JSON Config Settings");
                mainConfig.AppJsonConfig = newJsonAsset;
                mainConfig.ApplyJsonOnInitialize = newAutoApply;
                EditorUtility.SetDirty(mainConfig);
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
            using (new EditorGUI.DisabledScope(mainConfig.AppJsonConfig == null))
            {
                if (GUILayout.Button("Apply Assigned JSON to Config Now", GUILayout.Height(24f)))
                {
                    ImportJsonIntoConfig(mainConfig.AppJsonConfig.text, mainConfig.AppJsonConfig.name);
                }
            }
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Card 2: Import Options & Actions
            MultipleAdsUIStyles.BeginCard();
            EditorGUILayout.LabelField("Import Per-App JSON", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(2f);

            replaceEntriesOnImport = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Replace existing Ad Entries (instead of Merge)",
                    "When unchecked (recommended), matching placements are merged and other ad networks (UnityAds, LevelPlay, AppLovin, etc.) are preserved."
                ),
                replaceEntriesOnImport
            );
            autoSyncSdkAfterImport = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    " Auto-sync PlayerSettings & External SDK Settings after import",
                    "Automatically runs MultipleAdsSdkConfigSynchronizer to push App Name, Package Name, and AdMob App IDs to PlayerSettings, AndroidManifest, and GoogleMobileAdsSettings."
                ),
                autoSyncSdkAfterImport
            );

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Import from .json File...", GUILayout.Height(26f)))
            {
                string path = EditorUtility.OpenFilePanel("Import MultipleAds Per-App JSON", Application.dataPath, "json");
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    ImportJsonIntoConfig(File.ReadAllText(path), Path.GetFileName(path));
                }
            }
            if (GUILayout.Button("Paste & Import from Clipboard", GUILayout.Height(26f)))
            {
                string clip = EditorGUIUtility.systemCopyBuffer;
                if (string.IsNullOrWhiteSpace(clip))
                {
                    EditorUtility.DisplayDialog("Clipboard Empty", "Copy a per-App JSON from the AdMob Batch Creator userscript first.", "OK");
                }
                else
                {
                    ImportJsonIntoConfig(clip, "Clipboard");
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
            EditorGUILayout.LabelField("Or paste JSON below to preview / edit before importing:", MultipleAdsUIStyles.SubtitleStyle);
            jsonPasteScroll = EditorGUILayout.BeginScrollView(jsonPasteScroll, GUILayout.Height(90f));
            pastedJsonBuffer = EditorGUILayout.TextArea(pastedJsonBuffer, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(pastedJsonBuffer)))
            {
                if (GUILayout.Button("Apply Pasted JSON", GUILayout.Height(22f)))
                {
                    ImportJsonIntoConfig(pastedJsonBuffer, "Pasted JSON");
                }
                if (GUILayout.Button("Clear", GUILayout.Width(64f), GUILayout.Height(22f)))
                {
                    pastedJsonBuffer = "";
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.EndHorizontal();
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.SuccessColor);

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Card 3: Export & Userscript Helper
            MultipleAdsUIStyles.BeginCard();
            EditorGUILayout.LabelField("Export Current Config to Per-App JSON", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(2f);

            exportNetworkType = (AdNetworkType)EditorGUILayout.EnumPopup("Target Network", exportNetworkType);
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy JSON to Clipboard", GUILayout.Height(24f)))
            {
                string json = mainConfig.ExportAppJson(exportNetworkType, prettyPrint: true);
                EditorGUIUtility.systemCopyBuffer = json;
                pastedJsonBuffer = json;
                Debug.Log($"[MultipleAds] Exported {exportNetworkType} per-App JSON to clipboard.");
            }
            if (GUILayout.Button("Save as .json File...", GUILayout.Height(24f)))
            {
                string defaultName = string.IsNullOrWhiteSpace(mainConfig.GlobalPackageName)
                    ? "multipleads_app"
                    : mainConfig.GlobalPackageName.Trim();
                string savePath = EditorUtility.SaveFilePanel(
                    "Export MultipleAds Per-App JSON",
                    Application.dataPath,
                    $"{defaultName}.admob.json",
                    "json"
                );
                if (!string.IsNullOrEmpty(savePath))
                {
                    string json = mainConfig.ExportAppJson(exportNetworkType, prettyPrint: true);
                    File.WriteAllText(savePath, json);
                    AssetDatabase.Refresh();
                    EditorUtility.DisplayDialog("JSON Exported", $"Saved per-App JSON to:\n{savePath}", "OK");
                }
            }
            EditorGUILayout.EndHorizontal();

            MultipleAdsUIStyles.DrawDivider(6f);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("AdMob Browser Userscript (Tampermonkey / Violentmonkey)", MultipleAdsUIStyles.SubtitleStyle);
            if (GUILayout.Button("Reveal .user.js", GUILayout.Width(115f), GUILayout.Height(20f)))
            {
                RevealUserscriptFile();
            }
            EditorGUILayout.EndHorizontal();
            MultipleAdsUIStyles.EndCard();
        }

        private void ImportJsonIntoConfig(string jsonText, string sourceLabel)
        {
            try
            {
                var parsed = MultipleAdsAppJson.FromJson(jsonText);
                var network = parsed.GetNetworkType();
                var providerConfig = mainConfig.GetProviderConfig(network);

                Undo.RecordObject(mainConfig, "Import MultipleAds JSON");
                if (providerConfig != null)
                {
                    Undo.RecordObject(providerConfig, "Import Provider App IDs from JSON");
                }

                MultipleAdsJsonImportResult result = parsed.ApplyTo(mainConfig, replaceEntriesOnImport);

                EditorUtility.SetDirty(mainConfig);
                if (result.UpdatedProviderConfig != null)
                {
                    EditorUtility.SetDirty(result.UpdatedProviderConfig);
                }

                int syncedSdkCount = 0;
                if (autoSyncSdkAfterImport)
                {
                    MultipleAdsSdkConfigSynchronizer.SyncGlobalAppInfo(mainConfig);
                    syncedSdkCount = MultipleAdsSdkConfigSynchronizer.SyncAllSdkSettings(mainConfig);
                }

                AssetDatabase.SaveAssets();
                if (serializedConfig != null) serializedConfig.Update();
                Repaint();

                string providerWarning = result.UpdatedProviderConfig == null
                    ? $"\n\nNote: No provider config asset for '{result.NetworkType}' was found in ProviderConfigs, so App IDs were skipped. Enable the {result.NetworkType} module and re-import to apply App IDs."
                    : "";

                string syncNote = autoSyncSdkAfterImport
                    ? $"\nSynced PlayerSettings & {syncedSdkCount} external SDK asset(s)."
                    : "";

                EditorUtility.DisplayDialog(
                    "JSON Imported Successfully",
                    $"Source: {sourceLabel}\n" +
                    $"App: {mainConfig.GlobalAppName} ({mainConfig.GlobalPackageName})\n" +
                    $"Target Ads for Children (COPPA): {(mainConfig.TargetAdsForChildren ? "Yes" : "No")}\n" +
                    $"Network: {result.NetworkType}\n" +
                    $"Ad Units: +{result.AddedUnits} added, {result.UpdatedUnits} updated\n" +
                    $"Placements Catalog: +{result.AddedPlacements} added\n" +
                    $"Provider App IDs updated: {(result.UpdatedProviderAppIds ? "Yes" : "No")}" +
                    syncNote +
                    providerWarning,
                    "OK"
                );
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MultipleAds] Failed to import JSON from '{sourceLabel}': {ex.Message}");
                EditorUtility.DisplayDialog(
                    "JSON Import Failed",
                    $"Could not parse or apply JSON from '{sourceLabel}':\n\n{ex.Message}",
                    "OK"
                );
            }
        }

        private static void RevealUserscriptFile()
        {
            string resolvedRoot = MultipleAdsPaths.GetResolvedPackagePath();
            string candidate = !string.IsNullOrEmpty(resolvedRoot)
                ? Path.Combine(resolvedRoot, "Tools", "admob-batch-creator.user.js")
                : Path.GetFullPath("Packages/com.herghys.multipleadsmanager/Tools/admob-batch-creator.user.js");

            if (File.Exists(candidate))
            {
                EditorUtility.RevealInFinder(candidate);
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Userscript Not Found",
                    $"Expected userscript at:\n{candidate}",
                    "OK"
                );
            }
        }
    }
}
