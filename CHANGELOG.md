# Changelog

All notable changes to this package will be documented in this file.

## [1.0.7] - 2026-12-05
### Added
- **AdMob Batch Creator Userscript (`Tools/admob-batch-creator.user.js`)**: Added a Tampermonkey/Violentmonkey browser userscript for `https://apps.admob.com/*` with a floating collapsible Shadow-DOM drawer UI for setting up Android/iOS apps (live store search or non-live apps + COPPA `targetAdsForChildren`), batch-creating multiple ad units (`Banner`, `Interstitial`, `Rewarded`, `RewardedInterstitial`, `AppOpen`) with Reward Name & Count support, auto-capturing generated App IDs and Ad Unit IDs into persistent local storage, scraping existing AdMob pages, and exporting per-App JSON files.
- **Per-App JSON Configuration Support (`MultipleAdsAppJson`)**: Added a `JsonUtility`-compatible per-App JSON schema (`Runtime/Config/MultipleAdsAppJson.cs`) with `FromJson`, `ToJson`, `FromConfig`, and `ApplyTo` helpers, plus optional `AppJsonConfig` (`TextAsset`) and `ApplyJsonOnInitialize` runtime clone loading on `MultipleAdsConfig` and `MultipleAdsManager`.
- **Editor JSON Import / Export Sub-Tab**: Added a **JSON Import / Export** sub-tab inside `MultipleAdsPlacementsWindow` supporting `.json` file import, clipboard paste import, Merge vs. Replace modes, optional automatic `PlayerSettings` & external SDK synchronization, per-network JSON export, and a 1-click **Reveal `.user.js`** shortcut.

### Fixed
- **Android Build Compatibility for Disabled Ad Providers**: Fixed an issue in `MultipleAdsAndroidOptimizer` where disabling an ad provider (`GoogleAds`, `LevelPlay`, `AppLovin`, `UnityAds`, or `Vungle`) without uninstalling its Unity SDK package would strip its core native Gradle AAR dependencies from `mainTemplate.gradle` (and `IronSourceSDKDependencies.xml` for LevelPlay), causing Java/Kotlin bridge compilation errors (`package ... does not exist`) during Android builds. Core native SDK dependencies are now preserved whenever the Unity SDK package is still installed, while unused mediation adapters (`admob-adapter`, `applovin-adapter`, `unityads-adapter`) continue to be stripped safely.

## [1.0.6] - 2026-12-04
### Fixed
- **Module Disable Button**: Fixed an issue in `MultipleAdsPackageManager.SyncSdkInstalledDefines()` where disabling an ad module whose SDK is installed would immediately re-enable its scripting define symbol on rescan. `SyncSdkInstalledDefines()` now only manages `<SDK>_SDK_INSTALLED` defines independently of module enable/disable state.

## [1.0.5] - 2026-11-28
### Added
- **Shared Editor UI Design System (`MultipleAdsUIStyles`)**: Introduced dark/light-skin-aware card layouts, format badges, status pills, native Unity Android/iOS/SDK Key platform icons, and reusable inline ID input rows with Paste (auto-trimmed), Copy, and Clear controls.
- **Real-Time ID Validation**: Added inline validation for App IDs and Ad Unit IDs to catch leading/trailing whitespace (with a 1-click **Trim** action) and swapped Google AdMob App ID (`~`) vs. Ad Unit ID (`/`) formats.
- **Unified "Ads Units & Placements" Window**: Split into three dedicated sub-tabs — **Ad Unit IDs**, **App IDs**, and **Placement Catalog** — featuring search, format filtering, platform focus switching (`All` | `Android` | `iOS`), Expand/Collapse All, an inline Quick-Add Ad Unit form, and inline provider App ID / SDK Key editing with per-provider and bulk SDK asset synchronization.

### Changed
- **Reordered Navigation & Menus**: Placed **Modules** before **Ads Units & Placements** across the editor navigation bar and `Tools > MultipleAds` menu (`Global App` → `Modules` → `Ads Units & Placements` → `Mediation` → `Optimization`).
- **Hidden "Full Setup Window"**: Hid the legacy Full Setup window from `Window`, `Tools > MultipleAds`, the navigation toolbar, and Inspector buttons while keeping `MultipleAdsSetupWindow` intact for internal/legacy compatibility.
- **Streamlined Window Header & Inspectors**: Grouped secondary header maintenance tools into a compact `Tools ▾` dropdown next to `Scan`, integrated inline App ID editing into **Active Mediation**, and upgraded `BaseAdConfig`, `MultipleAdsConfig`, and `MultipleAdsManager` custom inspectors.

### Fixed
- Fixed `Object.GetInstanceID()` obsolete compilation errors (`CS0619`) on Unity 6+ by using asset-path string keys instead.
- Fixed overlapping IMGUI labels/pills in horizontal rows and fixed the `Name` textbox and `[Custom...]` placement field inside the New Ad Unit form.

## [1.0.4] - 2026-11-08
### Added
- **Ad Open Callback Overloads**: Added dedicated `onOpened` action callback overloads across `IAdProvider`, `MultipleAdsManager`, and all provider implementations/templates (`GoogleAds`, `LevelPlay`, `UnityAds`, `AppLovin`, `Vungle`, `MockAds`):
  - `ShowInterstitial(Action onOpened, Action onClosed)`
  - `ShowInterstitial(string adUnitId, string placement, Action onOpened, Action onClosed)`
  - `ShowRewarded(Action onRewardEarned, Action onOpened, Action onClosed)`
  - `ShowRewarded(string adUnitId, string placement, Action onRewardEarned, Action onOpened, Action onClosed)`
  - `ShowRewarded(string adUnitId, string placement, Action<AdReward> onRewardEarned, Action onOpened, Action onClosed)`
- **Module Script Auto-Patching on Update**: Added automatic detection and patching of installed module provider scripts in `Assets/MultipleAds/Modules/` whenever the package updates, interface changes, or on domain reload. Outdated scripts are automatically updated to match the latest template signatures (with `.bak` backups created if modified), eliminating CS0535 compilation errors.
- **Package Update Checker ("Check for Updates")**: Introduced `MultipleAdsUpdateManager` with `Tools > MultipleAds > Check for Updates`, automatic update checks on opening any MultipleAds setup window, and a prominent in-window notification banner with "Update Package", "Changelog", and "Dismiss" controls.
- **Manual Module Regeneration & Repair**: Added `Tools > MultipleAds > Regenerate Module` menu item (with `Regenerate Module Script` alias) and `[Regenerate Module]` buttons across `MultipleAdsSetupWindow` (header and modules section), `MultipleAdsModulesWindow`, and `MultipleAdsEditorWindowBase` for on-demand module template script regeneration and synchronization.
- **Manifest & UPM Package Update Postprocessor**: Added `MultipleAdsPackagePostprocessor` and PackageManager event listening to automatically regenerate and synchronize installed module scripts from package `.txt` templates whenever `Packages/manifest.json`, `packages-lock.json`, or package files are updated or imported.
- **Dynamic Template Path Resolution for UPM/Git Caching**: Enhanced `MultipleAdsPaths` and `MultipleAdsModuleManager` with `PackageInfo.FindForAssembly` and `GetResolvedPackagePath()` to guarantee templates are located whether installed as an embedded package or cached in `Library/PackageCache/` via Git URL.
- **Overload Disambiguation**: Replaced optional parameter overloads with explicit, unambiguous method signatures for `ShowInterstitial` and `ShowRewarded` in `MultipleAdsManager`, eliminating compiler ambiguity `CS0121`.
- **Backwards Compatibility**: Preserved all original single-callback and parameterless overloads (`ShowInterstitial(Action onClosed = null)`, `ShowInterstitial(string adUnitId, string placement, Action onClosed = null)`, `ShowRewarded(Action onRewardEarned, Action onClosed = null)`, etc.) so existing code without `onOpened` remains fully supported without breaking changes.
- **`TEST_ADS` Scripting Define**: Enforced editor-only test ad IDs gated behind `#if UNITY_EDITOR && TEST_ADS`, ensuring test IDs are strictly prohibited in build artifacts.

### Fixed
- **LoadCheck Infinite Loop**: Fixed an issue where `LoadCheck` would run indefinitely and repeatedly log `[MultipleAds] LoadCheck: Missing AdsConfig for Google Mobile Ads (AdMob). Auto-creating...` when script compilation errors were present. Added `EditorUtility.scriptCompilationFailed` validation, disk existence checks before asset recreation, and rescan throttling.
- Fixed compilation error `CS0535` across all ad providers and module templates by properly implementing both legacy and `onOpened` overloads for `IAdProvider`.

## [1.0.2] - 2026-11-04
### Added
- **Unity Ads Module Support**: Added `UnityAds` (`com.unity.ads`) module definition, `UnityAdsConfig` and `UnityAdsProvider` templates (`UNITY_ADS` & `UNITY_ADS_SDK_INSTALLED`), default format test ad IDs (`Banner_Android`/`Banner_iOS`, `Interstitial_Android`/`Interstitial_iOS`, `Rewarded_Android`/`Rewarded_iOS`), and ProGuard rules (`proguard-unityads.txt`).
- **Android Optimization for Unity Ads**: Added `EnableProguardUnityAds` toggle and `UNITY_ADS` adapter/standalone SDK status in `MultipleAdsOptimizationWindow` and `MultipleAdsAndroidOptimizer`.
### Fixed
- Enforce Event Systems for mock disabled.

## [1.0.1] - 2026-11-02
### Added
- **Auto-Scan & Auto-Create Configs**: Automatically scan and create `MultipleAdsManager Config` and provider-specific `AdsConfig` assets upon installing or adding an ad provider.
- **Startup `LoadCheck` Verification**: Added one-time configuration validation on application load or editor window initialization to auto-generate missing configs without persistent background asset postprocessing overhead.
- **"Add Config" Quick Action**: Added explicit "Add Config" action button whenever an enabled ad provider is missing its configuration asset.

### Changed
- **Decoupled MockAds Config from Package**: Moved `MockAdsConfig.asset` out of package resources into the project's `Assets/MultipleAds/AdsConfig/`, keeping the package free of project assets while maintaining automatic presence checks and creation when missing.
- **Right-Aligned Module Action UI**: Redesigned right-hand action column across `MultipleAdsModulesWindow` and `MultipleAdsSetupWindow` with unified right alignment (`GUILayout.FlexibleSpace`, `RightBoldLabel`), standardized button widths (94px), concise "Install SDK" action buttons (192px) with package details in tooltips to prevent text cropping.
- **LevelPlay 9.5.1 Integration**: Updated LevelPlay template and integration to use modern `Unity.Services.LevelPlay` namespace, `LevelPlayBannerPosition.Center`, and current event callback signatures.

### Fixed
- Fixed compilation error `CS0246` from legacy ironSource mediation namespace in LevelPlay provider.
- Fixed text squishing, clipping, and irregular button offsets in module card rows.

## [1.0.0] - 2026-11-02
- Initial package release of MultipleAdsManager.
- Multi-network mediation support for Google Mobile Ads, LevelPlay, AppLovin, Vungle, and MockAds.
- Unified Runtime, Editor tools, and Samples.
- Bundled default ProGuard and AndroidManifest text templates directly inside the package (`Editor/Templates/`).
- Granular permission stripping toggles in Optimization section for `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION`, `READ_PHONE_STATE`, `WRITE_EXTERNAL_STORAGE`, and `AD_ID`.
- Modular toggle controls for Core and per-provider ProGuard / R8 rules with active module detection.
