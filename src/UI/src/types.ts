import { Color } from "cs2/bindings"
import { Entity } from "cs2/utils"

// A district that belongs to a group, with the per-district numbers its overview row shows
export interface DistrictMember extends ResidentStats {
    entity: Entity
    name: string
}

/*
    The resident figures a district, or a whole group, reads out.

    Every figure arrives for every group type, since a bound type's shape can't vary between instances.
    
    A figure the sweep had nothing to work out arrives as `kNoValue`.
*/
export interface ResidentStats {
    population: number
    happiness: number
    wealth: number
    income: number
    // Residents who could enter the group's own school level, rounded up from summed probabilities
    eligible: number
    // Residents already enrolled at the group's own school level - a subset of eligible
    enrolled: number
    // Average crime accumulation, as a whole percent of the game's own maximum
    crimeChance: number
    // Average fire hazard, on vanilla's own 0-100 scale
    fireRisk: number
    // Average settled-resident health, on vanilla's own 0-100 scale
    health: number
    // Residents currently occupying a hospital patient slot somewhere in the city
    activePatients: number
    // Residents the district loses in a day, rounded up from summed chances
    deathsPerDay: number
    // Garbage the district's own buildings generate per day
    garbageGeneration: number
    // Mail waiting to be sent or received across the district's mail-producing buildings
    mailGeneration: number
    // How strongly the buildings in a park district draw tourists to the city
    touristAppeal: number
    // Average visits a month to a park district, by tourists and residents alike
    monthlyVisitors: number
    // Average visitor rating out of five stars, across the park districts that have one
    parkRating: number
}

// A service building assigned to a group, with the per-building numbers its buildings row shows
export interface AssignedBuilding {
    entity: Entity
    name: string
    type: number
    // Whole-percent efficiency, or kNoValue when the building reports none
    efficiency: number
    // Places taken, or kNoValue when the building has no such places to report
    occupants: number
    // Places there are, with installed upgrades folded in; kNoValue likewise
    capacity: number
    // What the building works through in a day, with installed upgrades folded in; kNoValue for a type with no throughput
    processingCapacity: number
    // Locale id for the asset's display name (e.g. "Assets.NAME[PoliceStation01]"),
    // with the raw prefab name as the fallback when nothing resolves it.
    assetNameId: string
    assetName: string
}

// A service building of the currently filtered type, with the assignment state its row needs
export interface ServiceBuilding {
    entity: Entity
    name: string
    type: number
    hasAssignment: boolean
    assignedGroup: Entity
    assignedGroupName: string
    // Locale id for the asset's display name (e.g. "Assets.NAME[PoliceStation01]"),
    // with the raw prefab name as the fallback when nothing resolves it.
    assetNameId: string
    assetName: string
}

// The adjustable value a policy carries on top of being switched on or off
export interface PolicySlider {
    min: number
    max: number
    default: number
    step: number
    // A cs2/l10n Unit name, or "" when the game reports none for the policy
    unit: string
}

// How one member district has a policy set, as its row inside an expanded policy reads it
export interface DistrictPolicyState {
    entity: Entity
    name: string
    active: boolean
    // The value the district carries; only meaningful when the policy has a slider
    value: number
}

// A district policy, with how every district of the focused group currently has it set
export interface GroupPolicy {
    // The policy prefab, which is what every policy write names as its subject
    entity: Entity
    // The hash the game keys Policy.TITLE and Policy.DESCRIPTION on
    id: string
    icon: string
    slider: PolicySlider | null
    // Empty when no group is focused, or when the focused group has no districts
    districts: DistrictPolicyState[]
}

export interface Group extends ResidentStats {
    entity: Entity
    name: string
    type: number
    color: Color
    members: DistrictMember[]
    buildings: AssignedBuilding[]
}
