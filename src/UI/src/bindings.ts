import { bindValue } from "cs2/api"
import { Entity } from "cs2/utils"

import mod from "../mod.json"

import { Group, GroupPolicy, GroupPolicyState, GroupStats, ServiceBuilding } from "./types"

// Every binding the C# side exposes to the UI.

// Every group, in creation order
export const groups$ = bindValue<Group[]>(mod.id, "groups", [])

// Every group's figures, which keep a stats sweep running for as long as anything subscribes
export const groupStats$ = bindValue<GroupStats[]>(mod.id, "groupStats", [])

// Every service building that can carry a group assignment
export const serviceBuildings$ = bindValue<ServiceBuilding[]>(mod.id, "serviceBuildings", [])

// Every district policy the focused group's kind of district can carry
export const groupPolicies$ = bindValue<GroupPolicy[]>(mod.id, "groupPolicies", [])

// How each district of the focused group has every one of those policies set
export const groupPolicyStates$ = bindValue<GroupPolicyState[]>(mod.id, "groupPolicyStates", [])

// Whether any group type can set district policies, or only Civic and Parks groups
export const allowPoliciesForAllGroupTypes$ = bindValue<boolean>(mod.id, "allowPoliciesForAllGroupTypes", false)

// The group whose district selection is currently active, or the null entity when none is
export const selectingGroup$ = bindValue<Entity>(mod.id, "selectingGroup", { index: 0, version: 0 })

// Display toggles
export const showOverlay$ = bindValue<boolean>(mod.id, "showOverlay", true)
export const showServiceBuildings$ = bindValue<boolean>(mod.id, "showServiceBuildings", false)
export const areasVisible$ = bindValue<boolean>(mod.id, "areasVisible", false)

// How the overlay is drawn, saved as mod settings so they carry across every city
export const overlayEnableGroupLabels$ = bindValue<boolean>(mod.id, "overlayEnableGroupLabels", true)
export const overlayGroupLabelOrder$ = bindValue<number>(mod.id, "overlayGroupLabelOrder", 0)
export const overlayGroupLabelScalePercent$ = bindValue<number>(mod.id, "overlayGroupLabelScalePercent", 200)
export const overlayFillSaturationPercent$ = bindValue<number>(mod.id, "overlayFillSaturationPercent", 60)
export const overlayBorderWidth$ = bindValue<number>(mod.id, "overlayBorderWidth", 15)
export const overlayBorderTransparency$ = bindValue<number>(mod.id, "overlayBorderTransparency", 0)
export const overlayDesaturationPercent$ = bindValue<number>(mod.id, "overlayDesaturationPercent", 80)

// True while the overlay is actually on screen, which C# can revoke out from under us
export const overlayVisible$ = bindValue<boolean>(mod.id, "overlayVisible", false)

// The district area tool wants the same screen space our panel occupies
export const areaToolActive$ = bindValue<boolean>(mod.id, "areaToolActive", false)

// Every other reason C# has decided our panel doesn't belong on screen right now
export const shouldDismissPanel$ = bindValue<boolean>(mod.id, "shouldDismissPanel", false)

// True when the currently selected entity has an active district-group assignment
export const selectedBuildingHasGroupAssignment$ = bindValue<boolean>(
    mod.id,
    "selectedBuildingHasGroupAssignment",
    false
)

// Whether the city has unlocked the mod, or the player has chosen not to wait for that
export const modIconVisible$ = bindValue<boolean>(mod.id, "modIconVisible", false)

// Whether the player owns the DLC that park districts come with
export const ownsParkAdventures$ = bindValue<boolean>(mod.id, "ownsParkAdventures", false)

// True only in a Debug build of the C# side
export const isDebugBuild$ = bindValue<boolean>(mod.id, "isDebugBuild", false)

// Whether the C# log is accepting Debug-level entries, so the UI can drop its own before sending them
export const debugLogging$ = bindValue<boolean>(mod.id, "debugLogging", false)
