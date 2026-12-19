import { useState } from "react"

import { LocalizedNumber, Unit } from "cs2/l10n"
import { Scrollable } from "cs2/ui"
import { entityKey } from "cs2/utils"

import { GameText } from "../../components/GameText"
import { VC, getPolicySections } from "../../components/vanilla"
import { Group, GroupPolicy, PolicySection } from "../../types"
import { VanillaLabel, VanillaLocale, useTranslation } from "../../utils/locale"
import { logger } from "../../utils/log"

import { PolicyRow } from "./PolicyRow"
import css from "./index.module.scss"

interface PoliciesTabProps {
    group: Group
    policies: GroupPolicy[]
    className?: string
}

// Lists every district policy the game has, set for the group at once or district by district.
export const PoliciesTab = ({ group, policies, className }: PoliciesTabProps) => {
    const t = useTranslation()
    const [expanded, setExpanded] = useState<string[]>([])

    if (group.members.length === 0) {
        return <div className={`${css.empty} ${className ?? ""}`}>{t("noDistrictsInGroup")}</div>
    }

    const onToggleExpanded = (policy: GroupPolicy) => {
        const isExpanded = expanded.includes(policy.id)
        logger.debug(`Policy row expansion toggled; policy:${policy.id} expanded:${!isExpanded}`)
        setExpanded(
            isExpanded ? expanded.filter((id) => id !== policy.id) : [...expanded, policy.id]
        )
    }

    const renderPolicy = (policy: GroupPolicy) => (
        <PolicyRow
            key={policy.id}
            group={group}
            policy={policy}
            expanded={expanded.includes(policy.id)}
            onToggleExpanded={() => onToggleExpanded(policy)}
        />
    )

    const sections = getPolicySections(policies)
    const hasExclusiveGroups = policies.some((policy) => policy.exclusiveGroup !== null)

    const renderGroup = (grouped: GroupPolicy[]) =>
        grouped[0].exclusiveGroup !== null ? (
            <VC.ExclusivePolicyGroup
                key={entityKey(grouped[0].exclusiveGroup)}
                className={css.exclusiveGroup}
                policies={grouped}
                gapPosition="top"
                renderPolicy={renderPolicy}
            />
        ) : (
            <div key={grouped[0].id} className={hasExclusiveGroups ? css.indented : ""}>
                {grouped.map(renderPolicy)}
            </div>
        )

    const renderSubsection = (label: VanillaLabel, level: number, groups: GroupPolicy[][]) =>
        groups.length > 0 && (
            <>
                <div className={`${css.subsectionHeading} ${hasExclusiveGroups ? css.indented : ""}`}>
                    <GameText label={label} args={{ LEVEL: <LocalizedNumber value={level} unit={Unit.Integer} /> }} />
                </div>

                {groups.map(renderGroup)}
            </>
        )

    const renderSection = ({ level, groups }: PolicySection) => {
        if (level === undefined) {
            return groups.map(renderGroup)
        }

        const isPerk = (grouped: GroupPolicy[]) => grouped[0].exclusiveGroup !== null

        return (
            <>
                {renderSubsection(VanillaLocale.policyPerkHeading, level, groups.filter(isPerk))}
                {renderSubsection(
                    VanillaLocale.policyPoliciesHeading,
                    level,
                    groups.filter((grouped) => !isPerk(grouped))
                )}
            </>
        )
    }

    return (
        <div className={`${css.tab} ${className ?? ""}`}>
            <Scrollable vertical={true} trackVisibility="reserve" className={css.list}>
                {sections.map((section) => (
                    <div key={section.key}>
                        {section.heading && <div className={css.sectionHeading}>{section.heading}</div>}
                        {renderSection(section)}
                    </div>
                ))}
            </Scrollable>
        </div>
    )
}
