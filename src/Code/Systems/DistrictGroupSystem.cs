using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.Areas;
using Game.Simulation;
using Game.UI;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace DistrictGroups
{
    // System that actually owns district-group entities and expands group membership into ServiceDistrict buffers of assigned buildings.
    //
    // Persistence: groups are ordinary entities whose components implement ISerializable, so the game's save system handles them.
    public partial class DistrictGroupSystem : GameSystemBase
    {
        // Default colors that are assigned in order to groups as they are created.
        private static readonly Color[] kPalette =
        {
            new Color(0.90f, 0.30f, 0.25f, 1f), // red
            new Color(0.25f, 0.55f, 0.95f, 1f), // blue
            new Color(0.30f, 0.80f, 0.40f, 1f), // green
            new Color(0.95f, 0.75f, 0.20f, 1f), // amber
            new Color(0.70f, 0.40f, 0.90f, 1f), // purple
            new Color(0.20f, 0.80f, 0.80f, 1f), // teal
            new Color(0.95f, 0.50f, 0.75f, 1f), // pink
            new Color(0.60f, 0.75f, 0.20f, 1f), // olive
            new Color(0.95f, 0.55f, 0.15f, 1f), // orange
            new Color(0.45f, 0.50f, 0.95f, 1f), // indigo
            new Color(0.55f, 0.35f, 0.20f, 1f), // brown
            new Color(0.55f, 0.60f, 0.65f, 1f), // slate
        };

        private EntityQuery m_GroupQuery;
        private EntityQuery m_AssignmentQuery;
        // Same component as m_AssignmentQuery, but including disabled (unassigned) buildings too
        private EntityQuery m_AllAssignmentsQuery;
        private EntityQuery m_UnlockedDistrictPrefabQuery;

        // Whether the city has progressed far enough to draw districts, without which there is nothing to group.
        public bool DistrictsUnlocked => !m_UnlockedDistrictPrefabQuery.IsEmpty;

        // Bumped on every group/assignment mutation (including renames and per-building assignment)
        public int Version { get; private set; }
        // Bumped only when a group's membership, type, or color changes
        public int GroupCompositionVersion { get; private set; }
        // Bumped only when a group's name changes, or a group is created or deleted
        public int NameVersion { get; private set; }

        // The one group the player is looking at in detail, or Entity.Null when they aren't looking at any.
        private Entity m_FocusedGroup = Entity.Null;
        public Entity FocusedGroup => m_FocusedGroup;

        // Next palette index to hand out to a newly created group.
        private int m_NextColorIndex;

        // Read-only usage only (GetRenderedLabelName in the Debug partial) - group labels read the
        // name directly off DistrictGroupData each rebuild, no NameSystem registration needed.
        private NameSystem m_NameSystem;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();
            m_GroupQuery = GetEntityQuery(ComponentType.ReadOnly<DistrictGroupData>());
            m_AssignmentQuery = GetEntityQuery(ComponentType.ReadOnly<DistrictGroupAssignment>());
            m_AllAssignmentsQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<DistrictGroupAssignment>() },
                Options = EntityQueryOptions.IgnoreComponentEnabledState,
            });
            m_UnlockedDistrictPrefabQuery = GetEntityQuery(
                ComponentType.ReadOnly<DistrictData>(),
                ComponentType.Exclude<Locked>());
            InitializeDebugSupport();
            Enabled = false;
        }

        protected override void OnUpdate()
        {
        }

        // The game only purges entities it knows about when a city unloads, so mod-created group entities survive into the next session as ghosts with dangling references
        // Purge before every load; the incoming save then deserializes its own groups fresh.
        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            int count = m_GroupQuery.CalculateEntityCount();
            if (count > 0)
            {
                Mod.log.Info($"Purging leftover groups on preload; purpose:{purpose} mode:{mode} count:{count}");
                EntityManager.DestroyEntity(m_GroupQuery);
            }
            m_NextColorIndex = 0;

            // Named the outgoing city's group, and the panel that set it is gone with that city.
            m_FocusedGroup = Entity.Null;
        }

        // Safety net for saves that already contain corrupted groups: drop member entries whose district no longer exists,
        // or is not of the kind the group's type holds.
        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode != GameMode.Game)
            {
                return;
            }

            using NativeArray<Entity> groups = m_GroupQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity group in groups)
            {
                GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
                DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group);
                int pruned = 0;
                for (int i = members.Length - 1; i >= 0; i--)
                {
                    Entity district = members[i].m_District;
                    if (!EntityManager.Exists(district) || !CanHoldDistrict(type, district))
                    {
                        members.RemoveAt(i);
                        pruned++;
                    }
                }
                if (pruned > 0)
                {
                    Mod.log.Info($"Load cleanup pruned dangling members; group:{GetGroupName(group)} count:{pruned}");
                    ReexpandGroup(group);
                }
            }

            // Saves from before m_Color existed deserialize it with a negative alpha; hand those
            // groups a real palette color now so every group ends the load with an intrinsic color.
            foreach (Entity group in groups)
            {
                DistrictGroupData data = EntityManager.GetComponentData<DistrictGroupData>(group);
                if (data.m_Color.a < 0f)
                {
                    data.m_Color = kPalette[m_NextColorIndex++ % kPalette.Length];
                    EntityManager.SetComponentData(group, data);
                    Mod.log.Debug($"Assigned color to legacy group; group:{GetGroupName(group)}");
                }
            }

            m_NextColorIndex = groups.Length;
        }

        // Shared with DistrictGroupSection, which detects the type of whatever
        // building is currently selected in the info panel.
        public GroupServiceType DetectServiceType(Entity prefab)
        {
            if (!EntityManager.Exists(prefab))
            {
                return GroupServiceType.Generic;
            }
            if (EntityManager.HasComponent<PoliceStationData>(prefab)) return GroupServiceType.Police;
            if (EntityManager.HasComponent<PrisonData>(prefab)) return GroupServiceType.Police;
            if (EntityManager.HasComponent<FireStationData>(prefab)) return GroupServiceType.Fire;
            if (EntityManager.HasComponent<EmergencyShelterData>(prefab)) return GroupServiceType.Fire;
            if (EntityManager.HasComponent<HospitalData>(prefab)) return GroupServiceType.Healthcare;
            if (EntityManager.HasComponent<DeathcareFacilityData>(prefab)) return GroupServiceType.Deathcare;
            if (EntityManager.HasComponent<GarbageFacilityData>(prefab)) return GroupServiceType.Garbage;
            if (EntityManager.HasComponent<PostFacilityData>(prefab)) return GroupServiceType.Post;
            if (EntityManager.HasComponent<AdminBuildingData>(prefab)) return GroupServiceType.Administration;
            if (EntityManager.HasComponent<WelfareOfficeData>(prefab)) return GroupServiceType.Administration;
            if (EntityManager.HasComponent<MaintenanceDepotData>(prefab)
                && (EntityManager.GetComponentData<MaintenanceDepotData>(prefab).m_MaintenanceType & MaintenanceType.Park) != 0)
            {
                return GroupServiceType.Parks;
            }
            if (EntityManager.HasComponent<SchoolData>(prefab))
            {
                SchoolData school = EntityManager.GetComponentData<SchoolData>(prefab);
                switch (school.m_EducationLevel)
                {
                    case 1: return GroupServiceType.EducationElementary;
                    case 2: return GroupServiceType.EducationHighSchool;
                    case 3: return GroupServiceType.EducationCollege;
                    default: return GroupServiceType.EducationUniversity;
                }
            }
            return GroupServiceType.Generic;
        }

        public GroupServiceType DetectBuildingServiceType(Entity building)
        {
            if (!EntityManager.HasComponent<PrefabRef>(building))
            {
                return GroupServiceType.Generic;
            }
            Entity prefab = EntityManager.GetComponentData<PrefabRef>(building).m_Prefab;
            return DetectServiceType(prefab);
        }

        // Administration is never a pickable group type,
        // so welfare offices and administration buildings may only join Civic (Generic) groups.
        public bool IsRestrictedToGenericGroup(Entity prefab)
        {
            return EntityManager.Exists(prefab)
                && (EntityManager.HasComponent<WelfareOfficeData>(prefab) || EntityManager.HasComponent<AdminBuildingData>(prefab));
        }

        // Whether a district is of the kind that groups of this type hold.
        public bool CanHoldDistrict(GroupServiceType type, Entity district) =>
            GroupServiceTypes.HoldsParkDistricts(type)
                ? EntityManager.HasComponent<LeisureDistrict>(district)
                : EntityManager.HasComponent<District>(district);

        // Whether a building can be told to serve the kind of district that groups of this type hold.
        public bool CanServeGroupType(Entity building, GroupServiceType type) =>
            GroupServiceTypes.HoldsParkDistricts(type)
                ? EntityManager.HasBuffer<ServiceOverlayDistrict>(building)
                : EntityManager.HasBuffer<ServiceDistrict>(building);

        // Creates a group of the given type under the next default name.
        public Entity CreateGroup(GroupServiceType type)
        {
            string template = LocalizedText.Get(LocalizationKey.NewGroupDefaultName, "New Group {NUMBER}");
            string name = template.Replace("{NUMBER}", (m_GroupQuery.CalculateEntityCount() + 1).ToString());
            return CreateGroup(name, type);
        }

        public Entity CreateGroup(string name, GroupServiceType type)
        {
            Entity group = EntityManager.CreateEntity();
            Color color = kPalette[m_NextColorIndex++ % kPalette.Length];
            EntityManager.AddComponentData(group, new DistrictGroupData { m_Name = name, m_Type = type, m_Color = color });
            EntityManager.AddBuffer<DistrictGroupMember>(group);
            Version++;
            GroupCompositionVersion++;
            NameVersion++;
            Mod.log.Debug($"Created new group; group:{group} type:{type}");
            return group;
        }

        // Narrows the world view to a single group while its details are on screen. Entity.Null - or
        // a group the world no longer has - widens it back out to the panel's whole filtered type.
        public void SetFocusedGroup(Entity group)
        {
            bool groupExists = EntityManager.Exists(group);
            Entity focused = groupExists ? group : Entity.Null;
            if (m_FocusedGroup == focused)
            {
                return;
            }

            m_FocusedGroup = focused;
            Mod.log.Debug($"Focused group changed; group:{m_FocusedGroup}");
        }

        public void DeleteGroup(Entity group)
        {
            Mod.log.Debug($"Deleting group; group:{group}");

            // Nothing may go on pointing at a group that is about to stop existing.
            if (m_FocusedGroup == group)
            {
                SetFocusedGroup(Entity.Null);
            }

            using NativeArray<Entity> buildings = GetAssignedBuildings(group, Allocator.Temp);
            foreach (Entity building in buildings)
            {
                UnassignBuilding(building);
            }
            EntityManager.DestroyEntity(group);
            Version++;
            GroupCompositionVersion++;
            NameVersion++;
            Mod.log.Debug($"Finished deleting group; group:{group}");
        }

        public void RenameGroup(Entity group, string name)
        {
            DistrictGroupData data = EntityManager.GetComponentData<DistrictGroupData>(group);
            data.m_Name = name;
            EntityManager.SetComponentData(group, data);
            Version++;
            NameVersion++;
            Mod.log.Debug($"Renamed group; group:{group} name:{name}");
        }

        // Changes a group's type, letting go of any district or building the new type has no place for.
        public void SetGroupType(Entity group, GroupServiceType type)
        {
            DistrictGroupData data = EntityManager.GetComponentData<DistrictGroupData>(group);
            bool districtKindChanged =
                GroupServiceTypes.HoldsParkDistricts(data.m_Type) != GroupServiceTypes.HoldsParkDistricts(type);
            data.m_Type = type;
            EntityManager.SetComponentData(group, data);
            if (districtKindChanged)
            {
                RemoveMismatchedContents(group, type);
            }
            Version++;
            GroupCompositionVersion++;
            Mod.log.Debug($"Set group type; group:{group} type:{type}");
        }

        private void RemoveMismatchedContents(Entity group, GroupServiceType type)
        {
            /*
                Buildings go first, while their own district lists are still intact: one that leaves the group
                keeps serving the districts it already had, and only the ones that stay follow the emptied group.
            */
            int buildingCount = 0;
            using NativeArray<Entity> buildings = GetAssignedBuildings(group, Allocator.Temp);
            foreach (Entity building in buildings)
            {
                if (!CanServeGroupType(building, type))
                {
                    UnassignBuilding(building);
                    buildingCount++;
                }
            }

            int districtCount = 0;
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group);
            for (int i = members.Length - 1; i >= 0; i--)
            {
                if (!CanHoldDistrict(type, members[i].m_District))
                {
                    members.RemoveAt(i);
                    districtCount++;
                }
            }

            ReexpandGroup(group);
            Mod.log.Debug($"Removed contents the new group type cannot hold; group:{group} type:{type} " +
                $"district_count:{districtCount} building_count:{buildingCount}");
        }

        // Notifies the system that the composition has changed from external systems.
        public void NotifyCompositionChanged()
        {
            Version++;
            GroupCompositionVersion++;
        }

        public void SetGroupColor(Entity group, Color color)
        {
            DistrictGroupData data = EntityManager.GetComponentData<DistrictGroupData>(group);
            data.m_Color = color;
            EntityManager.SetComponentData(group, data);
            Version++;
            GroupCompositionVersion++;
            Mod.log.Debug($"Set group color; group:{group}");
        }

        // Adds a district to the group, or returns false when it is already there or the group's type cannot hold it.
        public bool AddMember(Entity group, Entity district)
        {
            Mod.log.Debug($"Adding district to group; district:{district} group:{group}");
            GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
            if (!CanHoldDistrict(type, district))
            {
                Mod.log.Warn($"Cannot add district, group type does not hold its kind; district:{district} group:{group} type:{type}");
                return false;
            }
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group);
            foreach (DistrictGroupMember member in members)
            {
                if (member.m_District == district)
                {
                    Mod.log.Debug($"District already in group, skipping; district:{district} group:{group}");
                    return false;
                }
            }
            members.Add(new DistrictGroupMember(district));
            ReexpandGroup(group);
            Version++;
            GroupCompositionVersion++;
            Mod.log.Debug($"Finished adding district to group; district:{district} group:{group}");
            return true;
        }

        public bool RemoveMember(Entity group, Entity district)
        {
            Mod.log.Debug($"Removing district from group; district:{district} group:{group}");
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group);
            for (int i = 0; i < members.Length; i++)
            {
                if (members[i].m_District == district)
                {
                    members.RemoveAt(i);
                    ReexpandGroup(group);
                    Version++;
                    GroupCompositionVersion++;
                    Mod.log.Debug($"Finished removing district from group; district:{district} group:{group}");
                    return true;
                }
            }
            Mod.log.Debug($"District not found in group, skipping; district:{district} group:{group}");
            return false;
        }

        // Updates the member districts of the provided group, leaving out any its type cannot hold.
        public void SetMembers(Entity group, NativeArray<Entity> desiredDistricts)
        {
            GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group);
            members.Clear();
            foreach (Entity district in desiredDistricts)
            {
                if (CanHoldDistrict(type, district))
                {
                    members.Add(new DistrictGroupMember(district));
                }
            }
            Version++;
            GroupCompositionVersion++;
            Mod.log.Debug($"Set group members from selection; group:{group} count:{members.Length}");
        }

        // while assigned, the group owns the content of every operating district buffer the building has.
        public bool AssignBuilding(Entity building, Entity group)
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;
            GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
            if (!CanServeGroupType(building, type))
            {
                Mod.log.Error($"Cannot assign group, building cannot serve its kind of district; building:{building} group:{group} type:{type}");
                return false;
            }
            if (EntityManager.HasComponent<DistrictGroupAssignment>(building))
            {
                EntityManager.SetComponentData(building, new DistrictGroupAssignment(group));
                EntityManager.SetComponentEnabled<DistrictGroupAssignment>(building, true);
            }
            else
            {
                EntityManager.AddComponentData(building, new DistrictGroupAssignment(group));
            }
            double assignmentMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds : 0.0;
            ExpandToBuilding(building, group);
            Version++;

            if (debugLogging)
            {
                double totalMs = stopwatch.Elapsed.TotalMilliseconds;
                Mod.log.Debug($"Assigned group to building; group:{group} building:{building} " +
                    $"duration_ms:{totalMs:F3} assignment_ms:{assignmentMs:F3} expand_ms:{totalMs - assignmentMs:F3}");
            }

            return true;
        }

        public bool UnassignBuilding(Entity building)
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;
            if (!EntityManager.HasComponent<DistrictGroupAssignment>(building)
                || EntityManager.GetComponentData<DistrictGroupAssignment>(building).m_Group == Entity.Null)
            {
                Mod.log.Debug($"Building has no group assignment, skipping; building:{building}");
                return false;
            }
            // m_Group is the source of truth for "assigned" (robust even if the enabled bit doesn't
            // round-trip through save/load); disabling too is what keeps this off the query fast path.
            EntityManager.SetComponentData(building, new DistrictGroupAssignment(Entity.Null));
            EntityManager.SetComponentEnabled<DistrictGroupAssignment>(building, false);
            double assignmentMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds : 0.0;
            Version++;

            if (debugLogging)
            {
                Mod.log.Debug($"Unassigned building; building:{building} " +
                    $"duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3} assignment_ms:{assignmentMs:F3}");
            }

            return true;
        }

        public void ReexpandGroup(Entity group)
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;

            using NativeArray<Entity> buildings = GetAssignedBuildings(group, Allocator.Temp);
            double lookupMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds : 0.0;
            using NativeArray<Entity> validDistricts = GetValidMemberDistricts(group, Allocator.Temp);
            foreach (Entity building in buildings)
            {
                ExpandToBuilding(building, validDistricts);
            }

            if (debugLogging)
            {
                Mod.log.Debug($"Reexpanded group; group:{GetGroupName(group)} duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3} " +
                    $"lookup_ms:{lookupMs:F3} building_count:{buildings.Length} district_count:{validDistricts.Length}");
            }
        }

        private void ExpandToBuilding(Entity building, Entity group)
        {
            using NativeArray<Entity> validDistricts = GetValidMemberDistricts(group, Allocator.Temp);
            ExpandToBuilding(building, validDistricts);
        }

        private void ExpandToBuilding(Entity building, NativeArray<Entity> validDistricts)
        {
            /*
                The game keeps city districts and park districts in separate buffers, and a park maintenance
                depot carries both and serves everything listed in either. Both are emptied before one is
                filled, or the depot would go on serving districts the group knows nothing about.
            */
            bool servesCityDistricts = EntityManager.HasBuffer<ServiceDistrict>(building);
            bool servesParkDistricts = EntityManager.HasBuffer<ServiceOverlayDistrict>(building);
            DynamicBuffer<ServiceDistrict> cityDistricts = servesCityDistricts
                ? EntityManager.GetBuffer<ServiceDistrict>(building)
                : default;
            DynamicBuffer<ServiceOverlayDistrict> parkDistricts = servesParkDistricts
                ? EntityManager.GetBuffer<ServiceOverlayDistrict>(building)
                : default;

            if (servesCityDistricts)
            {
                cityDistricts.Clear();
            }
            if (servesParkDistricts)
            {
                parkDistricts.Clear();
            }

            foreach (Entity district in validDistricts)
            {
                bool isParkDistrict = EntityManager.HasComponent<LeisureDistrict>(district);
                if (isParkDistrict && servesParkDistricts)
                {
                    parkDistricts.Add(new ServiceOverlayDistrict(district));
                }
                else if (!isParkDistrict && servesCityDistricts)
                {
                    cityDistricts.Add(new ServiceDistrict(district));
                }
            }
        }

        // The group's member districts that still exist, which is the only set safe to hand onwards.
        //
        // membership pruning happens in DistrictGroupSyncSystem and on load,
        // but a dead district must never reach a vanilla buffer.
        // Filtered once per group instead of once per assigned building.
        public NativeArray<Entity> GetValidMemberDistricts(Entity group, Allocator allocator)
        {
            GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group, isReadOnly: true);
            using NativeList<Entity> valid = new NativeList<Entity>(members.Length, Allocator.Temp);
            foreach (DistrictGroupMember member in members)
            {
                Entity district = member.m_District;
                if (!EntityManager.Exists(district)
                    || !CanHoldDistrict(type, district)
                    || EntityManager.HasComponent<Game.Common.Deleted>(district))
                {
                    continue;
                }
                valid.Add(district);
            }
            return valid.ToArray(allocator);
        }

        public NativeArray<Entity> GetGroups(Allocator allocator)
        {
            return m_GroupQuery.ToEntityArray(allocator);
        }

        public bool HasGroups => !m_GroupQuery.IsEmptyIgnoreFilter;

        public NativeArray<Entity> GetAssignedBuildings(Entity group, Allocator allocator)
        {
            using NativeArray<Entity> candidates = m_AssignmentQuery.ToEntityArray(Allocator.Temp);
            using NativeArray<DistrictGroupAssignment> assignments = m_AssignmentQuery.ToComponentDataArray<DistrictGroupAssignment>(Allocator.Temp);
            using NativeList<Entity> result = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            for (int i = 0; i < candidates.Length; i++)
            {
                if (assignments[i].m_Group == group)
                {
                    result.Add(candidates[i]);
                }
            }
            return result.ToArray(allocator);
        }

        public Entity FindGroupByName(string name)
        {
            using NativeArray<Entity> groups = m_GroupQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity group in groups)
            {
                if (EntityManager.GetComponentData<DistrictGroupData>(group).m_Name.ToString() == name)
                {
                    return group;
                }
            }
            return Entity.Null;
        }

        public string GetGroupName(Entity group)
        {
            return EntityManager.Exists(group) && EntityManager.HasComponent<DistrictGroupData>(group)
                ? EntityManager.GetComponentData<DistrictGroupData>(group).m_Name.ToString()
                : "<missing>";
        }

        // Wipes every group and building assignment the mod has ever written
        public void RemoveAllData()
        {
            int groupCount = m_GroupQuery.CalculateEntityCount();
            using NativeArray<Entity> assignedBuildings = m_AllAssignmentsQuery.ToEntityArray(Allocator.Temp);
            Mod.log.Info($"Removing all district-group data from the world; group_count:{groupCount} building_count:{assignedBuildings.Length}");

            foreach (Entity building in assignedBuildings)
            {
                EntityManager.RemoveComponent<DistrictGroupAssignment>(building);
            }

            EntityManager.DestroyEntity(m_GroupQuery);

            m_FocusedGroup = Entity.Null;
            m_NextColorIndex = 0;
            Version++;
            GroupCompositionVersion++;
            NameVersion++;

            Mod.log.Info("Finished removing all district-group data from the world");
        }

        // Same definition UnassignBuilding checks: m_Group is authoritative, not the enabled bit.
        public bool IsBuildingAssigned(Entity building) =>
            EntityManager.HasComponent<DistrictGroupAssignment>(building)
            && EntityManager.GetComponentData<DistrictGroupAssignment>(building).m_Group != Entity.Null;
    }
}
