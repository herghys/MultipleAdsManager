using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    [CustomEditor(typeof(BaseAdConfig), true)]
    [CanEditMultipleObjects]
    public class BaseAdConfigCustomEditor : UnityEditor.Editor
    {
        private bool testIdsExpanded = false;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var config = target as BaseAdConfig;
            string providerTitle = config != null ? config.NetworkName : "Ad Provider";
            AdNetworkType networkType = config != null ? config.NetworkType : AdNetworkType.GoogleAds;

            EditorGUILayout.Space(4);

            // Header Card
            MultipleAdsUIStyles.BeginCard(elevated: true);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"{providerTitle} Configuration", MultipleAdsUIStyles.SectionTitleStyle);
            GUILayout.FlexibleSpace();
            if (config != null)
            {
                MultipleAdsUIStyles.DrawPill(
                    config.Enabled ? "Enabled" : "Disabled",
                    config.Enabled ? MultipleAdsUIStyles.SuccessColor : MultipleAdsUIStyles.NeutralColor
                );
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(
                "Manages platform App IDs / SDK keys, mediation weights, and editor-only test ad IDs.",
                MultipleAdsUIStyles.SubtitleStyle
            );
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);

            // Platform App IDs / SDK Keys (Primary Task First!)
            if (config != null && networkType != AdNetworkType.Mock)
            {
                MultipleAdsUIStyles.BeginCard();
                MultipleAdsUIStyles.GetAppIdLabels(networkType, out string androidLabel, out string iosLabel, out bool singleKey);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(singleKey ? "SDK Key" : "Platform App IDs / Keys", MultipleAdsUIStyles.CardTitleStyle);
                GUILayout.FlexibleSpace();
                if (networkType == AdNetworkType.GoogleAds || networkType == AdNetworkType.LevelPlay || networkType == AdNetworkType.AppLovin)
                {
                    if (GUILayout.Button("Sync to SDK Asset", EditorStyles.miniButton, GUILayout.Width(118f), GUILayout.Height(19f)))
                    {
                        MultipleAdsUIStyles.SyncSingleProvider(config);
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);

                var androidIdProp = serializedObject.FindProperty("androidAppId");
                var iosIdProp = serializedObject.FindProperty("iosAppId");
                var androidKeyProp = serializedObject.FindProperty("androidAppKey");
                var iosKeyProp = serializedObject.FindProperty("iosAppKey");

                string curAndroid = androidIdProp != null ? androidIdProp.stringValue : "";
                string curIos = iosIdProp != null ? iosIdProp.stringValue : "";

                string cfgKey = $"{networkType}_{config.name}";
                MultipleAdsUIStyles.ValidateAppId(networkType, curAndroid, out string aMsg, out MessageType aSev, out bool aSpace);
                string newAndroid = MultipleAdsUIStyles.DrawIdInputRow(
                    $"Inspector_AppId_A_{cfgKey}",
                    singleKey ? "SDK" : "AND",
                    singleKey ? MultipleAdsUIStyles.SdkKeyBadgeColor : MultipleAdsUIStyles.AndroidBadgeColor,
                    androidLabel,
                    curAndroid,
                    MultipleAdsUIStyles.GetAppIdPlaceholder(networkType, false),
                    aMsg,
                    aSev,
                    aSpace,
                    108f
                );

                string newIos = curIos;
                if (!singleKey)
                {
                    EditorGUILayout.Space(MultipleAdsUIStyles.SpaceXS);
                    MultipleAdsUIStyles.ValidateAppId(networkType, curIos, out string iMsg, out MessageType iSev, out bool iSpace);
                    newIos = MultipleAdsUIStyles.DrawIdInputRow(
                        $"Inspector_AppId_I_{cfgKey}",
                        "iOS",
                        MultipleAdsUIStyles.IosBadgeColor,
                        iosLabel,
                        curIos,
                        MultipleAdsUIStyles.GetAppIdPlaceholder(networkType, true),
                        iMsg,
                        iSev,
                        iSpace,
                        108f
                    );
                }
                else
                {
                    newIos = newAndroid;
                }

                if (androidIdProp != null && androidIdProp.stringValue != newAndroid)
                {
                    androidIdProp.stringValue = newAndroid;
                }
                if (iosIdProp != null && iosIdProp.stringValue != newIos)
                {
                    iosIdProp.stringValue = newIos;
                }
                if (androidKeyProp != null && androidKeyProp.stringValue != newAndroid)
                {
                    androidKeyProp.stringValue = newAndroid;
                }
                if (iosKeyProp != null && iosKeyProp.stringValue != newIos)
                {
                    iosKeyProp.stringValue = newIos;
                }

                MultipleAdsUIStyles.EndCard();
            }

            // Provider Settings & App Info
            MultipleAdsUIStyles.BeginCard();
            EditorGUILayout.LabelField("Provider Settings", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(2);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("networkName"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("networkType"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("enabled"));

            MultipleAdsUIStyles.DrawDivider(4f);

            EditorGUILayout.LabelField("App Information (Synced with Global)", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(2);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("appName"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("appStoreDetails"));

            MultipleAdsUIStyles.DrawDivider(4f);

            EditorGUILayout.LabelField("Mediation Weights (0 - 100)", MultipleAdsUIStyles.CardTitleStyle);
            EditorGUILayout.Space(2);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("bannerWeight"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("interstitialWeight"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("rewardedWeight"));
            MultipleAdsUIStyles.EndCard();

            // Progressive Disclosure: Collapsible Test Ad IDs section
            MultipleAdsUIStyles.BeginCard();
            testIdsExpanded = EditorGUILayout.Foldout(testIdsExpanded, "Format Test Ad IDs (Editor Only Reference Library)", true, EditorStyles.foldout);
            if (testIdsExpanded)
            {
                DrawTestAdIdsSection(serializedObject, config);
            }
            MultipleAdsUIStyles.EndCard();

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(4);

            // Quick Navigation (routes to modular windows — Full Setup hidden)
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open Ads Units & Placements", GUILayout.Height(26)))
            {
                MultipleAdsWindowRouter.OpenPlacements();
            }
            if (GUILayout.Button("Open Active Mediation", GUILayout.Height(26)))
            {
                MultipleAdsWindowRouter.OpenMediation();
            }
            EditorGUILayout.EndHorizontal();
        }

        public static void DrawTestAdIdsSection(SerializedObject serializedObject, BaseAdConfig config)
        {
            if (config == null) return;

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Strictly restricted to Unity Editor (#UNITY_EDITOR && #TEST_ADS). Never used in player builds.", MultipleAdsUIStyles.SubtitleStyle);
            EditorGUILayout.Space(4);

            var testAdIdsProp = serializedObject.FindProperty("testAdIds");
            config.EnsureDefaultTestAdIds(false);

            if (testAdIdsProp != null && testAdIdsProp.isArray)
            {
                for (int i = 0; i < testAdIdsProp.arraySize; i++)
                {
                    var entryProp = testAdIdsProp.GetArrayElementAtIndex(i);
                    if (entryProp == null) continue;

                    var adTypeProp = entryProp.FindPropertyRelative("adType");
                    var enabledProp = entryProp.FindPropertyRelative("enabled");
                    var androidIdProp = entryProp.FindPropertyRelative("androidTestAdId");
                    var iosIdProp = entryProp.FindPropertyRelative("iosTestAdId");

                    IAdsType adType = (IAdsType)adTypeProp.enumValueIndex;

                    MultipleAdsUIStyles.BeginCard(nested: true);

                    EditorGUILayout.BeginHorizontal();
                    if (enabledProp != null)
                    {
                        enabledProp.boolValue = EditorGUILayout.Toggle(enabledProp.boolValue, GUILayout.Width(18));
                    }
                    MultipleAdsUIStyles.DrawFormatBadge(adType);
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();

                    if (enabledProp != null && enabledProp.boolValue)
                    {
                        EditorGUILayout.Space(2);
                        if (androidIdProp != null) EditorGUILayout.PropertyField(androidIdProp, new GUIContent("Android Test ID"));
                        if (iosIdProp != null) EditorGUILayout.PropertyField(iosIdProp, new GUIContent("iOS Test ID"));
                    }
                    else
                    {
                        EditorGUILayout.LabelField("Test Ad ID disabled for this format", MultipleAdsUIStyles.SubtitleStyle);
                    }

                    MultipleAdsUIStyles.EndCard();
                }

                EditorGUILayout.Space(4);
                if (GUILayout.Button("Reset to Official Default Test IDs", GUILayout.Height(22)))
                {
                    if (EditorUtility.DisplayDialog("Reset Test IDs", "Reset all test ad IDs to official provider defaults?", "Yes, Reset", "Cancel"))
                    {
                        config.EnsureDefaultTestAdIds(true);
                        serializedObject.Update();
                    }
                }
            }
        }
    }
}
