using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    public abstract class MultipleAdsEditorWindowBase : EditorWindow
    {
        protected MultipleAdsConfig mainConfig;
        protected SerializedObject serializedConfig;
        protected Vector2 scrollPos;

        protected virtual void OnEnable()
        {
            MultipleAdsConfigGenerator.LoadCheck(showDialog: false);
            LoadOrCreateConfig();
            minSize = new Vector2(520, 540);
            MultipleAdsUpdateManager.CheckForUpdates(silent: true);
        }

        protected virtual void OnFocus()
        {
            LoadOrCreateConfig();
        }

        public void LoadOrCreateConfig()
        {
            mainConfig = MultipleAdsConfigGenerator.GetConfig();

            if (mainConfig != null)
            {
                serializedConfig = new SerializedObject(mainConfig);
            }
            else
            {
                serializedConfig = null;
            }
        }

        public virtual void RefreshAfterScan()
        {
            LoadOrCreateConfig();
            Repaint();
        }

        public void DrawSharedHeader(string activeTabName, string sectionTitle, string sectionDescription)
        {
            DrawUpdateBanner();

            MultipleAdsUIStyles.BeginCard(elevated: true);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(sectionTitle, MultipleAdsUIStyles.SectionTitleStyle);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button(new GUIContent("Scan", "Scan installed SDK packages, active modules, and test ad configurations."), GUILayout.Height(22), GUILayout.Width(58)))
            {
                TriggerManualScan();
            }

            if (GUILayout.Button(new GUIContent("Tools ▾", "Config & module maintenance actions"), GUILayout.Height(22), GUILayout.Width(72)))
            {
                ShowHeaderToolsMenu();
            }
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(sectionDescription))
            {
                EditorGUILayout.LabelField(sectionDescription, MultipleAdsUIStyles.SubtitleStyle);
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
            DrawNavigationToolbar(activeTabName);

            MultipleAdsUIStyles.EndCard();
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
        }

        private void ShowHeaderToolsMenu()
        {
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Select Config Asset"), false, () =>
            {
                if (mainConfig == null)
                {
                    mainConfig = MultipleAdsConfigGenerator.RegenerateConfig(showDialog: false);
                }
                LoadOrCreateConfig();
                if (mainConfig != null)
                {
                    EditorGUIUtility.PingObject(mainConfig);
                    Selection.activeObject = mainConfig;
                }
                else
                {
                    EditorUtility.DisplayDialog("Config Asset", "MultipleAdsManager Config asset was not found.", "OK");
                }
            });

            menu.AddItem(new GUIContent("Setup AdsManager on Scene"), false, () =>
            {
                MultipleAdsSceneSetup.SetupAdsManagerOnScene(showDialog: true);
            });

            menu.AddSeparator("");

            menu.AddItem(new GUIContent("Regenerate Config Asset"), false, () =>
            {
                mainConfig = MultipleAdsConfigGenerator.RegenerateConfig(showDialog: true);
                LoadOrCreateConfig();
                Repaint();
            });

            menu.AddItem(new GUIContent("Regenerate Installed Modules"), false, () =>
            {
                int patched = MultipleAdsModuleManager.CheckAndPatchInstalledModules(force: true, verbose: true);
                string msg = patched > 0
                    ? $"Module regeneration complete.\n\nRegenerated: {patched} module(s) from package templates (v{MultipleAdsUpdateManager.CurrentVersion})."
                    : "All installed modules are already up to date with package templates.";
                EditorUtility.DisplayDialog("Regenerate Module", msg, "OK");
                TriggerManualScan();
                Repaint();
            });

            menu.ShowAsContext();
        }

        public void DrawSharedHeader(string sectionTitle, string sectionDescription)
        {
            DrawSharedHeader(sectionTitle, sectionTitle, sectionDescription);
        }

        public static void DrawUpdateBanner()
        {
            if (!MultipleAdsUpdateManager.IsUpdateAvailable) return;

            GUI.backgroundColor = new Color(0.2f, 0.6f, 1f, 0.35f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = Color.white;

            EditorGUILayout.BeginHorizontal();
            var icon = EditorGUIUtility.IconContent("d_Favorite") ?? EditorGUIUtility.IconContent("console.infoicon");
            if (icon != null && icon.image != null)
            {
                GUILayout.Label(icon, GUILayout.Width(20), GUILayout.Height(20));
            }

            EditorGUILayout.LabelField(
                $"New update available: v{MultipleAdsUpdateManager.LatestVersion} (Current: v{MultipleAdsUpdateManager.CurrentVersion})",
                EditorStyles.boldLabel
            );

            GUILayout.FlexibleSpace();

            if (GUILayout.Button(new GUIContent("Update Package", "Update MultipleAdsManager to the latest version"), GUILayout.Width(110), GUILayout.Height(22)))
            {
                MultipleAdsUpdateManager.UpdatePackage();
            }

            if (GUILayout.Button(new GUIContent("Changelog", "View changelog and release notes on GitHub"), GUILayout.Width(80), GUILayout.Height(22)))
            {
                MultipleAdsUpdateManager.OpenChangelog();
            }

            if (GUILayout.Button(new GUIContent("✕", "Dismiss update notice for this version"), EditorStyles.miniButton, GUILayout.Width(22), GUILayout.Height(22)))
            {
                MultipleAdsUpdateManager.DismissUpdateBanner();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }

        // Full Setup tab intentionally hidden while keeping MultipleAdsSetupWindow intact.
        private static readonly string[] NavTabs = new[]
        {
            "Global App",
            "Modules",
            "Ads Units & Placements",
            "Mediation",
            "Optimization"
        };

        private void DrawNavigationToolbar(string activeTabName)
        {
            int activeIndex = 0;
            if (activeTabName == "Modules") activeIndex = 1;
            else if (activeTabName == "Ads Units & Placements" || activeTabName == "Ads Placements" || activeTabName == "Placements" || activeTabName == "Ad & App IDs") activeIndex = 2;
            else if (activeTabName == "Mediation") activeIndex = 3;
            else if (activeTabName == "Optimization") activeIndex = 4;

            int newIndex = activeIndex;
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < NavTabs.Length; i++)
            {
                GUIStyle btnStyle = i == 0
                    ? EditorStyles.miniButtonLeft
                    : (i == NavTabs.Length - 1 ? EditorStyles.miniButtonRight : EditorStyles.miniButtonMid);

                bool isSelected = (i == activeIndex);
                bool toggled = GUILayout.Toggle(isSelected, NavTabs[i], btnStyle, GUILayout.Height(22f));
                if (toggled && !isSelected)
                {
                    newIndex = i;
                }
            }
            EditorGUILayout.EndHorizontal();

            if (newIndex != activeIndex)
            {
                switch (newIndex)
                {
                    case 0: MultipleAdsWindowRouter.OpenGlobalSettings(this); break;
                    case 1: MultipleAdsWindowRouter.OpenModules(this); break;
                    case 2: MultipleAdsWindowRouter.OpenPlacements(this); break;
                    case 3: MultipleAdsWindowRouter.OpenMediation(this); break;
                    case 4: MultipleAdsWindowRouter.OpenOptimization(this); break;
                }
            }
        }

        public static void TriggerManualScan()
        {
            BuildTargetGroup target = MultipleAdsBuildTargetCompat.SelectedBuildTargetGroup;
            ModuleUIState.ScanAll(target, clearOverrides: true);
            MultipleAdsConfigGenerator.AutoScanAndCreateConfigs(forceRescan: true, showDialog: false);
            MultipleAdsPackageManager.Scan();
            ModuleUIState.ScanAll(target, clearOverrides: false);
            MultipleAdsConfigGenerator.RefreshAllOpenWindows();

            var config = MultipleAdsConfigGenerator.GetConfig();
            int activeTestCount = 0;
            if (config != null && config.AdEntries != null)
            {
                foreach (var entry in config.AdEntries)
                {
                    if (entry == null || entry.ProviderAdIds == null) continue;
                    foreach (var p in entry.ProviderAdIds)
                    {
                        if (p != null && p.UseTestAdId)
                        {
                            activeTestCount++;
                        }
                    }
                }
            }

            EditorUtility.DisplayDialog("MultipleAds Scan Complete",
                $"Manual scan completed:\n" +
                $"• Scanned Packages/packages-lock.json and manifest.json\n" +
                $"• Verified assembly types for active SDKs\n" +
                $"• Verified ad placements and ad unit mappings\n" +
                $"• Ad Unit Provider(s) using Test Ad IDs: {activeTestCount}", "OK");
        }

        protected static string DrawTextFieldWithPlaceholder(string label, string text, string placeholder, string tooltip = null)
        {
            string controlName = "PlaceholderField_" + label.Replace(" ", "");
            var content = new GUIContent(label, tooltip);
            Rect position = EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight);
            Rect fieldRect = EditorGUI.PrefixLabel(position, content);

            bool hasText = !string.IsNullOrEmpty(text);
            Rect inputRect = hasText ? new Rect(fieldRect.x, fieldRect.y, fieldRect.width - 24, fieldRect.height) : fieldRect;
            Rect clearBtnRect = new Rect(fieldRect.xMax - 22, fieldRect.y, 22, fieldRect.height);

            GUI.SetNextControlName(controlName);
            string result = EditorGUI.TextField(inputRect, text);

            if (hasText)
            {
                if (GUI.Button(clearBtnRect, new GUIContent("×", "Clear to empty"), EditorStyles.miniButton))
                {
                    result = "";
                    GUI.FocusControl(null);
                }
            }

            bool isFocused = GUI.GetNameOfFocusedControl() == controlName;
            if (string.IsNullOrEmpty(result) && !isFocused && !string.IsNullOrEmpty(placeholder))
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var placeholderStyle = new GUIStyle(EditorStyles.label)
                    {
                        normal = { textColor = MultipleAdsUIStyles.PlaceholderColor },
                        fontStyle = FontStyle.Italic,
                        alignment = TextAnchor.MiddleLeft,
                        contentOffset = new Vector2(4, 0)
                    };
                    placeholderStyle.Draw(inputRect, new GUIContent(placeholder), false, false, false, false);
                }
            }

            return result;
        }
    }

    public static class MultipleAdsAdUnitsUI
    {
        private static readonly HashSet<int> expandedEntries = new HashSet<int>();
        private static string searchQuery = "";
        private static int formatFilterIndex = 0; // 0 = All, 1..5 = IAdsType + 1

        // Inline Quick-Add Form State
        private static bool showAddForm = false;
        private static string draftName = "";
        private static IAdsType draftType = IAdsType.Banner;
        private static string draftPlacement = "";
        private static bool draftUseCustomPlacement = false;
        private static string draftRewardItem = "Reward";
        private static int draftRewardAmount = 1;

        private const string PrefPlatformFilter = "MultipleAds_AdUnits_PlatformFilter";
        private static int PlatformFilter
        {
            get => EditorPrefs.GetInt(PrefPlatformFilter, 0);
            set => EditorPrefs.SetInt(PrefPlatformFilter, value);
        }

        private static GUIContent[] GetPlatformTabContents()
        {
            return new[]
            {
                new GUIContent("All", "Show both Android & iOS IDs"),
                new GUIContent(" Android", MultipleAdsUIStyles.GetPlatformIcon("AND"), "Show Android IDs only"),
                new GUIContent(" iOS", MultipleAdsUIStyles.GetPlatformIcon("iOS"), "Show iOS IDs only")
            };
        }

        private static readonly string[] FormatFilterLabels = { "All", "Banner", "Interstitial", "Rewarded", "App Open", "Rew. Int." };

        public static void DrawAdUnits(MultipleAdsConfig config, SerializedObject serializedConfig)
        {
            if (config == null) return;

            // Top Action Row: Title + Platform Switcher + Add Ad Unit
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Ad Unit IDs", MultipleAdsUIStyles.SectionTitleStyle);
            GUILayout.FlexibleSpace();

            int newPlatform = GUILayout.Toolbar(PlatformFilter, GetPlatformTabContents(), EditorStyles.miniButton, GUILayout.Width(190f), GUILayout.Height(22f));
            if (newPlatform != PlatformFilter)
            {
                PlatformFilter = newPlatform;
                GUI.FocusControl(null);
            }

            GUILayout.Space(6f);

            Color prevBg = GUI.backgroundColor;
            if (!showAddForm)
            {
                GUI.backgroundColor = MultipleAdsUIStyles.InfoColor;
            }
            if (GUILayout.Button(showAddForm ? "Cancel" : "+ Add Ad Unit", GUILayout.Width(100f), GUILayout.Height(22f)))
            {
                showAddForm = !showAddForm;
                if (showAddForm)
                {
                    ResetDraftForm(config);
                }
                GUI.FocusControl(null);
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndHorizontal();

            // Inline Quick-Add Drawer
            if (showAddForm)
            {
                EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
                DrawQuickAddForm(config);
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Zero-state when no ad units exist
            if (config.AdEntries == null || config.AdEntries.Count == 0)
            {
                MultipleAdsUIStyles.BeginCard(elevated: true);
                EditorGUILayout.LabelField("No Ad Units Configured Yet", MultipleAdsUIStyles.CardTitleStyle);
                EditorGUILayout.LabelField("Create your first ad unit (Banner, Interstitial, Rewarded, or App Open) to map placement names to Android & iOS ad unit IDs.", MultipleAdsUIStyles.SubtitleStyle);
                EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
                if (GUILayout.Button("+ Create Your First Ad Unit", GUILayout.Height(26f), GUILayout.Width(190f)))
                {
                    showAddForm = true;
                    ResetDraftForm(config);
                }
                MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);
                return;
            }

            // Filter & Search Bar
            DrawFilterBar(config);

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            var activeNetworks = GetActiveNetworks(config);
            var catalog = config.AdPlacementsCatalog ?? new List<string>();
            bool isTestAdsActive = MultipleAdsBuildTargetCompat.HasDefine(BuildTargetGroup.Unknown, MultipleAdsBuildTargetCompat.TestAdsDefine);

            int shownCount = 0;
            for (int i = 0; i < config.AdEntries.Count; i++)
            {
                var entry = config.AdEntries[i];
                if (entry == null) continue;

                if (!MatchesFilters(entry)) continue;

                shownCount++;
                DrawAdUnitCard(config, entry, i, activeNetworks, catalog, isTestAdsActive);
            }

            if (shownCount == 0)
            {
                MultipleAdsUIStyles.BeginCard(nested: true);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("No ad units match the current search or format filter.", MultipleAdsUIStyles.SubtitleStyle);
                if (GUILayout.Button("Clear Filters", EditorStyles.miniButton, GUILayout.Width(90f), GUILayout.Height(20f)))
                {
                    searchQuery = "";
                    formatFilterIndex = 0;
                    GUI.FocusControl(null);
                }
                EditorGUILayout.EndHorizontal();
                MultipleAdsUIStyles.EndCard();
            }
        }

        private static void ResetDraftForm(MultipleAdsConfig config)
        {
            draftType = IAdsType.Banner;
            draftUseCustomPlacement = false;
            draftPlacement = config.AdPlacementsCatalog != null && config.AdPlacementsCatalog.Count > 0
                ? config.AdPlacementsCatalog[0]
                : MultipleAdsConfig.GetDefaultPlacement(draftType);
            draftName = string.IsNullOrEmpty(draftPlacement) ? draftType.ToString() : draftPlacement;
            draftRewardItem = "Reward";
            draftRewardAmount = 1;
        }

        private static void DrawQuickAddForm(MultipleAdsConfig config)
        {
            MultipleAdsUIStyles.BeginCard(elevated: true);
            GUILayout.Label("New Ad Unit", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Row 1: Format + Display Name (explicit GUILayout.Label + unlabeled fields to avoid PrefixLabel hit-rect bugs in horizontal groups)
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Format", GUILayout.Width(68f));
            EditorGUI.BeginChangeCheck();
            IAdsType newType = (IAdsType)EditorGUILayout.EnumPopup(draftType, GUILayout.Width(135f));
            if (EditorGUI.EndChangeCheck())
            {
                bool nameWasDefault = string.IsNullOrEmpty(draftName) || draftName == draftType.ToString() || draftName == draftPlacement;
                draftType = newType;
                string suggested = MultipleAdsConfig.GetDefaultPlacement(draftType);
                if (!draftUseCustomPlacement && config.AdPlacementsCatalog != null && config.AdPlacementsCatalog.Contains(suggested))
                {
                    draftPlacement = suggested;
                }
                if (nameWasDefault)
                {
                    draftName = string.IsNullOrEmpty(draftPlacement) ? draftType.ToString() : draftPlacement;
                }
            }

            GUILayout.Space(10f);
            GUILayout.Label("Name", GUILayout.Width(42f));
            GUI.SetNextControlName("QuickAdd_DraftName");
            draftName = EditorGUILayout.TextField(draftName ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Row 2: Placement
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Placement", GUILayout.Width(68f));
            var catalog = config.AdPlacementsCatalog ?? new List<string>();
            if (catalog.Count > 0)
            {
                var options = new List<string>(catalog) { "[Custom...]" };
                int curIdx = options.IndexOf(draftPlacement);
                bool isCustom = draftUseCustomPlacement || (curIdx < 0 && !string.IsNullOrEmpty(draftPlacement));
                int selIdx = isCustom ? options.Count - 1 : (curIdx >= 0 ? curIdx : 0);

                int chosen = EditorGUILayout.Popup(selIdx, options.ToArray(), isCustom ? GUILayout.Width(135f) : GUILayout.ExpandWidth(true));
                if (chosen >= 0 && chosen < options.Count - 1)
                {
                    draftUseCustomPlacement = false;
                    draftPlacement = options[chosen];
                }
                else
                {
                    if (!draftUseCustomPlacement)
                    {
                        draftUseCustomPlacement = true;
                        if (curIdx >= 0) draftPlacement = "";
                    }
                    GUILayout.Space(6f);
                    GUI.SetNextControlName("QuickAdd_CustomPlacement");
                    draftPlacement = EditorGUILayout.TextField(draftPlacement ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                }
            }
            else
            {
                GUI.SetNextControlName("QuickAdd_CustomPlacement");
                draftPlacement = EditorGUILayout.TextField(draftPlacement ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
            }
            EditorGUILayout.EndHorizontal();

            // Reward fields if applicable
            if (draftType == IAdsType.Rewarded || draftType == IAdsType.RewardedInterstitial)
            {
                EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Reward", GUILayout.Width(68f));
                draftRewardItem = EditorGUILayout.TextField(draftRewardItem ?? "Reward", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                GUILayout.Space(10f);
                GUILayout.Label("Amount", GUILayout.Width(50f));
                draftRewardAmount = Mathf.Max(1, EditorGUILayout.IntField(draftRewardAmount, GUILayout.Width(70f)));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Cancel", GUILayout.Width(72f), GUILayout.Height(22f)))
            {
                showAddForm = false;
                GUI.FocusControl(null);
            }

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = MultipleAdsUIStyles.SuccessColor;
            bool canCreate = !string.IsNullOrWhiteSpace(draftName) || !string.IsNullOrWhiteSpace(draftPlacement);
            using (new EditorGUI.DisabledScope(!canCreate))
            {
                if (GUILayout.Button("Create Ad Unit", GUILayout.Width(120f), GUILayout.Height(22f)))
                {
                    Undo.RecordObject(config, "Add Ad Unit");
                    if (config.AdEntries == null)
                    {
                        var field = typeof(MultipleAdsConfig).GetField("adEntries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        field?.SetValue(config, new List<AdsTypeEntry>());
                    }

                    string finalPlacement = !string.IsNullOrWhiteSpace(draftPlacement) ? draftPlacement.Trim() : draftType.ToString();
                    string finalName = !string.IsNullOrWhiteSpace(draftName) ? draftName.Trim() : finalPlacement;

                    var newEntry = new AdsTypeEntry(finalName, draftType, finalPlacement, draftRewardItem, draftRewardAmount);
                    config.AdEntries.Add(newEntry);

                    // Auto-add custom placement to catalog if new
                    if (config.AdPlacementsCatalog != null && !config.AdPlacementsCatalog.Contains(finalPlacement))
                    {
                        config.AdPlacementsCatalog.Add(finalPlacement);
                    }

                    int newIndex = config.AdEntries.Count - 1;
                    expandedEntries.Add(newIndex);
                    formatFilterIndex = 0;
                    searchQuery = "";
                    showAddForm = false;
                    EditorUtility.SetDirty(config);
                    GUI.FocusControl(null);
                    GUIUtility.ExitGUI();
                }
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndHorizontal();

            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);
        }

        private static void DrawFilterBar(MultipleAdsConfig config)
        {
            // Row 1: Search + Expand/Collapse
            EditorGUILayout.BeginHorizontal();

            Rect searchRect = EditorGUILayout.GetControlRect(false, 20f, GUILayout.ExpandWidth(true));
            GUI.SetNextControlName("AdUnitsSearchField");
            searchQuery = EditorGUI.TextField(searchRect, searchQuery, EditorStyles.toolbarSearchField);
            if (string.IsNullOrEmpty(searchQuery) && GUI.GetNameOfFocusedControl() != "AdUnitsSearchField" && Event.current.type == EventType.Repaint)
            {
                Rect phRect = new Rect(searchRect.x + 14f, searchRect.y, searchRect.width - 18f, searchRect.height);
                var phStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = MultipleAdsUIStyles.PlaceholderColor }
                };
                phStyle.Draw(phRect, new GUIContent("Search name, placement, or ad unit ID..."), false, false, false, false);
            }

            if (!string.IsNullOrEmpty(searchQuery))
            {
                if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20f), GUILayout.Height(19f)))
                {
                    searchQuery = "";
                    GUI.FocusControl(null);
                }
            }

            GUILayout.Space(6f);

            if (GUILayout.Button("Expand All", EditorStyles.miniButtonLeft, GUILayout.Width(72f), GUILayout.Height(19f)))
            {
                for (int i = 0; i < config.AdEntries.Count; i++) expandedEntries.Add(i);
            }
            if (GUILayout.Button("Collapse", EditorStyles.miniButtonRight, GUILayout.Width(64f), GUILayout.Height(19f)))
            {
                expandedEntries.Clear();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Row 2: Format Filter Toolbar
            formatFilterIndex = GUILayout.Toolbar(formatFilterIndex, FormatFilterLabels, EditorStyles.miniButton, GUILayout.Height(19f));
        }

        private static bool MatchesFilters(AdsTypeEntry entry)
        {
            if (formatFilterIndex > 0)
            {
                IAdsType targetType = (IAdsType)(formatFilterIndex - 1);
                if (entry.AdType != targetType) return false;
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string q = searchQuery.Trim();
                bool matchName = !string.IsNullOrEmpty(entry.AdName) && entry.AdName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchPlacement = !string.IsNullOrEmpty(entry.AdPlacement) && entry.AdPlacement.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchId = false;
                if (entry.ProviderAdIds != null)
                {
                    foreach (var p in entry.ProviderAdIds)
                    {
                        if (p == null) continue;
                        if ((!string.IsNullOrEmpty(p.AndroidAdId) && p.AndroidAdId.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                            (!string.IsNullOrEmpty(p.IosAdId) && p.IosAdId.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            matchId = true;
                            break;
                        }
                    }
                }
                if (!matchName && !matchPlacement && !matchId) return false;
            }

            return true;
        }

        private static List<AdNetworkType> GetActiveNetworks(MultipleAdsConfig config)
        {
            var activeNetworks = new List<AdNetworkType>();
            if (config.ProviderConfigs != null)
            {
                foreach (var p in config.ProviderConfigs)
                {
                    if (p != null && p.Enabled && !activeNetworks.Contains(p.NetworkType))
                    {
                        activeNetworks.Add(p.NetworkType);
                    }
                }
            }
            if (config.EnableMockInEditor && !activeNetworks.Contains(AdNetworkType.Mock))
            {
                activeNetworks.Add(AdNetworkType.Mock);
            }
            if (activeNetworks.Count == 0)
            {
                activeNetworks.Add(AdNetworkType.GoogleAds);
            }
            return activeNetworks;
        }

        private static void DrawAdUnitCard(
            MultipleAdsConfig config,
            AdsTypeEntry entry,
            int index,
            List<AdNetworkType> activeNetworks,
            List<string> catalog,
            bool isTestAdsActive)
        {
            bool isExpanded = expandedEntries.Contains(index);
            Color formatColor = MultipleAdsUIStyles.GetFormatColor(entry.AdType);

            // Compute coverage stats across non-Mock networks
            int nonMockTotal = 0;
            int configuredProviders = 0;
            int testProviders = 0;
            bool hasValidationError = false;

            foreach (var net in activeNetworks)
            {
                if (net == AdNetworkType.Mock) continue;
                nonMockTotal++;
                var p = entry.GetProviderAdIdEntry(net);
                if (p != null)
                {
                    bool hasA = !string.IsNullOrWhiteSpace(p.AndroidAdId);
                    bool hasI = !string.IsNullOrWhiteSpace(p.IosAdId);
                    if (hasA || hasI) configuredProviders++;
                    if (p.UseTestAdId && isTestAdsActive) testProviders++;

                    if (!MultipleAdsUIStyles.ValidateAdUnitId(net, p.AndroidAdId, out _, out MessageType aSev, out _) && aSev == MessageType.Error)
                        hasValidationError = true;
                    if (!MultipleAdsUIStyles.ValidateAdUnitId(net, p.IosAdId, out _, out MessageType iSev, out _) && iSev == MessageType.Error)
                        hasValidationError = true;
                }
            }

            MultipleAdsUIStyles.BeginCard();

            // Card Header Row
            EditorGUILayout.BeginHorizontal();

            Rect chevronRect = GUILayoutUtility.GetRect(14f, 18f, GUILayout.Width(14f), GUILayout.Height(18f));
            bool newExpanded = EditorGUI.Foldout(chevronRect, isExpanded, GUIContent.none, true);

            MultipleAdsUIStyles.DrawFormatBadge(entry.AdType);
            GUILayout.Space(6f);

            string displayTitle = string.IsNullOrWhiteSpace(entry.AdName) ? "Untitled Ad Unit" : entry.AdName;
            string placementSub = !string.IsNullOrWhiteSpace(entry.AdPlacement) ? entry.AdPlacement : "No Placement";
            string headerText = string.Equals(displayTitle, placementSub, StringComparison.OrdinalIgnoreCase)
                ? displayTitle
                : $"{displayTitle}  ·  {placementSub}";

            if (GUILayout.Button(headerText, MultipleAdsUIStyles.CardTitleStyle, GUILayout.MinWidth(60f), GUILayout.ExpandWidth(true), GUILayout.Height(18f)))
            {
                newExpanded = !isExpanded;
            }

            if (newExpanded != isExpanded)
            {
                GUI.FocusControl(null);
                if (newExpanded) expandedEntries.Add(index);
                else expandedEntries.Remove(index);
            }

            GUILayout.Space(6f);

            // Coverage / Validation Pill
            if (hasValidationError)
            {
                MultipleAdsUIStyles.DrawPill("Invalid ID", MultipleAdsUIStyles.ErrorColor);
            }
            else if (nonMockTotal > 0)
            {
                if (configuredProviders == nonMockTotal)
                {
                    MultipleAdsUIStyles.DrawPill($"{configuredProviders}/{nonMockTotal} Ready", MultipleAdsUIStyles.SuccessColor);
                }
                else if (configuredProviders > 0)
                {
                    MultipleAdsUIStyles.DrawPill($"{configuredProviders}/{nonMockTotal} Set", MultipleAdsUIStyles.InfoColor);
                }
                else if (testProviders > 0)
                {
                    MultipleAdsUIStyles.DrawPill("Test Only", MultipleAdsUIStyles.InfoColor);
                }
                else
                {
                    MultipleAdsUIStyles.DrawPill("No IDs", MultipleAdsUIStyles.WarningColor);
                }
            }
            else
            {
                MultipleAdsUIStyles.DrawPill("Mock Only", MultipleAdsUIStyles.NeutralColor);
            }

            GUILayout.Space(4f);

            if (GUILayout.Button(new GUIContent("×", "Remove this ad unit"), EditorStyles.miniButton, GUILayout.Width(22f), GUILayout.Height(18f)))
            {
                bool shouldRemove = configuredProviders == 0 || EditorUtility.DisplayDialog(
                    "Remove Ad Unit",
                    $"Remove '{displayTitle}' ({entry.AdType})?\n\nThis ad unit has {configuredProviders} configured provider ID(s).",
                    "Remove",
                    "Cancel"
                );
                if (shouldRemove)
                {
                    Undo.RecordObject(config, "Remove Ad Unit");
                    config.AdEntries.RemoveAt(index);
                    expandedEntries.Remove(index);
                    EditorUtility.SetDirty(config);
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUILayout.EndHorizontal();

            // Expanded Content
            if (newExpanded)
            {
                MultipleAdsUIStyles.DrawDivider(4f);

                EditorGUI.BeginChangeCheck();

                // Compact Metadata Row 1: Display Name + Format
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Name", GUILayout.Width(68f));
                string newName = EditorGUILayout.TextField(entry.AdName ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                GUILayout.Space(10f);
                GUILayout.Label("Format", GUILayout.Width(48f));
                IAdsType newType = (IAdsType)EditorGUILayout.EnumPopup(entry.AdType, GUILayout.Width(135f));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

                // Compact Metadata Row 2: Placement
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Placement", GUILayout.Width(68f));
                string newPlacement = entry.AdPlacement ?? "";
                if (catalog.Count > 0)
                {
                    var options = new List<string>(catalog) { "[Custom...]" };
                    int curIdx = options.IndexOf(entry.AdPlacement);
                    bool isCustom = curIdx < 0 && !string.IsNullOrEmpty(entry.AdPlacement);
                    int selIdx = isCustom ? options.Count - 1 : (curIdx >= 0 ? curIdx : 0);

                    int chosen = EditorGUILayout.Popup(selIdx, options.ToArray(), isCustom ? GUILayout.Width(135f) : GUILayout.ExpandWidth(true));
                    if (chosen >= 0 && chosen < options.Count - 1)
                    {
                        newPlacement = options[chosen];
                    }
                    else if (chosen == options.Count - 1 || isCustom)
                    {
                        GUILayout.Space(6f);
                        newPlacement = EditorGUILayout.TextField(entry.AdPlacement ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                    }
                }
                else
                {
                    newPlacement = EditorGUILayout.TextField(entry.AdPlacement ?? "", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                }
                EditorGUILayout.EndHorizontal();

                // Reward fields (only when Rewarded / RewardedInterstitial)
                string newRewardItem = entry.RewardItemName;
                int newRewardAmount = entry.RewardAmount;
                if (newType == IAdsType.Rewarded || newType == IAdsType.RewardedInterstitial)
                {
                    EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label("Reward", GUILayout.Width(68f));
                    newRewardItem = EditorGUILayout.TextField(entry.RewardItemName ?? "Reward", GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
                    GUILayout.Space(10f);
                    GUILayout.Label("Amount", GUILayout.Width(50f));
                    newRewardAmount = Mathf.Max(1, EditorGUILayout.IntField(entry.RewardAmount, GUILayout.Width(70f)));
                    EditorGUILayout.EndHorizontal();
                }

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(config, "Modify Ad Unit Details");
                    entry.AdName = newName;
                    entry.AdType = newType;
                    entry.AdPlacement = newPlacement;
                    entry.RewardItemName = newRewardItem;
                    entry.RewardAmount = newRewardAmount;
                    EditorUtility.SetDirty(config);
                }

                MultipleAdsUIStyles.DrawDivider(5f);

                // Provider Ad Unit IDs
                foreach (var net in activeNetworks)
                {
                    DrawProviderAdUnitBlock(config, entry, index, net, isTestAdsActive);
                }
            }

            MultipleAdsUIStyles.EndCard(formatColor);
        }

        private static void DrawProviderAdUnitBlock(
            MultipleAdsConfig config,
            AdsTypeEntry entry,
            int entryIndex,
            AdNetworkType net,
            bool isTestAdsActive)
        {
            var pEntry = entry.GetProviderAdIdEntry(net);
            bool isMock = net == AdNetworkType.Mock;

            MultipleAdsUIStyles.BeginCard(nested: true);

            if (isMock)
            {
                string mockAdId = AdsTypeEntry.GetDefaultMockId(entry.AdType);
                if (pEntry != null && (pEntry.AndroidAdId != mockAdId || pEntry.IosAdId != mockAdId || pEntry.UseTestAdId))
                {
                    entry.SetProviderEntry(net, mockAdId, mockAdId, false);
                    EditorUtility.SetDirty(config);
                }

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Mock Simulator", EditorStyles.boldLabel);
                GUILayout.Space(6f);
                MultipleAdsUIStyles.DrawPill(mockAdId, MultipleAdsUIStyles.NeutralColor);
                GUILayout.FlexibleSpace();
                GUILayout.Label("Editor Only · Auto-managed", MultipleAdsUIStyles.SubtitleStyle);
                EditorGUILayout.EndHorizontal();

                MultipleAdsUIStyles.EndCard();
                return;
            }

            string curAndroid = pEntry != null ? (pEntry.AndroidAdId ?? "") : "";
            string curIos = pEntry != null ? (pEntry.IosAdId ?? "") : "";
            bool curUseTest = pEntry != null && pEntry.UseTestAdId;

            bool hasA = !string.IsNullOrWhiteSpace(curAndroid);
            bool hasI = !string.IsNullOrWhiteSpace(curIos);

            string badgeText;
            Color badgeColor;
            if (curUseTest && isTestAdsActive)
            {
                badgeText = "Test ID Active";
                badgeColor = MultipleAdsUIStyles.InfoColor;
            }
            else if (hasA && hasI)
            {
                badgeText = "Android & iOS";
                badgeColor = MultipleAdsUIStyles.SuccessColor;
            }
            else if (hasA || hasI)
            {
                badgeText = hasA ? "Android Only" : "iOS Only";
                badgeColor = MultipleAdsUIStyles.InfoColor;
            }
            else
            {
                badgeText = "Not Set";
                badgeColor = MultipleAdsUIStyles.WarningColor;
            }

            // Provider Header Row: Name + Status Pill + Inline Test ID Toggle
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(net.ToString(), EditorStyles.boldLabel);
            GUILayout.Space(6f);
            MultipleAdsUIStyles.DrawPill(badgeText, badgeColor);
            GUILayout.FlexibleSpace();

            EditorGUI.BeginChangeCheck();
            bool newUseTest = EditorGUILayout.ToggleLeft(
                new GUIContent("Use Test ID (Editor)", $"Use official {net} test ID in Unity Editor when #TEST_ADS is enabled."),
                curUseTest,
                EditorStyles.miniLabel,
                GUILayout.Width(128f)
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(config, $"Toggle {net} Test Ad ID for {entry.AdName}");
                entry.SetProviderEntry(net, curAndroid, curIos, newUseTest);
                EditorUtility.SetDirty(config);
            }
            EditorGUILayout.EndHorizontal();

            // Compact Test ID status note (only when enabled)
            if (newUseTest)
            {
                EditorGUILayout.Space(2f);
                if (!isTestAdsActive)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("▲ #TEST_ADS is disabled globally — real IDs will be used in Editor.", MultipleAdsUIStyles.SubtitleStyle);
                    if (GUILayout.Button("Enable #TEST_ADS", EditorStyles.miniButton, GUILayout.Width(108f), GUILayout.Height(17f)))
                    {
                        Undo.RecordObject(config, "Enable Test Ads in Editor");
                        config.RawUseTestAdsOnEditor = true;
                        EditorUtility.SetDirty(config);
                        MultipleAdsBuildTargetCompat.SetTestAdsDefine(true);
                    }
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    BaseAdConfig provConfig = config.GetProviderConfig(net);
                    string testA = provConfig != null ? provConfig.GetTestAdId(entry.AdType, false) : "";
                    string testI = provConfig != null ? provConfig.GetTestAdId(entry.AdType, true) : "";
                    string preview = PlatformFilter == 1
                        ? $"Editor Test ID (Android): {testA}"
                        : (PlatformFilter == 2
                            ? $"Editor Test ID (iOS): {testI}"
                            : $"Editor Test IDs active · Android: {testA} | iOS: {testI}");
                    EditorGUILayout.LabelField(preview, MultipleAdsUIStyles.SubtitleStyle);
                }
            }

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            // Production Ad Unit ID Inputs
            int pFilter = PlatformFilter;
            EditorGUI.BeginChangeCheck();
            string newAndroid = curAndroid;
            string newIos = curIos;

            if (pFilter == 0 || pFilter == 1)
            {
                MultipleAdsUIStyles.ValidateAdUnitId(net, curAndroid, out string aMsg, out MessageType aSev, out bool aSpace);
                newAndroid = MultipleAdsUIStyles.DrawIdInputRow(
                    $"AdId_A_{entryIndex}_{net}",
                    "AND",
                    MultipleAdsUIStyles.AndroidBadgeColor,
                    "",
                    curAndroid,
                    MultipleAdsUIStyles.GetAdUnitPlaceholder(net, entry.AdType, false),
                    aMsg,
                    aSev,
                    aSpace,
                    0f
                );
            }

            if (pFilter == 0 || pFilter == 2)
            {
                if (pFilter == 0) EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
                MultipleAdsUIStyles.ValidateAdUnitId(net, curIos, out string iMsg, out MessageType iSev, out bool iSpace);
                newIos = MultipleAdsUIStyles.DrawIdInputRow(
                    $"AdId_I_{entryIndex}_{net}",
                    "iOS",
                    MultipleAdsUIStyles.IosBadgeColor,
                    "",
                    curIos,
                    MultipleAdsUIStyles.GetAdUnitPlaceholder(net, entry.AdType, true),
                    iMsg,
                    iSev,
                    iSpace,
                    0f
                );
            }

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(config, $"Edit {net} Ad Unit IDs");
                entry.SetProviderEntry(net, newAndroid, newIos, newUseTest);
                EditorUtility.SetDirty(config);
            }

            MultipleAdsUIStyles.EndCard();
        }
    }
}
