using System;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using Game.UI;
using Unity.Entities;
using UnityEngine.Device;

namespace DistrictGroups
{
    [FileLocation(nameof(DistrictGroups))]
    [SettingsUITabOrder(kTabGeneral, kTabDeveloper)]
    [SettingsUIGroupOrder(kSectionDefault, kSectionDebug, kSectionVersion)]
    [SettingsUIShowGroupName(kSectionDebug)]
    public class Setting : ModSetting
    {
        // Whether group names draw over or under the game's own district names where the two overlap.
        public enum GroupLabelOrder
        {
            AboveDistrictNames = 0,
            BelowDistrictNames = 1,
        }

        public const string kTabGeneral = "General";
        public const string kTabDeveloper = "Developer";

        public const string kSectionDefault = "Default";
        public const string kSectionDebug = "Debug";
        public const string kSectionVersion = "Version";

        private const string kIssueUrl = "https://github.com/Mordil/cs2-district-groups/issues/new";

        public const int kDefaultOverlayBorderWidth = 15;
        public const int kMinOverlayBorderWidth = 5;
        public const int kMaxOverlayBorderWidth = 50;
        public const int kDefaultOverlayBorderTransparency = 0;
        public const int kDefaultOverlayDesaturationPercent = 80;
        public const int kDefaultOverlayFillSaturationPercent = 60;
        public const bool kDefaultOverlayEnableGroupLabels = true;
        public const GroupLabelOrder kDefaultOverlayGroupLabelOrder = GroupLabelOrder.AboveDistrictNames;
        public const int kDefaultOverlayGroupLabelScalePercent = 200;
        public const int kMinOverlayGroupLabelScalePercent = 100;
        public const int kMaxOverlayGroupLabelScalePercent = 400;
        public const bool kDefaultAlwaysUnlockMod = false;
        public const int kDefaultRefreshRateSeconds = 10;
        public const bool kDefaultAllowPoliciesForAllGroupTypes = false;
#if DEBUG
        public const bool kDefaultEnableDebugLogging = true;
#else
        public const bool kDefaultEnableDebugLogging = false;
#endif

        private bool m_EnableDebugLogging;

        // There's nothing in memory to dump while sitting on the main menu.
        public bool IsNotInGame() => GameManager.instance.gameMode != GameMode.Game;

        public Setting(IMod mod) : base(mod)
        {
            SetDefaults();
        }

        public override void SetDefaults()
        {
            OverlayBorderWidth = kDefaultOverlayBorderWidth;
            OverlayBorderTransparency = kDefaultOverlayBorderTransparency;
            OverlayDesaturationPercent = kDefaultOverlayDesaturationPercent;
            OverlayFillSaturationPercent = kDefaultOverlayFillSaturationPercent;
            OverlayEnableGroupLabels = kDefaultOverlayEnableGroupLabels;
            OverlayGroupLabelOrder = kDefaultOverlayGroupLabelOrder;
            OverlayGroupLabelScalePercent = kDefaultOverlayGroupLabelScalePercent;
            AlwaysUnlockMod = kDefaultAlwaysUnlockMod;
            RefreshRateSeconds = kDefaultRefreshRateSeconds;
            AllowPoliciesForAllGroupTypes = kDefaultAllowPoliciesForAllGroupTypes;
            EnableDebugLogging = kDefaultEnableDebugLogging;
        }

        /*
            The overlay's look is tuned from the mod's own panel, where the overlay is on screen to preview
            each change, so these are kept out of the options menu while still saving like any other setting.
        */

        // Whether each group's name is drawn as text above its overlay.
        [SettingsUIHidden]
        public bool OverlayEnableGroupLabels { get; set; }

        // Whether group names draw over or under district names.
        [SettingsUIHidden]
        public GroupLabelOrder OverlayGroupLabelOrder { get; set; }

        // How much larger group names draw when zoomed out, and how much further out they stay visible, as a percentage of district names.
        [SettingsUIHidden]
        public int OverlayGroupLabelScalePercent { get; set; }

        // How much the rest of the scene is desaturated while the group overlay is visible, from 0 to 100.
        [SettingsUIHidden]
        public int OverlayDesaturationPercent { get; set; }

        // Transparency of the group boundary overlay lines drawn by the overlay system; 0 is fully opaque, 100 fully transparent.
        [SettingsUIHidden]
        public int OverlayBorderTransparency { get; set; }

        // Width (in world units) of the group boundary overlay lines drawn by the overlay system.
        [SettingsUIHidden]
        public int OverlayBorderWidth { get; set; }

        // How saturated the group fill color is. The setting spans the full 0-100% range, but the value actually between 35-100%, scaled.
        [SettingsUIHidden]
        public int OverlayFillSaturationPercent { get; set; }

        // Shows the mod icon in every city; when off, it waits for the city to unlock districts.
        [SettingsUISection(kTabGeneral, kSectionDefault)]
        public bool AlwaysUnlockMod { get; set; }

        // How often the mod recomputes aggregate district information
        [SettingsUISlider(min = 1, max = 30, step = 1, unit = Unit.kInteger)]
        [SettingsUISection(kTabGeneral, kSectionDefault)]
        public int RefreshRateSeconds { get; set; }

        // Lets any group type set district policies; when off, only Civic and Parks groups can.
        [SettingsUISection(kTabGeneral, kSectionDefault)]
        public bool AllowPoliciesForAllGroupTypes { get; set; }

        // Resets every mod setting back to its shipped default.
        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kTabGeneral, kSectionDefault)]
        public bool ResetSettings
        {
            set
            {
                Mod.log.Info("ResetSettings button clicked");

                SetDefaults();
                ApplyAndSave();
            }
        }

        // Gates the log's own minimum severity, so disabling this stops Debug-level entries at the source instead of just hiding them from a report.
        [SettingsUISection(kTabGeneral, kSectionDebug)]
        public bool EnableDebugLogging
        {
            get => m_EnableDebugLogging;
            set
            {
                m_EnableDebugLogging = value;
                Mod.log.effectivenessLevel = value ? Level.Debug : Level.Info;
            }
        }

        // Writes group/building/district counts and a full per-group breakdown to the log file, for troubleshooting reports.
        [SettingsUIButton]
        [SettingsUISection(kTabGeneral, kSectionDebug)]
        [SettingsUIHideByCondition(typeof(Setting), nameof(IsNotInGame))]
        public bool DumpDebugData
        {
            set => TryDumpDebugData();
        }

        // Captures a dump alongside the report so it's already in the log by the time the player pastes it into the issue.
        private void TryDumpDebugData()
        {
            Mod.log.Info($"Attempting to dump debug data; in_game:{!IsNotInGame()}");

            World.DefaultGameObjectInjectionWorld?
                .GetExistingSystemManaged<DistrictGroupSystem>()?
                .DumpDebugData();
        }

        // Opens the mod's GitHub issue tracker in the player's default browser.
        [SettingsUIButton]
        [SettingsUISection(kTabGeneral, kSectionDebug)]
        public bool FileBug
        {
            set
            {
                Mod.log.Debug("FileBug Settings button clicked");

                TryDumpDebugData();

                try
                {
                    Application.OpenURL(kIssueUrl);
                    Mod.log.Debug("Issue tracker opened successfully");
                }
                catch (Exception e)
                {
                    Mod.log.Error($"Could not open issue tracker URL; url:{kIssueUrl} error:{e.Message}");
                }
            }
        }

        // Read-only, so players can confirm which build they're on when reporting issues.
        [SettingsUISection(kTabGeneral, kSectionVersion)]
        public string ModVersion => Mod.Version;

        // Read-only, so players can tell a shipped Release build apart from a Debug one.
        [SettingsUISection(kTabGeneral, kSectionVersion)]
        public string ReleaseChannel =>
#if DEBUG
            "Debug";
#else
            "Release";
#endif

        // Wipes every group, building assignment, and overlay asset the mod has added to the current save.
        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kTabGeneral, kSectionVersion)]
        [SettingsUIHideByCondition(typeof(Setting), nameof(IsNotInGame))]
        public bool RemoveModData
        {
            set => TryRemoveModData();
        }

        private void TryRemoveModData()
        {
            Mod.log.Info("RemoveModData button clicked");

            World world = World.DefaultGameObjectInjectionWorld;
            world?.GetExistingSystemManaged<DistrictGroupSystem>()?.RemoveAllData();
            world?.GetExistingSystemManaged<DistrictGroupOverlaySystem>()?.RemoveAllData();
            world?.GetExistingSystemManaged<DistrictGroupServiceBuildingSystem>()?.RemoveAllData();

            Mod.log.Info("Finished removing all mod data");
        }

        #region DEVELOPER
#if DEBUG
#else
/*
    because settings are reflection based, properties need to be stripped in release or each annotation wrapped in #if DEBUG,
    but because code still references these properties, we need to provide constants
*/
#endif
        #endregion
    }
}
