using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    public class MultipleAdsMediationWindow : MultipleAdsEditorWindowBase
    {
        private void OnGUI()
        {
            if (mainConfig == null) LoadOrCreateConfig();

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            DrawSharedHeader("Mediation", "Active Mediation & Weights",
                "Manage active provider App IDs / SDK keys, set waterfall distribution weights (0 - 100), and sync external SDK assets.");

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

            DrawProvidersSection();

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceMD);
            EditorGUILayout.EndScrollView();
        }

        private void DrawProvidersSection()
        {
            MultipleAdsUIStyles.DrawProviderAppIdsPanel(mainConfig, this, showSyncAllButton: true);

            var cleanConfigs = mainConfig.ProviderConfigs != null
                ? mainConfig.ProviderConfigs.Where(c => c != null && c.NetworkType != AdNetworkType.Mock).ToList()
                : new List<BaseAdConfig>();

            if (cleanConfigs.Count == 0) return;

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceMD);

            MultipleAdsUIStyles.DrawSectionHeader(
                "Mediation Weights Distribution (0 - 100)",
                "Controls relative traffic share across active networks for each ad format."
            );
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            DrawWeightGroup("Banner", IAdsType.Banner, cleanConfigs);
            DrawWeightGroup("Interstitial", IAdsType.Interstitial, cleanConfigs);
            DrawWeightGroup("Rewarded", IAdsType.Rewarded, cleanConfigs);
        }

        private void DrawWeightGroup(string groupTitle, IAdsType adType, List<BaseAdConfig> providers)
        {
            Color formatColor = MultipleAdsUIStyles.GetFormatColor(adType);
            MultipleAdsUIStyles.BeginCard();

            int totalWeight = 0;
            foreach (var cfg in providers)
            {
                if (cfg.Enabled)
                {
                    totalWeight += Mathf.Max(0, GetWeightForType(cfg, adType));
                }
            }

            EditorGUILayout.BeginHorizontal();
            MultipleAdsUIStyles.DrawFormatBadge(adType);
            GUILayout.Space(6f);
            GUILayout.Label($"{groupTitle} Distribution", MultipleAdsUIStyles.CardTitleStyle);
            GUILayout.FlexibleSpace();
            MultipleAdsUIStyles.DrawPill(
                totalWeight > 0 ? $"Total: {totalWeight}" : "No Weight",
                totalWeight > 0 ? MultipleAdsUIStyles.NeutralColor : MultipleAdsUIStyles.WarningColor
            );
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

            foreach (var cfg in providers)
            {
                int currentWeight = GetWeightForType(cfg, adType);
                float pct = (cfg.Enabled && totalWeight > 0) ? (float)currentWeight / totalWeight * 100f : 0f;

                using (new EditorGUI.DisabledScope(!cfg.Enabled))
                {
                    EditorGUILayout.BeginHorizontal();
                    string labelText = cfg.Enabled
                        ? (totalWeight > 0 ? $"{cfg.NetworkName} ({pct:0.#}%)" : cfg.NetworkName)
                        : $"{cfg.NetworkName} (Disabled)";
                    EditorGUILayout.LabelField(labelText, EditorStyles.label, GUILayout.Width(175f));

                    EditorGUI.BeginChangeCheck();
                    int newWeight = EditorGUILayout.IntSlider(currentWeight, 0, 100);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(cfg, $"Change {adType} Weight for {cfg.NetworkName}");
                        SetWeightForType(cfg, adType, newWeight);
                        EditorUtility.SetDirty(cfg);
                    }

                    EditorGUILayout.EndHorizontal();
                }
            }

            MultipleAdsUIStyles.EndCard(formatColor);
        }

        private static int GetWeightForType(BaseAdConfig cfg, IAdsType adType)
        {
            switch (adType)
            {
                case IAdsType.Banner: return cfg.BannerWeight;
                case IAdsType.Interstitial: return cfg.InterstitialWeight;
                case IAdsType.Rewarded: return cfg.RewardedWeight;
                default: return 50;
            }
        }

        private static void SetWeightForType(BaseAdConfig cfg, IAdsType adType, int weight)
        {
            switch (adType)
            {
                case IAdsType.Banner: cfg.BannerWeight = weight; break;
                case IAdsType.Interstitial: cfg.InterstitialWeight = weight; break;
                case IAdsType.Rewarded: cfg.RewardedWeight = weight; break;
            }
        }
    }
}
