import { CSSProperties } from "react"

import { Icon } from "cs2/ui"

import { kParksType } from "../constants"
import { useTranslation } from "../utils/locale"

import { dlcIconSrc, gameIconSrc } from "./icons"
import { VT } from "./vanilla"

import css from "./SelectDistrictsButton.module.scss"

// Toggles district-picking mode for a group; `selected` reflects whether it's currently active.
export const SelectDistrictsButton = (props: {
    groupType: number;
    selected: boolean;
    onSelect: () => void;
    style?: CSSProperties;
    className?: string;
}) => {
    const t = useTranslation()

    return (
        <button
            className={[VT.sectionPrimaryButton.button, css.selectDistrictsButton, props.className, props.selected ? "selected" : ""]
                .filter(Boolean).join(" ")}
            style={props.style}
            onClick={props.onSelect}
        >
            <Icon className={VT.sectionPrimaryButton.icon} src={props.groupType === kParksType ? dlcIconSrc("ParkDistrictTool") : gameIconSrc("Districts")} />
            <span className={VT.sectionPrimaryButton.label}>{t("selectDistrictsButton")}</span>
        </button>
    )
}
