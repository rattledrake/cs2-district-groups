using System;
using Colossal.UI.Binding;
using UnityEngine;

namespace DistrictGroups
{
    public partial class DistrictGroupsUISystem
    {
        /*
            A slider drag writes a new value every frame, so each write applies straight away for a live
            preview, but the save to disk waits until the value has stopped changing for a moment.
        */
        private const float kSettingsSaveDelaySeconds = 1f;

        // When the pending settings save is due, or infinity when there is nothing to save.
        private float m_SettingsSaveDueTime = float.PositiveInfinity;

        private void SetupSettingsBindings()
        {
            BindSetting("overlayEnableGroupLabels", "setOverlayEnableGroupLabels",
                Setting.kDefaultOverlayEnableGroupLabels,
                setting => setting.OverlayEnableGroupLabels,
                (setting, value) => setting.OverlayEnableGroupLabels = value);

            BindSetting("overlayGroupLabelOrder", "setOverlayGroupLabelOrder",
                (int)Setting.kDefaultOverlayGroupLabelOrder,
                setting => (int)setting.OverlayGroupLabelOrder,
                (setting, value) => setting.OverlayGroupLabelOrder = Enum.IsDefined(typeof(Setting.GroupLabelOrder), value)
                    ? (Setting.GroupLabelOrder)value
                    : Setting.kDefaultOverlayGroupLabelOrder);

            BindSetting("overlayGroupLabelScalePercent", "setOverlayGroupLabelScalePercent",
                Setting.kDefaultOverlayGroupLabelScalePercent,
                setting => setting.OverlayGroupLabelScalePercent,
                (setting, value) => setting.OverlayGroupLabelScalePercent = Mathf.Clamp(
                    value,
                    Setting.kMinOverlayGroupLabelScalePercent,
                    Setting.kMaxOverlayGroupLabelScalePercent));

            BindSetting("overlayFillSaturationPercent", "setOverlayFillSaturationPercent",
                Setting.kDefaultOverlayFillSaturationPercent,
                setting => setting.OverlayFillSaturationPercent,
                (setting, value) => setting.OverlayFillSaturationPercent = Mathf.Clamp(value, 0, 100));

            BindSetting("overlayBorderWidth", "setOverlayBorderWidth",
                Setting.kDefaultOverlayBorderWidth,
                setting => setting.OverlayBorderWidth,
                (setting, value) => setting.OverlayBorderWidth = Mathf.Clamp(
                    value,
                    Setting.kMinOverlayBorderWidth,
                    Setting.kMaxOverlayBorderWidth));

            BindSetting("overlayBorderTransparency", "setOverlayBorderTransparency",
                Setting.kDefaultOverlayBorderTransparency,
                setting => setting.OverlayBorderTransparency,
                (setting, value) => setting.OverlayBorderTransparency = Mathf.Clamp(value, 0, 100));

            BindSetting("overlayDesaturationPercent", "setOverlayDesaturationPercent",
                Setting.kDefaultOverlayDesaturationPercent,
                setting => setting.OverlayDesaturationPercent,
                (setting, value) => setting.OverlayDesaturationPercent = Mathf.Clamp(value, 0, 100));
        }

        // Exposes one setting to the UI as a value binding, plus a trigger that writes it and schedules a save.
        private void BindSetting<T>(
            string bindingName,
            string triggerName,
            T fallback,
            Func<Setting, T> get,
            Action<Setting, T> set)
        {
            AddUpdateBinding(new GetterValueBinding<T>(kBindingGroup, bindingName,
                () => Mod.Settings != null ? get(Mod.Settings) : fallback));

            AddBinding(new TriggerBinding<T>(kBindingGroup, triggerName, value =>
            {
                Setting setting = Mod.Settings;
                if (setting == null)
                {
                    Mod.log.Warn($"Setting changed before settings loaded, ignoring; setting:{bindingName}");
                    return;
                }

                set(setting, value);
                m_SettingsSaveDueTime = UnityEngine.Time.realtimeSinceStartup + kSettingsSaveDelaySeconds;
            }));
        }

        // Saves once the settings have settled, or right away when forced.
        private void SaveSettingsIfDue(bool force = false)
        {
            if (float.IsPositiveInfinity(m_SettingsSaveDueTime))
            {
                return;
            }

            if (!force && UnityEngine.Time.realtimeSinceStartup < m_SettingsSaveDueTime)
            {
                return;
            }

            m_SettingsSaveDueTime = float.PositiveInfinity;
            Mod.log.Debug($"Saving settings changed from the panel; forced:{force}");
            Mod.Settings?.ApplyAndSave();
        }
    }
}
