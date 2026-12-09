using System;
using System.Collections.Generic;
using UnityEngine;

namespace Herghys.MultipleAdsManager.Runtime
{
    [Serializable]
    public class MultipleAdsAppJson
    {
        public int schemaVersion = 1;
        public string network = nameof(AdNetworkType.GoogleAds);
        public string exportedAt = "";
        public MultipleAdsAppJsonInfo app = new MultipleAdsAppJsonInfo();
        public List<MultipleAdsAdUnitJson> adUnits = new List<MultipleAdsAdUnitJson>();

        public AdNetworkType GetNetworkType()
        {
            if (!string.IsNullOrWhiteSpace(network) &&
                Enum.TryParse(network.Trim(), true, out AdNetworkType parsed))
            {
                return parsed;
            }
            return AdNetworkType.GoogleAds;
        }

        public static MultipleAdsAppJson FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("JSON content is empty.", nameof(json));
            }

            MultipleAdsAppJson data = JsonUtility.FromJson<MultipleAdsAppJson>(json);
            if (data == null || data.app == null)
            {
                throw new FormatException("Invalid MultipleAds JSON format: missing 'app' object.");
            }

            if (data.adUnits == null)
            {
                data.adUnits = new List<MultipleAdsAdUnitJson>();
            }

            return data;
        }

        public string ToJson(bool prettyPrint = true)
        {
            return JsonUtility.ToJson(this, prettyPrint);
        }

        public static MultipleAdsAppJson FromConfig(MultipleAdsConfig config, AdNetworkType networkType = AdNetworkType.GoogleAds)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            BaseAdConfig provider = config.GetProviderConfig(networkType);

            var data = new MultipleAdsAppJson
            {
                schemaVersion = 1,
                network = networkType.ToString(),
                exportedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                app = new MultipleAdsAppJsonInfo
                {
                    appName = !string.IsNullOrWhiteSpace(config.GlobalAppName)
                        ? config.GlobalAppName
                        : (provider != null ? provider.AppName : ""),
                    packageName = !string.IsNullOrWhiteSpace(config.GlobalPackageName)
                        ? config.GlobalPackageName
                        : (provider != null ? provider.AppStoreDetails : ""),
                    storeUrl = "",
                    isLiveOnStore = false,
                    targetAdsForChildren = config.TargetAdsForChildren,
                    androidAppId = provider != null ? (provider.AndroidAppId ?? "") : "",
                    iosAppId = provider != null ? (provider.IosAppId ?? "") : ""
                },
                adUnits = new List<MultipleAdsAdUnitJson>()
            };

            if (config.AdEntries != null)
            {
                foreach (var entry in config.AdEntries)
                {
                    if (entry == null) continue;
                    var providerEntry = entry.GetProviderAdIdEntry(networkType);
                    bool isReward = entry.AdType == IAdsType.Rewarded || entry.AdType == IAdsType.RewardedInterstitial;

                    data.adUnits.Add(new MultipleAdsAdUnitJson
                    {
                        adName = entry.AdName ?? "",
                        adType = entry.AdType.ToString(),
                        adPlacement = string.IsNullOrWhiteSpace(entry.AdPlacement)
                            ? MultipleAdsConfig.GetDefaultPlacement(entry.AdType)
                            : entry.AdPlacement,
                        androidAdId = providerEntry != null ? (providerEntry.AndroidAdId ?? "") : "",
                        iosAdId = providerEntry != null ? (providerEntry.IosAdId ?? "") : "",
                        rewardItemName = isReward ? entry.RewardItemName : "",
                        rewardAmount = isReward ? entry.RewardAmount : 0
                    });
                }
            }

            return data;
        }

        public MultipleAdsJsonImportResult ApplyTo(MultipleAdsConfig config, bool replaceExistingEntries = false)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var result = new MultipleAdsJsonImportResult
            {
                NetworkType = GetNetworkType()
            };

            // 1. App Info & COPPA
            if (app != null)
            {
                if (!string.IsNullOrWhiteSpace(app.appName))
                {
                    config.GlobalAppName = app.appName.Trim();
                }

                if (!string.IsNullOrWhiteSpace(app.packageName))
                {
                    config.GlobalPackageName = app.packageName.Trim();
                }

                config.TargetAdsForChildren = app.targetAdsForChildren;

                // Update matching provider config App IDs
                BaseAdConfig provider = config.GetProviderConfig(result.NetworkType);
                if (provider != null)
                {
                    if (!string.IsNullOrWhiteSpace(app.appName))
                    {
                        provider.AppName = app.appName.Trim();
                    }
                    if (!string.IsNullOrWhiteSpace(app.packageName))
                    {
                        provider.AppStoreDetails = app.packageName.Trim();
                    }
                    if (!string.IsNullOrWhiteSpace(app.androidAppId))
                    {
                        provider.AndroidAppId = app.androidAppId.Trim();
                        result.UpdatedProviderAppIds = true;
                    }
                    if (!string.IsNullOrWhiteSpace(app.iosAppId))
                    {
                        provider.IosAppId = app.iosAppId.Trim();
                        result.UpdatedProviderAppIds = true;
                    }
                    result.UpdatedProviderConfig = provider;
                }
            }

            // 2. Ad Units & Placements
            if (replaceExistingEntries)
            {
                config.AdEntries.Clear();
            }

            if (adUnits != null)
            {
                foreach (var unit in adUnits)
                {
                    if (unit == null) continue;

                    IAdsType adType = ParseAdType(unit.adType);
                    string adPlacement = !string.IsNullOrWhiteSpace(unit.adPlacement)
                        ? unit.adPlacement.Trim()
                        : MultipleAdsConfig.GetDefaultPlacement(adType);
                    string adName = !string.IsNullOrWhiteSpace(unit.adName)
                        ? unit.adName.Trim()
                        : adPlacement;

                    // Ensure placement exists in catalog
                    if (!config.AdPlacementsCatalog.Exists(p => string.Equals(p, adPlacement, StringComparison.OrdinalIgnoreCase)))
                    {
                        config.AdPlacementsCatalog.Add(adPlacement);
                        result.AddedPlacements++;
                    }

                    bool isReward = adType == IAdsType.Rewarded || adType == IAdsType.RewardedInterstitial;
                    string rewardName = isReward
                        ? (!string.IsNullOrWhiteSpace(unit.rewardItemName) ? unit.rewardItemName.Trim() : "Reward")
                        : "Reward";
                    int rewardAmount = isReward && unit.rewardAmount > 0 ? unit.rewardAmount : 1;

                    AdsTypeEntry target = replaceExistingEntries
                        ? null
                        : config.AdEntries.Find(e =>
                            e != null &&
                            e.AdType == adType &&
                            (string.Equals(e.AdPlacement, adPlacement, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(e.AdName, adName, StringComparison.OrdinalIgnoreCase)));

                    if (target == null)
                    {
                        target = new AdsTypeEntry(adName, adType, adPlacement, rewardName, rewardAmount);
                        config.AdEntries.Add(target);
                        result.AddedUnits++;
                    }
                    else
                    {
                        target.AdName = adName;
                        target.AdPlacement = adPlacement;
                        if (isReward)
                        {
                            if (!string.IsNullOrWhiteSpace(unit.rewardItemName))
                                target.RewardItemName = rewardName;
                            if (unit.rewardAmount > 0)
                                target.RewardAmount = rewardAmount;
                        }
                        result.UpdatedUnits++;
                    }

                    // Merge platform ad IDs for the target network (preserve existing ID if incoming platform ID is empty)
                    var existingProviderEntry = target.GetProviderAdIdEntry(result.NetworkType);
                    string incomingAndroid = unit.androidAdId != null ? unit.androidAdId.Trim() : "";
                    string incomingIos = unit.iosAdId != null ? unit.iosAdId.Trim() : "";

                    string finalAndroid = !string.IsNullOrEmpty(incomingAndroid)
                        ? incomingAndroid
                        : (existingProviderEntry != null ? existingProviderEntry.AndroidAdId : "");
                    string finalIos = !string.IsNullOrEmpty(incomingIos)
                        ? incomingIos
                        : (existingProviderEntry != null ? existingProviderEntry.IosAdId : "");

                    if (!string.IsNullOrEmpty(finalAndroid) || !string.IsNullOrEmpty(finalIos) || existingProviderEntry != null)
                    {
                        target.SetAdIdForProvider(result.NetworkType, finalAndroid, finalIos);
                    }
                }
            }

            return result;
        }

        private static IAdsType ParseAdType(string rawType)
        {
            if (string.IsNullOrWhiteSpace(rawType)) return IAdsType.Banner;
            string cleaned = rawType.Trim().Replace(" ", "").Replace("_", "").Replace("-", "");
            if (Enum.TryParse(cleaned, true, out IAdsType parsed))
            {
                return parsed;
            }
            return IAdsType.Banner;
        }
    }

    [Serializable]
    public class MultipleAdsAppJsonInfo
    {
        public string appName = "";
        public string packageName = "";
        public string storeUrl = "";
        public bool isLiveOnStore = false;
        public bool targetAdsForChildren = false;
        public string androidAppId = "";
        public string iosAppId = "";
    }

    [Serializable]
    public class MultipleAdsAdUnitJson
    {
        public string adName = "";
        public string adType = "Banner";
        public string adPlacement = "";
        public string androidAdId = "";
        public string iosAdId = "";
        public string rewardItemName = "";
        public int rewardAmount = 0;
    }

    public struct MultipleAdsJsonImportResult
    {
        public AdNetworkType NetworkType;
        public int AddedUnits;
        public int UpdatedUnits;
        public int AddedPlacements;
        public bool UpdatedProviderAppIds;
        public BaseAdConfig UpdatedProviderConfig;

        public override string ToString()
        {
            return $"[{NetworkType}] +{AddedUnits} added, {UpdatedUnits} updated, +{AddedPlacements} placement(s), App IDs updated: {UpdatedProviderAppIds}";
        }
    }
}
