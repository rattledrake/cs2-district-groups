using Colossal;
using System.Collections.Generic;

namespace DistrictGroups
{
    public class LocaleFR : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocaleFR(Setting setting)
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
                { m_Setting.GetSettingsLocaleID(), "Groupes de quartiers" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabGeneral), "Général" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabOverlay), "Superposition" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabDeveloper), "Développeur" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDefault), "Par défaut" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDebug), "Dépannage" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderWidth)), "Épaisseur de la bordure" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderWidth)), "Épaisseur des lignes de délimitation des quartiers tracées sur la superposition." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderTransparency)), "Transparence de la bordure" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderTransparency)), "Transparence des lignes de délimitation des quartiers tracées sur la superposition.\n\n0 % est entièrement opaque, 100 % est entièrement transparent." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Désaturation de la scène" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayDesaturationPercent)), "À quel point le reste de la scène est désaturé lorsque la superposition des groupes est visible.\n\n0 % laisse la scène inchangée, 100 % correspond à un rendu en niveaux de gris." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Saturation du remplissage" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "À quel point les zones de remplissage de la superposition du groupe sont saturées.\n\n100 % correspond à la couleur pleine du groupe ; les valeurs plus faibles s'estompent vers le gris." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Utiliser la transparence du remplissage" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Active la transparence pour les zones de remplissage de la superposition du groupe.\n\nLorsqu'elle est désactivée, la superposition affiche une couleur pleine et entièrement opaque qui masque tous les autres éléments visuels." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Afficher les étiquettes des groupes" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Lorsque cette option est activée, les noms des groupes s'affichent avec la superposition sur la carte.\n\nCela peut affecter les performances." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableDebugLogging)), "Activer la journalisation de débogage" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableDebugLogging)), "Écrit des entrées détaillées de niveau débogage dans le fichier journal du mod.\n\nCela peut affecter les performances." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.DumpDebugData)), "Journaliser les données de débogage du mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.DumpDebugData)), "Écrit l'état complet du mod (groupes, bâtiments de service, etc.) dans le fichier journal du mod.\n\nJoignez le fichier journal lorsque vous signalez un bug." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.FileBug)), "Signaler un bug" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.FileBug)), "Journalise les données de débogage, puis ouvre le suivi des tickets GitHub du mod dans votre navigateur." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlwaysUnlockMod)), "Toujours déverrouillé" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlwaysUnlockMod)), "Ce mod est-il toujours déverrouillé ?\n\nSi cette option est désactivée, le mod se déverrouille au fil de la partie, une fois l'outil de création de quartier déverrouillé." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RefreshRateSeconds)), "Fréquence de mise à jour" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RefreshRateSeconds)), "Le nombre de secondes à attendre entre les mises à jour de l'interface pour les informations agrégées des quartiers.\n\nUne mise à jour fréquente peut avoir un impact négatif sur les performances." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Définir des politiques depuis tous les groupes" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Permet à tous les groupes de quartiers de définir des politiques de quartier." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ResetSettings)), "Réinitialiser les paramètres" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ResetSettings)), "Réinitialise tous les paramètres du mod à leurs valeurs par défaut." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.ResetSettings)), "Tous les paramètres du mod reviendront à leurs valeurs par défaut.\r\nVoulez-vous continuer ?" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ModVersion)), "Version" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ModVersion)), "La version installée du mod.\n\nIndiquez-la lorsque vous signalez un bug." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ReleaseChannel)), "Canal de publication" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ReleaseChannel)), "" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RemoveModData)), "Supprimer les données du mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RemoveModData)), "Supprime tous les groupes de quartiers, les affectations de bâtiments de service et les ressources de surimpression que le mod a ajoutés à la partie actuelle." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.RemoveModData)), "Tous les groupes de quartiers, les affectations de bâtiments de service et les données de surimpression seront définitivement supprimés de cette partie.\r\nCette action est irréversible.\r\nVoulez-vous continuer ?" },

                { LocalizationKey.PanelTitle, "Groupes de quartiers" },
                { LocalizationKey.GroupsTabLabel, "Groupes" },
                { LocalizationKey.AssignmentsTabLabel, "Bâtiments de service" },
                { LocalizationKey.SelectTypeForAssignments, "Sélectionnez un type de service pour afficher ses bâtiments de service." },
                { LocalizationKey.NoServiceBuildingsMatchFilter, "Aucun bâtiment de service ne correspond à ce filtre." },
                { LocalizationKey.HideAssignedBuildingsLabel, "Masquer les bâtiments assignés" },
                { LocalizationKey.HideAssignedBuildingsTooltip, "Masque les bâtiments de service déjà assignés à un **groupe de quartiers**." },
                { LocalizationKey.NewGroupButton, "Nouveau groupe" },
                { LocalizationKey.NewGroupButtonTooltip, "Ajoute un nouveau groupe sans quartier membre." },
                { LocalizationKey.NewGroupDefaultName, "Nouveau groupe {NUMBER}" },
                { LocalizationKey.FilterTooltipLine1, "Filtre la liste des groupes par **type**." },
                { LocalizationKey.FilterTooltipAssignmentsLine1, "Filtre la liste des bâtiments de service par **type**." },
                { LocalizationKey.AllGroupsLabel, "Tous les groupes" },
                { LocalizationKey.NoGroupsYet, "Aucun groupe pour le moment. Créez-en un avec le bouton NOUVEAU GROUPE." },
                { LocalizationKey.NoGroupsMatchFilter, "Aucun groupe ne correspond à ce filtre." },
                { LocalizationKey.DisplayDistrictAreasLabel, "Afficher tous les quartiers" },
                { LocalizationKey.ShowGroupOverlayLabel, "Afficher la superposition des groupes" },
                { LocalizationKey.ShowServiceBuildingsLabel, "Afficher les bâtiments de service" },

                { LocalizationKey.DeleteGroupTooltipLine1, "Supprime définitivement le groupe." },
                { LocalizationKey.DeleteGroupTooltipLine2, "Les bâtiments assignés perdront leurs **quartiers d'exploitation**." },
                { LocalizationKey.TypePickerTooltipLine1, "Modifie le **type** du groupe." },
                { LocalizationKey.TypePickerTooltipLine2, "Les groupes **civiques** peuvent être assignés à n'importe quel bâtiment de service." },
                { LocalizationKey.TypePickerTooltipLine3, "Tous les autres types ne sont disponibles que pour les bâtiments de service correspondants." },
                { LocalizationKey.TypePickerTooltipLine4, "Seuls les groupes de type **{TYPE}** peuvent contenir des **secteurs des parcs**, et ils ne peuvent contenir aucun autre quartier. Passer à ce type ou le quitter retire tous les quartiers du groupe." },
                { LocalizationKey.DeleteGroupConfirmMessage, "« {NAME} » est assigné à {COUNT} bâtiment(s) de service.\nLes bâtiments de service assignés desserviront de nouveau toute la ville." },
                { LocalizationKey.DeleteGroupDialogTitle, "Supprimer le groupe de quartiers ?" },
                { LocalizationKey.RemoveMemberTooltip, "Retire le quartier du groupe." },
                { LocalizationKey.RemoveBuildingTooltip, "Retire le bâtiment du groupe." },
                { LocalizationKey.SelectDistrictsButton, "Sélectionner des quartiers" },
                { LocalizationKey.GroupColorTooltip, "Couleur du groupe" },
                { LocalizationKey.OverviewTabLabel, "Vue d'ensemble" },
                { LocalizationKey.EligibleColumnLabel, "Éligibles" },
                { LocalizationKey.NoDistrictsInGroup, "Il n'y a aucun quartier dans ce groupe.\nAjoutez des quartiers avec le bouton SÉLECTIONNER DES QUARTIERS." },
                { LocalizationKey.NoBuildingsInGroup, "Ce groupe n'a pas encore de bâtiments assignés." },
                { LocalizationKey.ApplyPolicyToGroupTooltip, "Applique la politique aux {COUNT} quartiers de ce groupe." },
                { LocalizationKey.ClearPolicyFromGroupTooltip, "Retire la politique des {COUNT} quartiers de ce groupe." },
                { LocalizationKey.ApplyPolicyToEligibleTooltip, "Applique la politique à tous les quartiers qui remplissent ses conditions ({COUNT})." },
                { LocalizationKey.ClearPolicyFromEligibleTooltip, "Retire la politique de tous les quartiers où elle est active ({COUNT})." },
                { LocalizationKey.RequiredPolicyTooltip, "Cette politique ne peut être remplacée qu'en en activant une autre à sa place." },
                { LocalizationKey.MixedPolicyValueTooltip, "Les quartiers de ce groupe ont des valeurs différentes." },
                { LocalizationKey.MetadataBuildingsTooltip, "Bâtiments assignés" },
                { LocalizationKey.ShowOverlayAndBuildingsLabel, "Afficher la superposition et les bâtiments" },

                { LocalizationKey.ToggleTooltipTitle, "**GROUPES DE QUARTIERS**" },
                { LocalizationKey.ToggleTooltipBody, "Créez des groupes de quartiers à assigner aux bâtiments de service pour une gestion automatique des **quartiers d'exploitation**." },

                { LocalizationKey.SectionTooltipLine1, "Les bâtiments de service peuvent être assignés à un **groupe de quartiers**." },
                { LocalizationKey.SectionTooltipLine2, "Une fois assigné, le groupe gère les **quartiers d'exploitation** du bâtiment." },
                { LocalizationKey.SectionTooltipLine3, "Sans assignation, les **quartiers d'exploitation** sont gérés manuellement." },
                { LocalizationKey.SectionTooltipLine4, "REMARQUE : le panneau d'informations peut prendre quelques secondes avant de se mettre à jour visuellement après un changement d'assignation." },
                { LocalizationKey.SectionLabel, "GROUPE DE QUARTIERS" },
                { LocalizationKey.ReadOnlySectionTooltipLine1, "Ce bâtiment est actuellement affecté à un groupe de quartiers." },
                { LocalizationKey.ReadOnlySectionTooltipLine2, "Les affectations de **quartier** sont gérées par le **groupe de quartiers affecté**." },
                { LocalizationKey.ReadOnlySectionTooltipLine3, "Si le **groupe de quartiers** ne comporte aucun **quartier**, ce bâtiment fournira ses services partout dans son **rayon d'action**." },
                { LocalizationKey.UnassignOption, "Désassigner" },
                { LocalizationKey.UnassignTooltipDisabled, "Aucun groupe n'est assigné." },
                { LocalizationKey.UnassignTooltipEnabled, "Retire l'assignation de groupe actuelle." },
                { LocalizationKey.UnassignedLabel, "Non assigné" },
                { LocalizationKey.GroupSearchTitle, "Sélectionner un groupe de quartiers" },
                { LocalizationKey.SearchGroupsPlaceholder, "Rechercher..." },
                { LocalizationKey.NoGroupsMatchSearch, "Aucun groupe ne correspond à votre recherche." },
                { LocalizationKey.NoGroupsInSection, "Aucun groupe trouvé." },

                { LocalizationKey.MembershipSectionLabel, "GROUPES DE QUARTIERS" },
                { LocalizationKey.MembershipSectionTooltipLine1, "Les **groupes de quartiers** auxquels ce quartier appartient." },
                { LocalizationKey.MembershipSectionTooltipLine2, "Les bâtiments de service assignés à l'un de ces groupes desserviront ce quartier." },

                { LocalizationKey.TypeGeneric, "Civique" },

                { LocalizationKey.MilestoneRewardName, "Groupes de quartiers" },
                { LocalizationKey.MilestoneRewardDescription, "Réunit des quartiers urbains en groupes pouvant être assignés aux bâtiments de service afin de gérer leurs quartiers d'exploitation." },
            };
        }

        public void Unload() { }
    }
}
