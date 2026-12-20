import { useEffect, useRef, useState } from "react"

import { useValue } from "cs2/api"
import { game, infoview } from "cs2/bindings"
import { Button, FormattedParagraphs, Tooltip } from "cs2/ui"
import { Entity, entityEquals, entityKey } from "cs2/utils"

import {
    areaToolActive$,
    groups$,
    modIconVisible$,
    overlayVisible$,
    selectingGroup$,
    shouldDismissPanel$,
} from "../bindings"
import { kGroupInfoPanelMaxWidth, kIconStylePaths, kPanelWidth } from "../constants"
import { useGroupInspectionRequests } from "../inspectGroup"
import { markdownRenderer } from "../shared"
import { setOverlay, toggleDistrictSelection } from "../triggers"
import { useTranslation } from "../utils/locale"
import { logger } from "../utils/log"
import { useEnterExitPhase } from "../utils/useEnterExitPhase"
import { GroupInfoPanel } from "GroupInfoPanel"
import { MainPanel } from "MainPanel"

import css from "./index.module.scss"

const kFadeDurationMs = 150
const kDetailsSwapDurationMs = 120
// The type name the game gives its Manage Park panel
const kParkManagementPanel: string = "Game.UI.InGame.ParkManagementPanel"

interface PanelBodyProps {
    onClose: () => void
    // Reports the group whose details are on screen, or null for the group list
    onViewedGroupChange: (group: Entity | null) => void
    // The group whose details to open on, or null when the player opened the panel themselves.
    inspectRequest: Entity | null
    onInspectRequestHandled: () => void
}

// Whichever group's details the player last chose to view takes over the whole panel shell,
// in place of MainPanel, until they close it and land back on the group list.
const PanelBody = ({ onClose, onViewedGroupChange, inspectRequest, onInspectRequestHandled }: PanelBodyProps) => {
    const groups = useValue(groups$)
    const [viewingGroupEntity, setViewingGroupEntity] = useState<Entity | null>(null)
    const [detailsVisible, setDetailsVisible] = useState(false)
    const { phase, mounted: detailsMounted } = useEnterExitPhase(detailsVisible, kDetailsSwapDurationMs)

    // Only forget which group we were viewing once its exit transition has actually
    // finished, so GroupInfoPanel keeps the data it needs to render while fading out.
    useEffect(() => {
        if (!detailsMounted) {
            setViewingGroupEntity(null)
        }
    }, [detailsMounted])

    const viewingGroup = viewingGroupEntity !== null
        ? groups.find((g) => entityEquals(g.entity, viewingGroupEntity))
        : undefined

    const showingDetails = detailsMounted && viewingGroup !== undefined

    useEffect(() => {
        onViewedGroupChange(showingDetails ? viewingGroupEntity : null)
    }, [showingDetails, viewingGroupEntity])

    const openDetails = (entity: Entity) => {
        setViewingGroupEntity(entity)
        setDetailsVisible(true)
    }

    // An Inspect action names the group up front, so skip past the group list straight to its details.
    useEffect(() => {
        if (inspectRequest === null) {
            return
        }
        openDetails(inspectRequest)
        onInspectRequestHandled()
    }, [inspectRequest])

    return showingDetails ? (
        <GroupInfoPanel group={viewingGroup} onClose={() => setDetailsVisible(false)} phase={phase} />
    ) : (
        <MainPanel onClose={onClose} onViewGroupDetails={openDetails} />
    )
}

/*

    The panel shell stays permanently mounted for the fade transition, but
    MainPanel (and the Dropdown/Tooltip it contains) is unmounted after
    the fade-out completes and freshly remounted on every open.

    This avoids Dropdown/Tooltip ever initializing their hover
    wiring while an ancestor is opacity:0/pointer-events:none — the state
    that broke the filter's tooltip when the content stayed mounted
    through the very first (hidden) render.
*/

export const GroupManager = () => {
    const t = useTranslation()
    const [open, setOpen] = useState(false)
    const activeGamePanel = useValue(game.activeGamePanel$)
    const managingPark = activeGamePanel?.__Type === kParkManagementPanel
    const { phase, mounted: contentMounted } = useEnterExitPhase(open && !managingPark, kFadeDurationMs)
    const areaToolActive = useValue(areaToolActive$)
    const modIconVisible = useValue(modIconVisible$)
    const overlayVisible = useValue(overlayVisible$)
    const selectingGroup = useValue(selectingGroup$)
    const shouldDismissPanel = useValue(shouldDismissPanel$)
    const iconPath = kIconStylePaths[open ? 0 : 1]
    const dismissedByAreaTool = useRef(false)
    const [viewedGroup, setViewedGroup] = useState<Entity | null>(null)
    const [inspectRequest, setInspectRequest] = useState<Entity | null>(null)

    const openPanel = () => {
        logger.debug("Panel opened;")

        // An explicit open supersedes any pending area-tool restore, and the setOverlay
        // below cancels the area tool anyway - which would otherwise trip that restore.
        dismissedByAreaTool.current = false
        setOpen(true)

        // Also what stands down the active tool and the vanilla info panel on the C# side
        setOverlay(true)

        // We occupy the same corner as the Info Views menu - dismiss it so they don't overlap.
        infoview.closeInfoviewMenu()
    }

    const closePanel = () => {
        logger.debug("Panel closed;")
        setOpen(false)
        setOverlay(false)

        // we don't want to leave the player in a weird tool state after dismissing our UI
        if (!entityEquals(selectingGroup, { index: 0, version: 0 })) {
            logger.debug("Dismissing UI with active district selection, toggling off;")
            toggleDistrictSelection(selectingGroup)
        }
    }

    const togglePanel = () => (open ? closePanel() : openPanel())

    useGroupInspectionRequests((group) => {
        logger.debug(`Group inspection requested from the info panel; entity:${entityKey(group)}`)
        setInspectRequest(group)
        if (!open) {
            openPanel()
        }
    })

    // The district area tool shares the same screen space our panel occupies.
    // If it opens while we're displaying our UI, we want to dismiss until the player is done.
    // Then restore our UI, because they may want to do something with the areas they just painted.
    useEffect(() => {
        if (areaToolActive) {
            if (open) {
                dismissedByAreaTool.current = true
                closePanel()
            }
        } else if (dismissedByAreaTool.current) {
            dismissedByAreaTool.current = false
            openPanel()
        }
    }, [areaToolActive])

    // Every other reason our panel doesn't belong on screen right now
    // Unlike the area tool, this is likely not a temporary detour worth restoring our panel after.
    const wasDismissRequested = useRef(shouldDismissPanel)
    const wasOverlayVisible = useRef(overlayVisible)
    useEffect(() => {
        const dismissRequested = shouldDismissPanel && !wasDismissRequested.current
        // C# forced the overlay off out from under us, e.g. loading into another city
        const overlayForcedOff = !overlayVisible && wasOverlayVisible.current

        wasDismissRequested.current = shouldDismissPanel
        wasOverlayVisible.current = overlayVisible

        if (open && (dismissRequested || overlayForcedOff)) {
            closePanel()
        }
    }, [shouldDismissPanel, overlayVisible])

    /*
        The Manage Park panel covers the same part of the screen and answers the same close actions, so ours
        hides for as long as it is up. The player usually got there from a group's details, so that is where
        they land again afterwards.
    */
    const wasManagingPark = useRef(managingPark)
    useEffect(() => {
        const finishedManaging = wasManagingPark.current && !managingPark
        wasManagingPark.current = managingPark

        if (open && finishedManaging) {
            logger.debug("Panel restored after managing a park;")
            setInspectRequest(viewedGroup)
        }
    }, [managingPark])

    const panelToggleTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[t("toggleTooltipTitle"), t("toggleTooltipBody")]}
        />
    )

    return (
        <>
            {modIconVisible &&
                <Tooltip tooltip={panelToggleTooltip}>
                    <Button
                        variant="floating"
                        src={iconPath}
                        tinted={!open}
                        selected={open}
                        onSelect={togglePanel}
                    />
                </Tooltip>
            }

            <div
                className={`${css.panelShell} ${css[phase]}`}
                style={{ width: `${viewedGroup !== null ? kGroupInfoPanelMaxWidth : kPanelWidth}rem` }}
            >
                {contentMounted &&
                    <PanelBody
                        onClose={closePanel}
                        onViewedGroupChange={setViewedGroup}
                        inspectRequest={inspectRequest}
                        onInspectRequestHandled={() => setInspectRequest(null)}
                    />
                }
            </div>
        </>
    )
}
