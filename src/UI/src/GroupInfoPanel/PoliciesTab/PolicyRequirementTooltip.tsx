import { LocalizedFraction, LocalizedNumber, Unit } from "cs2/l10n"

import { GameText } from "../../components/GameText"
import { VC } from "../../components/vanilla"
import { GroupPolicy } from "../../types"
import { VanillaLocale } from "../../utils/locale"

import css from "./index.module.scss"

interface PolicyRequirementTooltipProps {
    policy: GroupPolicy
    // How many visitors one district has welcomed; left out when speaking for the whole group
    visitors?: number
}

// What is still missing before a policy can be switched on.
export const PolicyRequirementTooltip = ({ policy, visitors }: PolicyRequirementTooltipProps) => (
    <div>
        {policy.locked && <VC.Requirements requirements={policy.requirements} />}

        {policy.minVisitors > 0 && (
            <div className={css.visitorRequirement}>
                <GameText label={VanillaLocale.visitorsWelcomed} />

                <div className={css.visitorCount}>
                    {visitors === undefined ? (
                        <LocalizedNumber value={policy.minVisitors} unit={Unit.Integer} />
                    ) : (
                        <LocalizedFraction
                            value={Math.min(visitors, policy.minVisitors)}
                            total={policy.minVisitors}
                            unit={Unit.Integer}
                        />
                    )}
                </div>
            </div>
        )}
    </div>
)
