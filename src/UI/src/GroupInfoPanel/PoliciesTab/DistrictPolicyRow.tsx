import { entityKey } from "cs2/utils"

import { Checkbox } from "../../components/Checkbox"
import { setDistrictPolicyActive, setDistrictPolicyValue } from "../../triggers"
import { DistrictPolicyState, GroupPolicy } from "../../types"
import { useTranslation } from "../../utils/locale"
import { logger } from "../../utils/log"

import { PolicyRequirementTooltip } from "./PolicyRequirementTooltip"
import { PolicyValueSlider } from "./PolicyValueSlider"
import css from "./index.module.scss"

interface DistrictPolicyRowProps {
    policy: GroupPolicy
    district: DistrictPolicyState
}

// One member district's own setting for a policy, listed when its policy row is expanded.
export const DistrictPolicyRow = ({ policy, district }: DistrictPolicyRowProps) => {
    const t = useTranslation()
    const mustStayActive = district.active && policy.exclusiveRequired

    const onToggle = (active: boolean) => {
        logger.debug(`District policy toggled; district:${entityKey(district.entity)} policy:${policy.id} active:${active}`)
        setDistrictPolicyActive(district.entity, policy.entity, active)
    }

    const onValue = (value: number) => {
        logger.debug(`District policy value changed; district:${entityKey(district.entity)} policy:${policy.id} value:${value}`)
        setDistrictPolicyValue(district.entity, policy.entity, value)
    }

    const tooltip = !district.available
        ? <PolicyRequirementTooltip policy={policy} visitors={district.visitors} />
        : mustStayActive ? t("requiredPolicyTooltip") : undefined

    return (
        <div className={css.districtRow}>
            <div className={css.districtHeader}>
                <Checkbox
                    checked={district.active}
                    onChange={onToggle}
                    label={district.name}
                    disabled={!district.available || mustStayActive}
                    tooltip={tooltip}
                    className={`${css.districtToggle} ${district.available ? "" : css.unavailable}`}
                />

                <div className={css.caretSpacer} />
            </div>

            {policy.slider !== null && district.active && (
                <PolicyValueSlider slider={policy.slider} value={district.value} onCommit={onValue} />
            )}
        </div>
    )
}
