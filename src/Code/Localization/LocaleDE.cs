using Colossal;
using System.Collections.Generic;

namespace DistrictGroups
{
    public class LocaleDE : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocaleDE(Setting setting)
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
                { m_Setting.GetSettingsLocaleID(), "District Groups" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabGeneral), "Allgemein" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabOverlay), "Overlay" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabDeveloper), "Entwickler" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDefault), "Standard" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDebug), "Fehlerbehebung" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderWidth)), "Randbreite" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderWidth)), "Breite der Grenzlinien der Bezirke, die auf dem Overlay gezeichnet werden." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderTransparency)), "Randtransparenz" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderTransparency)), "Transparenz der Grenzlinien der Bezirke, die auf dem Overlay gezeichnet werden.\n\n0% ist vollständig deckend, 100% ist vollständig transparent." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Szenenentsättigung" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Wie stark der Rest der Szene entsättigt wird, während das Gruppen-Overlay sichtbar ist.\n\n0% lässt die Szene unverändert, 100% ergibt eine Graustufendarstellung." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Füllsättigung" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Wie gesättigt die Füllflächen des Gruppen-Overlays sind.\n\n100% entspricht der vollen Farbe der Gruppe; niedrigere Werte verblassen in Richtung Grau." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Fülltransparenz verwenden" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Aktiviert Transparenz für die Füllflächen des Gruppen-Overlays.\n\nWenn deaktiviert, zeigt das Overlay eine durchgehend deckende Farbe an, die alle anderen visuellen Elemente verdeckt." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Gruppenbeschriftungen anzeigen" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Wenn aktiviert, werden die Gruppennamen zusammen mit dem Overlay auf der Karte angezeigt.\n\nDies kann die Leistung beeinträchtigen." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableDebugLogging)), "Debug-Protokollierung aktivieren" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableDebugLogging)), "Schreibt ausführliche Einträge der Debug-Ebene in die Protokolldatei des Mods.\n\nDies kann die Leistung beeinträchtigen." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.DumpDebugData)), "Debug-Moddaten protokollieren" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.DumpDebugData)), "Schreibt den gesamten Mod-Zustand (Gruppen, Dienstleistungsgebäude usw.) in die Protokolldatei des Mods.\n\nFüge die Protokolldatei bei, wenn du einen Fehlerbericht einreichst." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.FileBug)), "Fehler melden" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.FileBug)), "Protokolliert Debug-Daten und öffnet anschließend den GitHub-Issue-Tracker des Mods in deinem Browser." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlwaysUnlockMod)), "Immer freigeschaltet" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlwaysUnlockMod)), "Ist diese Mod immer freigeschaltet?\n\nWenn deaktiviert, wird die Mod im Spielverlauf freigeschaltet, sobald das Bezirkserstellungswerkzeug freigeschaltet wurde." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RefreshRateSeconds)), "Aktualisierungsrate" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RefreshRateSeconds)), "Die Anzahl an Sekunden, die zwischen Aktualisierungen der aggregierten Bezirksinformationen in der Benutzeroberfläche gewartet wird.\n\nHäufiges Aktualisieren kann sich negativ auf die Leistung auswirken." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Bestimmungen aus allen Gruppen festlegen" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Erlaubt allen Bezirksgruppen, Bezirksbestimmungen festzulegen." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ResetSettings)), "Einstellungen zurücksetzen" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ResetSettings)), "Setzt alle Mod-Einstellungen auf ihre Standardwerte zurück." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.ResetSettings)), "Alle Mod-Einstellungen werden auf ihre Standardwerte zurückgesetzt.\r\nMöchtest du fortfahren?" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ModVersion)), "Version" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ModVersion)), "Die installierte Version des Mods.\n\nGib diese an, wenn du einen Fehlerbericht einreichst." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ReleaseChannel)), "Release-Kanal" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ReleaseChannel)), "" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RemoveModData)), "Mod-Daten entfernen" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RemoveModData)), "Löscht alle Bezirksgruppen, Zuweisungen von Dienstleistungsgebäuden und Overlay-Ressourcen, die der Mod dem aktuellen Spielstand hinzugefügt hat." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.RemoveModData)), "Alle Bezirksgruppen, Zuweisungen von Dienstleistungsgebäuden und Overlay-Daten werden endgültig aus diesem Spielstand gelöscht.\r\nDies kann nicht rückgängig gemacht werden.\r\nMöchtest du fortfahren?" },

                { LocalizationKey.PanelTitle, "District Groups" },
                { LocalizationKey.GroupsTabLabel, "Gruppen" },
                { LocalizationKey.AssignmentsTabLabel, "Dienstleistungsgebäude" },
                { LocalizationKey.SelectTypeForAssignments, "Wähle einen Diensttyp, um dessen Dienstleistungsgebäude aufzulisten." },
                { LocalizationKey.NoServiceBuildingsMatchFilter, "Keine Dienstleistungsgebäude entsprechen diesem Filter." },
                { LocalizationKey.HideAssignedBuildingsLabel, "Zugewiesene Gebäude verbergen" },
                { LocalizationKey.HideAssignedBuildingsTooltip, "Verbirgt Dienstleistungsgebäude, die bereits einer **Bezirksgruppe** zugewiesen sind." },
                { LocalizationKey.NewGroupButton, "Neue Gruppe" },
                { LocalizationKey.NewGroupButtonTooltip, "Fügt eine neue Gruppe ohne Mitgliedsbezirke hinzu." },
                { LocalizationKey.NewGroupDefaultName, "Neue Gruppe {NUMBER}" },
                { LocalizationKey.FilterTooltipLine1, "Filtert die Liste der Gruppen nach ihrem **Typ**." },
                { LocalizationKey.FilterTooltipAssignmentsLine1, "Filtert die Liste der Dienstleistungsgebäude nach ihrem **Typ**." },
                { LocalizationKey.AllGroupsLabel, "Alle Gruppen" },
                { LocalizationKey.NoGroupsYet, "Noch keine Gruppen vorhanden. Erstelle eine mit der Schaltfläche NEUE GRUPPE." },
                { LocalizationKey.NoGroupsMatchFilter, "Keine Gruppen entsprechen diesem Filter." },
                { LocalizationKey.DisplayDistrictAreasLabel, "Alle Bezirke anzeigen" },
                { LocalizationKey.ShowGroupOverlayLabel, "Gruppen-Overlay anzeigen" },
                { LocalizationKey.ShowServiceBuildingsLabel, "Dienstleistungsgebäude anzeigen" },

                { LocalizationKey.DeleteGroupTooltipLine1, "Löscht die Gruppe endgültig." },
                { LocalizationKey.DeleteGroupTooltipLine2, "Zugewiesene Gebäude verlieren ihre **in Betrieb befindlichen Bezirke**." },
                { LocalizationKey.TypePickerTooltipLine1, "Ändert den **Typ** der Gruppe." },
                { LocalizationKey.TypePickerTooltipLine2, "Gruppen des Typs **Bürger** können jedem Dienstleistungsgebäude zugewiesen werden." },
                { LocalizationKey.TypePickerTooltipLine3, "Alle anderen Typen stehen nur passenden Dienstleistungsgebäuden zur Verfügung." },
                { LocalizationKey.TypePickerTooltipLine4, "Nur Gruppen des Typs **{TYPE}** können **Parkbezirke** enthalten, und sie können keine anderen Bezirke enthalten. Beim Wechsel zu oder von diesem Typ werden alle Bezirke aus der Gruppe entfernt." },
                { LocalizationKey.DeleteGroupConfirmMessage, "\"{NAME}\" ist {COUNT} Dienstleistungsgebäude(n) zugewiesen.\nZugewiesene Dienstleistungsgebäude werden wieder die gesamte Stadt versorgen." },
                { LocalizationKey.DeleteGroupDialogTitle, "Bezirksgruppe löschen?" },
                { LocalizationKey.RemoveMemberTooltip, "Entfernt den Bezirk aus der Gruppe." },
                { LocalizationKey.RemoveBuildingTooltip, "Entfernt das Gebäude aus der Gruppe." },
                { LocalizationKey.SelectDistrictsButton, "Bezirke auswählen" },
                { LocalizationKey.GroupColorTooltip, "Gruppenfarbe" },
                { LocalizationKey.OverviewTabLabel, "Übersicht" },
                { LocalizationKey.EligibleColumnLabel, "Zugangsberechtigt" },
                { LocalizationKey.NoDistrictsInGroup, "In dieser Gruppe gibt es keine Bezirke.\nFüge Bezirke mit der Schaltfläche BEZIRKE AUSWÄHLEN hinzu." },
                { LocalizationKey.NoBuildingsInGroup, "Diese Gruppe hat noch keine zugewiesenen Gebäude." },
                { LocalizationKey.ApplyPolicyToGroupTooltip, "Wendet die Bestimmung auf alle {COUNT} Bezirke dieser Gruppe an." },
                { LocalizationKey.ClearPolicyFromGroupTooltip, "Hebt die Bestimmung in allen {COUNT} Bezirken dieser Gruppe auf." },
                { LocalizationKey.ApplyPolicyToEligibleTooltip, "Wendet die Bestimmung auf alle Bezirke an, die ihre Anforderungen erfüllen ({COUNT})." },
                { LocalizationKey.ClearPolicyFromEligibleTooltip, "Hebt die Bestimmung in allen Bezirken auf, in denen sie gilt ({COUNT})." },
                { LocalizationKey.RequiredPolicyTooltip, "Diese Bestimmung kann nur ersetzt werden, indem stattdessen eine andere aktiviert wird." },
                { LocalizationKey.MixedPolicyValueTooltip, "Die Bezirke dieser Gruppe haben unterschiedliche Werte." },
                { LocalizationKey.MetadataBuildingsTooltip, "Zugewiesene Gebäude" },
                { LocalizationKey.ShowOverlayAndBuildingsLabel, "Overlay und Gebäude anzeigen" },

                { LocalizationKey.ToggleTooltipTitle, "**BEZIRKSGRUPPEN**" },
                { LocalizationKey.ToggleTooltipBody, "Erstelle Gruppen von Bezirken, die du Dienstleistungsgebäuden zuweisen kannst, um deren **in Betrieb befindliche Bezirke** automatisch zu verwalten." },

                { LocalizationKey.SectionTooltipLine1, "Dienstleistungsgebäude können einer **Bezirksgruppe** zugewiesen werden." },
                { LocalizationKey.SectionTooltipLine2, "Bei Zuweisung verwaltet die Gruppe die **in Betrieb befindlichen Bezirke** für das Gebäude." },
                { LocalizationKey.SectionTooltipLine3, "Ohne Zuweisung werden die **in Betrieb befindlichen Bezirke** manuell verwaltet." },
                { LocalizationKey.SectionTooltipLine4, "HINWEIS: Es kann einige Sekunden dauern, bis sich die Anzeige des Infopanels nach einer Änderung der Zuweisung aktualisiert." },
                { LocalizationKey.SectionLabel, "BEZIRKSGRUPPE" },
                { LocalizationKey.ReadOnlySectionTooltipLine1, "Dieses Gebäude ist derzeit einer Bezirksgruppe zugewiesen." },
                { LocalizationKey.ReadOnlySectionTooltipLine2, "**Stadtbezirk**-Zuweisungen werden von der **zugewiesenen Bezirksgruppe** verwaltet." },
                { LocalizationKey.ReadOnlySectionTooltipLine3, "Wenn die **Bezirksgruppe** keinen **Stadtbezirk** enthält, bietet dieses Gebäude seine Dienstleistung überall innerhalb seines **Einsatzgebiets** an." },
                { LocalizationKey.UnassignOption, "Zuweisung aufheben" },
                { LocalizationKey.UnassignTooltipDisabled, "Keine Gruppe zugewiesen." },
                { LocalizationKey.UnassignTooltipEnabled, "Entfernt die aktuelle Gruppenzuweisung." },
                { LocalizationKey.UnassignedLabel, "Nicht zugewiesen" },
                { LocalizationKey.GroupSearchTitle, "Bezirksgruppe auswählen" },
                { LocalizationKey.SearchGroupsPlaceholder, "Suchen..." },
                { LocalizationKey.NoGroupsMatchSearch, "Keine Gruppen entsprechen deiner Suche." },
                { LocalizationKey.NoGroupsInSection, "Keine Gruppen gefunden." },

                { LocalizationKey.MembershipSectionLabel, "BEZIRKSGRUPPEN" },
                { LocalizationKey.MembershipSectionTooltipLine1, "Die **Bezirksgruppen**, zu denen dieser Bezirk gehört." },
                { LocalizationKey.MembershipSectionTooltipLine2, "Dienstleistungsgebäude, die einer dieser Gruppen zugewiesen sind, versorgen diesen Bezirk." },

                { LocalizationKey.TypeGeneric, "Bürger" },

                { LocalizationKey.MilestoneRewardName, "District Groups" },
                { LocalizationKey.MilestoneRewardDescription, "Fasst Stadtbezirke zu Gruppen zusammen, die Dienstleistungsgebäuden zugewiesen werden können, um deren in Betrieb befindliche Bezirke zu verwalten." },
            };
        }

        public void Unload() { }
    }
}
