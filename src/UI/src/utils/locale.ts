import { useLocalization } from "cs2/l10n"

// Locale-id builder: keeps ids consistent with the C# dictionary sources
// under src/Code/UILocale.cs, which must define matching keys - the
// "DistrictGroups.UI[Key]" scheme matches the game's own locale id style.
const id = (key: string) => `DistrictGroups.UI[${key}]`

export const kLocale = {
    panelTitle: id("PanelTitle"),
    groupsTabLabel: id("GroupsTabLabel"),
    assignmentsTabLabel: id("AssignmentsTabLabel"),
    selectTypeForAssignments: id("SelectTypeForAssignments"),
    noServiceBuildingsMatchFilter: id("NoServiceBuildingsMatchFilter"),
    hideAssignedBuildingsLabel: id("HideAssignedBuildingsLabel"),
    hideAssignedBuildingsTooltip: id("HideAssignedBuildingsTooltip"),
    newGroupButton: id("NewGroupButton"),
    newGroupButtonTooltip: id("NewGroupButtonTooltip"),
    filterTooltipLine1: id("FilterTooltipLine1"),
    filterTooltipAssignmentsLine1: id("FilterTooltipAssignmentsLine1"),
    allGroupsLabel: id("AllGroupsLabel"),
    noGroupsYet: id("NoGroupsYet"),
    noGroupsMatchFilter: id("NoGroupsMatchFilter"),
    displayDistrictAreasLabel: id("DisplayDistrictAreasLabel"),
    showGroupOverlayLabel: id("ShowGroupOverlayLabel"),
    showServiceBuildingsLabel: id("ShowServiceBuildingsLabel"),

    groupLabelsLabel: id("GroupLabelsLabel"),
    groupLabelsTooltip: id("GroupLabelsTooltip"),
    groupLabelsAboveDistrictNames: id("GroupLabelsAboveDistrictNames"),
    groupLabelsBelowDistrictNames: id("GroupLabelsBelowDistrictNames"),
    groupLabelScaleLabel: id("GroupLabelScaleLabel"),
    groupLabelScaleTooltip: id("GroupLabelScaleTooltip"),
    fillSaturationLabel: id("FillSaturationLabel"),
    fillSaturationTooltip: id("FillSaturationTooltip"),
    borderWidthLabel: id("BorderWidthLabel"),
    borderWidthTooltip: id("BorderWidthTooltip"),
    borderTransparencyLabel: id("BorderTransparencyLabel"),
    borderTransparencyTooltip: id("BorderTransparencyTooltip"),
    sceneDesaturationLabel: id("SceneDesaturationLabel"),
    sceneDesaturationTooltip: id("SceneDesaturationTooltip"),

    deleteGroupTooltipLine1: id("DeleteGroupTooltipLine1"),
    deleteGroupTooltipLine2: id("DeleteGroupTooltipLine2"),
    typePickerTooltipLine1: id("TypePickerTooltipLine1"),
    typePickerTooltipLine2: id("TypePickerTooltipLine2"),
    typePickerTooltipLine3: id("TypePickerTooltipLine3"),
    typePickerTooltipLine4: id("TypePickerTooltipLine4"),
    deleteGroupConfirmMessage: id("DeleteGroupConfirmMessage"),
    deleteGroupDialogTitle: id("DeleteGroupDialogTitle"),
    removeMemberTooltip: id("RemoveMemberTooltip"),
    removeBuildingTooltip: id("RemoveBuildingTooltip"),
    selectDistrictsButton: id("SelectDistrictsButton"),
    groupColorTooltip: id("GroupColorTooltip"),
    overviewTabLabel: id("OverviewTabLabel"),
    eligibleColumnLabel: id("EligibleColumnLabel"),
    noDistrictsInGroup: id("NoDistrictsInGroup"),
    noBuildingsInGroup: id("NoBuildingsInGroup"),
    applyPolicyToGroupTooltip: id("ApplyPolicyToGroupTooltip"),
    clearPolicyFromGroupTooltip: id("ClearPolicyFromGroupTooltip"),
    applyPolicyToEligibleTooltip: id("ApplyPolicyToEligibleTooltip"),
    clearPolicyFromEligibleTooltip: id("ClearPolicyFromEligibleTooltip"),
    requiredPolicyTooltip: id("RequiredPolicyTooltip"),
    mixedPolicyValueTooltip: id("MixedPolicyValueTooltip"),
    metadataBuildingsTooltip: id("MetadataBuildingsTooltip"),
    showOverlayAndBuildingsLabel: id("ShowOverlayAndBuildingsLabel"),

    toggleTooltipTitle: id("ToggleTooltipTitle"),
    toggleTooltipBody: id("ToggleTooltipBody"),

    sectionTooltipLine1: id("SectionTooltipLine1"),
    sectionTooltipLine2: id("SectionTooltipLine2"),
    sectionTooltipLine3: id("SectionTooltipLine3"),
    sectionTooltipLine4: id("SectionTooltipLine4"),
    sectionLabel: id("SectionLabel"),
    readOnlySectionTooltipLine1: id("ReadOnlySectionTooltipLine1"),
    readOnlySectionTooltipLine2: id("ReadOnlySectionTooltipLine2"),
    readOnlySectionTooltipLine3: id("ReadOnlySectionTooltipLine3"),
    unassignOption: id("UnassignOption"),
    unassignTooltipDisabled: id("UnassignTooltipDisabled"),
    unassignTooltipEnabled: id("UnassignTooltipEnabled"),
    unassignedLabel: id("UnassignedLabel"),
    groupSearchTitle: id("GroupSearchTitle"),
    searchGroupsPlaceholder: id("SearchGroupsPlaceholder"),
    noGroupsMatchSearch: id("NoGroupsMatchSearch"),
    noGroupsInSection: id("NoGroupsInSection"),

    membershipSectionLabel: id("MembershipSectionLabel"),
    membershipSectionTooltipLine1: id("MembershipSectionTooltipLine1"),
    membershipSectionTooltipLine2: id("MembershipSectionTooltipLine2"),

    typeGeneric: id("TypeGeneric"),
} as const

// English fallbacks - shown as-is until a locale source (en-US at minimum,
// see src/Code/UILocale.cs) registers a translation for the id, and also
// used to fill in translate()'s own fallback parameter.
const kFallback: Record<keyof typeof kLocale, string> = {
    panelTitle: "District Groups",
    groupsTabLabel: "Groups",
    assignmentsTabLabel: "Service Buildings",
    selectTypeForAssignments: "Select a service type to list its service buildings.",
    noServiceBuildingsMatchFilter: "No service buildings match this filter.",
    hideAssignedBuildingsLabel: "Hide assigned buildings",
    hideAssignedBuildingsTooltip: "Hides service buildings that are already assigned to a **district group**.",
    newGroupButton: "New Group",
    newGroupButtonTooltip: "Adds a new group with no member districts.",
    filterTooltipLine1: "Filter the list of groups by their **type**.",
    filterTooltipAssignmentsLine1: "Filter the list of service buildings by their **type**.",
    allGroupsLabel: "All Groups",
    noGroupsYet: "No groups yet. Create one with the NEW GROUP button.",
    noGroupsMatchFilter: "No groups match this filter.",
    displayDistrictAreasLabel: "Show all districts",
    showGroupOverlayLabel: "Show group overlay",
    showServiceBuildingsLabel: "Show service buildings",

    groupLabelsLabel: "Show group labels",
    groupLabelsAboveDistrictNames: "Above district names",
    groupLabelsBelowDistrictNames: "Below district names",
    groupLabelsTooltip: "When enabled, group names will be displayed with the overlay on the map.",
    groupLabelScaleLabel: "Group label scale",
    groupLabelScaleTooltip:
        "When zoomed out, group names are drawn larger and stay on screen further away.\n\n1.0× matches district names.",
    fillSaturationLabel: "Fill saturation",
    fillSaturationTooltip: "How saturated the group overlay fill areas are.\n\n100% is the group's full color, while lower values are more greyscale.",
    borderWidthLabel: "Border width",
    borderWidthTooltip: "Width of the district boundary lines drawn on the overlay.",
    borderTransparencyLabel: "Border transparency",
    borderTransparencyTooltip:
        "Transparency of the district boundary lines drawn on the overlay.\n\n0% is fully opaque, 100% is fully transparent.",
    sceneDesaturationLabel: "Scene desaturation",
    sceneDesaturationTooltip:
        "How much the rest of the scene is desaturated while the group overlay is visible.\n\n0% leaves the scene untouched, 100% is grayscale.",

    deleteGroupTooltipLine1: "Permanently delete the group.",
    deleteGroupTooltipLine2: "Assigned buildings will lose their **operating districts**.",
    typePickerTooltipLine1: "Change the **type** of the group.",
    typePickerTooltipLine2: "**Civic** groups can be assigned to any service building.",
    typePickerTooltipLine3: "All other types are only available to matching service buildings.",
    typePickerTooltipLine4:
        "Only **{TYPE}** groups can contain **Park Districts**, and they cannot contain any other district. Switching to or from this type removes all districts from the group.",
    deleteGroupConfirmMessage:
        '"{NAME}" is assigned to {COUNT} service building(s).\nAssigned service building(s) will serve the whole city again.',
    deleteGroupDialogTitle: "Delete District Group?",
    removeMemberTooltip: "Remove the district from the group.",
    removeBuildingTooltip: "Remove the building from the group.",
    selectDistrictsButton: "Select Districts",
    groupColorTooltip: "Group Color",
    overviewTabLabel: "Overview",
    eligibleColumnLabel: "Eligible",
    noDistrictsInGroup: "There are no districts in this group.\nAdd districts with the SELECT DISTRICTS button.",
    noBuildingsInGroup: "This group has no assigned buildings yet.",
    applyPolicyToGroupTooltip: "Applies the policy to all {COUNT} districts in this group.",
    clearPolicyFromGroupTooltip: "Removes the policy from all {COUNT} districts in this group.",
    applyPolicyToEligibleTooltip: "Applies the policy to every district that meets its requirements ({COUNT}).",
    clearPolicyFromEligibleTooltip: "Removes the policy from every district that has it ({COUNT}).",
    requiredPolicyTooltip: "This policy can only be replaced by activating another one in its place.",
    mixedPolicyValueTooltip: "Districts in this group are set to different values.",
    metadataBuildingsTooltip: "Assigned buildings",
    showOverlayAndBuildingsLabel: "Show overlay and buildings",

    toggleTooltipTitle: "**DISTRICT GROUPS**",
    toggleTooltipBody:
        "Create groups of districts to assign to service buildings for self-managing of **operating districts**.",

    sectionTooltipLine1: "Service buildings can be assigned to a **district group**.",
    sectionTooltipLine2: "When assigned, the group will manage the **operating districts** for the building.",
    sectionTooltipLine3: "When unassigned, **operating districts** are controlled manually.",
    sectionTooltipLine4: "NOTE: The Info Panel can take a few seconds to visually update after changing the assignment.",
    sectionLabel: "DISTRICT GROUP",
    readOnlySectionTooltipLine1: "This building is currently assigned to a district group.",
    readOnlySectionTooltipLine2:
        "**City district** assignments are controlled by the **assigned district group**.",
    readOnlySectionTooltipLine3:
        "If the **district group** does not have **city districts**, this building will provide services everywhere within their **operational radius**.",
    unassignOption: "Unassign",
    unassignTooltipDisabled: "No group is assigned.",
    unassignTooltipEnabled: "Removes the current group assignment.",
    unassignedLabel: "Unassigned",
    groupSearchTitle: "Select District Group",
    searchGroupsPlaceholder: "Search...",
    noGroupsMatchSearch: "No groups match your search.",
    noGroupsInSection: "No groups found.",

    membershipSectionLabel: "DISTRICT GROUPS",
    membershipSectionTooltipLine1: "The **district groups** this district belongs to.",
    membershipSectionTooltipLine2: "Service buildings assigned to any of these groups will provide service to this district.",

    typeGeneric: "Civic",
}

// A display string the game itself ships, with the English text to fall back on.
export interface VanillaLabel {
    id: string
    fallback: string
}

// Locale ids owned by the game rather than the mod.
export const VanillaLocale = {
    details: { id: "SelectedInfoPanel.DETAILS", fallback: "View Details" },
    total: { id: "TransportInfoPanel.TOTAL", fallback: "Total" },
    deleteAction: { id: "SelectedInfoPanel.DELETE", fallback: "Delete" },
    cancelAction: { id: "Common.CANCEL", fallback: "Cancel" },
    editNameTooltip: {
        id: "SelectedInfoPanel.TOOLTIP[TitleSection]",
        fallback: "Select to edit the name.",
    },
    policiesTab: { id: "SelectedInfoPanel.POLICIES", fallback: "Policies" },
    visibility: { id: "SelectedInfoPanel.VISIBILITY", fallback: "Visibility" },
    operatingDistricts: {
        id: "SelectedInfoPanel.OPERATING_DISTRICTS",
        fallback: "Operating Districts",
    },
    districts: { id: "Glossary.SECTION_TITLE[Districts]", fallback: "Districts" },
    parkDistricts: { id: "Glossary.SECTION_TITLE[ParkDistricts]", fallback: "Park Districts" },
    populationColumn: { id: "Glossary.SECTION_TITLE[Population]", fallback: "Population" },
    happinessColumn: { id: "Glossary.SECTION_TITLE[Happiness]", fallback: "Happiness" },
    wealthColumn: { id: "StatisticsPanel.STAT_TITLE[Wealth]", fallback: "Wealth" },
    averageHouseholdWealth: {
        id: "SelectedInfoPanel.AVERAGE_HOUSEHOLD_WEALTH",
        fallback: "Average wealth",
    },
    incomeColumn: { id: "StatisticsPanel.STAT_TITLE[Income]", fallback: "Income" },
    buildings: { id: "EconomyPanel.SERVICES_TITLE_BUILDINGS", fallback: "Buildings" },
    efficiencyColumn: { id: "SelectedInfoPanel.EFFICIENCY", fallback: "Efficiency" },
    policeType: { id: "SubServices.NAME[Police]", fallback: "Police" },
    fireAndRescueType: { id: "Infoviews.INFOVIEW[FireRescue]", fallback: "Fire & Rescue" },
    healthcareType: { id: "SubServices.NAME[Healthcare]", fallback: "Healthcare" },
    deathcareType: { id: "SubServices.NAME[Deathcare]", fallback: "Deathcare" },
    garbageType: {
        id: "SubServices.NAME[GarbageManagement]",
        fallback: "Garbage Management",
    },
    elementarySchoolType: {
        id: "EducationInfoPanel.EDUCATION_LEVEL[Elementary]",
        fallback: "Elementary School",
    },
    highSchoolType: {
        id: "EducationInfoPanel.EDUCATION_LEVEL[High School]",
        fallback: "High School",
    },
    collegeType: { id: "EducationInfoPanel.EDUCATION_LEVEL[College]", fallback: "College" },
    universityType: {
        id: "EducationInfoPanel.EDUCATION_LEVEL[University]",
        fallback: "University",
    },
    postType: { id: "SubServices.NAME[CommunicationsPost]", fallback: "Post" },
    parksType: { id: "SubServices.NAME[Parks & Recreation]", fallback: "Parks & Recreation" },
    fireHazard: { id: "Infoviews.INFOMODE[FireHazard]", fallback: "Fire Hazard" },
    averageFireHazard: {
        id: "FireAndRescueInfoPanel.AVERAGE_FIRE_HAZARD",
        fallback: "Average Fire Hazard",
    },
    shelterCapacity: { id: "Properties.SHELTER_CAPACITY", fallback: "Shelter Capacity" },
    crimeProbability: { id: "Infoviews.INFOMODE[Crime Probability]", fallback: "Crime Probability" },
    averageCrimeProbability: {
        id: "PoliceInfoPanel.AVERAGE_CRIME_PROBABILITY",
        fallback: "Average Crime Probability",
    },
    prisoners: { id: "SelectedInfoPanel.PRISON_PRISONERS", fallback: "Prisoners" },
    jailCapacity: { id: "Properties.JAIL_CAPACITY", fallback: "Jail Capacity" },
    patients: { id: "HealthcareInfoPanel.PATIENTS", fallback: "Patients" },
    averageHealth: { id: "HealthcareInfoPanel.AVERAGE_HEALTH", fallback: "Average Health" },
    patientCapacity: { id: "Properties.PATIENT_CAPACITY", fallback: "Patient Capacity" },
    deceased: { id: "SelectedInfoPanel.DEATHCARE_BODIES", fallback: "Deceased" },
    deceasedStorage: { id: "Properties.DECEASED_STORAGE", fallback: "Storage Capacity" },
    deceasedProcessingCapacity: {
        id: "Properties.DECEASED_PROCESSING_CAPACITY",
        fallback: "Processing Capacity",
    },
    storedGarbage: {
        id: "SelectedInfoPanel.GARBAGE_MANAGEMENT_STORED_GARBAGE",
        fallback: "Stored Garbage",
    },
    garbageAccumulation: {
        id: "Infoviews.INFOMODE[Garbage Accumulation]",
        fallback: "Garbage Accumulation",
    },
    garbageStorage: { id: "Properties.GARBAGE_STORAGE", fallback: "Storage Capacity" },
    garbageProcessingCapacity: {
        id: "Properties.GARBAGE_PROCESSING_CAPACITY",
        fallback: "Processing Capacity",
    },
    students: { id: "EducationInfoPanel.STUDENT_COUNT", fallback: "Students" },
    studentCapacity: { id: "Properties.STUDENT_CAPACITY", fallback: "Student Capacity" },
    demand: { id: "Glossary.SECTION_TITLE[Demand]", fallback: "Demand" },
    mail: { id: "SelectedInfoPanel.MAIL", fallback: "Mail" },
    storedMail: { id: "SelectedInfoPanel.MAIL_STORED_MAIL[Stored]", fallback: "Stored Mail" },
    mailAccumulation: { id: "Infoviews.INFOMODE[Mail Accumulation]", fallback: "Mail Accumulation" },
    mailStorage: { id: "Properties.MAIL_STORAGE_CAPACITY", fallback: "Storage Capacity" },
    monthlyVisitors: { id: "ParkManagement.MONTHLY_VISITORS", fallback: "Monthly Visitors" },
    touristAppeal: { id: "ParkManagement.TOURIST_ATTRACTIVENESS", fallback: "Tourist Appeal" },
    parkRating: { id: "ParkManagement.METRIC_RATING", fallback: "Rating" },
    ratingNotAvailable: { id: "ParkManagement.RATING_NOT_AVAILABLE", fallback: "N/A" },
    policyPerkHeading: { id: "ParkManagement.POLICY_SUBSECTION_PERK", fallback: "Level {LEVEL} Perk" },
    policyPoliciesHeading: {
        id: "ParkManagement.POLICY_SUBSECTION_POLICIES",
        fallback: "Level {LEVEL} Policies",
    },
    visitorsWelcomed: { id: "TooltipTags.LABEL[VisitorsWelcomed]", fallback: "Visitors welcomed" },
    manageParkTooltip: {
        id: "ParkManagement.TOOLTIP_PARK_MANAGEMENT",
        fallback: "Open the Park District Management view for this Park District.",
    },
    focusTooltip: {
        id: "SelectedInfoPanel.TOOLTIP[ActionsSectionFocus]",
        fallback: "Center the camera on the selected item.",
    },
}

/*
    The band names the game shows for citizen happiness and household wealth, in the order of the
    C# enums whose ordinals the bindings send (Game.Citizens.CitizenHappiness and
    Game.UI.InGame.HouseholdWealthKey).
*/
const kHappinessThresholds: VanillaLabel[] = [
    { id: "SelectedInfoPanel.CITIZEN_HAPPINESS_TITLE[Depressed]", fallback: "Unhappy" },
    { id: "SelectedInfoPanel.CITIZEN_HAPPINESS_TITLE[Sad]", fallback: "Sad" },
    { id: "SelectedInfoPanel.CITIZEN_HAPPINESS_TITLE[Neutral]", fallback: "Neutral" },
    { id: "SelectedInfoPanel.CITIZEN_HAPPINESS_TITLE[Content]", fallback: "Content" },
    { id: "SelectedInfoPanel.CITIZEN_HAPPINESS_TITLE[Happy]", fallback: "Happy" },
]

const kWealthThresholds: VanillaLabel[] = [
    { id: "WealthInfoPanel.AVERAGE_WEALTH_KEY[Wretched]", fallback: "Wretched" },
    { id: "WealthInfoPanel.AVERAGE_WEALTH_KEY[Poor]", fallback: "Poor" },
    { id: "WealthInfoPanel.AVERAGE_WEALTH_KEY[Modest]", fallback: "Modest" },
    { id: "WealthInfoPanel.AVERAGE_WEALTH_KEY[Comfortable]", fallback: "Comfortable" },
    { id: "WealthInfoPanel.AVERAGE_WEALTH_KEY[Wealthy]", fallback: "Wealthy" },
]

// The label for a happiness band, or null for the kNoValue ordinal.
export const happinessThreshold = (ordinal: number): VanillaLabel | null =>
    kHappinessThresholds[ordinal] ?? null

// The label for a household-wealth band, or null for the kNoValue ordinal.
export const wealthThreshold = (ordinal: number): VanillaLabel | null =>
    kWealthThresholds[ordinal] ?? null

export type LocaleKey = keyof typeof kLocale

// translate() has no built-in {PLACEHOLDER} substitution (that's only wired
// up for the JSX <LocalizedString> component's `args`), so plain-string
// contexts here - tooltip paragraphs, dialog messages - interpolate by hand.
export const useTranslation = () => {
    const { translate } = useLocalization()
    return (key: LocaleKey, params?: Record<string, string | number>): string => {
        const fallback = kFallback[key]
        const template = translate(kLocale[key], fallback) ?? fallback
        if (!params) {
            return template
        }
        return Object.entries(params).reduce(
            (text, [name, value]) => text.split(`{${name.toUpperCase()}}`).join(String(value)),
            template
        )
    }
}

// Vanilla labels as plain strings, for contexts (sorting, comparison) that can't render JSX;
// anywhere a ReactNode will do, GameText is the better fit.
export const useVanillaLabels = (labels: VanillaLabel[]): string[] => {
    const { translate } = useLocalization()
    return labels.map((label) => translate(label.id, label.fallback) ?? label.fallback)
}
