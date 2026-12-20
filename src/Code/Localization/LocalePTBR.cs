using Colossal;
using System.Collections.Generic;

namespace DistrictGroups
{
    public class LocalePTBR : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocalePTBR(Setting setting)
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
                { m_Setting.GetSettingsLocaleID(), "Grupos de Distritos" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabGeneral), "Principal" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabOverlay), "Sobreposição" },
                { m_Setting.GetOptionTabLocaleID(Setting.kTabDeveloper), "Desenvolvedor" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDefault), "Padrão" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kSectionDebug), "Solução de Problemas" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderWidth)), "Largura da borda" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderWidth)), "Largura das linhas de contorno dos distritos desenhadas na sobreposição." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayBorderTransparency)), "Transparência da borda" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayBorderTransparency)), "Transparência das linhas de contorno dos distritos desenhadas na sobreposição.\n\n0% é totalmente opaco, 100% é totalmente transparente." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayDesaturationPercent)), "Dessaturação da cena" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayDesaturationPercent)), "O quanto o restante da cena é dessaturado enquanto a sobreposição do grupo está visível.\n\n0% deixa a cena inalterada, 100% fica em escala de cinza." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "Saturação do preenchimento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillSaturationPercent)), "O quão saturadas são as áreas de preenchimento da sobreposição do grupo.\n\n100% é a cor completa do grupo; valores menores esmaecem em direção ao cinza." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Usar transparência do preenchimento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayFillUseTransparency)), "Ativa a transparência para as áreas de preenchimento da sobreposição do grupo.\n\nQuando desativada, a sobreposição exibirá uma cor sólida e totalmente opaca que oculta todos os outros elementos visuais." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Mostrar rótulos dos grupos" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.OverlayEnableGroupLabels)), "Quando ativada, os nomes dos grupos serão exibidos com a sobreposição no mapa.\n\nIsso pode afetar o desempenho." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableDebugLogging)), "Ativar registro de depuração" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableDebugLogging)), "Grava entradas detalhadas de nível Debug no arquivo de log do mod.\n\nIsso pode afetar o desempenho." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.DumpDebugData)), "Registrar dados de depuração do mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.DumpDebugData)), "Grava todo o estado do mod (grupos, edifícios de serviço, etc.) no arquivo de log do mod.\n\nInclua o arquivo de log ao registrar um relatório de erro." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.FileBug)), "Registrar um erro" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.FileBug)), "Registra dados de depuração e depois abre o rastreador de problemas do GitHub do mod no seu navegador." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlwaysUnlockMod)), "Sempre desbloqueado" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlwaysUnlockMod)), "Este mod está sempre desbloqueado?\n\nQuando desativado, o mod é desbloqueado como parte do jogo, assim que a ferramenta de criação de distrito for desbloqueada." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RefreshRateSeconds)), "Taxa de atualização" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RefreshRateSeconds)), "O número de segundos a esperar entre as atualizações da interface para informações agregadas de distritos.\n\nAtualizar com frequência pode afetar negativamente o desempenho." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Definir políticas de todos os grupos" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowPoliciesForAllGroupTypes)), "Permite que todos os grupos de distrito definam políticas de distrito." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ResetSettings)), "Redefinir configurações" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ResetSettings)), "Redefine todas as configurações do mod para os valores padrão." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.ResetSettings)), "Todas as configurações do mod voltarão aos valores padrão.\r\nDeseja continuar?" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ModVersion)), "Versão" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ModVersion)), "A versão instalada do mod.\n\nInclua esta informação ao registrar um relatório de erro." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.ReleaseChannel)), "Canal de lançamento" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.ReleaseChannel)), "" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RemoveModData)), "Remover dados do mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RemoveModData)), "Exclui todos os grupos de distritos, atribuições de edifícios de serviço e recursos de sobreposição que o mod adicionou à partida atual." },
                { m_Setting.GetOptionWarningLocaleID(nameof(Setting.RemoveModData)), "Todos os grupos de distritos, atribuições de edifícios de serviço e dados de sobreposição serão permanentemente excluídos desta partida.\r\nEsta ação não pode ser desfeita.\r\nDeseja continuar?" },

                { LocalizationKey.PanelTitle, "Grupos de Distritos" },
                { LocalizationKey.GroupsTabLabel, "Grupos" },
                { LocalizationKey.AssignmentsTabLabel, "Edifícios de serviço" },
                { LocalizationKey.SelectTypeForAssignments, "Selecione um tipo de serviço para listar seus edifícios de serviço." },
                { LocalizationKey.NoServiceBuildingsMatchFilter, "Nenhum edifício de serviço corresponde a este filtro." },
                { LocalizationKey.HideAssignedBuildingsLabel, "Ocultar edifícios atribuídos" },
                { LocalizationKey.HideAssignedBuildingsTooltip, "Oculta os edifícios de serviço já atribuídos a um **grupo de distritos**." },
                { LocalizationKey.NewGroupButton, "Novo Grupo" },
                { LocalizationKey.NewGroupButtonTooltip, "Adiciona um novo grupo sem distritos membros." },
                { LocalizationKey.NewGroupDefaultName, "Novo Grupo {NUMBER}" },
                { LocalizationKey.FilterTooltipLine1, "Filtra a lista de grupos pelo **tipo**." },
                { LocalizationKey.FilterTooltipAssignmentsLine1, "Filtra a lista de edifícios de serviço pelo **tipo**." },
                { LocalizationKey.AllGroupsLabel, "Todos os Grupos" },
                { LocalizationKey.NoGroupsYet, "Ainda não há grupos. Crie um com o botão NOVO GRUPO." },
                { LocalizationKey.NoGroupsMatchFilter, "Nenhum grupo corresponde a este filtro." },
                { LocalizationKey.DisplayDistrictAreasLabel, "Mostrar todos os distritos" },
                { LocalizationKey.ShowGroupOverlayLabel, "Mostrar sobreposição do grupo" },
                { LocalizationKey.ShowServiceBuildingsLabel, "Mostrar edifícios de serviço" },

                { LocalizationKey.DeleteGroupTooltipLine1, "Exclui o grupo permanentemente." },
                { LocalizationKey.DeleteGroupTooltipLine2, "Os edifícios atribuídos perderão seus **distritos em operação**." },
                { LocalizationKey.TypePickerTooltipLine1, "Altera o **tipo** do grupo." },
                { LocalizationKey.TypePickerTooltipLine2, "Grupos **Cívicos** podem ser atribuídos a qualquer edifício de serviço." },
                { LocalizationKey.TypePickerTooltipLine3, "Todos os outros tipos só estão disponíveis para edifícios de serviço correspondentes." },
                { LocalizationKey.TypePickerTooltipLine4, "Somente grupos do tipo **{TYPE}** podem conter **distritos de parque**, e eles não podem conter nenhum outro distrito. Mudar para este tipo ou deixar de usá-lo remove todos os distritos do grupo." },
                { LocalizationKey.DeleteGroupConfirmMessage, "\"{NAME}\" está atribuído a {COUNT} edifício(s) de serviço.\nO(s) edifício(s) de serviço atribuído(s) voltará(ão) a atender a cidade inteira." },
                { LocalizationKey.DeleteGroupDialogTitle, "Excluir Grupo de Distritos?" },
                { LocalizationKey.RemoveMemberTooltip, "Remove o distrito do grupo." },
                { LocalizationKey.RemoveBuildingTooltip, "Remove o edifício do grupo." },
                { LocalizationKey.SelectDistrictsButton, "Selecionar Distritos" },
                { LocalizationKey.GroupColorTooltip, "Cor do Grupo" },
                { LocalizationKey.OverviewTabLabel, "Panorama" },
                { LocalizationKey.EligibleColumnLabel, "Elegíveis" },
                { LocalizationKey.NoDistrictsInGroup, "Não há distritos neste grupo.\nAdicione distritos com o botão SELECIONAR DISTRITOS." },
                { LocalizationKey.NoBuildingsInGroup, "Este grupo ainda não tem edifícios atribuídos." },
                { LocalizationKey.ApplyPolicyToGroupTooltip, "Aplica a política a todos os {COUNT} distritos deste grupo." },
                { LocalizationKey.ClearPolicyFromGroupTooltip, "Remove a política de todos os {COUNT} distritos deste grupo." },
                { LocalizationKey.ApplyPolicyToEligibleTooltip, "Aplica a política a todos os distritos que cumprem seus requisitos ({COUNT})." },
                { LocalizationKey.ClearPolicyFromEligibleTooltip, "Remove a política de todos os distritos em que ela está ativa ({COUNT})." },
                { LocalizationKey.RequiredPolicyTooltip, "Esta política só pode ser substituída ativando outra em seu lugar." },
                { LocalizationKey.MixedPolicyValueTooltip, "Os distritos deste grupo têm valores diferentes." },
                { LocalizationKey.MetadataBuildingsTooltip, "Edifícios atribuídos" },
                { LocalizationKey.ShowOverlayAndBuildingsLabel, "Mostrar sobreposição e edifícios" },

                { LocalizationKey.ToggleTooltipTitle, "**GRUPOS DE DISTRITOS**" },
                { LocalizationKey.ToggleTooltipBody, "Crie grupos de distritos para atribuir a edifícios de serviço e gerenciar automaticamente os **distritos em operação**." },

                { LocalizationKey.SectionTooltipLine1, "Edifícios de serviço podem ser atribuídos a um **grupo de distritos**." },
                { LocalizationKey.SectionTooltipLine2, "Quando atribuído, o grupo gerenciará os **distritos em operação** do edifício." },
                { LocalizationKey.SectionTooltipLine3, "Quando não atribuído, os **distritos em operação** são gerenciados manualmente." },
                { LocalizationKey.SectionTooltipLine4, "OBSERVAÇÃO: O Painel de Informações pode levar alguns segundos para atualizar visualmente após a alteração da atribuição." },
                { LocalizationKey.SectionLabel, "GRUPO DE DISTRITOS" },
                { LocalizationKey.ReadOnlySectionTooltipLine1, "Este edifício está atualmente atribuído a um grupo de distritos." },
                { LocalizationKey.ReadOnlySectionTooltipLine2, "As atribuições de **distrito municipal** são gerenciadas pelo **grupo de distritos atribuído**." },
                { LocalizationKey.ReadOnlySectionTooltipLine3, "Se o **grupo de distritos** não tiver nenhum **distrito municipal**, este edifício prestará seus serviços em todos os lugares dentro do seu **raio operacional**." },
                { LocalizationKey.UnassignOption, "Remover atribuição" },
                { LocalizationKey.UnassignTooltipDisabled, "Nenhum grupo está atribuído." },
                { LocalizationKey.UnassignTooltipEnabled, "Remove a atribuição de grupo atual." },
                { LocalizationKey.UnassignedLabel, "Não atribuído" },
                { LocalizationKey.GroupSearchTitle, "Selecionar Grupo de Distritos" },
                { LocalizationKey.SearchGroupsPlaceholder, "Pesquisar..." },
                { LocalizationKey.NoGroupsMatchSearch, "Nenhum grupo corresponde à sua pesquisa." },
                { LocalizationKey.NoGroupsInSection, "Nenhum grupo encontrado." },

                { LocalizationKey.MembershipSectionLabel, "GRUPOS DE DISTRITOS" },
                { LocalizationKey.MembershipSectionTooltipLine1, "Os **grupos de distritos** aos quais este distrito pertence." },
                { LocalizationKey.MembershipSectionTooltipLine2, "Edifícios de serviço atribuídos a qualquer um destes grupos atenderão este distrito." },

                { LocalizationKey.TypeGeneric, "Cívico" },

                { LocalizationKey.MilestoneRewardName, "Grupos de Distritos" },
                { LocalizationKey.MilestoneRewardDescription, "Reúne distritos municipais em grupos que podem ser atribuídos a edifícios de serviço para gerenciar seus distritos em operação." },
            };
        }

        public void Unload() { }
    }
}
