import { useMemo } from "react"

import { useValue } from "cs2/api"
import { Entity, entityKey } from "cs2/utils"

import { groupStats$ } from "../bindings"
import { kNoValue } from "../constants"
import { GroupStats } from "../types"

// Stands in for a group whose figures haven't arrived yet, so every readout shows its placeholder.
const noGroupStats = (entity: Entity): GroupStats => ({
    entity,
    population: kNoValue,
    happiness: kNoValue,
    wealth: kNoValue,
    income: kNoValue,
    eligible: kNoValue,
    enrolled: kNoValue,
    crimeChance: kNoValue,
    fireRisk: kNoValue,
    health: kNoValue,
    activePatients: kNoValue,
    deathsPerDay: kNoValue,
    garbageGeneration: kNoValue,
    mailGeneration: kNoValue,
    touristAppeal: kNoValue,
    monthlyVisitors: kNoValue,
    parkRating: kNoValue,
    members: [],
    buildings: [],
})

// Looks up any group's figures, keeping stats sweeping for as long as the caller is mounted.
export const useGroupStatsLookup = (): ((group: Entity) => GroupStats) => {
    const stats = useValue(groupStats$)
    const byGroup = useMemo(
        () => new Map(stats.map((entry) => [entityKey(entry.entity), entry])),
        [stats]
    )
    return (group) => byGroup.get(entityKey(group)) ?? noGroupStats(group)
}

// One group's figures, keeping stats sweeping for as long as the caller is mounted.
export const useGroupStats = (group: Entity): GroupStats => useGroupStatsLookup()(group)
