using Colossal;
using System.Collections.Generic;

namespace DistrictGroups
{
    public class LocaleIT : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocaleIT(Setting setting)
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
                { m_Setting.GetSettingsLocaleID(), "Gruppi di Quartieri" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabGeneral), "Principale" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabOverlay), "Sovrimpressione" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabDeveloper), "Sviluppatore" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDefault), "Predefinito" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDebug), "Risoluzione problemi" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderWidth)), "Larghezza del bordo" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderWidth)), "Larghezza delle linee di confine dei quartieri disegnate sulla sovrimpressione." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderTransparency)), "Trasparenza del bordo" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderTransparency)), "Trasparenza delle linee di confine dei quartieri disegnate sulla sovrimpressione.\n\n0% è completamente opaco, 100% è completamente trasparente." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Desaturazione della scena" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Quanto viene desaturato il resto della scena mentre la sovrimpressione del gruppo è visibile.\n\n0% lascia la scena inalterata, 100% è in scala di grigi." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Saturazione del riempimento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Quanto sono sature le aree di riempimento della sovrimpressione del gruppo.\n\n100% è il colore pieno del gruppo; valori più bassi sfumano verso il grigio." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Usa la trasparenza del riempimento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Attiva la trasparenza per le aree di riempimento della sovrimpressione del gruppo.\n\nSe disattivata, la sovrimpressione mostrerà un colore solido e completamente opaco che nasconde tutti gli altri elementi visivi." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Mostra etichette dei gruppi" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Se attivata, i nomi dei gruppi verranno visualizzati con la sovrimpressione sulla mappa.\n\nQuesto potrebbe influire sulle prestazioni." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableDebugLogging)), "Attiva log di debug" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableDebugLogging)), "Scrive voci dettagliate di livello Debug nel file di log della mod.\n\nQuesto potrebbe influire sulle prestazioni." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.DumpDebugData)), "Registra dati di debug della mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.DumpDebugData)), "Scrive tutto lo stato della mod (gruppi, edifici di servizio, ecc.) nel file di log della mod.\n\nAllega il file di log quando segnali un bug." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.FileBug)), "Segnala un bug" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.FileBug)), "Registra i dati di debug, poi apre il tracker delle segnalazioni GitHub della mod nel tuo browser." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlwaysUnlockMod)), "Sempre sbloccata" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlwaysUnlockMod)), "Questa mod è sempre sbloccata?\n\nSe l'opzione è disattivata, la mod si sblocca nel corso della partita, quando viene sbloccato lo strumento creazione quartiere." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RefreshRateSeconds)), "Frequenza di aggiornamento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RefreshRateSeconds)), "Il numero di secondi da attendere tra gli aggiornamenti dell'interfaccia per le informazioni aggregate sui quartieri.\n\nAggiornare frequentemente potrebbe influire negativamente sulle prestazioni." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Impostare politiche da tutti i gruppi" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Consente a tutti i gruppi di quartieri di impostare politiche di quartiere." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ResetSettings)), "Ripristina impostazioni" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ResetSettings)), "Ripristina tutte le impostazioni della mod ai valori predefiniti." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.ResetSettings)), "Tutte le impostazioni della mod torneranno ai valori predefiniti.\r\nVuoi procedere?" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ModVersion)), "Versione" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ModVersion)), "La versione installata della mod.\n\nIncludi questa informazione quando segnali un bug." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ReleaseChannel)), "Canale di rilascio" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ReleaseChannel)), "" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RemoveModData)), "Rimuovi dati della mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RemoveModData)), "Elimina tutti i gruppi di quartieri, le assegnazioni degli edifici di servizio e le risorse di sovrimpressione che la mod ha aggiunto alla partita corrente." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.RemoveModData)), "Tutti i gruppi di quartieri, le assegnazioni degli edifici di servizio e i dati di sovrimpressione verranno eliminati definitivamente da questa partita.\r\nQuesta azione non può essere annullata.\r\nVuoi procedere?" },

                { LocalizationKey.PanelTitle, "Gruppi di Quartieri" },
                { LocalizationKey.GroupsTabLabel, "Gruppi" },
                { LocalizationKey.AssignmentsTabLabel, "Edifici di servizio" },
                { LocalizationKey.SelectTypeForAssignments, "Seleziona un tipo di servizio per elencare i suoi edifici di servizio." },
                { LocalizationKey.NoServiceBuildingsMatchFilter, "Nessun edificio di servizio corrisponde a questo filtro." },
                { LocalizationKey.HideAssignedBuildingsLabel, "Nascondi edifici assegnati" },
                { LocalizationKey.HideAssignedBuildingsTooltip, "Nasconde gli edifici di servizio già assegnati a un **gruppo di quartieri**." },
                { LocalizationKey.NewGroupButton, "Nuovo Gruppo" },
                { LocalizationKey.NewGroupButtonTooltip, "Aggiunge un nuovo gruppo senza quartieri membri." },
                { LocalizationKey.NewGroupDefaultName, "Nuovo Gruppo {NUMBER}" },
                { LocalizationKey.FilterTooltipLine1, "Filtra l'elenco dei gruppi per **tipo**." },
                { LocalizationKey.FilterTooltipAssignmentsLine1, "Filtra l'elenco degli edifici di servizio per **tipo**." },
                { LocalizationKey.AllGroupsLabel, "Tutti i Gruppi" },
                { LocalizationKey.NoGroupsYet, "Ancora nessun gruppo. Creane uno con il pulsante NUOVO GRUPPO." },
                { LocalizationKey.NoGroupsMatchFilter, "Nessun gruppo corrisponde a questo filtro." },
                { LocalizationKey.DisplayDistrictAreasLabel, "Mostra tutti i quartieri" },
                { LocalizationKey.ShowGroupOverlayLabel, "Mostra sovrimpressione del gruppo" },
                { LocalizationKey.ShowServiceBuildingsLabel, "Mostra gli edifici di servizio" },

                { LocalizationKey.DeleteGroupTooltipLine1, "Elimina definitivamente il gruppo." },
                { LocalizationKey.DeleteGroupTooltipLine2, "Gli edifici assegnati perderanno i loro **quartieri operativi**." },
                { LocalizationKey.TypePickerTooltipLine1, "Cambia il **tipo** del gruppo." },
                { LocalizationKey.TypePickerTooltipLine2, "I gruppi **civici** possono essere assegnati a qualsiasi edificio di servizio." },
                { LocalizationKey.TypePickerTooltipLine3, "Tutti gli altri tipi sono disponibili solo per gli edifici di servizio corrispondenti." },
                { LocalizationKey.TypePickerTooltipLine4, "Solo i gruppi di tipo **{TYPE}** possono contenere **distretti dei parchi**, e non possono contenere altri quartieri. Passando a questo tipo o abbandonandolo, tutti i quartieri vengono rimossi dal gruppo." },
                { LocalizationKey.DeleteGroupConfirmMessage, "\"{NAME}\" è assegnato a {COUNT} edificio/i di servizio.\nGli edifici di servizio assegnati torneranno a servire l'intera città." },
                { LocalizationKey.DeleteGroupDialogTitle, "Eliminare il Gruppo di Quartieri?" },
                { LocalizationKey.RemoveMemberTooltip, "Rimuovi il quartiere dal gruppo." },
                { LocalizationKey.RemoveBuildingTooltip, "Rimuovi l'edificio dal gruppo." },
                { LocalizationKey.SelectDistrictsButton, "Seleziona Quartieri" },
                { LocalizationKey.GroupColorTooltip, "Colore del Gruppo" },
                { LocalizationKey.OverviewTabLabel, "Panoramica" },
                { LocalizationKey.EligibleColumnLabel, "Idonei" },
                { LocalizationKey.NoDistrictsInGroup, "Non ci sono quartieri in questo gruppo.\nAggiungi quartieri con il pulsante SELEZIONA QUARTIERI." },
                { LocalizationKey.NoBuildingsInGroup, "Questo gruppo non ha ancora edifici assegnati." },
                { LocalizationKey.ApplyPolicyToGroupTooltip, "Applica la politica a tutti i {COUNT} quartieri di questo gruppo." },
                { LocalizationKey.ClearPolicyFromGroupTooltip, "Rimuove la politica da tutti i {COUNT} quartieri di questo gruppo." },
                { LocalizationKey.ApplyPolicyToEligibleTooltip, "Applica la politica a tutti i quartieri che ne soddisfano i requisiti ({COUNT})." },
                { LocalizationKey.ClearPolicyFromEligibleTooltip, "Rimuove la politica da tutti i quartieri in cui è attiva ({COUNT})." },
                { LocalizationKey.RequiredPolicyTooltip, "Questa politica può essere sostituita solo attivandone un'altra al suo posto." },
                { LocalizationKey.MixedPolicyValueTooltip, "I quartieri di questo gruppo hanno valori diversi." },
                { LocalizationKey.MetadataBuildingsTooltip, "Edifici assegnati" },
                { LocalizationKey.ShowOverlayAndBuildingsLabel, "Mostra sovrimpressione ed edifici" },

                { LocalizationKey.ToggleTooltipTitle, "**GRUPPI DI QUARTIERI**" },
                { LocalizationKey.ToggleTooltipBody, "Crea gruppi di quartieri da assegnare agli edifici di servizio per la gestione automatica dei **quartieri operativi**." },

                { LocalizationKey.SectionTooltipLine1, "Gli edifici di servizio possono essere assegnati a un **gruppo di quartieri**." },
                { LocalizationKey.SectionTooltipLine2, "Quando assegnato, il gruppo gestirà i **quartieri operativi** dell'edificio." },
                { LocalizationKey.SectionTooltipLine3, "Quando non assegnato, i **quartieri operativi** vengono gestiti manualmente." },
                { LocalizationKey.SectionTooltipLine4, "NOTA: il pannello informativo potrebbe richiedere alcuni secondi per aggiornarsi visivamente dopo la modifica dell'assegnazione." },
                { LocalizationKey.SectionLabel, "GRUPPO DI QUARTIERI" },
                { LocalizationKey.ReadOnlySectionTooltipLine1, "Questo edificio è attualmente assegnato a un gruppo di quartieri." },
                { LocalizationKey.ReadOnlySectionTooltipLine2, "Le assegnazioni di **quartiere** sono gestite dal **gruppo di quartieri assegnato**." },
                { LocalizationKey.ReadOnlySectionTooltipLine3, "Se il **gruppo di quartieri** non contiene alcun **quartiere**, questo edificio fornirà i suoi servizi ovunque all'interno del suo **raggio operativo**." },
                { LocalizationKey.UnassignOption, "Rimuovi assegnazione" },
                { LocalizationKey.UnassignTooltipDisabled, "Nessun gruppo assegnato." },
                { LocalizationKey.UnassignTooltipEnabled, "Rimuove l'assegnazione del gruppo corrente." },
                { LocalizationKey.UnassignedLabel, "Non assegnato" },
                { LocalizationKey.GroupSearchTitle, "Seleziona Gruppo di Quartieri" },
                { LocalizationKey.SearchGroupsPlaceholder, "Cerca..." },
                { LocalizationKey.NoGroupsMatchSearch, "Nessun gruppo corrisponde alla tua ricerca." },
                { LocalizationKey.NoGroupsInSection, "Nessun gruppo trovato." },

                { LocalizationKey.MembershipSectionLabel, "GRUPPI DI QUARTIERI" },
                { LocalizationKey.MembershipSectionTooltipLine1, "I **gruppi di quartieri** a cui appartiene questo quartiere." },
                { LocalizationKey.MembershipSectionTooltipLine2, "Gli edifici di servizio assegnati a uno qualsiasi di questi gruppi serviranno questo quartiere." },

                { LocalizationKey.TypeGeneric, "Civico" },

                { LocalizationKey.MilestoneRewardName, "Gruppi di Quartieri" },
                { LocalizationKey.MilestoneRewardDescription, "Riunisce i quartieri cittadini in gruppi che possono essere assegnati agli edifici di servizio per gestirne i quartieri operativi." },
            };
        }

        public void Unload() { }
    }
}
