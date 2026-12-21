import { useValue } from "cs2/api"
import { Scrollable } from "cs2/ui"
import { Entity, entityEquals, entityKey } from "cs2/utils"

import { groups$, selectingGroup$ } from "../../bindings"
import { useGroupStatsLookup } from "../../groupStats/useGroupStats"
import { useTranslation } from "../../utils/locale"

import { GroupCard } from "./GroupCard"

interface GroupManagementTabProps {
    filterType: number
    className?: string
    onViewGroupDetails: (entity: Entity) => void
}

export const GroupManagementTab = ({ filterType, className, onViewGroupDetails }: GroupManagementTabProps) => {
    const t = useTranslation()
    const groups = useValue(groups$)
    const statsOf = useGroupStatsLookup()
    const selectingGroup = useValue(selectingGroup$)

    const displayedGroups = groups
        .filter((g) => g.type === filterType)
        .sort((a, b) => a.name.localeCompare(b.name))

    return (
        <Scrollable
            vertical={true}
            trackVisibility="reserve"
            className={className}
        >
            {groups.length === 0 && (
                <div>{t("noGroupsYet")}</div>
            )}

            {groups.length > 0 && displayedGroups.length === 0 && (
                <div>{t("noGroupsMatchFilter")}</div>
            )}

            {displayedGroups.map((group) => (
                <GroupCard
                    key={entityKey(group.entity)}
                    group={group}
                    stats={statsOf(group.entity)}
                    selectingDistricts={entityEquals(selectingGroup, group.entity)}
                    onViewDetails={() => onViewGroupDetails(group.entity)}
                />
            ))}
        </Scrollable>
    )
}
