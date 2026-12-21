using Colossal.Entities;
using Colossal.PSI.Common;
using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Areas;
using Game.Common;
using Game.Dlc;
using Game.Policies;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Game.UI;
using Game.UI.InGame;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using static DistrictGroups.EntityJson;

namespace DistrictGroups
{
    public partial class DistrictGroupsUISystem : UISystemBase
    {
        /* This needs to be the same as in mod.json */
        public const string kBindingGroup = "district-groups";

        // Sent for any figure there is nothing to report for, so the UI can show a placeholder instead of a misleading zero.
        public const int kNoValue = -1;

        private DistrictGroupSystem m_GroupSystem;
        private DistrictStatsSystem m_StatsSystem;
        private DistrictGroupOverlaySystem m_OverlaySystem;
        private DistrictGroupServiceBuildingSystem m_ServiceBuildingSystem;
        private DistrictGroupSelectionSystem m_SelectionSystem;
        private DistrictGroupPolicySystem m_PolicySystem;
        private NameSystem m_NameSystem;
        private PrefabSystem m_PrefabSystem;
        private PrefabUISystem m_PrefabUISystem;
        private SelectedInfoUISystem m_SelectedInfoUISystem;
        private CameraUpdateSystem m_CameraUpdateSystem;
        private ToolSystem m_ToolSystem;
        private DefaultToolSystem m_DefaultToolSystem;
        private AreaToolSystem m_AreaToolSystem;
        private SelectionToolSystem m_SelectionToolSystem;
        private GamePanelUISystem m_GamePanelUISystem;
        private EntityQuery m_GroupQuery;
        // Every building currently assigned to a group. Disabled means unassigned, and a query over an
        // enableable component leaves those out.
        private EntityQuery m_AssignmentQuery;

        // Which buildings belong to which group, bucketed once for a whole payload. Lists are reused
        // between payloads, so a steady state of refreshes allocates nothing.
        private readonly Dictionary<Entity, List<Entity>> m_BuildingsByGroup =
            new Dictionary<Entity, List<Entity>>();

        // What a building row and a policy row are read off.
        private ComponentLookup<PrefabRef> m_BuildingPrefabs;
        private BufferLookup<Game.Buildings.InstalledUpgrade> m_InstalledUpgrades;
        private BufferLookup<Game.Buildings.Efficiency> m_BuildingEfficiencies;
        private BufferLookup<Game.Economy.Resources> m_BuildingResources;
        private BufferLookup<Game.Buildings.Student> m_BuildingStudents;
        private BufferLookup<Game.Buildings.Occupant> m_Occupants;
        private BufferLookup<Game.Buildings.Patient> m_BuildingPatients;
        private ComponentLookup<Game.Buildings.DeathcareFacility> m_DeathcareState;
        private BufferLookup<Policy> m_DistrictPolicies;

        // The one prefab component each service type keeps its own places and throughput on.
        private ComponentLookup<SchoolData> m_Schools;
        private ComponentLookup<PoliceStationData> m_PoliceStations;
        private ComponentLookup<PrisonData> m_Prisons;
        private ComponentLookup<EmergencyShelterData> m_EmergencyShelters;
        private ComponentLookup<HospitalData> m_Hospitals;
        private ComponentLookup<PostFacilityData> m_PostFacilities;
        private ComponentLookup<GarbageFacilityData> m_GarbageFacilities;
        private ComponentLookup<DeathcareFacilityData> m_DeathcareFacilities;

        // What a landfill's player-drawn dumping areas are measured with.
        private BufferLookup<Game.Areas.SubArea> m_SubAreas;
        private ComponentLookup<Game.Areas.Storage> m_AreaStorages;
        private ComponentLookup<Game.Areas.Geometry> m_AreaGeometries;
        private ComponentLookup<StorageAreaData> m_PrefabStorageAreas;

        // Remembers whatever the vanilla info panel was showing (if anything)
        // at the moment our panel opened, so closing our panel restores it —
        // the two panels share the same screen corner and shouldn't compete.
        private Entity m_SavedSelection = Entity.Null;

        // Whether the player owns Park Adventures, the DLC that park districts come with.
        private bool m_OwnsParkAdventures;

        private RawValueBinding m_GroupsBinding;
        private RawValueBinding m_GroupStatsBinding;
        private RawValueBinding m_ServiceBuildingsBinding;
        private RawValueBinding m_SelectingGroupBinding;
        private RawValueBinding m_GroupPoliciesBinding;
        private RawValueBinding m_GroupPolicyStatesBinding;
        private int m_LastSeenGroupVersion = -1;
        private int m_LastSeenStatsVersion = -1;
        private int m_LastSeenTypeFilter = -1;
        private int m_LastSeenTargetVersion;
        private int m_LastSeenAssignmentOrderVersion = -1;
        private int m_LastSeenPolicyListVersion = -1;
        private int m_LastSeenDistrictPolicyStateVersion = -1;
        private int m_LastSeenGroupCompositionVersion = -1;
        private Entity m_LastSeenFocusedGroup = Entity.Null;
        private Entity m_LastSeenSelectingGroup = Entity.Null;
        private int m_LastSeenGroupsRefreshVersion = RefreshClock.kNeverRefreshed;
        private int m_LastSeenServiceBuildingsRefreshVersion = RefreshClock.kNeverRefreshed;
        private int m_LastSeenParkPoliciesRefreshVersion = RefreshClock.kNeverRefreshed;

        // The policy list the groupPolicies binding last sent, so a focus change onto the other kind of district can be told apart.
        private IReadOnlyList<DistrictPolicy> m_WrittenPolicyList;

        // Scratch space for the focused group's member districts, reused by every policy payload.
        private readonly List<PolicyDistrict> m_PolicyDistricts = new List<PolicyDistrict>();

        // One assigned building as its row reads it, holding what each of its figures would otherwise resolve again.
        private struct Facility
        {
            public Entity m_Building;
            public Entity m_Prefab;
            public GroupServiceType m_Type;
            // Uncreated for a building carrying no upgrades, which is most of them.
            public DynamicBuffer<Game.Buildings.InstalledUpgrade> m_Upgrades;
        }

        // One member district as the policy payload reads it, holding what every policy would otherwise resolve again.
        private readonly struct PolicyDistrict
        {
            public readonly Entity m_District;
            public readonly string m_Name;
            public readonly DynamicBuffer<Policy> m_Policies;
            public readonly int m_Visitors;

            public PolicyDistrict(Entity district, string name, DynamicBuffer<Policy> policies, int visitors)
            {
                m_District = district;
                m_Name = name;
                m_Policies = policies;
                m_Visitors = visitors;
            }
        }

        // Lets the UI know if we're in a debug build
        public static bool IsDebugBuild =>
#if DEBUG
            true;
#else
            false;
#endif

        protected override void OnCreate()
        {
            base.OnCreate();

            m_GroupSystem = World.GetOrCreateSystemManaged<DistrictGroupSystem>();
            m_StatsSystem = World.GetOrCreateSystemManaged<DistrictStatsSystem>();
            m_OverlaySystem = World.GetOrCreateSystemManaged<DistrictGroupOverlaySystem>();
            m_ServiceBuildingSystem = World.GetOrCreateSystemManaged<DistrictGroupServiceBuildingSystem>();
            m_SelectionSystem = World.GetOrCreateSystemManaged<DistrictGroupSelectionSystem>();
            m_PolicySystem = World.GetOrCreateSystemManaged<DistrictGroupPolicySystem>();
            m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_PrefabUISystem = World.GetOrCreateSystemManaged<PrefabUISystem>();
            m_SelectedInfoUISystem = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();
            m_CameraUpdateSystem = World.GetOrCreateSystemManaged<CameraUpdateSystem>();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_DefaultToolSystem = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            m_AreaToolSystem = World.GetOrCreateSystemManaged<AreaToolSystem>();
            m_SelectionToolSystem = World.GetOrCreateSystemManaged<SelectionToolSystem>();
            m_GamePanelUISystem = World.GetOrCreateSystemManaged<GamePanelUISystem>();
            m_GroupQuery = GetEntityQuery(ComponentType.ReadOnly<DistrictGroupData>());
            m_AssignmentQuery = GetEntityQuery(ComponentType.ReadOnly<DistrictGroupAssignment>());

            m_BuildingPrefabs = GetComponentLookup<PrefabRef>(true);
            m_InstalledUpgrades = GetBufferLookup<Game.Buildings.InstalledUpgrade>(true);
            m_BuildingEfficiencies = GetBufferLookup<Game.Buildings.Efficiency>(true);
            m_BuildingResources = GetBufferLookup<Game.Economy.Resources>(true);
            m_BuildingStudents = GetBufferLookup<Game.Buildings.Student>(true);
            m_Occupants = GetBufferLookup<Game.Buildings.Occupant>(true);
            m_BuildingPatients = GetBufferLookup<Game.Buildings.Patient>(true);
            m_DeathcareState = GetComponentLookup<Game.Buildings.DeathcareFacility>(true);
            m_DistrictPolicies = GetBufferLookup<Policy>(true);

            m_Schools = GetComponentLookup<SchoolData>(true);
            m_PoliceStations = GetComponentLookup<PoliceStationData>(true);
            m_Prisons = GetComponentLookup<PrisonData>(true);
            m_EmergencyShelters = GetComponentLookup<EmergencyShelterData>(true);
            m_Hospitals = GetComponentLookup<HospitalData>(true);
            m_PostFacilities = GetComponentLookup<PostFacilityData>(true);
            m_GarbageFacilities = GetComponentLookup<GarbageFacilityData>(true);
            m_DeathcareFacilities = GetComponentLookup<DeathcareFacilityData>(true);

            m_SubAreas = GetBufferLookup<Game.Areas.SubArea>(true);
            m_AreaStorages = GetComponentLookup<Game.Areas.Storage>(true);
            m_AreaGeometries = GetComponentLookup<Game.Areas.Geometry>(true);
            m_PrefabStorageAreas = GetComponentLookup<StorageAreaData>(true);

            SetupRootBindings();
            SetupOverlayBindings();
            SetupGroupManagementPanelBindings();
            SetupPolicyBindings();
            SetupSettingsBindings();
        }

        protected override void OnDestroy()
        {
            SaveSettingsIfDue(force: true);

            base.OnDestroy();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);

            m_OwnsParkAdventures = PlatformManager.instance.IsDlcOwned(Dlc.ParkAdventures);
            Mod.log.Debug($"Checked Park Adventures ownership; owned:{m_OwnsParkAdventures}");
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            /*
            Update UI bindings with the latest data if it's been mutated or if the refresh interval says it's time to update

            This is to avoid writing data to the UI that hasn't changed, every single frame...
            */

            int groupVersion = m_GroupSystem.Version;
            int statsVersion = m_StatsSystem.StatsVersion;
            int typeFilter = m_OverlaySystem.TypeFilter;
            int targetVersion = m_ServiceBuildingSystem.TargetVersion;
            int assignmentOrderVersion = EntityManager.GetComponentOrderVersion<DistrictGroupAssignment>();
            Entity selectingGroup = m_SelectionSystem.SelectingGroup;

            bool mutated = groupVersion != m_LastSeenGroupVersion;
            // The stats sweep lands a frame or more after it was asked for, so its totals arrive on their own.
            bool statsArrived = statsVersion != m_LastSeenStatsVersion;
            bool filterChanged = typeFilter != m_LastSeenTypeFilter;
            bool targetsChanged = targetVersion != m_LastSeenTargetVersion;
            // A demolished building leaves its group without any mutation, but it does change which buildings are assigned.
            bool assignmentsReordered = assignmentOrderVersion != m_LastSeenAssignmentOrderVersion;

            m_LastSeenGroupVersion = groupVersion;
            m_LastSeenStatsVersion = statsVersion;
            m_LastSeenTypeFilter = typeFilter;
            m_LastSeenTargetVersion = targetVersion;
            m_LastSeenAssignmentOrderVersion = assignmentOrderVersion;

            // To avoid heavy UI updates on a single frame, they're staggered into different phases
            bool groupsRefreshDue = RefreshClock.IsDue(RefreshPhase.Groups, ref m_LastSeenGroupsRefreshVersion);
            bool serviceBuildingsRefreshDue = RefreshClock.IsDue(
                RefreshPhase.ServiceBuildings,
                ref m_LastSeenServiceBuildingsRefreshVersion);

            /*
                A due refresh only asks for a fresh sweep rather than writing the group stats straight away.
                The sweep lands a frame or more later and reports itself through statsArrived, which writes them once.
                Writing on the due frame too would send the whole payload twice, the first time with the old stats.
                Stats are only asked for while a view showing them is open, so nothing else ever starts a sweep.

                The group list carries nothing a sweep works out, so the views that only need it never redraw for one.
            */
            if (groupsRefreshDue)
            {
                m_StatsSystem.InvalidateDistrictStats();
                if (m_GroupStatsBinding.active)
                {
                    m_StatsSystem.RequestStats();
                }
            }

            if (mutated || assignmentsReordered)
            {
                m_GroupsBinding.Update();
            }

            if (mutated || assignmentsReordered || statsArrived)
            {
                m_GroupStatsBinding.Update();
            }

            if (mutated || filterChanged || targetsChanged || serviceBuildingsRefreshDue)
            {
                m_ServiceBuildingsBinding.Update();
            }

            if (selectingGroup != m_LastSeenSelectingGroup)
            {
                m_LastSeenSelectingGroup = selectingGroup;
                m_SelectingGroupBinding.Update();
            }

            int policyListVersion = m_PolicySystem.ListVersion;
            int districtPolicyStateVersion = m_PolicySystem.DistrictStateVersion;
            int compositionVersion = m_GroupSystem.GroupCompositionVersion;
            Entity focusedGroup = m_GroupSystem.FocusedGroup;
            GroupServiceType focusedType = GetFocusedGroupType();
            IReadOnlyList<DistrictPolicy> focusedPolicies = m_PolicySystem.GetPolicies(focusedType);

            bool policyListRebuilt = policyListVersion != m_LastSeenPolicyListVersion;
            bool districtPoliciesChanged = districtPolicyStateVersion != m_LastSeenDistrictPolicyStateVersion;
            bool membersChanged = compositionVersion != m_LastSeenGroupCompositionVersion;
            bool focusChanged = focusedGroup != m_LastSeenFocusedGroup;
            bool policyListSwapped = !ReferenceEquals(focusedPolicies, m_WrittenPolicyList);

            m_LastSeenPolicyListVersion = policyListVersion;
            m_LastSeenDistrictPolicyStateVersion = districtPolicyStateVersion;
            m_LastSeenGroupCompositionVersion = compositionVersion;
            m_LastSeenFocusedGroup = focusedGroup;

            // Visitors and park experience both grow without touching any policy, so a park group's policies are also read again on a timer
            bool parkProgressDue = GroupServiceTypes.HoldsParkDistricts(focusedType)
                && RefreshClock.IsDue(RefreshPhase.ParkPolicies, ref m_LastSeenParkPoliciesRefreshVersion);

            /*
                The policy list is the costly half to write, since the game's own requirement and effect
                descriptions are built fresh for every policy, and it changes far less often than how the
                districts have each policy set. Its only moving part is the unlock progress a locked policy
                shows, which for park policies is park experience.
            */
            if (policyListRebuilt || policyListSwapped || (parkProgressDue && HasLockedPolicy(focusedPolicies)))
            {
                m_GroupPoliciesBinding.Update();
            }

            if (policyListRebuilt || districtPoliciesChanged || membersChanged || focusChanged || parkProgressDue)
            {
                m_GroupPolicyStatesBinding.Update();
            }

            SaveSettingsIfDue();
        }

        // The type of the group on screen, or Generic when there is none.
        private GroupServiceType GetFocusedGroupType() =>
            EntityManager.TryGetComponent(m_GroupSystem.FocusedGroup, out DistrictGroupData group)
                ? group.m_Type
                : GroupServiceType.Generic;

        private static bool HasLockedPolicy(IReadOnlyList<DistrictPolicy> policies)
        {
            foreach (DistrictPolicy policy in policies)
            {
                if (policy.m_Requirement.m_Locked)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsCameraBlockingPanel()
        {
            IGameCameraController active = m_CameraUpdateSystem.activeCameraController;

            if (ReferenceEquals(active, m_CameraUpdateSystem.gamePlayController))
            {
                return false;
            }

            return !ReferenceEquals(active, m_CameraUpdateSystem.orbitCameraController)
                || m_CameraUpdateSystem.orbitCameraController.mode != Game.OrbitCameraController.Mode.Follow;
        }

        // Global bindings not scoped to any one panel
        private void SetupRootBindings()
        {
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "isDebugBuild",
                () => IsDebugBuild));

            // Lets the UI drop its own Debug lines before paying to send them over
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "debugLogging",
                () => Mod.log.isDebugEnabled));

            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "modIconVisible",
                () => (Mod.Settings?.AlwaysUnlockMod ?? Setting.kDefaultAlwaysUnlockMod)
                    || m_GroupSystem.DistrictsUnlocked));

            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "ownsParkAdventures",
                () => m_OwnsParkAdventures));

            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "selectedBuildingHasGroupAssignment",
                () => EntityManager.Exists(m_SelectedInfoUISystem.selectedEntity)
                    && m_GroupSystem.IsBuildingAssigned(m_SelectedInfoUISystem.selectedEntity)));

            AddBinding(new TriggerBinding<string, string>(kBindingGroup, "log", LogFromUI));
        }

        private void SetupOverlayBindings()
        {
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "areasVisible",
                () => m_OverlaySystem.AreasVisible));
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "showOverlay",
                () => m_OverlaySystem.ShowOverlay));
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "areaToolActive",
                () => m_OverlaySystem.IsAreaToolActive));
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "overlayVisible",
                () => m_OverlaySystem.Visible));
            // Everything that means our panel doesn't belong on screen right now
            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "shouldDismissPanel",
                () => m_GamePanelUISystem.activePanel is InfoviewMenu
                    || m_SelectedInfoUISystem.selectedEntity != Entity.Null
                    || IsCameraBlockingPanel()
                    || (m_ToolSystem.activeTool != null
                        && m_ToolSystem.activeTool != m_DefaultToolSystem
                        && m_ToolSystem.activeTool != m_AreaToolSystem
                        && m_ToolSystem.activeTool != m_SelectionToolSystem)));

            AddBinding(new TriggerBinding<bool>(kBindingGroup, "setOverlay", OnPanelOpenChanged));
            AddBinding(new TriggerBinding<int>(kBindingGroup, "setOverlayFilter",
                type => m_OverlaySystem.SetTypeFilter(type)));
            AddBinding(new TriggerBinding<bool>(kBindingGroup, "setAreasVisible",
                visible => m_OverlaySystem.SetAreasVisible(visible)));
            AddBinding(new TriggerBinding<bool>(kBindingGroup, "setShowOverlay",
                show => m_OverlaySystem.SetShowOverlay(show)));

            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "showServiceBuildings",
                () => m_ServiceBuildingSystem.ShowServiceBuildings));
            AddBinding(new TriggerBinding<bool>(kBindingGroup, "setShowServiceBuildings",
                show => m_ServiceBuildingSystem.SetShowServiceBuildings(show)));
            AddBinding(new TriggerBinding<bool>(kBindingGroup, "setHideAssignedBuildings",
                hide => m_ServiceBuildingSystem.SetHideAssignedBuildings(hide)));
        }

        private void SetupPolicyBindings()
        {
            m_GroupPoliciesBinding = new RawValueBinding(kBindingGroup, "groupPolicies", WriteGroupPolicies);
            m_GroupPolicyStatesBinding = new RawValueBinding(kBindingGroup, "groupPolicyStates", WriteGroupPolicyStates);
            AddBinding(m_GroupPoliciesBinding);
            AddBinding(m_GroupPolicyStatesBinding);

            AddUpdateBinding(new GetterValueBinding<bool>(kBindingGroup, "allowPoliciesForAllGroupTypes",
                () => Mod.Settings?.AllowPoliciesForAllGroupTypes ?? Setting.kDefaultAllowPoliciesForAllGroupTypes));

            AddBinding(new TriggerBinding<Entity, Entity, bool>(kBindingGroup, "setGroupPolicyActive",
                (group, policy, active) => m_PolicySystem.SetGroupPolicyActive(group, policy, active)));
            AddBinding(new TriggerBinding<Entity, Entity, float>(kBindingGroup, "setGroupPolicyValue",
                (group, policy, value) => m_PolicySystem.SetGroupPolicyValue(group, policy, value)));
            AddBinding(new TriggerBinding<Entity, Entity, bool>(kBindingGroup, "setDistrictPolicyActive",
                (district, policy, active) => m_PolicySystem.SetDistrictPolicyActive(district, policy, active)));
            AddBinding(new TriggerBinding<Entity, Entity, float>(kBindingGroup, "setDistrictPolicyValue",
                (district, policy, value) => m_PolicySystem.SetDistrictPolicyValue(district, policy, value)));
        }

        private void SetupGroupManagementPanelBindings()
        {
            m_GroupsBinding = new RawValueBinding(kBindingGroup, "groups", WriteGroups);
            m_GroupStatsBinding = new RawValueBinding(kBindingGroup, "groupStats", WriteGroupStats);
            m_ServiceBuildingsBinding = new RawValueBinding(kBindingGroup, "serviceBuildings", WriteServiceBuildings);
            m_SelectingGroupBinding = new RawValueBinding(kBindingGroup, "selectingGroup",
                writer => WriteEntity(writer, m_SelectionSystem.SelectingGroup));
            AddBinding(m_GroupsBinding);
            AddBinding(m_GroupStatsBinding);
            AddBinding(m_ServiceBuildingsBinding);
            AddBinding(m_SelectingGroupBinding);

            AddBinding(new TriggerBinding(kBindingGroup, "createGroup",
                () => m_GroupSystem.CreateGroup((GroupServiceType)m_OverlaySystem.TypeFilter)));
            AddBinding(new TriggerBinding<Entity>(kBindingGroup, "deleteGroup",
                group => m_GroupSystem.DeleteGroup(group)));
            AddBinding(new TriggerBinding<Entity, string>(kBindingGroup, "renameGroup",
                (group, name) => m_GroupSystem.RenameGroup(group, name)));
            AddBinding(new TriggerBinding<Entity, int>(kBindingGroup, "setGroupType",
                (group, type) => OnSetGroupType(group, (GroupServiceType)type)));
            AddBinding(new TriggerBinding<Entity, Color>(kBindingGroup, "setGroupColor",
                (group, color) => m_GroupSystem.SetGroupColor(group, color)));
            AddBinding(new TriggerBinding<Entity, Entity>(kBindingGroup, "removeMember",
                (group, district) =>
                {
                    m_GroupSystem.RemoveMember(group, district);
                    m_SelectionSystem.NotifyMemberRemoved(group);
                }));
            AddBinding(new TriggerBinding<Entity>(kBindingGroup, "toggleDistrictSelection",
                group => m_SelectionSystem.ToggleSelection(group)));

            // The group info panel narrows the overlay and the service-building markers to the one
            // group it shows; clearing widens both back out to the panel's filtered type.
            AddBinding(new TriggerBinding<Entity>(kBindingGroup, "setFocusedGroup",
                group => m_GroupSystem.SetFocusedGroup(group)));
            AddBinding(new TriggerBinding(kBindingGroup, "clearFocusedGroup",
                () => m_GroupSystem.SetFocusedGroup(Entity.Null)));

            // The info-panel section's own "assignGroup"/"unassignGroup" always mean
            // the selected building; these name the building instead, since the
            // panel assigns buildings it never selects.
            AddBinding(new TriggerBinding<Entity, Entity>(kBindingGroup, "assignBuildingGroup",
                (building, group) => m_GroupSystem.AssignBuilding(building, group)));
            AddBinding(new TriggerBinding<Entity>(kBindingGroup, "unassignBuildingGroup",
                building => m_GroupSystem.UnassignBuilding(building)));
        }
    }
}
