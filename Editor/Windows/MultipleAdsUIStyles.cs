using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Herghys.MultipleAdsManager.Runtime;

namespace Herghys.MultipleAdsManager.Editor
{
    /// <summary>
    /// Shared design tokens, accessible semantic colors, validation helpers,
    /// and reusable IMGUI components for MultipleAds Editor windows and inspectors.
    /// </summary>
    public static class MultipleAdsUIStyles
    {
        // 8pt-inspired spacing scale
        public const float SpaceXS = 4f;
        public const float SpaceSM = 8f;
        public const float SpaceMD = 12f;
        public const float SpaceLG = 16f;

        private static readonly Dictionary<uint, Texture2D> solidTextures = new Dictionary<uint, Texture2D>();

        private static bool IsDark => EditorGUIUtility.isProSkin;

        // Semantic Palette (WCAG AA contrast in both Dark & Light Unity skins)
        public static Color CardBg => IsDark ? new Color(0.20f, 0.20f, 0.21f, 1f) : new Color(0.84f, 0.84f, 0.85f, 1f);
        public static Color CardBgElevated => IsDark ? new Color(0.23f, 0.23f, 0.25f, 1f) : new Color(0.88f, 0.88f, 0.89f, 1f);
        public static Color CardBgNested => IsDark ? new Color(0.17f, 0.17f, 0.18f, 1f) : new Color(0.79f, 0.79f, 0.81f, 1f);
        public static Color CardBorder => IsDark ? new Color(0.30f, 0.30f, 0.33f, 1f) : new Color(0.65f, 0.65f, 0.68f, 1f);
        public static Color DividerColor => IsDark ? new Color(0.32f, 0.32f, 0.35f, 0.7f) : new Color(0.65f, 0.65f, 0.68f, 0.7f);
        public static Color MutedTextColor => IsDark ? new Color(0.68f, 0.68f, 0.71f, 1f) : new Color(0.32f, 0.32f, 0.36f, 1f);
        public static Color PlaceholderColor => IsDark ? new Color(0.58f, 0.58f, 0.62f, 0.65f) : new Color(0.38f, 0.38f, 0.42f, 0.7f);

        public static Color SuccessColor => IsDark ? new Color(0.24f, 0.78f, 0.48f, 1f) : new Color(0.10f, 0.56f, 0.30f, 1f);
        public static Color WarningColor => IsDark ? new Color(0.95f, 0.68f, 0.20f, 1f) : new Color(0.72f, 0.45f, 0.04f, 1f);
        public static Color ErrorColor => IsDark ? new Color(0.94f, 0.36f, 0.36f, 1f) : new Color(0.75f, 0.16f, 0.16f, 1f);
        public static Color InfoColor => IsDark ? new Color(0.32f, 0.66f, 0.98f, 1f) : new Color(0.12f, 0.44f, 0.78f, 1f);
        public static Color NeutralColor => IsDark ? new Color(0.55f, 0.56f, 0.60f, 1f) : new Color(0.42f, 0.43f, 0.48f, 1f);

        public static Color AndroidBadgeColor => IsDark ? new Color(0.24f, 0.75f, 0.46f, 1f) : new Color(0.12f, 0.55f, 0.30f, 1f);
        public static Color IosBadgeColor => IsDark ? new Color(0.32f, 0.64f, 0.98f, 1f) : new Color(0.12f, 0.42f, 0.78f, 1f);
        public static Color SdkKeyBadgeColor => IsDark ? new Color(0.68f, 0.52f, 0.96f, 1f) : new Color(0.44f, 0.28f, 0.76f, 1f);

        private static Texture androidIconCached;
        private static Texture iosIconCached;
        private static Texture sdkKeyIconCached;
        private static bool iconsInitialized;

        private static Texture TryLoadEditorIcon(params string[] names)
        {
            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name)) continue;
                var c = EditorGUIUtility.IconContent(name);
                if (c != null && c.image != null) return c.image;
            }
            return null;
        }

        private static void EnsurePlatformIcons()
        {
            if (iconsInitialized) return;
            iconsInitialized = true;

            androidIconCached = TryLoadEditorIcon(
                IsDark ? "d_BuildSettings.Android.Small" : "BuildSettings.Android.Small",
                "BuildSettings.Android.Small",
                "BuildSettings.Android"
            );
            iosIconCached = TryLoadEditorIcon(
                IsDark ? "d_BuildSettings.iPhone.Small" : "BuildSettings.iPhone.Small",
                "BuildSettings.iPhone.Small",
                "BuildSettings.iPhone"
            );
            sdkKeyIconCached = TryLoadEditorIcon(
                IsDark ? "d_SettingsIcon" : "SettingsIcon",
                IsDark ? "d_AssemblyLock" : "AssemblyLock",
                "d_FilterByType"
            );
        }

        public static Texture GetPlatformIcon(string platformTag)
        {
            EnsurePlatformIcons();
            if (platformTag == "AND" || platformTag == "Android") return androidIconCached;
            if (platformTag == "iOS" || platformTag == "IOS") return iosIconCached;
            return sdkKeyIconCached;
        }

        public static string GetPlatformTooltip(string platformTag)
        {
            if (platformTag == "AND" || platformTag == "Android") return "Android";
            if (platformTag == "iOS" || platformTag == "IOS") return "iOS";
            return "Shared SDK Key (Android & iOS)";
        }

        public static void DrawPlatformIconBadge(string platformTag, Color accentColor, float size = 22f, float height = 20f)
        {
            Rect rect = GUILayoutUtility.GetRect(size, height, GUILayout.Width(size), GUILayout.Height(height));
            Texture icon = GetPlatformIcon(platformTag);
            string tooltip = GetPlatformTooltip(platformTag);

            if (Event.current.type == EventType.Repaint)
            {
                Color bg = new Color(accentColor.r, accentColor.g, accentColor.b, IsDark ? 0.20f : 0.14f);
                Color border = new Color(accentColor.r, accentColor.g, accentColor.b, IsDark ? 0.50f : 0.40f);
                EditorGUI.DrawRect(rect, bg);
                DrawBorder(rect, border, 1f);

                if (icon != null)
                {
                    float iconSize = Mathf.Min(rect.width - 4f, rect.height - 4f, 14f);
                    Rect iconRect = new Rect(
                        rect.x + (rect.width - iconSize) * 0.5f,
                        rect.y + (rect.height - iconSize) * 0.5f,
                        iconSize,
                        iconSize
                    );
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
                }
                else
                {
                    DrawPillRect(rect, platformTag, accentColor);
                }
            }

            // Invisible tooltip hit area
            GUI.Label(rect, new GUIContent("", tooltip));
        }

        public static Color GetFormatColor(IAdsType type)
        {
            switch (type)
            {
                case IAdsType.Banner: return IsDark ? new Color(0.30f, 0.66f, 0.96f, 1f) : new Color(0.12f, 0.44f, 0.76f, 1f);
                case IAdsType.Interstitial: return IsDark ? new Color(0.66f, 0.50f, 0.96f, 1f) : new Color(0.42f, 0.26f, 0.76f, 1f);
                case IAdsType.Rewarded: return IsDark ? new Color(0.24f, 0.78f, 0.50f, 1f) : new Color(0.10f, 0.55f, 0.32f, 1f);
                case IAdsType.AppOpen: return IsDark ? new Color(0.95f, 0.64f, 0.22f, 1f) : new Color(0.74f, 0.44f, 0.06f, 1f);
                case IAdsType.RewardedInterstitial: return IsDark ? new Color(0.22f, 0.78f, 0.76f, 1f) : new Color(0.08f, 0.52f, 0.52f, 1f);
                default: return NeutralColor;
            }
        }

        public static string GetFormatShortLabel(IAdsType type)
        {
            switch (type)
            {
                case IAdsType.RewardedInterstitial: return "Rew. Interstitial";
                case IAdsType.AppOpen: return "App Open";
                default: return type.ToString();
            }
        }

        public static Texture2D GetSolidTexture(Color color)
        {
            Color32 c32 = color;
            uint key = ((uint)c32.r << 24) | ((uint)c32.g << 16) | ((uint)c32.b << 8) | c32.a;
            if (solidTextures.TryGetValue(key, out Texture2D tex) && tex != null)
            {
                return tex;
            }

            tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            solidTextures[key] = tex;
            return tex;
        }

        // Cached Styles
        private static GUIStyle sectionTitleStyle;
        public static GUIStyle SectionTitleStyle
        {
            get
            {
                if (sectionTitleStyle == null)
                {
                    sectionTitleStyle = new GUIStyle(EditorStyles.boldLabel)
                    {
                        fontSize = 13,
                        margin = new RectOffset(0, 0, 2, 2)
                    };
                }
                return sectionTitleStyle;
            }
        }

        private static GUIStyle cardTitleStyle;
        public static GUIStyle CardTitleStyle
        {
            get
            {
                if (cardTitleStyle == null)
                {
                    cardTitleStyle = new GUIStyle(EditorStyles.boldLabel)
                    {
                        fontSize = 12,
                        alignment = TextAnchor.MiddleLeft,
                        clipping = TextClipping.Clip,
                        margin = new RectOffset(0, 0, 0, 0)
                    };
                }
                return cardTitleStyle;
            }
        }

        private static GUIStyle subtitleStyle;
        public static GUIStyle SubtitleStyle
        {
            get
            {
                if (subtitleStyle == null)
                {
                    subtitleStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel)
                    {
                        fontSize = 11
                    };
                }
                subtitleStyle.normal.textColor = MutedTextColor;
                return subtitleStyle;
            }
        }

        private static GUIStyle pillTextStyle;
        private static GUIStyle PillTextStyle
        {
            get
            {
                if (pillTextStyle == null)
                {
                    pillTextStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        padding = new RectOffset(6, 6, 1, 1),
                        margin = new RectOffset(0, 0, 0, 0),
                        fontSize = 10
                    };
                }
                return pillTextStyle;
            }
        }

        private static GUIStyle placeholderStyle;
        private static GUIStyle PlaceholderStyle
        {
            get
            {
                if (placeholderStyle == null)
                {
                    placeholderStyle = new GUIStyle(EditorStyles.label)
                    {
                        fontStyle = FontStyle.Italic,
                        alignment = TextAnchor.MiddleLeft,
                        contentOffset = new Vector2(4, 0),
                        clipping = TextClipping.Clip
                    };
                }
                placeholderStyle.normal.textColor = PlaceholderColor;
                return placeholderStyle;
            }
        }

        private static GUIStyle validationStyle;
        private static GUIStyle ValidationStyle
        {
            get
            {
                if (validationStyle == null)
                {
                    validationStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel)
                    {
                        fontSize = 10,
                        padding = new RectOffset(2, 2, 1, 1)
                    };
                }
                return validationStyle;
            }
        }

        private static GUIStyle cardStyle;
        private static GUIStyle nestedCardStyle;
        private static GUIStyle elevatedCardStyle;

        private static GUIStyle GetCardStyle(bool nested, bool elevated)
        {
            if (nested)
            {
                if (nestedCardStyle == null)
                {
                    nestedCardStyle = new GUIStyle
                    {
                        padding = new RectOffset(10, 10, 8, 8),
                        margin = new RectOffset(0, 0, 4, 4)
                    };
                }
                nestedCardStyle.normal.background = GetSolidTexture(CardBgNested);
                return nestedCardStyle;
            }

            if (elevated)
            {
                if (elevatedCardStyle == null)
                {
                    elevatedCardStyle = new GUIStyle
                    {
                        padding = new RectOffset(12, 12, 10, 10),
                        margin = new RectOffset(0, 0, 4, 6)
                    };
                }
                elevatedCardStyle.normal.background = GetSolidTexture(CardBgElevated);
                return elevatedCardStyle;
            }

            if (cardStyle == null)
            {
                cardStyle = new GUIStyle
                {
                    padding = new RectOffset(12, 12, 10, 10),
                    margin = new RectOffset(0, 0, 4, 6)
                };
            }
            cardStyle.normal.background = GetSolidTexture(CardBg);
            return cardStyle;
        }

        public static void BeginCard(bool nested = false, bool elevated = false)
        {
            EditorGUILayout.BeginVertical(GetCardStyle(nested, elevated));
        }

        public static void EndCard(Color? leftAccent = null)
        {
            EditorGUILayout.EndVertical();
            Rect rect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint && rect.width > 2f && rect.height > 2f)
            {
                DrawBorder(rect, CardBorder, 1f);
                if (leftAccent.HasValue)
                {
                    EditorGUI.DrawRect(new Rect(rect.x, rect.y, 3f, rect.height), leftAccent.Value);
                }
            }
        }

        public static void DrawBorder(Rect rect, Color color, float thickness = 1f)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void DrawDivider(float verticalSpacing = 6f)
        {
            EditorGUILayout.Space(verticalSpacing);
            Rect r = EditorGUILayout.GetControlRect(false, 1f);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(r, DividerColor);
            }
            EditorGUILayout.Space(verticalSpacing);
        }

        public static void DrawPill(string text, Color accentColor, float fixedWidth = 0f, float height = 18f)
        {
            GUIContent content = new GUIContent(text);
            float width = fixedWidth > 0f ? fixedWidth : Mathf.Max(42f, PillTextStyle.CalcSize(content).x + 8f);
            Rect rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            DrawPillRect(rect, text, accentColor);
        }

        public static void DrawPillRect(Rect rect, string text, Color accentColor)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Color bg = new Color(accentColor.r, accentColor.g, accentColor.b, IsDark ? 0.22f : 0.16f);
                Color border = new Color(accentColor.r, accentColor.g, accentColor.b, IsDark ? 0.55f : 0.45f);
                EditorGUI.DrawRect(rect, bg);
                DrawBorder(rect, border, 1f);

                Color prevColor = PillTextStyle.normal.textColor;
                PillTextStyle.normal.textColor = IsDark
                    ? Color.Lerp(accentColor, Color.white, 0.35f)
                    : Color.Lerp(accentColor, Color.black, 0.20f);
                PillTextStyle.Draw(rect, new GUIContent(text), false, false, false, false);
                PillTextStyle.normal.textColor = prevColor;
            }
        }

        public static void DrawFormatBadge(IAdsType type)
        {
            DrawPill(GetFormatShortLabel(type), GetFormatColor(type));
        }

        public static void DrawSectionHeader(string title, string subtitle = null)
        {
            EditorGUILayout.LabelField(title, SectionTitleStyle);
            if (!string.IsNullOrEmpty(subtitle))
            {
                EditorGUILayout.LabelField(subtitle, SubtitleStyle);
            }
        }

        // Provider-specific Metadata & Error Prevention Validation
        public static void GetAppIdLabels(AdNetworkType network, out string androidLabel, out string iosLabel, out bool singleSharedKey)
        {
            singleSharedKey = false;
            switch (network)
            {
                case AdNetworkType.GoogleAds:
                    androidLabel = "Android App ID";
                    iosLabel = "iOS App ID";
                    break;
                case AdNetworkType.LevelPlay:
                    androidLabel = "Android App Key";
                    iosLabel = "iOS App Key";
                    break;
                case AdNetworkType.AppLovin:
                    androidLabel = "MAX SDK Key";
                    iosLabel = "MAX SDK Key";
                    singleSharedKey = true;
                    break;
                case AdNetworkType.UnityAds:
                    androidLabel = "Android Game ID";
                    iosLabel = "iOS Game ID";
                    break;
                case AdNetworkType.Vungle:
                    androidLabel = "Android App ID";
                    iosLabel = "iOS App ID";
                    break;
                default:
                    androidLabel = "Android App ID";
                    iosLabel = "iOS App ID";
                    break;
            }
        }

        public static string GetAppIdPlaceholder(AdNetworkType network, bool isIos)
        {
            switch (network)
            {
                case AdNetworkType.GoogleAds:
                    return "ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY";
                case AdNetworkType.LevelPlay:
                    return isIos ? "e.g. 1a2b3c4d5 (iOS App Key)" : "e.g. 1a2b3c4d5 (Android App Key)";
                case AdNetworkType.AppLovin:
                    return "Paste AppLovin MAX SDK Key (shared across Android & iOS)";
                case AdNetworkType.UnityAds:
                    return isIos ? "e.g. 5432109 (iOS Game ID)" : "e.g. 5432108 (Android Game ID)";
                case AdNetworkType.Vungle:
                    return isIos ? "e.g. 64a1b2c3d4e5 (iOS App ID)" : "e.g. 64a1b2c3d4e5 (Android App ID)";
                default:
                    return isIos ? "Enter iOS App ID / Key" : "Enter Android App ID / Key";
            }
        }

        public static string GetAdUnitPlaceholder(AdNetworkType network, IAdsType adType, bool isIos)
        {
            switch (network)
            {
                case AdNetworkType.GoogleAds:
                    return "ca-app-pub-XXXXXXXXXXXXXXXX/YYYYYYYYYY";
                case AdNetworkType.LevelPlay:
                    return $"e.g. Default{adType} or LevelPlay Ad Unit ID";
                case AdNetworkType.AppLovin:
                    return "e.g. 1a2b3c4d5e6f7g8h (MAX Ad Unit ID)";
                case AdNetworkType.UnityAds:
                    return isIos ? $"{adType}_iOS" : $"{adType}_Android";
                case AdNetworkType.Vungle:
                    return $"e.g. {adType.ToString().ToUpperInvariant()}-1234567";
                default:
                    return isIos ? "Enter iOS Ad Unit ID" : "Enter Android Ad Unit ID";
            }
        }

        public static bool ValidateAppId(AdNetworkType network, string value, out string message, out MessageType severity, out bool hasWhitespaceIssue)
        {
            message = null;
            severity = MessageType.None;
            hasWhitespaceIssue = false;

            if (string.IsNullOrEmpty(value)) return true;

            if (value != value.Trim() || value.Contains(" "))
            {
                message = "Contains spaces or leading/trailing whitespace.";
                severity = MessageType.Warning;
                hasWhitespaceIssue = true;
                return false;
            }

            if (network == AdNetworkType.GoogleAds)
            {
                if (value.Contains("/"))
                {
                    message = "This looks like an Ad Unit ID ('/'). AdMob App IDs use '~' (ca-app-pub-xxx~yyy).";
                    severity = MessageType.Error;
                    return false;
                }
                if (!value.StartsWith("ca-app-pub-", StringComparison.Ordinal))
                {
                    message = "AdMob App IDs usually start with 'ca-app-pub-'.";
                    severity = MessageType.Warning;
                    return false;
                }
            }

            return true;
        }

        public static bool ValidateAdUnitId(AdNetworkType network, string value, out string message, out MessageType severity, out bool hasWhitespaceIssue)
        {
            message = null;
            severity = MessageType.None;
            hasWhitespaceIssue = false;

            if (string.IsNullOrEmpty(value)) return true;

            if (value != value.Trim() || value.Contains(" "))
            {
                message = "Contains spaces or leading/trailing whitespace.";
                severity = MessageType.Warning;
                hasWhitespaceIssue = true;
                return false;
            }

            if (network == AdNetworkType.GoogleAds)
            {
                if (value.Contains("~"))
                {
                    message = "This looks like an AdMob App ID ('~'). Ad Unit IDs use '/' (ca-app-pub-xxx/yyy).";
                    severity = MessageType.Error;
                    return false;
                }
                if (!value.StartsWith("ca-app-pub-", StringComparison.Ordinal))
                {
                    message = "AdMob Ad Unit IDs usually start with 'ca-app-pub-'.";
                    severity = MessageType.Warning;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Draws an enhanced ID input field with platform badge, aligned label, placeholder text,
        /// inline Paste/Copy/Clear actions, and real-time format validation.
        /// </summary>
        public static string DrawIdInputRow(
            string controlId,
            string platformTag,
            Color platformColor,
            string label,
            string value,
            string placeholder,
            string validationMessage,
            MessageType validationSeverity,
            bool hasWhitespaceIssue,
            float labelWidth = 112f)
        {
            value = value ?? "";
            string result = value;

            EditorGUILayout.BeginHorizontal();

            // Platform icon badge (Android / iOS / SDK Key)
            DrawPlatformIconBadge(platformTag, platformColor, 24f, 20f);
            GUILayout.Space(4f);

            // Aligned label
            if (!string.IsNullOrEmpty(label) && labelWidth > 0f)
            {
                GUILayout.Label(label, EditorStyles.label, GUILayout.Width(labelWidth), GUILayout.Height(20f));
            }

            // Input rect
            Rect fieldRect = EditorGUILayout.GetControlRect(false, 20f, GUILayout.MinWidth(80f), GUILayout.ExpandWidth(true));
            GUI.SetNextControlName(controlId);
            result = EditorGUI.TextField(fieldRect, result);

            // Placeholder overlay when empty & not focused
            bool isFocused = GUI.GetNameOfFocusedControl() == controlId;
            if (string.IsNullOrEmpty(result) && !isFocused && !string.IsNullOrEmpty(placeholder) && Event.current.type == EventType.Repaint)
            {
                PlaceholderStyle.Draw(fieldRect, new GUIContent(placeholder), false, false, false, false);
            }

            // Subtle validation border highlight
            if (!string.IsNullOrEmpty(validationMessage) && Event.current.type == EventType.Repaint)
            {
                Color borderCol = validationSeverity == MessageType.Error ? ErrorColor : WarningColor;
                DrawBorder(fieldRect, borderCol, 1f);
            }

            // Action buttons (Paste when empty; Copy + Clear when filled)
            if (string.IsNullOrEmpty(result))
            {
                if (GUILayout.Button(new GUIContent("Paste", "Paste ID from clipboard (automatically trimmed)"), EditorStyles.miniButton, GUILayout.Width(48f), GUILayout.Height(20f)))
                {
                    string clip = EditorGUIUtility.systemCopyBuffer;
                    if (!string.IsNullOrEmpty(clip))
                    {
                        result = clip.Trim();
                        GUI.FocusControl(null);
                    }
                }
            }
            else
            {
                if (GUILayout.Button(new GUIContent("Copy", "Copy ID to clipboard"), EditorStyles.miniButtonLeft, GUILayout.Width(42f), GUILayout.Height(20f)))
                {
                    EditorGUIUtility.systemCopyBuffer = result;
                }
                if (GUILayout.Button(new GUIContent("×", "Clear ID"), EditorStyles.miniButtonRight, GUILayout.Width(22f), GUILayout.Height(20f)))
                {
                    result = "";
                    GUI.FocusControl(null);
                }
            }

            EditorGUILayout.EndHorizontal();

            // Inline validation feedback
            if (!string.IsNullOrEmpty(validationMessage))
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(28f + (string.IsNullOrEmpty(label) ? 0f : labelWidth + 4f));

                Color prev = ValidationStyle.normal.textColor;
                ValidationStyle.normal.textColor = validationSeverity == MessageType.Error ? ErrorColor : WarningColor;
                string prefix = validationSeverity == MessageType.Error ? "● " : "▲ ";
                EditorGUILayout.LabelField(prefix + validationMessage, ValidationStyle);
                ValidationStyle.normal.textColor = prev;

                if (hasWhitespaceIssue)
                {
                    if (GUILayout.Button("Trim", EditorStyles.miniButton, GUILayout.Width(42f), GUILayout.Height(16f)))
                    {
                        result = result.Replace(" ", "").Trim();
                        GUI.FocusControl(null);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            return result;
        }

        /// <summary>
        /// Syncs LevelPlay's subclass fields (androidAppKey / iosAppKey) when BaseAdConfig App IDs change.
        /// </summary>
        public static void SyncProviderAppIdFields(BaseAdConfig cfg, string androidId, string iosId)
        {
            if (cfg == null) return;
            cfg.AndroidAppId = androidId;
            cfg.IosAppId = iosId;

            var so = new SerializedObject(cfg);
            so.Update();
            var androidKeyProp = so.FindProperty("androidAppKey");
            var iosKeyProp = so.FindProperty("iosAppKey");
            bool modified = false;
            if (androidKeyProp != null && androidKeyProp.stringValue != androidId)
            {
                androidKeyProp.stringValue = androidId;
                modified = true;
            }
            if (iosKeyProp != null && iosKeyProp.stringValue != iosId)
            {
                iosKeyProp.stringValue = iosId;
                modified = true;
            }
            if (modified)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(cfg);
        }

        private static readonly HashSet<string> expandedTestIdConfigs = new HashSet<string>();

        private static string GetConfigKey(BaseAdConfig cfg)
        {
            if (cfg == null) return "";
            string path = AssetDatabase.GetAssetPath(cfg);
            return !string.IsNullOrEmpty(path) ? path : $"{cfg.NetworkType}_{cfg.name}";
        }

        /// <summary>
        /// Renders a unified, inline editor for all active provider App IDs / SDK Keys.
        /// Used in both the Ads & App IDs window and the Mediation window.
        /// </summary>
        public static void DrawProviderAppIdsPanel(MultipleAdsConfig mainConfig, EditorWindow hostWindow, bool showSyncAllButton = true)
        {
            if (mainConfig == null) return;

            var cleanConfigs = mainConfig.ProviderConfigs != null
                ? mainConfig.ProviderConfigs.Where(c => c != null && c.NetworkType != AdNetworkType.Mock).ToList()
                : new List<BaseAdConfig>();

            if (cleanConfigs.Count == 0)
            {
                BeginCard(elevated: true);
                EditorGUILayout.LabelField("No Ad Network Modules Active", CardTitleStyle);
                EditorGUILayout.LabelField("Add and enable at least one ad network (Google AdMob, LevelPlay, AppLovin, Unity Ads, or Vungle) to configure its App ID / SDK Key here.", SubtitleStyle);
                EditorGUILayout.Space(SpaceSM);
                if (GUILayout.Button("Open Ad Network Modules", GUILayout.Height(26), GUILayout.Width(190)))
                {
                    MultipleAdsWindowRouter.OpenModules(hostWindow);
                }
                EndCard(InfoColor);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("App IDs", SectionTitleStyle);
            GUILayout.FlexibleSpace();
            if (showSyncAllButton)
            {
                if (GUILayout.Button(new GUIContent("Sync All to SDK Assets", "Push App IDs / SDK Keys to GoogleMobileAdsSettings, LevelPlayMediationSettings, and AppLovinSettings."), GUILayout.Height(22), GUILayout.Width(160)))
                {
                    int synced = MultipleAdsSdkConfigSynchronizer.SyncAllSdkSettings(mainConfig);
                    EditorUtility.DisplayDialog(
                        "External SDK Settings Synchronized",
                        synced > 0
                            ? $"Synchronized credentials to {synced} external SDK settings asset(s)."
                            : "No external SDK settings assets needed updates (or SDK packages are not yet installed).",
                        "OK");
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(SpaceXS);

            foreach (var cfg in cleanConfigs)
            {
                DrawSingleProviderAppIdCard(cfg);
            }
        }

        public static void DrawSingleProviderAppIdCard(BaseAdConfig cfg)
        {
            if (cfg == null) return;

            GetAppIdLabels(cfg.NetworkType, out string androidLabel, out string iosLabel, out bool singleKey);

            bool hasAndroid = !string.IsNullOrWhiteSpace(cfg.AndroidAppId);
            bool hasIos = !string.IsNullOrWhiteSpace(cfg.IosAppId);

            string statusText;
            Color statusColor;
            if (!cfg.Enabled)
            {
                statusText = "Disabled";
                statusColor = NeutralColor;
            }
            else if (singleKey)
            {
                statusText = hasAndroid ? "Configured" : "Missing Key";
                statusColor = hasAndroid ? SuccessColor : WarningColor;
            }
            else if (hasAndroid && hasIos)
            {
                statusText = "Android & iOS";
                statusColor = SuccessColor;
            }
            else if (hasAndroid || hasIos)
            {
                statusText = hasAndroid ? "Android Only" : "iOS Only";
                statusColor = InfoColor;
            }
            else
            {
                statusText = "Not Set";
                statusColor = WarningColor;
            }

            BeginCard();

            // Card Header
            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginChangeCheck();
            bool newEnabled = EditorGUILayout.Toggle(cfg.Enabled, GUILayout.Width(18f));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(cfg, $"Toggle {cfg.NetworkName} Enabled");
                cfg.Enabled = newEnabled;
                EditorUtility.SetDirty(cfg);
            }

            GUILayout.Label(cfg.NetworkName, CardTitleStyle);
            GUILayout.Space(6f);
            DrawPill(statusText, statusColor);

            GUILayout.FlexibleSpace();

            // Per-provider Sync button for SDKs with external settings assets
            if (cfg.NetworkType == AdNetworkType.GoogleAds || cfg.NetworkType == AdNetworkType.LevelPlay || cfg.NetworkType == AdNetworkType.AppLovin)
            {
                if (GUILayout.Button(new GUIContent("Sync SDK", $"Sync {cfg.NetworkName} credentials to its external SDK settings asset."), EditorStyles.miniButton, GUILayout.Width(68f), GUILayout.Height(19f)))
                {
                    SyncSingleProvider(cfg);
                }
            }

            if (GUILayout.Button(new GUIContent("Inspector", $"Select {cfg.NetworkName} ScriptableObject in Inspector."), EditorStyles.miniButton, GUILayout.Width(68f), GUILayout.Height(19f)))
            {
                EditorGUIUtility.PingObject(cfg);
                Selection.activeObject = cfg;
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(SpaceSM);

            using (new EditorGUI.DisabledScope(!cfg.Enabled))
            {
                EditorGUI.BeginChangeCheck();

                string cfgKey = GetConfigKey(cfg);
                string curAndroid = cfg.AndroidAppId ?? "";
                string curIos = cfg.IosAppId ?? "";

                ValidateAppId(cfg.NetworkType, curAndroid, out string aMsg, out MessageType aSev, out bool aSpace);
                string newAndroid = DrawIdInputRow(
                    $"AppId_Android_{cfgKey}",
                    singleKey ? "SDK" : "AND",
                    singleKey ? SdkKeyBadgeColor : AndroidBadgeColor,
                    androidLabel,
                    curAndroid,
                    GetAppIdPlaceholder(cfg.NetworkType, false),
                    aMsg,
                    aSev,
                    aSpace,
                    112f
                );

                string newIos = curIos;
                if (!singleKey)
                {
                    EditorGUILayout.Space(SpaceXS);
                    ValidateAppId(cfg.NetworkType, curIos, out string iMsg, out MessageType iSev, out bool iSpace);
                    newIos = DrawIdInputRow(
                        $"AppId_iOS_{cfgKey}",
                        "iOS",
                        IosBadgeColor,
                        iosLabel,
                        curIos,
                        GetAppIdPlaceholder(cfg.NetworkType, true),
                        iMsg,
                        iSev,
                        iSpace,
                        112f
                    );
                }
                else
                {
                    newIos = newAndroid;
                }

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(cfg, $"Edit {cfg.NetworkName} App ID");
                    SyncProviderAppIdFields(cfg, newAndroid, newIos);
                }
            }

            // Progressive Disclosure: Collapsible Editor Test Ad IDs reference
            EditorGUILayout.Space(SpaceXS);
            string id = GetConfigKey(cfg);
            bool testExpanded = expandedTestIdConfigs.Contains(id);

            EditorGUILayout.BeginHorizontal();
            bool newTestExpanded = EditorGUILayout.Foldout(testExpanded, "Editor Test Ad IDs (Reference Library)", true, EditorStyles.foldout);
            if (newTestExpanded != testExpanded)
            {
                if (newTestExpanded) expandedTestIdConfigs.Add(id);
                else expandedTestIdConfigs.Remove(id);
            }
            EditorGUILayout.EndHorizontal();

            if (newTestExpanded)
            {
                EditorGUILayout.Space(SpaceXS);
                DrawCompactTestAdIds(cfg);
            }

            EndCard(statusColor);
        }

        private static void DrawCompactTestAdIds(BaseAdConfig cfg)
        {
            cfg.EnsureDefaultTestAdIds(false);
            var list = cfg.TestAdIds;
            if (list == null) return;

            BeginCard(nested: true);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Used only in Unity Editor when #TEST_ADS is enabled.", SubtitleStyle);
            if (GUILayout.Button("Reset Defaults", EditorStyles.miniButton, GUILayout.Width(96f), GUILayout.Height(18f)))
            {
                if (EditorUtility.DisplayDialog("Reset Test IDs", $"Reset {cfg.NetworkName} test ad IDs to official defaults?", "Reset", "Cancel"))
                {
                    Undo.RecordObject(cfg, "Reset Test Ad IDs");
                    cfg.EnsureDefaultTestAdIds(true);
                    EditorUtility.SetDirty(cfg);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(SpaceXS);

            for (int i = 0; i < list.Count; i++)
            {
                var entry = list[i];
                if (entry == null) continue;

                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginChangeCheck();
                bool enabled = EditorGUILayout.Toggle(entry.Enabled, GUILayout.Width(16f));
                DrawFormatBadge(entry.AdType);

                using (new EditorGUI.DisabledScope(!enabled))
                {
                    string aId = EditorGUILayout.TextField(entry.AndroidTestAdId ?? "", GUILayout.ExpandWidth(true));
                    string iId = EditorGUILayout.TextField(entry.IosTestAdId ?? "", GUILayout.ExpandWidth(true));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(cfg, $"Edit {cfg.NetworkName} Test Ad ID");
                        entry.Enabled = enabled;
                        entry.AndroidTestAdId = aId;
                        entry.IosTestAdId = iId;
                        EditorUtility.SetDirty(cfg);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            EndCard();
        }

        public static void SyncSingleProvider(BaseAdConfig cfg)
        {
            if (cfg == null) return;
            bool synced = false;
            string assetName = "SDK Settings";

            if (cfg.NetworkType == AdNetworkType.GoogleAds)
            {
                assetName = "GoogleMobileAdsSettings";
                synced = MultipleAdsSdkConfigSynchronizer.SyncGoogleMobileAdsSettings(cfg.AndroidAppId, cfg.IosAppId);
            }
            else if (cfg.NetworkType == AdNetworkType.LevelPlay)
            {
                assetName = "LevelPlayMediationSettings";
                synced = MultipleAdsSdkConfigSynchronizer.SyncLevelPlayMediationSettings(cfg.AndroidAppId, cfg.IosAppId);
            }
            else if (cfg.NetworkType == AdNetworkType.AppLovin)
            {
                assetName = "AppLovinSettings";
                synced = MultipleAdsSdkConfigSynchronizer.SyncAppLovinSettings(cfg.AndroidAppId);
            }

            EditorUtility.DisplayDialog(
                synced ? "Sync Complete" : "Settings Not Found",
                synced
                    ? $"{cfg.NetworkName} credentials were synced to {assetName}."
                    : $"{assetName} asset was not found or already up to date.",
                "OK"
            );
        }
    }
}
