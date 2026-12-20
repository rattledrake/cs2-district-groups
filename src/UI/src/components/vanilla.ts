import { getModule } from "cs2/modding"

import { GroupPolicy, PolicySection } from "../types"

// Central registry of vanilla game UI pieces pulled out of the game's own
// module registry - components/classnames/focus keys that aren't exported
// from the public cs2/ui package. Consolidating the getModule calls here
// means a game update only needs its paths fixed in one place.

// Vanilla Components
export const VC = {
    DropdownItem: getModule(
        "game-ui/common/input/dropdown/items/dropdown-item.tsx",
        "DropdownItem"
    ) as any,
    DropdownToggleBase: getModule(
        "game-ui/common/input/dropdown/dropdown-toggle.tsx",
        "DropdownToggleBase"
    ) as any,
    ColorField: getModule(
        "game-ui/common/input/color-picker/color-field/color-field.tsx",
        "ColorField"
    ) as any,
    InfoSection: getModule(
        "game-ui/game/components/selected-info-panel/shared-components/info-section/info-section.tsx",
        "InfoSection"
    ) as any,
    InfoRow: getModule(
        "game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx",
        "InfoRow"
    ) as any,
    Button: getModule("game-ui/common/input/button/button.tsx", "Button") as any,
    IconButton: getModule("game-ui/common/input/button/icon-button.tsx", "IconButton") as any,
    Slider: getModule("game-ui/common/input/slider/slider.tsx", "Slider") as any,
    InfoLink: getModule(
        "game-ui/game/components/selected-info-panel/shared-components/info-link/info-link.tsx",
        "InfoLink"
    ) as any,
    TabBar: getModule("game-ui/common/tabs/tabs.tsx", "TabBar") as any,
    Tab: getModule("game-ui/common/tabs/tabs.tsx", "Tab") as any,
    TabNav: getModule("game-ui/common/tabs/tabs.tsx", "TabNav") as any,
    StarRatingBar: getModule(
        "game-ui/game/components/park-management/star-rating-bar.tsx",
        "StarRatingBar"
    ) as any,
    ExclusivePolicyGroup: getModule(
        "game-ui/game/components/policy/exclusive-policy-group.tsx",
        "ExclusivePolicyGroup"
    ) as any,
    Requirements: getModule(
        "game-ui/game/components/progression/unlocking-requirements/unlocking-requirements.tsx",
        "Requirements"
    ) as any,
    TintedIcon: getModule("game-ui/common/image/tinted-icon.tsx", "TintedIcon") as any,
    SwitchToggle: getModule(
        "game-ui/common/input/toggle/switch-toggle/switch-toggle.tsx",
        "SwitchToggle"
    ) as any,
}

const iconButtonClasses = getModule(
    "game-ui/common/input/button/icon-button.module.scss",
    "classes"
) as any
const roundHighlightButtonClasses = getModule(
    "game-ui/common/input/button/themes/round-highlight-button.module.scss",
    "classes"
) as any

// Vanilla Themes (real CSS-module classname maps compiled by the game)
export const VT = {
    checkbox: getModule(
        "game-ui/common/input/toggle/checkbox/checkbox.module.scss",
        "classes"
    ) as any,
    editorDropdown: getModule(
        "game-ui/editor/themes/editor-dropdown.module.scss",
        "classes"
    ) as any,
    sectionPrimaryButton: getModule(
        "game-ui/game/components/selected-info-panel/shared-components/primary-button/section-primary-button.module.scss",
        "classes"
    ) as any,
    iconButton: iconButtonClasses,
    roundHighlightButton: roundHighlightButtonClasses,
    roundIconButton: {
        button: `${iconButtonClasses.button} ${roundHighlightButtonClasses.button}`,
        icon: iconButtonClasses.icon,
    },
    actionButton: getModule(
        "game-ui/game/components/selected-info-panel/selected-info-sections/shared-sections/actions-section/action-button.module.scss",
        "classes"
    ) as any,
    panel: getModule("game-ui/common/panel/panel.module.scss", "classes") as any,
    districtVisibilitySection: getModule(
        "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/district-visibility-section/district-visibility-section.module.scss",
        "classes"
    ) as any,
    districtsSection: getModule(
        "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/districts-section/districts-section.module.scss",
        "classes"
    ) as any,
    table: getModule(
        "game-ui/game/components/transportation-overview-panel/transportation-overview-page.module.scss",
        "classes"
    ) as any,
    tableRow: getModule(
        "game-ui/game/components/transportation-overview-panel/transport-line-item/transport-line-item.module.scss",
        "classes"
    ) as any,
}

// Sorts policies into the sections the game's own policy lists show, in their order.
export const getPolicySections = getModule(
    "game-ui/game/components/policy/policy-group-section.tsx",
    "getPolicySections"
) as (policies: GroupPolicy[]) => PolicySection[]

// Snaps a slider's value to multiples of the step while it is dragged.
export const useSliderStepTransformer = getModule(
    "game-ui/common/input/slider/slider.tsx",
    "useStepTransformer"
) as (step: number) => (start: number, end: number, fraction: number) => number

// Vanilla Focus keys
export const VF = {
    FOCUS_DISABLED: getModule("game-ui/common/focus/focus-key.ts", "FOCUS_DISABLED") as any,
}
