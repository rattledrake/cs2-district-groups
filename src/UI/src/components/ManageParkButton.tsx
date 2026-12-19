import { MouseEvent } from "react"

import { Tooltip } from "cs2/ui"
import { Entity, entityKey } from "cs2/utils"

import { showParkManagement } from "../triggers"
import { VanillaLocale } from "../utils/locale"
import { logger } from "../utils/log"

import { GameText } from "./GameText"
import { gameIconSrc } from "./icons"
import { VC, VF, VT } from "./vanilla"

const stopMouseDown = (e: MouseEvent) => {
    e.preventDefault()
    e.stopPropagation()
}

// Opens the game's Manage Park panel on one park district.
export const ManageParkButton = ({ park }: { park: Entity }) => (
    <Tooltip tooltip={<GameText label={VanillaLocale.manageParkTooltip} />}>
        <VC.IconButton
            tinted={false}
            focusKey={VF.FOCUS_DISABLED}
            theme={VT.actionButton}
            src={gameIconSrc("ParksAndRecreation")}
            onSelect={() => {
                logger.debug(`Manage park clicked; entity:${entityKey(park)}`)
                showParkManagement(park)
            }}
            onMouseDown={stopMouseDown}
        />
    </Tooltip>
)
