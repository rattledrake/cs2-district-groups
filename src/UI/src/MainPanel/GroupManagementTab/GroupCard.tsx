import { CSSProperties, MouseEvent, useContext, useState } from "react"

import { trigger } from "cs2/api"
import { LocalizedNumber, LocalizedString, Unit } from "cs2/l10n"
import { ConfirmationDialog, DialogStack, FormattedParagraphs, Tooltip } from "cs2/ui"
import { entityKey } from "cs2/utils"

import { GameText } from "../../components/GameText"
import { gameIconSrc, glyphIconSrc, modIconSrc } from "../../components/icons"
import { MetadataItem } from "../../components/MetadataItem"
import { SelectDistrictsButton } from "../../components/SelectDistrictsButton"
import { VC, VF, VT } from "../../components/vanilla"
import { districtsLabel } from "../../constants"
import { cardStats, groupCapacity } from "../../groupStats/cards"
import { colorToCss, markdownRenderer } from "../../shared"
import { deleteGroup, removeMember, toggleDistrictSelection } from "../../triggers"
import { Group, GroupStats } from "../../types"
import { VanillaLocale, useTranslation } from "../../utils/locale"
import { logger } from "../../utils/log"
import { useEnterExitPhase } from "../../utils/useEnterExitPhase"

import css from "./GroupCard.module.scss"

const kExpandDurationMs = 250
const kBackgroundTintAlpha = 0.13
const kDividerTintAlpha = 0.5

// Tints the garbage icon on the group-level delete action to flag it as the
// harder-to-reverse one; the per-member remove below stays neutral.
const dangerIconStyle = { "--iconColor": "var(--negativeColor)" } as CSSProperties
const removeButtonStyle = { "height": "24rem", "width": "24rem" } as CSSProperties

const stopMouseDown = (e: MouseEvent) => {
    e.preventDefault()
    e.stopPropagation()
}

interface GroupCardProps {
    group: Group
    stats: GroupStats
    selectingDistricts: boolean
    onViewDetails: () => void
}

// One group's row in the manager, reading out whatever its own service type has to say about it.
export const GroupCard = ({ group, stats, selectingDistricts, onViewDetails }: GroupCardProps) => {
    const t = useTranslation()
    const [expanded, setExpanded] = useState(false)
    const { phase: expandPhase, mounted: expandedContentMounted } = useEnterExitPhase(
        expanded,
        kExpandDurationMs
    )
    const dialogStack = useContext(DialogStack)

    const deleteGroupTooltip = (
        <FormattedParagraphs
            renderer={markdownRenderer}
            text={[t("deleteGroupTooltipLine1"), t("deleteGroupTooltipLine2")]}
        />
    )

    const identityColor = colorToCss(group.color)
    const dividerTint = colorToCss(group.color, kDividerTintAlpha)
    const backgroundTint = colorToCss(group.color, kBackgroundTintAlpha)
    const backgroundTintStyle: CSSProperties = {
        backgroundImage: `linear-gradient(${backgroundTint}, ${backgroundTint})`,
    }

    // Deleting an unassigned group is pretty easy to recover from; deleting one
    // that's actively managing a building's operating districts is not, so let's get the user to double confirm
    const handleDeleteGroup = () => {
        logger.debug(`Delete group clicked; entity:${entityKey(group.entity)}`)
        if (group.buildingCount === 0) {
            deleteGroup(group.entity)
            return
        }
        const deleteGroupMessage = t("deleteGroupConfirmMessage", {
            name: group.name,
            count: group.buildingCount,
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

    const sortedMembers = [...stats.members].sort((a, b) => a.name.localeCompare(b.name))

    // What the group's own buildings add up to, which its type's demand figures are weighed against.
    const capacity = groupCapacity(stats.buildings)

    const toggleExpanded = () => {
        const next = !expanded

        if (!next && selectingDistricts) {
            logger.debug(`Collapsing group card with active district selection, toggling off; entity:${entityKey(group.entity)}`)
            toggleDistrictSelection(group.entity)
        }
        setExpanded(next)
    }

    return (
        <div className={css.groupCard}>
            <div className={css.colorStripe} style={{ backgroundColor: identityColor }} />

            <div className={css.cardBody}>
                <div style={backgroundTintStyle}>
                    <div className={css.groupDetailRow}>
                        <VC.IconButton
                            tinted={true}
                            focusKey={VF.FOCUS_DISABLED}
                            src={glyphIconSrc(expanded ? "ThickStrokeArrowDown" : "ThickStrokeArrowRight")}
                            theme={VT.roundIconButton}
                            className={css.rowIconButton}
                            onSelect={toggleExpanded}
                            onMouseDown={stopMouseDown}
                        />

                        <span className={css.groupName}>{group.name}</span>

                        <div className={css.viewDetailsLink}>
                            <VC.InfoLink
                                onSelect={() => {
                                    logger.debug(`View group details clicked; entity:${entityKey(group.entity)}`)
                                    onViewDetails()
                                }}
                            >
                                <LocalizedString
                                    id={VanillaLocale.details.id}
                                    fallback={VanillaLocale.details.fallback}
                                />
                            </VC.InfoLink>
                        </div>
                    </div>

                    <div className={css.metadataRow}>
                        <div className={css.metadataItems}>
                            <MetadataItem
                                icon={gameIconSrc("AreasCategory")}
                                value={<LocalizedNumber value={group.memberCount} unit={Unit.Integer} />}
                                tooltip={<GameText label={districtsLabel(group.type)} />}
                            />
                            <MetadataItem
                                icon={modIconSrc("building")}
                                value={<LocalizedNumber value={group.buildingCount} unit={Unit.Integer} />}
                                tooltip={t("metadataBuildingsTooltip")}
                            />
                            {cardStats(group.type).map((stat, index) => (
                                <MetadataItem
                                    key={index}
                                    icon={stat.icon}
                                    tinted={stat.tinted}
                                    value={stat.render(stats, capacity)}
                                    tooltip={stat.tooltip(stats, capacity)}
                                />
                            ))}
                        </div>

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
                    </div>
                </div>

                {expandedContentMounted && (
                    <div className={`${css.expandableContent} ${css[expandPhase]}`} style={{ borderTopColor: dividerTint }}>
                        <div className={css.memberList}>
                            {sortedMembers.map((member) => (
                                <div className={css.memberRow} key={entityKey(member.entity)}>
                                    <div className={css.memberName}>{member.name}</div>

                                    <div className={css.viewDetailsLink}>
                                        <VC.InfoLink
                                            onSelect={() => {
                                                logger.debug(`View district details clicked; entity:${entityKey(group.entity)} member:${entityKey(member.entity)}`)
                                                trigger("selectedInfo", "selectEntity", member.entity)
                                            }}
                                        >
                                            <LocalizedString
                                                id={VanillaLocale.details.id}
                                                fallback={VanillaLocale.details.fallback}
                                            />
                                        </VC.InfoLink>
                                    </div>

                                    <Tooltip tooltip={t("removeMemberTooltip")}>
                                        <div className={css.deleteButtonHover}>
                                            <VC.IconButton
                                                tinted={true}
                                                focusKey={VF.FOCUS_DISABLED}
                                                src={glyphIconSrc("Trash")}
                                                className={`${VT.districtsSection.deleteButton} ${css.memberDeleteButton}`}
                                                style={removeButtonStyle}
                                                onSelect={() => {
                                                    logger.debug(`Remove member clicked; entity:${entityKey(group.entity)} member:${entityKey(member.entity)}`)
                                                    removeMember(group.entity, member.entity)
                                                }}
                                                onMouseDown={stopMouseDown}
                                            />
                                        </div>
                                    </Tooltip>
                                </div>
                            ))}
                        </div>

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
                )}
            </div>
        </div>
    )
}
