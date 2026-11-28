using System;
using System.Collections.Generic;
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

        private int ActiveSubTab
        {
            get => Mathf.Clamp(EditorPrefs.GetInt(PrefSubTab, 0), 0, 2);
            set => EditorPrefs.SetInt(PrefSubTab, Mathf.Clamp(value, 0, 2));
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
                "Placement Catalog"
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
    }
}
