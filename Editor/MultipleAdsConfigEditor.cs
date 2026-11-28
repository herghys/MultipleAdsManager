using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    [CustomEditor(typeof(MultipleAdsConfig))]
    public class MultipleAdsConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(4);
            MultipleAdsUIStyles.BeginCard(elevated: true);
            EditorGUILayout.LabelField("MultipleAdsManager Configuration", MultipleAdsUIStyles.SectionTitleStyle);
            EditorGUILayout.LabelField(
                "Manages ad mediation sources, ad placements, weighted distribution, and test device IDs. " +
                "Each provider also has its own ScriptableObject under Assets/MultipleAds/AdsConfig/.",
                MultipleAdsUIStyles.SubtitleStyle
            );
            EditorGUILayout.Space(MultipleAdsUIStyles.SpaceSM);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Ads Units & Placements", GUILayout.Height(26)))
            {
                MultipleAdsWindowRouter.OpenPlacements();
            }
            if (GUILayout.Button("Global Settings", GUILayout.Height(26)))
            {
                MultipleAdsWindowRouter.OpenGlobalSettings();
            }
            if (GUILayout.Button("Mediation", GUILayout.Height(26)))
            {
                MultipleAdsWindowRouter.OpenMediation();
            }
            EditorGUILayout.EndHorizontal();
            MultipleAdsUIStyles.EndCard(MultipleAdsUIStyles.InfoColor);

            EditorGUILayout.Space(4);

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                var cfg = (MultipleAdsConfig)target;
                if (cfg != null)
                {
                    MultipleAdsBuildTargetCompat.SetTestAdsDefine(cfg.RawUseTestAdsOnEditor);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
