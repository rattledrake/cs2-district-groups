import { useEffect, useRef, useState } from "react"

import { useValue } from "cs2/api"
import { LocalizedNumber, Unit } from "cs2/l10n"
import { Button, FormattedParagraphs, Scrollable } from "cs2/ui"

import {
    overlayBorderTransparency$,
    overlayBorderWidth$,
    overlayDesaturationPercent$,
    overlayEnableGroupLabels$,
    overlayFillSaturationPercent$,
    overlayGroupLabelScalePercent$,
    overlayGroupLabelOrder$,
} from "../../bindings"
import { useSliderStepTransformer, VC, VF, VT } from "../../components/vanilla"
import { markdownRenderer } from "../../shared"
import {
    setOverlayBorderTransparency,
    setOverlayBorderWidth,
    setOverlayDesaturationPercent,
    setOverlayEnableGroupLabels,
    setOverlayFillSaturationPercent,
    setOverlayGroupLabelScalePercent,
    setOverlayGroupLabelOrder,
} from "../../triggers"
import { useTranslation } from "../../utils/locale"
import { logger } from "../../utils/log"

const kMinBorderWidth = 5
const kMaxBorderWidth = 50
const kMinGroupLabelScale = 1
const kMaxGroupLabelScale = 4
const kGroupLabelScaleStep = 0.1

// Where group names draw relative to district names; values match the C# Setting.GroupLabelOrder enum.
enum GroupLabelOrder {
    AboveDistrictNames = 0,
    BelowDistrictNames = 1,
}

interface SettingTooltipProps {
    text: string
}

// A setting's description, one paragraph per blank-line-separated block.
const SettingTooltip = ({ text }: SettingTooltipProps) => (
    <FormattedParagraphs renderer={markdownRenderer} text={text.split(/\n+/)} />
)

interface SettingToggleRowProps {
    // Names the setting in log lines
    name: string
    label: string
    tooltip: string
    checked: boolean
    onChange: (checked: boolean) => void
}

// An on/off setting, drawn like the game's district area visibility toggle.
const SettingToggleRow = ({ name, label, tooltip, checked, onChange }: SettingToggleRowProps) => {
    const theme = VT.districtVisibilitySection

    const onToggle = (next: boolean) => {
        logger.debug(`Overlay setting toggled; setting:${name} enabled:${next}`)
        onChange(next)
    }

    return (
        <VC.InfoRow
            uppercase={true}
            disableFocus={true}
            left={label}
            tooltip={<SettingTooltip text={tooltip} />}
            right={
                <VC.SwitchToggle
                    checked={checked}
                    focusKey={VF.FOCUS_DISABLED}
                    onChange={onToggle}
                    theme={{
                        toggle: theme.areaVisibilityToggle,
                        track: theme.areaVisibilityTrack,
                        thumb: theme.areaVisibilityThumb,
                    }}
                />
            }
        />
    )
}

// One choice in a segmented setting.
interface SegmentOption {
    value: number
    label: string
}

interface SettingSegmentedRowProps {
    // Names the setting in log lines
    name: string
    options: SegmentOption[]
    value: number
    // Shows the choice without letting it be changed
    disabled?: boolean
    onChange: (value: number) => void
}

// A choice between a few options, drawn like the game's district visibility mode buttons.
const SettingSegmentedRow = ({ name, options, value, disabled, onChange }: SettingSegmentedRowProps) => {
    const theme = VT.districtVisibilitySection

    const onSelect = (next: number) => {
        if (next === value) {
            return
        }

        logger.debug(`Overlay setting changed; setting:${name} value:${next}`)
        onChange(next)
    }

    return (
        <VC.InfoRow
            disableFocus={true}
            center={
                <div className={theme.visibilityToggleButtons}>
                    {options.map((option) => (
                        <Button
                            key={option.value}
                            theme={{ button: theme.toggleButton }}
                            focusKey={VF.FOCUS_DISABLED}
                            selected={option.value === value}
                            disabled={disabled}
                            onSelect={() => onSelect(option.value)}
                        >
                            {option.label}
                        </Button>
                    ))}
                </div>
            }
        />
    )
}

interface SettingSliderRowProps {
    // Names the setting in log lines
    name: string
    label: string
    tooltip: string
    value: number
    start: number
    end: number
    // Snapping interval for the thumb; defaults to whole numbers
    step?: number
    unit: Unit
    // Text drawn right after the value, such as a multiplication sign
    suffix?: string
    onChange: (value: number) => void
}

// A whole-number setting, drawn like the game's district name and marker scale sliders.
const SettingSliderRow = ({
    name,
    label,
    tooltip,
    value,
    start,
    end,
    step = 1,
    unit,
    suffix,
    onChange,
}: SettingSliderRowProps) => {
    const theme = VT.districtVisibilitySection
    const stepTransformer = useSliderStepTransformer(step)

    /*
        Every value a drag passes through is sent on so the overlay previews it live, but the binding
        echoes each one back a frame or more later. The control holds its own value while dragging so
        those stale echoes can't drag the thumb backwards, then takes the bound value again once released.
    */
    const [shown, setShown] = useState(value)
    const draggingRef = useRef(false)
    const shownRef = useRef(value)

    useEffect(() => {
        if (draggingRef.current) {
            return
        }

        shownRef.current = value
        setShown(value)
    }, [value])

    const onSliderChange = (next: number) => {
        shownRef.current = next
        setShown(next)
        onChange(next)

        if (!draggingRef.current) {
            logger.debug(`Overlay setting changed; setting:${name} value:${next}`)
        }
    }

    const onDragStart = () => {
        draggingRef.current = true
    }

    const onDragEnd = () => {
        draggingRef.current = false
        logger.debug(`Overlay setting changed; setting:${name} value:${shownRef.current}`)
    }

    return (
        <>
            <VC.InfoRow
                uppercase={true}
                disableFocus={true}
                left={label}
                tooltip={<SettingTooltip text={tooltip} />}
            />

            <div className={theme.scaleSlider}>
                <VC.Slider
                    className={theme.scaleSliderWrapper}
                    focusKey={VF.FOCUS_DISABLED}
                    value={shown}
                    start={start}
                    end={end}
                    gamepadStep={step}
                    valueTransformer={stepTransformer}
                    theme={{
                        slider: theme.scaleSliderTrack,
                        range: theme.scaleSliderRange,
                        thumb: theme.scaleSliderThumb,
                    }}
                    onChange={onSliderChange}
                    onDragStart={onDragStart}
                    onDragEnd={onDragEnd}
                />

                <div className={theme.scaleSliderValue}>
                    <LocalizedNumber value={shown} unit={unit} />
                    {suffix}
                </div>
            </div>
        </>
    )
}

interface SettingsTabProps {
    className?: string
}

// Tunes how the group overlay is drawn; every value saves as a mod setting, so it applies to every city.
export const SettingsTab = ({ className }: SettingsTabProps) => {
    const t = useTranslation()
    const enableGroupLabels = useValue(overlayEnableGroupLabels$)
    const groupLabelOrder = useValue(overlayGroupLabelOrder$)
    const groupLabelScalePercent = useValue(overlayGroupLabelScalePercent$)
    const fillSaturationPercent = useValue(overlayFillSaturationPercent$)
    const borderWidth = useValue(overlayBorderWidth$)
    const borderTransparency = useValue(overlayBorderTransparency$)
    const desaturationPercent = useValue(overlayDesaturationPercent$)

    return (
        <Scrollable
            vertical={true}
            trackVisibility="reserve"
            className={className}
        >
            <VC.InfoSection disableFocus={true}>
                <SettingToggleRow
                    name="group_labels"
                    label={t("groupLabelsLabel")}
                    tooltip={t("groupLabelsTooltip")}
                    checked={enableGroupLabels}
                    onChange={setOverlayEnableGroupLabels}
                />

                <SettingSegmentedRow
                    name="group_label_order"
                    value={groupLabelOrder}
                    disabled={!enableGroupLabels}
                    onChange={setOverlayGroupLabelOrder}
                    options={[
                        { value: GroupLabelOrder.AboveDistrictNames, label: t("groupLabelsAboveDistrictNames") },
                        { value: GroupLabelOrder.BelowDistrictNames, label: t("groupLabelsBelowDistrictNames") },
                    ]}
                />

                <SettingSliderRow
                    name="group_label_scale"
                    label={t("groupLabelScaleLabel")}
                    tooltip={t("groupLabelScaleTooltip")}
                    value={groupLabelScalePercent / 100}
                    start={kMinGroupLabelScale}
                    end={kMaxGroupLabelScale}
                    step={kGroupLabelScaleStep}
                    unit={Unit.FloatSingleFraction}
                    suffix="×"
                    onChange={(scale) => setOverlayGroupLabelScalePercent(Math.round(scale * 100))}
                />
            </VC.InfoSection>

            <VC.InfoSection disableFocus={true}>
                <SettingSliderRow
                    name="fill_saturation"
                    label={t("fillSaturationLabel")}
                    tooltip={t("fillSaturationTooltip")}
                    value={fillSaturationPercent}
                    start={0}
                    end={100}
                    unit={Unit.Percentage}
                    onChange={setOverlayFillSaturationPercent}
                />

                <SettingSliderRow
                    name="border_width"
                    label={t("borderWidthLabel")}
                    tooltip={t("borderWidthTooltip")}
                    value={borderWidth}
                    start={kMinBorderWidth}
                    end={kMaxBorderWidth}
                    unit={Unit.Integer}
                    onChange={setOverlayBorderWidth}
                />

                <SettingSliderRow
                    name="border_transparency"
                    label={t("borderTransparencyLabel")}
                    tooltip={t("borderTransparencyTooltip")}
                    value={borderTransparency}
                    start={0}
                    end={100}
                    unit={Unit.Percentage}
                    onChange={setOverlayBorderTransparency}
                />
            </VC.InfoSection>

            <VC.InfoSection disableFocus={true}>
                <SettingSliderRow
                    name="scene_desaturation"
                    label={t("sceneDesaturationLabel")}
                    tooltip={t("sceneDesaturationTooltip")}
                    value={desaturationPercent}
                    start={0}
                    end={100}
                    unit={Unit.Percentage}
                    onChange={setOverlayDesaturationPercent}
                />
            </VC.InfoSection>
        </Scrollable>
    )
}
