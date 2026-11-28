using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    [CustomEditor(typeof(MultipleAdsManager))]
    public class MultipleAdsManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty configProp;
        private SerializedProperty autoInitializeProp;

        private void OnEnable()
        {
            configProp = serializedObject.FindProperty("config");
            autoInitializeProp = serializedObject.FindProperty("autoInitialize");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var manager = (MultipleAdsManager)target;

            // Header Section (Full Setup Window button intentionally hidden)
            EditorGUILayout.Space(2);
            MultipleAdsUIStyles.BeginCard(elevated: true);
            EditorGUILayout.LabelField("MultipleAdsManager", MultipleAdsUIStyles.SectionTitleStyle);
            EditorGUILayout.LabelField("Coordinates multi-provider ad loading, mediation, fallbacks, and callbacks.", MultipleAdsUIStyles.SubtitleStyle);
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);

            EditorGUILayout.Space(4);

            // Warning if config is unassigned
            if (configProp.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("No MultipleAdsConfig assigned! MultipleAdsManager will attempt to load a fallback config at runtime, but assigning the asset is recommended.", MessageType.Warning);

                if (GUILayout.Button("Auto-Assign MultipleAdsConfig Asset", GUILayout.Height(24)))
                {
                    var cfg = MultipleAdsSceneSetup.GetOrCreateMainConfig();
                    if (cfg != null)
                    {
                        configProp.objectReferenceValue = cfg;
                        serializedObject.ApplyModifiedProperties();
                        EditorUtility.SetDirty(manager);
                    }
                }
                EditorGUILayout.Space(4);
            }

            // Core Properties
            EditorGUILayout.PropertyField(configProp);
            EditorGUILayout.PropertyField(autoInitializeProp);

            serializedObject.ApplyModifiedProperties();

            // Quick Navigation Buttons
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Global Settings", GUILayout.Height(24)))
            {
                MultipleAdsWindowRouter.OpenGlobalSettings();
            }
            if (GUILayout.Button("Ads Units & Placements", GUILayout.Height(24)))
            {
                MultipleAdsWindowRouter.OpenPlacements();
            }
            if (GUILayout.Button("Active Mediation", GUILayout.Height(24)))
            {
                MultipleAdsWindowRouter.OpenMediation();
            }
            EditorGUILayout.EndHorizontal();

            // Runtime Status
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(8);
                MultipleAdsUIStyles.BeginCard();
                EditorGUILayout.LabelField("Runtime Information", MultipleAdsUIStyles.CardTitleStyle);
                EditorGUILayout.Space(2);
                EditorGUILayout.LabelField($"Initialized: {(manager.IsInitialized ? "Yes" : "No")}");
                EditorGUILayout.LabelField($"Full-screen Ad Showing: {(manager.IsFullScreenAdShowing ? "Yes" : "No")}");
                MultipleAdsUIStyles.EndCard(manager.IsInitialized ? MultipleAdsUIStyles.SuccessColor : MultipleAdsUIStyles.WarningColor);
            }
        }
    }
}
