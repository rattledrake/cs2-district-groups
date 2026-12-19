import { CSSProperties, MouseEvent, useContext, useEffect, useRef, useState } from "react"

import { useValue } from "cs2/api"
import { InputActionConsumer } from "cs2/input"
import { ConfirmationDialog, DialogStack, FormattedParagraphs, Tooltip } from "cs2/ui"
import { entityEquals, entityKey } from "cs2/utils"

import { allowPoliciesForAllGroupTypes$, groupPolicies$, selectingGroup$, showOverlay$, showServiceBuildings$ } from "../bindings"
import { Checkbox } from "../components/Checkbox"
import { ColorPicker } from "../components/ColorPicker"
import { GameText } from "../components/GameText"
import { GroupTypeSelector } from "../components/GroupTypeSelector"
import { glyphIconSrc } from "../components/icons"
import { SelectDistrictsButton } from "../components/SelectDistrictsButton"
import { VC, VF, VT } from "../components/vanilla"
import { kGenericType, kGroupInfoPanelMaxWidth, kPanelWidth, kParksType, kTypeIcons, useIsTypeAvailable, useTypeLabels } from "../constants"
import { markdownRenderer } from "../shared"
import {
    clearFocusedGroup,
    deleteGroup,
    renameGroup,
    setFocusedGroup,
    setGroupColor,
    setGroupType,
    setShowOverlay,
    setShowServiceBuildings,
    toggleDistrictSelection,
} from "../triggers"
import { Group } from "../types"
import { VanillaLocale, useTranslation } from "../utils/locale"
import { logger } from "../utils/log"
import { TransitionPhase } from "../utils/useEnterExitPhase"

import { BuildingsTab } from "./BuildingsTab"
import { OverviewTab } from "./OverviewTab"
import { PoliciesTab } from "./PoliciesTab"
import css from "./index.module.scss"

const dangerIconStyle = { "--iconColor": "var(--negativeColor)" } as CSSProperties
const removeButtonStyle = { "height": "24rem", "width": "24rem" } as CSSProperties
const panelWidthStyle = { "minWidth": `${kPanelWidth}rem`, "maxWidth": `${kGroupInfoPanelMaxWidth}rem` } as CSSProperties

const stopMouseDown = (e: MouseEvent) => {
    e.preventDefault()
    e.stopPropagation()
}

enum GroupInfoTab {
    Overview = 0,
    Buildings = 1,
    Policies = 2,
}

const kTabOrder = [GroupInfoTab.Overview, GroupInfoTab.Buildings, GroupInfoTab.Policies]

interface GroupInfoPanelProps {
    group: Group
    onClose: () => void
    phase: TransitionPhase
}

// Detail view for a single district group; the name and identity color are editable here.
let lastGroupInfoTab = GroupInfoTab.Overview
export const GroupInfoPanel = ({ group, onClose, phase }: GroupInfoPanelProps) => {
    const t = useTranslation()
    const typeLabels = useTypeLabels()
    const isTypeAvailable = useIsTypeAvailable()
    const selectingGroup = useValue(selectingGroup$)
    const selectingDistricts = entityEquals(selectingGroup, group.entity)
    const showOverlay = useValue(showOverlay$)
    const showServiceBuildings = useValue(showServiceBuildings$)
    const policies = useValue(groupPolicies$)
    const allowPoliciesForAllGroupTypes = useValue(allowPoliciesForAllGroupTypes$)
    const restoreShowOverlay = useRef(showOverlay)
    const restoreShowServiceBuildings = useRef(showServiceBuildings)
    const [nameDraft, setNameDraft] = useState(group.name)
    const [nameFocused, setNameFocused] = useState(false)
    const [activeTab, setActiveTab] = useState(lastGroupInfoTab)
    const dialogStack = useContext(DialogStack)

    // Park policies are only ever set from Parks groups, so those never need the "all group types" setting on
    const hasPolicies = policies.length > 0
        && (allowPoliciesForAllGroupTypes || group.type === kGenericType || group.type === kParksType)
    const tabs = hasPolicies ? kTabOrder : kTabOrder.filter((tab) => tab !== GroupInfoTab.Policies)
    const selectedTab = tabs.includes(activeTab) ? activeTab : GroupInfoTab.Overview

    const deleteGroupTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[t("deleteGroupTooltipLine1"), t("deleteGroupTooltipLine2")]}
        />
    )

    const typePickerTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[
                t("typePickerTooltipLine1"),
                t("typePickerTooltipLine2"),
                t("typePickerTooltipLine3"),
                ...(isTypeAvailable(kParksType)
                    ? [t("typePickerTooltipLine4", { type: typeLabels[kParksType] })]
                    : []),
            ]}
        />
    )

    /*
        Deleting an unassigned group is pretty easy to recover from; deleting one
        that's actively managing a building's operating districts is not, so let's get the user to double confirm.
    */
    const handleDeleteGroup = () => {
        logger.debug(`Delete group clicked; entity:${entityKey(group.entity)}`)
        if (group.buildings.length === 0) {
            deleteGroup(group.entity)
            return
        }
        const deleteGroupMessage = t("deleteGroupConfirmMessage", {
            name: group.name,
            count: group.buildings.length,
        })
        dialogStack.showDialog(
            <ConfirmationDialog
                title={t("deleteGroupDialogTitle")}
                message={deleteGroupMessage}
                multiline={true}
                confirm={<GameText label={VanillaLocale.deleteAction} />}
                cancel={<GameText label={VanillaLocale.cancelAction} />}
                onConfirm={() => {
                    logger.debug(`Delete group confirmed; entity:${entityKey(group.entity)}`)
                    deleteGroup(group.entity)
                    dialogStack.closeAll()
                }}
                onCancel={() => {
                    logger.debug(`Delete group dialog dismissed; entity:${entityKey(group.entity)}`)
                    dialogStack.closeAll()
                }}
            />
        )
    }

    // display overlay and buildings together, since it's filtered to the group being inspected
    // we restore the original state when the panel dismisses
    useEffect(() => {
        logger.debug(`Forcing group overlay and service buildings on for the group info panel; prev_overlay:${restoreShowOverlay.current} prev_buildings:${restoreShowServiceBuildings.current}`)
        setShowOverlay(true)
        setShowServiceBuildings(true)

        return () => {
            logger.debug(`Restoring display toggles after leaving the group info panel; overlay:${restoreShowOverlay.current} buildings:${restoreShowServiceBuildings.current}`)
            setShowOverlay(restoreShowOverlay.current)
            setShowServiceBuildings(restoreShowServiceBuildings.current)
        }
    }, [])

    // notify when we present or dismiss a single group
    useEffect(() => {
        logger.debug(`Focusing overlay on group; entity:${entityKey(group.entity)}`)
        setFocusedGroup(group.entity)

        return () => {
            logger.debug(`Clearing overlay group focus; entity:${entityKey(group.entity)}`)
            clearFocusedGroup()
        }
    }, [group.entity])

    /*
        Stay in sync with external changes (e.g. our own rename echoing back through the binding)
        but never while the user is actively typing, or every binding refresh would clobber in-progress edits.
    */
    useEffect(() => {
        if (!nameFocused) {
            setNameDraft(group.name)
        }
    }, [group.name, nameFocused])

    const commitName = () => {
        setNameFocused(false)
        const trimmed = nameDraft.trim()
        if (trimmed.length === 0) {
            setNameDraft(group.name)
        } else if (trimmed !== group.name) {
            logger.debug(`Group renamed; entity:${entityKey(group.entity)} name:${trimmed}`)
            renameGroup(group.entity, trimmed)
        }
    }

    const onTabSelect = (tab: GroupInfoTab) => {
        logger.debug(`Group info tab changed; tab:${GroupInfoTab[tab]}`)
        lastGroupInfoTab = tab
        setActiveTab(tab)
    }

    const onShowOverlayAndBuildingsChange = (checked: boolean) => {
        logger.debug(`Show overlay and buildings toggled; show:${checked}`)
        setShowOverlay(checked)
        setShowServiceBuildings(checked)
    }

    const renderTab = () => {
        if (selectedTab === GroupInfoTab.Buildings) {
            return <BuildingsTab group={group} className={css.tabContent} />
        }

        if (selectedTab === GroupInfoTab.Policies) {
            return <PoliciesTab group={group} policies={policies} className={css.tabContent} />
        }

        return <OverviewTab group={group} className={css.tabContent} />
    }

    const handleClose = () => {
        if (selectingDistricts) {
            logger.debug(`Closing group info panel with active district selection, toggling off; entity:${entityKey(group.entity)}`)
            toggleDistrictSelection(group.entity)
        }
        onClose()
    }

    return (
        <InputActionConsumer actions={{ Close: handleClose, Back: handleClose }} ignoreFocusState={true}>
            <div className={`${css.panel} ${css[phase]}`} style={panelWidthStyle}>
                <div className={css.header}>
                    <div className={css.titleRow}>
                        <ColorPicker
                            value={group.color}
                            onChange={(color) => {
                                if (color == group.color) {
                                    return
                                }

                                logger.debug(`Group color changed; entity:${entityKey(group.entity)}`)
                                setGroupColor(group.entity, color)
                            }}
                            tooltip={t("groupColorTooltip")}
                            className={css.colorSwatch}
                        />

                        <Tooltip tooltip={<GameText label={VanillaLocale.editNameTooltip} />}>
                            <input
                                className={css.title}
                                value={nameDraft}
                                onFocus={() => setNameFocused(true)}
                                onChange={(e) => setNameDraft((e.target as HTMLInputElement).value)}
                                onBlur={commitName}
                                onKeyDown={(e) => {
                                    if (e.key === "Enter") {
                                        (e.target as HTMLInputElement).blur()
                                    }
                                }}
                            />
                        </Tooltip>

                        <VC.IconButton
                            tinted={true}
                            focusKey={VF.FOCUS_DISABLED}
                            src={VT.panel.closeIcon}
                            theme={VT.roundIconButton}
                            className={VT.panel.closeButton}
                            onSelect={handleClose}
                            onMouseDown={stopMouseDown}
                        />
                    </div>
                </div>

                <div className={css.content}>
                    <div className={css.actionSection}>
                        <GroupTypeSelector
                            className={css.typeSelector}
                            value={group.type}
                            onChange={(newType) => {
                                if (newType == group.type) {
                                    return
                                }

                                logger.debug(`Group type changed; entity:${entityKey(group.entity)} type:${newType}`)
                                setGroupType(group.entity, newType)
                            }}
                            labels={typeLabels}
                            iconSrc={kTypeIcons[group.type]}
                            optionIcons={kTypeIcons}
                            tooltip={typePickerTooltip}
                        />

                        <SelectDistrictsButton
                            groupType={group.type}
                            selected={selectingDistricts}
                            className={css.selectDistrictButton}
                            onSelect={() => {
                                logger.debug(`Toggle district selection clicked; entity:${entityKey(group.entity)}`)
                                toggleDistrictSelection(group.entity)
                            }}
                        />
                    </div>

                    <VC.TabBar className={css.tabBar}>
                        <VC.Tab
                            id={GroupInfoTab.Overview}
                            selectedId={selectedTab}
                            className={css.tab}
                            onSelect={onTabSelect}
                        >
                            {t("overviewTabLabel")}
                        </VC.Tab>

                        <VC.Tab
                            id={GroupInfoTab.Buildings}
                            selectedId={selectedTab}
                            className={css.tab}
                            onSelect={onTabSelect}
                        >
                            <GameText label={VanillaLocale.buildings} />
                        </VC.Tab>

                        {hasPolicies && (
                            <VC.Tab
                                id={GroupInfoTab.Policies}
                                selectedId={selectedTab}
                                className={css.tab}
                                onSelect={onTabSelect}
                            >
                                <GameText label={VanillaLocale.policiesTab} />
                            </VC.Tab>
                        )}
                    </VC.TabBar>

                    <VC.TabNav
                        tabs={tabs}
                        selectedTab={selectedTab}
                        onSelect={onTabSelect}
                    >
                        {renderTab()}
                    </VC.TabNav>
                </div>

                <div className={css.footer}>
                    <Tooltip tooltip={deleteGroupTooltip}>
                        <div className={css.deleteButtonHover}>
                            <VC.IconButton
                                tinted={true}
                                focusKey={VF.FOCUS_DISABLED}
                                src={glyphIconSrc("Garbage")}
                                className={VT.districtsSection.deleteButton}
                                style={{ ...dangerIconStyle, ...removeButtonStyle }}
                                onSelect={handleDeleteGroup}
                                onMouseDown={stopMouseDown}
                            />
                        </div>
                    </Tooltip>

                    <Checkbox
                        checked={showOverlay && showServiceBuildings}
                        onChange={onShowOverlayAndBuildingsChange}
                        label={t("showOverlayAndBuildingsLabel")}
                        className={css.toggleRow}
                    />
                </div>
            </div>
        </InputActionConsumer>
    )
}
