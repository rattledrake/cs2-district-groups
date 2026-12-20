using Colossal;
using System.Collections.Generic;

namespace DistrictGroups
{
    public class LocaleRU : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocaleRU(Setting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            /*
                Key strings for the custom mod UI must match locale.ts's id() exactly
            */

            return new Dictionary<string, string>
            {
                { m_Setting.GetSettingsLocaleID(), "Группы районов" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabGeneral), "Основные" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabOverlay), "Слой" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabDeveloper), "Разработчик" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDefault), "Общие" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDebug), "Устранение неполадок" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderWidth)), "Толщина границы" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderWidth)), "Толщина линий границ районов, отображаемых на слое." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderTransparency)), "Прозрачность границы" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderTransparency)), "Прозрачность линий границ районов, отображаемых на слое.\n\n0% — полностью непрозрачно, 100% — полностью прозрачно." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Обесцвечивание сцены" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Насколько обесцвечивается остальная часть сцены, когда отображается слой группы.\n\n0% — сцена остаётся без изменений, 100% — полностью чёрно-белая." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Насыщенность заливки" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Насколько насыщена заливка областей слоя группы.\n\n100% — исходный цвет группы, при меньших значениях цвет становится более серым." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Использовать прозрачность заливки" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Включает прозрачность для областей заливки слоя группы.\n\nЕсли отключено, слой будет отображаться сплошным, полностью непрозрачным цветом, скрывающим все остальные визуальные элементы." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Показывать подписи групп" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Если включено, названия групп будут отображаться вместе со слоем на карте.\n\nЭто может повлиять на производительность." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableDebugLogging)), "Включить отладочное логирование" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableDebugLogging)), "Записывает подробные отладочные записи в файл журнала мода.\n\nЭто может повлиять на производительность." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.DumpDebugData)), "Записать отладочные данные мода" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.DumpDebugData)), "Записывает всё состояние мода (группы, здания служб и т.д.) в файл журнала мода.\n\nПриложите файл журнала при подаче отчёта об ошибке." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.FileBug)), "Сообщить об ошибке" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.FileBug)), "Записывает отладочные данные, затем открывает трекер задач мода на GitHub в вашем браузере." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlwaysUnlockMod)), "Всегда разблокирован" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlwaysUnlockMod)), "Всегда ли этот мод разблокирован?\n\nЕсли отключено, мод разблокируется по ходу игры, когда станет доступен инструмент «Создание района»." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RefreshRateSeconds)), "Частота обновления" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RefreshRateSeconds)), "Количество секунд ожидания между обновлениями интерфейса для агрегированной информации о районах.\n\nЧастое обновление может негативно повлиять на производительность." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Установка постановлений из всех групп" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Позволяет всем группам районов устанавливать районные постановления." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ResetSettings)), "Сбросить настройки" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ResetSettings)), "Сбрасывает все настройки мода к значениям по умолчанию." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.ResetSettings)), "Все настройки мода будут возвращены к значениям по умолчанию.\r\nВы хотите продолжить?" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ModVersion)), "Версия" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ModVersion)), "Установленная версия мода.\n\nУкажите её при подаче отчёта об ошибке." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ReleaseChannel)), "Канал выпуска" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ReleaseChannel)), "" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RemoveModData)), "Удалить данные мода" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RemoveModData)), "Удаляет все группы районов, привязки зданий служб и ресурсы слоя, добавленные модом в текущее сохранение." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.RemoveModData)), "Все группы районов, привязки зданий служб и данные слоя будут безвозвратно удалены из этого сохранения.\r\nЭто действие невозможно отменить.\r\nВы хотите продолжить?" },

                { LocalizationKey.PanelTitle, "Группы районов" },
                { LocalizationKey.GroupsTabLabel, "Группы" },
                { LocalizationKey.AssignmentsTabLabel, "Здания служб" },
                { LocalizationKey.SelectTypeForAssignments, "Выберите тип службы, чтобы увидеть её здания служб." },
                { LocalizationKey.NoServiceBuildingsMatchFilter, "Нет зданий служб, соответствующих этому фильтру." },
                { LocalizationKey.HideAssignedBuildingsLabel, "Скрыть назначенные здания" },
                { LocalizationKey.HideAssignedBuildingsTooltip, "Скрывает здания служб, которым уже назначена **группа районов**." },
                { LocalizationKey.NewGroupButton, "Новая группа" },
                { LocalizationKey.NewGroupButtonTooltip, "Добавляет новую группу без районов-участников." },
                { LocalizationKey.NewGroupDefaultName, "Новая группа {NUMBER}" },
                { LocalizationKey.FilterTooltipLine1, "Фильтровать список групп по их **типу**." },
                { LocalizationKey.FilterTooltipAssignmentsLine1, "Фильтровать список зданий служб по их **типу**." },
                { LocalizationKey.AllGroupsLabel, "Все группы" },
                { LocalizationKey.NoGroupsYet, "Групп пока нет. Создайте новую с помощью кнопки НОВАЯ ГРУППА." },
                { LocalizationKey.NoGroupsMatchFilter, "Нет групп, соответствующих этому фильтру." },
                { LocalizationKey.DisplayDistrictAreasLabel, "Показать все районы" },
                { LocalizationKey.ShowGroupOverlayLabel, "Показать слой группы" },
                { LocalizationKey.ShowServiceBuildingsLabel, "Показать здания служб" },

                { LocalizationKey.DeleteGroupTooltipLine1, "Полностью удалить группу." },
                { LocalizationKey.DeleteGroupTooltipLine2, "Назначенные здания потеряют свои **районы обслуживания**." },
                { LocalizationKey.TypePickerTooltipLine1, "Изменить **тип** группы." },
                { LocalizationKey.TypePickerTooltipLine2, "Группы типа **Гражданский** можно назначить любому зданию службы." },
                { LocalizationKey.TypePickerTooltipLine3, "Все остальные типы доступны только для соответствующих зданий служб." },
                { LocalizationKey.TypePickerTooltipLine4, "Только группы типа **{TYPE}** могут содержать **парковые районы**, и никакие другие районы в них добавить нельзя. При переходе на этот тип или с него все районы удаляются из группы." },
                { LocalizationKey.DeleteGroupConfirmMessage, "«{NAME}» назначена {COUNT} зданиям служб.\nНазначенные здания служб будут снова обслуживать весь город." },
                { LocalizationKey.DeleteGroupDialogTitle, "Удалить группу районов?" },
                { LocalizationKey.RemoveMemberTooltip, "Удалить район из группы." },
                { LocalizationKey.RemoveBuildingTooltip, "Удалить здание из группы." },
                { LocalizationKey.SelectDistrictsButton, "Выбрать районы" },
                { LocalizationKey.GroupColorTooltip, "Цвет группы" },
                { LocalizationKey.OverviewTabLabel, "Обзор" },
                { LocalizationKey.EligibleColumnLabel, "Соответствуют требованиям" },
                { LocalizationKey.NoDistrictsInGroup, "В этой группе нет районов.\nДобавьте районы с помощью кнопки ВЫБРАТЬ РАЙОНЫ." },
                { LocalizationKey.NoBuildingsInGroup, "В этой группе пока нет назначенных зданий." },
                { LocalizationKey.ApplyPolicyToGroupTooltip, "Применяет постановление ко всем районам этой группы ({COUNT})." },
                { LocalizationKey.ClearPolicyFromGroupTooltip, "Отменяет постановление во всех районах этой группы ({COUNT})." },
                { LocalizationKey.ApplyPolicyToEligibleTooltip, "Применяет постановление ко всем районам, которые соответствуют его требованиям ({COUNT})." },
                { LocalizationKey.ClearPolicyFromEligibleTooltip, "Отменяет постановление во всех районах, где оно действует ({COUNT})." },
                { LocalizationKey.RequiredPolicyTooltip, "Это постановление можно заменить, только включив вместо него другое." },
                { LocalizationKey.MixedPolicyValueTooltip, "В районах этой группы заданы разные значения." },
                { LocalizationKey.MetadataBuildingsTooltip, "Назначенные здания" },
                { LocalizationKey.ShowOverlayAndBuildingsLabel, "Показать слой и здания" },

                { LocalizationKey.ToggleTooltipTitle, "**ГРУППЫ РАЙОНОВ**" },
                { LocalizationKey.ToggleTooltipBody, "Создавайте группы районов и назначайте их зданиям служб для автоматического управления **районами обслуживания**." },

                { LocalizationKey.SectionTooltipLine1, "Зданиям служб можно назначить **группу районов**." },
                { LocalizationKey.SectionTooltipLine2, "После назначения группа будет управлять **районами обслуживания** этого здания." },
                { LocalizationKey.SectionTooltipLine3, "Без назначенной группы **районы обслуживания** управляются вручную." },
                { LocalizationKey.SectionTooltipLine4, "ПРИМЕЧАНИЕ: панели информации может потребоваться несколько секунд, чтобы визуально обновиться после изменения назначения." },
                { LocalizationKey.SectionLabel, "ГРУППА РАЙОНОВ" },
                { LocalizationKey.ReadOnlySectionTooltipLine1, "Это здание сейчас назначено группе районов." },
                { LocalizationKey.ReadOnlySectionTooltipLine2, "Назначением **района города** управляет **назначенная группа районов**." },
                { LocalizationKey.ReadOnlySectionTooltipLine3, "Если **группа районов** не содержит ни одного **района города**, это здание будет предоставлять свои услуги везде в пределах своего **радиуса действия**." },
                { LocalizationKey.UnassignOption, "Отменить назначение" },
                { LocalizationKey.UnassignTooltipDisabled, "Группа не назначена." },
                { LocalizationKey.UnassignTooltipEnabled, "Удаляет текущее назначение группы." },
                { LocalizationKey.UnassignedLabel, "Не назначено" },
                { LocalizationKey.GroupSearchTitle, "Выбор группы районов" },
                { LocalizationKey.SearchGroupsPlaceholder, "Поиск..." },
                { LocalizationKey.NoGroupsMatchSearch, "Нет групп, соответствующих поиску." },
                { LocalizationKey.NoGroupsInSection, "Группы не найдены." },

                { LocalizationKey.MembershipSectionLabel, "ГРУППЫ РАЙОНОВ" },
                { LocalizationKey.MembershipSectionTooltipLine1, "**Группы районов**, в которые входит этот район." },
                { LocalizationKey.MembershipSectionTooltipLine2, "Здания служб, назначенные любой из этих групп, будут обслуживать этот район." },

                { LocalizationKey.TypeGeneric, "Гражданский" },

                { LocalizationKey.MilestoneRewardName, "Группы районов" },
                { LocalizationKey.MilestoneRewardDescription, "Объединяет районы города в группы, которые можно назначать зданиям служб для управления их районами обслуживания." },
            };
        }

        public void Unload() { }
    }
}
