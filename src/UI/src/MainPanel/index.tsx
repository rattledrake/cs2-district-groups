import { MouseEvent, useEffect, useRef, useState } from "react"

import { useValue } from "cs2/api"
import { AutoNavigationScope, InputActionConsumer, NavigationDirection } from "cs2/input"
import { Button, FormattedParagraphs, Tooltip } from "cs2/ui"
import { Entity, entityEquals } from "cs2/utils"

import { areasVisible$, selectingGroup$, showOverlay$, showServiceBuildings$ } from "../bindings"
import { Checkbox } from "../components/Checkbox"
import { GameText } from "../components/GameText"
import { GroupTypeSelector } from "../components/GroupTypeSelector"
import { glyphIconSrc, modIconSrc } from "../components/icons"
import { VC, VF, VT } from "../components/vanilla"
import { kPanelWidth, kTypeIcons, useTypeLabels } from "../constants"
import { markdownRenderer } from "../shared"
import {
    createGroup as createGroupTrigger,
    setAreasVisible,
    setHideAssignedBuildings,
    setOverlayFilter,
    setShowOverlay,
    setShowServiceBuildings,
    toggleDistrictSelection,
} from "../triggers"
import { VanillaLocale, useTranslation } from "../utils/locale"
import { logger } from "../utils/log"
import { useEnterExitPhase } from "../utils/useEnterExitPhase"

import { BuildingAssignmentsTab } from "./BuildingAssignmentsTab"
import { GroupManagementTab } from "./GroupManagementTab"
import css from "./index.module.scss"
import { SettingsTab } from "./SettingsTab"

enum PanelTab {
    Groups = 0,
    Assignments = 1,
    Settings = 2,
}

const kTabOrder = [PanelTab.Groups, PanelTab.Assignments, PanelTab.Settings]

const kFadeDurationMs = 120

interface MainPanelProps {
    onClose: () => void
    onViewGroupDetails: (entity: Entity) => void
}

let lastFilterType = 0
let lastPanelTab = PanelTab.Groups
export const MainPanel = ({ onClose, onViewGroupDetails }: MainPanelProps) => {
    const t = useTranslation()
    const typeLabels = useTypeLabels()
    const { phase } = useEnterExitPhase(true, kFadeDurationMs, { skipInitial: false })
    const [filterType, setFilterType] = useState(lastFilterType)
    const [activeTab, setActiveTab] = useState(lastPanelTab)
    const [hideAssigned, setHideAssigned] = useState(false)
    const areasVisible = useValue(areasVisible$)
    const showOverlay = useValue(showOverlay$)
    const showServiceBuildings = useValue(showServiceBuildings$)
    const selectingGroup = useValue(selectingGroup$)

    // The Assignments tab is useless without the service-building markers on screen, so being on it forces them on.
    // True only while that override is ours to undo a manual toggle by the player replaces it, and never gets overridden back.
    const forcedShowServiceBuildings = useRef(false)

    const filterTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[activeTab === PanelTab.Groups ? t("filterTooltipLine1") : t("filterTooltipAssignmentsLine1")]}
            nonInline
        />
    )

    const hideAssignedTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[t("hideAssignedBuildingsTooltip")]}
        />
    )

    // Navigating away from a group's card leaves district selection mode with no way back to close it.
    const cancelActiveDistrictSelection = () => {
        if (entityEquals(selectingGroup, { index: 0, version: 0 })) {
            return
        }
        logger.debug("Navigating away with active district selection, toggling off;")
        toggleDistrictSelection(selectingGroup)
    }

    const onFilterChange = (type: number) => {
        if (lastFilterType == type) {
            return
        }

        logger.debug(`Filter changed; type:${type}`)
        lastFilterType = type
        setFilterType(type)
        setOverlayFilter(type)
        cancelActiveDistrictSelection()
    }

    const onTabSelect = (tab: PanelTab) => {
        logger.debug(`Panel tab changed; tab:${PanelTab[tab]}`)
        lastPanelTab = tab
        setActiveTab(tab)

        if (tab !== activeTab) {
            cancelActiveDistrictSelection()
        }
    }

    // Puts back what the player had before the assignments tab forced the markers on.
    const clearForcedShowServiceBuildings = () => {
        if (!forcedShowServiceBuildings.current) {
            return
        }
        logger.debug("Restoring service buildings off after leaving the assignments tab;")
        forcedShowServiceBuildings.current = false
        setShowServiceBuildings(false)
    }

    useEffect(() => {
        if (activeTab !== PanelTab.Assignments) {
            clearForcedShowServiceBuildings()
            return
        }

        setHideAssigned(false)

        if (!showServiceBuildings) {
            logger.debug("Forcing service buildings on for the assignments tab;")
            forcedShowServiceBuildings.current = true
            setShowServiceBuildings(true)
        }
    }, [activeTab])

    useEffect(() => {
        // Only the Assignments tab does anything with this field
        setHideAssignedBuildings(activeTab === PanelTab.Assignments && hideAssigned)
    }, [activeTab, hideAssigned])

    useEffect(
        () => () => {
            // Closing the panel unmounts us, which counts as leaving the tab.
            clearForcedShowServiceBuildings()
            setHideAssignedBuildings(false)
        },
        []
    )

    const onCreateGroup = () => {
        logger.debug("New group clicked;")
        createGroupTrigger()
    }

    const onHideAssignedChange = (checked: boolean) => {
        logger.debug(`Hide assigned buildings toggled; hide:${checked}`)
        setHideAssigned(checked)
    }

    const onAreasVisibleChange = (checked: boolean) => {
        logger.debug(`Areas visible toggled; visible:${checked}`)
        setAreasVisible(checked)
    }

    const onShowOverlayChange = (checked: boolean) => {
        logger.debug(`Show group overlay toggled; show:${checked}`)
        setShowOverlay(checked)
    }

    const onShowServiceBuildingsChange = (checked: boolean) => {
        logger.debug(`Show service buildings toggled; show:${checked}`)
        // The player's own choice outlives the assignments tab's override.
        forcedShowServiceBuildings.current = false
        setShowServiceBuildings(checked)
    }

    return (
        <InputActionConsumer actions={{ Close: onClose, Back: onClose }} ignoreFocusState={true}>
            <div className={`${css.panel} ${css[phase]}`} style={{ width: `${kPanelWidth}rem` }}>
                <div className={css.header}>
                    <div className={css.titleRow}>
                        <span className={css.title}>{t("panelTitle")}</span>
                        <VC.IconButton
                            tinted={true}
                            focusKey={VF.FOCUS_DISABLED}
                            src={VT.panel.closeIcon}
                            theme={VT.roundIconButton}
                            className={VT.panel.closeButton}
                            onSelect={onClose}
                            onMouseDown={(e: MouseEvent) => {
                                e.preventDefault()
                                e.stopPropagation()
                            }}
                        />
                    </div>

                    <VC.TabBar className={css.tabBar}>
                        <Tooltip tooltip={t("groupsTabLabel")}>
                            <VC.Tab
                                id={PanelTab.Groups}
                                selectedId={activeTab}
                                onSelect={onTabSelect}
                            >
                                <VC.TintedIcon
                                    src={glyphIconSrc("Info")}
                                    className={css.tabIcon}
                                />
                            </VC.Tab>
                        </Tooltip>

                        <Tooltip tooltip={t("assignmentsTabLabel")}>
                            <VC.Tab
                                id={PanelTab.Assignments}
                                selectedId={activeTab}
                                onSelect={onTabSelect}
                            >
                                <VC.TintedIcon
                                    src={modIconSrc("service-buildings")}
                                    className={css.tabIcon}
                                />
                            </VC.Tab>
                        </Tooltip>

                        <Tooltip tooltip={<GameText label={VanillaLocale.visibility} />}>
                            <VC.Tab
                                id={PanelTab.Settings}
                                selectedId={activeTab}
                                onSelect={onTabSelect}
                            >
                                <VC.TintedIcon
                                    src={glyphIconSrc("EyeOpen")}
                                    className={css.tabIcon}
                                />
                            </VC.Tab>
                        </Tooltip>
                    </VC.TabBar>
                </div>

                <div className={css.panelContent}>
                    {activeTab !== PanelTab.Settings && (
                        <div className={css.actionSection}>
                            <GroupTypeSelector
                                value={filterType}
                                onChange={onFilterChange}
                                labels={typeLabels}
                                iconSrc={modIconSrc("FunnelFilter")}
                                optionIcons={kTypeIcons}
                                tooltip={filterTooltip}
                            />

                            {activeTab === PanelTab.Groups && (
                                <Tooltip tooltip={t("newGroupButtonTooltip")}>
                                    <Button
                                        variant="primary"
                                        className={css.newGroupButton}
                                        onSelect={onCreateGroup}
                                    >
                                        {t("newGroupButton")}
                                    </Button>
                                </Tooltip>
                            )}

                            {activeTab === PanelTab.Assignments && (
                                <Checkbox
                                    checked={hideAssigned}
                                    onChange={onHideAssignedChange}
                                    label={t("hideAssignedBuildingsLabel")}
                                    tooltip={hideAssignedTooltip}
                                    className={css.hideAssignedToggle}
                                />
                            )}
                        </div>
                    )}

                    <VC.TabNav
                        tabs={kTabOrder}
                        selectedTab={activeTab}
                        onSelect={onTabSelect}
                    >
                        <AutoNavigationScope
                            direction={NavigationDirection.Vertical}
                            allowLooping={true}
                        >
                            {activeTab === PanelTab.Groups && (
                                <GroupManagementTab
                                    filterType={filterType}
                                    className={css.list}
                                    onViewGroupDetails={onViewGroupDetails}
                                />
                            )}

                            {activeTab === PanelTab.Assignments && (
                                <BuildingAssignmentsTab
                                    className={css.list}
                                />
                            )}

                            {activeTab === PanelTab.Settings && (
                                <SettingsTab
                                    className={css.list}
                                />
                            )}
                        </AutoNavigationScope>
                    </VC.TabNav>
                </div>

                <div className={css.footer}>
                    <Checkbox
                        checked={showOverlay}
                        onChange={onShowOverlayChange}
                        label={t("showGroupOverlayLabel")}
                        className={css.areasToggleRow}
                    />

                    <Checkbox
                        checked={showServiceBuildings}
                        onChange={onShowServiceBuildingsChange}
                        label={t("showServiceBuildingsLabel")}
                        className={css.areasToggleRow}
                    />

                    <Checkbox
                        checked={areasVisible}
                        onChange={onAreasVisibleChange}
                        label={t("displayDistrictAreasLabel")}
                        className={css.areasToggleRow}
                    />
                </div>
            </div>
        </InputActionConsumer>
    )
}
