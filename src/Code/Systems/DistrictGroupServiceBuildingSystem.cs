using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Common;
using Game.Prefabs;
using Game.Tools;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace DistrictGroups
{
    // Controls the visibility of the Service Buildings in the District Groups Overlay
    public partial class DistrictGroupServiceBuildingSystem : GameSystemBase
    {
        private const float kSampleIntervalSeconds = 4f;
        private float m_LastSampleTime = float.NegativeInfinity;

        private const int kUnfilteredTargetVersion = -1;

        // Maps building and group types to their appropriate marker Prefab name
        private static readonly Dictionary<GroupServiceType, string> kTypeIconPrefabNames = new Dictionary<GroupServiceType, string>
        {
            { GroupServiceType.Generic, "Admin Building" },
            { GroupServiceType.Police, "Police Station" },
            { GroupServiceType.Fire, "Fire Station" },
            { GroupServiceType.Healthcare, "Hospital" },
            { GroupServiceType.Deathcare, "Deathcare Facility" },
            { GroupServiceType.Garbage, "Garbage Facility" },
            { GroupServiceType.EducationElementary, "School" },
            { GroupServiceType.EducationHighSchool, "School" },
            { GroupServiceType.EducationCollege, "School" },
            { GroupServiceType.EducationUniversity, "School" },
            { GroupServiceType.Post, "Post Facility" },
            { GroupServiceType.Parks, "Park Maintenance Depot" },
            { GroupServiceType.Administration, "Admin Building" },
        };

        private DistrictGroupSystem m_GroupSystem;
        private DistrictGroupOverlaySystem m_OverlaySystem;
        private GameScreenUISystem m_GameScreenUISystem;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_NotificationIconPrefabQuery;

        private Dictionary<GroupServiceType, TypeTargets> m_TypeTargets;

        private readonly Dictionary<GroupServiceType, Entity> m_IconPrefabEntities = new Dictionary<GroupServiceType, Entity>();

        private bool m_ShowServiceBuildings;
        public bool ShowServiceBuildings => m_ShowServiceBuildings;

        private bool m_HideAssignedBuildings;

        // Identifies the set GetTargetBuildings currently answers with, changing whenever that answer could have.
        // Assignments only add or drop buildings from that set while assigned ones are being hidden.
        public int TargetVersion => m_HideAssignedBuildings ? m_GroupSystem.Version : kUnfilteredTargetVersion;

        // What the markers on screen right now were built from
        private GroupServiceType m_MarkedType = GroupServiceType.Generic;
        private Entity m_MarkedGroup = Entity.Null;
        private int m_MarkedSetVersion = kUnfilteredTargetVersion;
        private int m_MarkedBuildingsOrderVersion;

        // Whether those markers were built while the overlay was active.
        private bool m_MarkedWhileActive = false;

        private readonly Dictionary<Entity, Entity> m_Markers = new Dictionary<Entity, Entity>();

        // Reused scratch buffers for batching work and avoiding GC pressure with creating these frequently
        private readonly HashSet<Entity> m_TargetBuffer = new HashSet<Entity>();
        private readonly List<Entity> m_StaleBuffer = new List<Entity>();

        // Buildings waiting on a marker, bucketed by the icon they need so each icon's markers
        // are still created as one batch. Buckets are reused across rebuilds, never reallocated.
        private readonly Dictionary<GroupServiceType, List<Entity>> m_PendingCreateBuckets =
            new Dictionary<GroupServiceType, List<Entity>>();

        private readonly List<Entity> m_PendingDestroyBuffer = new List<Entity>();

        private bool IsActive => m_ShowServiceBuildings && m_OverlaySystem.Visible && !m_GameScreenUISystem.isMenuActive;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_GroupSystem = World.GetOrCreateSystemManaged<DistrictGroupSystem>();
            m_OverlaySystem = World.GetOrCreateSystemManaged<DistrictGroupOverlaySystem>();
            m_GameScreenUISystem = World.GetOrCreateSystemManaged<GameScreenUISystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_NotificationIconPrefabQuery = GetEntityQuery(
                ComponentType.ReadOnly<NotificationIconData>(),
                ComponentType.ReadOnly<PrefabData>());

            TypeTargets schoolTargets = BuildTargets(ComponentType.ReadOnly<Game.Buildings.School>());
            m_TypeTargets = new Dictionary<GroupServiceType, TypeTargets>
            {
                { GroupServiceType.Generic, BuildTargets(ComponentType.ReadOnly<Game.Buildings.AdminBuilding>(), ComponentType.ReadOnly<Game.Buildings.WelfareOffice>()) },
                { GroupServiceType.Police, BuildTargets(ComponentType.ReadOnly<Game.Buildings.PoliceStation>(), ComponentType.ReadOnly<Game.Buildings.Prison>()) },
                { GroupServiceType.Fire, BuildTargets(ComponentType.ReadOnly<Game.Buildings.FireStation>(), ComponentType.ReadOnly<Game.Buildings.EmergencyShelter>()) },
                { GroupServiceType.Healthcare, BuildTargets(ComponentType.ReadOnly<Game.Buildings.Hospital>()) },
                { GroupServiceType.Deathcare, BuildTargets(ComponentType.ReadOnly<Game.Buildings.DeathcareFacility>()) },
                { GroupServiceType.Garbage, BuildTargets(ComponentType.ReadOnly<Game.Buildings.GarbageFacility>()) },
                { GroupServiceType.EducationElementary, schoolTargets },
                { GroupServiceType.EducationHighSchool, schoolTargets },
                { GroupServiceType.EducationCollege, schoolTargets },
                { GroupServiceType.EducationUniversity, schoolTargets },
                { GroupServiceType.Post, BuildTargets(ComponentType.ReadOnly<Game.Buildings.PostFacility>()) },
                { GroupServiceType.Parks, BuildTargets(ComponentType.ReadOnly<Game.Buildings.ParkMaintenance>()) },
            };
        }

        protected override void OnDestroy()
        {
            ClearAllMarkers();
            base.OnDestroy();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);

            // clear ours explicitly, so a marker from the previous city doesn't survive as a dangling ghost.
            ClearAllMarkers();
            m_MarkedType = GroupServiceType.Generic;
            m_MarkedGroup = Entity.Null;
            m_HideAssignedBuildings = false;
            m_MarkedSetVersion = kUnfilteredTargetVersion;
            m_MarkedBuildingsOrderVersion = 0;
            m_MarkedWhileActive = false;
            m_LastSampleTime = float.NegativeInfinity;
        }

        protected override void OnUpdate()
        {
            bool shouldSample = UnityEngine.Time.realtimeSinceStartup - m_LastSampleTime >= kSampleIntervalSeconds;
            if (shouldSample)
            {
                m_LastSampleTime = UnityEngine.Time.realtimeSinceStartup;
            }

            bool isActive = IsActive;
            GroupServiceType desiredType = isActive ? (GroupServiceType)m_OverlaySystem.TypeFilter : GroupServiceType.Generic;
            Entity desiredGroup = isActive ? m_GroupSystem.FocusedGroup : Entity.Null;
            bool activeChanged = isActive != m_MarkedWhileActive;
            bool typeChanged = desiredType != m_MarkedType;
            bool groupChanged = desiredGroup != m_MarkedGroup;
            bool targetsChanged = GetMarkerSetVersion(desiredGroup) != m_MarkedSetVersion;

            /*
                A matching building being built or demolished never touches a group, so the only sign of it
                is the world's structural version for the components that make a building that type.
                That version also moves for changes that leave the set as it was, so it is only checked on the
                sample interval, and only while markers are showing.
            */
            bool buildingsChanged = isActive
                && shouldSample
                && GetBuildingsOrderVersion(desiredType, desiredGroup) != m_MarkedBuildingsOrderVersion;
            if (activeChanged || typeChanged || groupChanged || targetsChanged || buildingsChanged)
            {
                RebuildMarkers(desiredType, desiredGroup, isActive);
            }
        }

        // The panel's own "Show service buildings" checkbox.
        public void SetShowServiceBuildings(bool show)
        {
            if (m_ShowServiceBuildings == show)
            {
                return;
            }
            m_ShowServiceBuildings = show;
            Mod.log.Debug($"Show service buildings toggled; show:{m_ShowServiceBuildings}");
        }

        // The assignments tab's own "Hide assigned buildings" checkbox.
        public void SetHideAssignedBuildings(bool hide)
        {
            if (m_HideAssignedBuildings == hide)
            {
                return;
            }
            m_HideAssignedBuildings = hide;
            Mod.log.Debug($"Hide assigned buildings toggled; hide:{m_HideAssignedBuildings}");
        }

        // Wipes every marker this system has ever added to the world.
        public void RemoveAllData()
        {
            Mod.log.Info("Removing all service-building marker state from the world");
            m_ShowServiceBuildings = false;
            m_HideAssignedBuildings = false;
            RebuildMarkers(GroupServiceType.Generic, Entity.Null, isActive: false);
            Mod.log.Info("Finished removing all service-building marker state from the world");
        }

        private TypeTargets BuildTargets(params ComponentType[] anyMarkers)
        {
            EntityQuery query = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Game.Buildings.Building>(), ComponentType.ReadOnly<PrefabRef>() },
                Any = anyMarkers,
                None = new[]
                {
                    ComponentType.ReadOnly<Owner>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            return new TypeTargets(query, anyMarkers);
        }

        private NativeArray<Entity> GetMarkerTargets(GroupServiceType type, Entity focusedGroup, bool isActive, Allocator allocator)
        {
            if (!isActive)
            {
                return new NativeArray<Entity>(0, allocator);
            }
            if (focusedGroup != Entity.Null)
            {
                return m_GroupSystem.GetAssignedBuildings(focusedGroup, allocator);
            }
            return GetTargetBuildings(type, allocator);
        }

        // Places markers on every building of `type`, or on just the buildings `focusedGroup` has
        // assigned when the panel is showing that one group.
        // Never marks anything while `isActive` is false
        private void RebuildMarkers(GroupServiceType type, Entity focusedGroup, bool isActive)
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;

            bool hasFocusedGroup = focusedGroup != Entity.Null;
            using NativeArray<Entity> targets = GetMarkerTargets(type, focusedGroup, isActive, Allocator.Temp);
            double queryMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds : 0.0;

            m_TargetBuffer.Clear();
            foreach (Entity building in targets)
            {
                /*
                    A group's assignments aren't narrowed by a query the way the per-type sets are, so a
                    building already on its way out of the world can still be listed among them.
                */
                bool isMarkable = !hasFocusedGroup || IsMarkable(building);
                if (isMarkable)
                {
                    m_TargetBuffer.Add(building);
                }
            }

            m_StaleBuffer.Clear();
            foreach (Entity building in m_Markers.Keys)
            {
                if (!m_TargetBuffer.Contains(building))
                {
                    m_StaleBuffer.Add(building);
                }
            }
            m_PendingDestroyBuffer.Clear();
            foreach (Entity building in m_StaleBuffer)
            {
                m_PendingDestroyBuffer.Add(m_Markers[building]);
                m_Markers.Remove(building);
            }
            double diffMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds - queryMs : 0.0;

            DestroyMarkers(m_PendingDestroyBuffer);
            int removed = m_StaleBuffer.Count;
            double destroyMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds - queryMs - diffMs : 0.0;

            /*
                A focused group holds whatever buildings the player assigned to it, and those need not
                all be the type the panel is filtered to - a group whose type was changed after the fact
                keeps the buildings it already had. So each building is marked with the icon for the
                service it actually provides, rather than for the filtered type.
            */
            foreach (List<Entity> bucket in m_PendingCreateBuckets.Values)
            {
                bucket.Clear();
            }
            foreach (Entity building in m_TargetBuffer)
            {
                if (m_Markers.ContainsKey(building))
                {
                    continue;
                }
                GroupServiceType iconType = hasFocusedGroup
                    ? m_GroupSystem.DetectBuildingServiceType(building)
                    : type;
                if (!m_PendingCreateBuckets.TryGetValue(iconType, out List<Entity> bucket))
                {
                    bucket = new List<Entity>();
                    m_PendingCreateBuckets[iconType] = bucket;
                }
                bucket.Add(building);
            }

            int added = 0;
            double beforeCreate = debugLogging ? stopwatch.Elapsed.TotalMilliseconds : 0.0;
            foreach (KeyValuePair<GroupServiceType, List<Entity>> pending in m_PendingCreateBuckets)
            {
                if (pending.Value.Count == 0)
                {
                    continue;
                }
                Entity iconPrefabEntity = ResolveIconPrefabEntity(pending.Key);
                if (iconPrefabEntity == Entity.Null)
                {
                    continue;
                }
                CreateMarkers(pending.Value, iconPrefabEntity);
                added += pending.Value.Count;
            }
            double createMs = debugLogging ? stopwatch.Elapsed.TotalMilliseconds - beforeCreate : 0.0;

            m_MarkedType = type;
            m_MarkedGroup = focusedGroup;
            m_MarkedSetVersion = GetMarkerSetVersion(focusedGroup);
            m_MarkedBuildingsOrderVersion = GetBuildingsOrderVersion(type, focusedGroup);
            m_MarkedWhileActive = isActive;

            if (debugLogging)
            {
                stopwatch.Stop();
                Mod.log.Debug($"Service building markers rebuilt; type:{type} focused_group:{focusedGroup} " +
                    $"hide_assigned:{m_HideAssignedBuildings} added_count:{added} removed_count:{removed} " +
                    $"total_count:{m_Markers.Count} query_ms:{queryMs:F3} diff_ms:{diffMs:F3} destroy_ms:{destroyMs:F3} " +
                    $"create_ms:{createMs:F3} duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3}");
            }
        }

        // Identifies the set the markers are placed on, changing whenever that set could have.
        // A focused group's markers come from its own assignments, so they track every assignment change.
        private int GetMarkerSetVersion(Entity focusedGroup) =>
            m_HideAssignedBuildings || focusedGroup != Entity.Null
                ? m_GroupSystem.Version
                : kUnfilteredTargetVersion;

        // Moves whenever a building the markers could be placed on is built, demolished or otherwise restructured.
        // A focused group's buildings all carry its assignment, so that one component covers them whatever their type.
        private int GetBuildingsOrderVersion(GroupServiceType type, Entity focusedGroup)
        {
            if (focusedGroup != Entity.Null)
            {
                return EntityManager.GetComponentOrderVersion<DistrictGroupAssignment>();
            }
            if (!m_TypeTargets.TryGetValue(type, out TypeTargets targets))
            {
                return 0;
            }

            int version = 0;
            foreach (ComponentType marker in targets.Markers)
            {
                version += EntityManager.GetComponentOrderVersion(marker);
            }
            return version;
        }

        // Every building of `type` the panel is currently listing, which both the markers and the panel's own rows are built from.
        public NativeArray<Entity> GetTargetBuildings(GroupServiceType type, Allocator allocator)
        {
            if (!m_TypeTargets.TryGetValue(type, out TypeTargets targets))
            {
                return new NativeArray<Entity>(0, allocator);
            }

            SchoolLevel? requiredLevel = GroupServiceTypes.GetSchoolLevel(type);

            using NativeArray<Entity> candidates = targets.Query.ToEntityArray(Allocator.Temp);
            using NativeList<Entity> filtered = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            foreach (Entity building in candidates)
            {
                // A building that can't serve this type's districts can never be assigned to its groups, so it is never a target.
                if (!m_GroupSystem.CanServeGroupType(building, type))
                {
                    continue;
                }
                if (requiredLevel.HasValue && !MatchesEducationLevel(building, requiredLevel.Value))
                {
                    continue;
                }
                if (m_HideAssignedBuildings && m_GroupSystem.IsBuildingAssigned(building))
                {
                    continue;
                }
                filtered.Add(building);
            }
            return filtered.ToArray(allocator);
        }

        // Every school tier shares one query, so the prefab's education level is what separates them.
        private bool MatchesEducationLevel(Entity building, SchoolLevel requiredLevel)
        {
            Entity prefab = EntityManager.GetComponentData<PrefabRef>(building).m_Prefab;
            return EntityManager.HasComponent<SchoolData>(prefab)
                && EntityManager.GetComponentData<SchoolData>(prefab).m_EducationLevel == (byte)requiredLevel;
        }

        // Finds the entity of the existing NotificationIconPrefab named for this type
        private Entity ResolveIconPrefabEntity(GroupServiceType type)
        {
            if (m_IconPrefabEntities.TryGetValue(type, out Entity cached))
            {
                return cached;
            }
            if (!kTypeIconPrefabNames.TryGetValue(type, out string prefabName))
            {
                return Entity.Null;
            }

            Entity resolved = Entity.Null;
            using NativeArray<Entity> entities = m_NotificationIconPrefabQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                PrefabData prefabData = EntityManager.GetComponentData<PrefabData>(entity);
                NotificationIconPrefab prefab = m_PrefabSystem.GetPrefab<NotificationIconPrefab>(prefabData);
                if (prefab.name == prefabName)
                {
                    resolved = entity;
                    break;
                }
            }

            if (resolved == Entity.Null)
            {
                Mod.log.Warn($"Could not resolve notification icon prefab; type:{type} prefab_name:{prefabName}");
            }
            m_IconPrefabEntities[type] = resolved;
            return resolved;
        }

        // Creates all markers for `buildings` as a single batch
        private void CreateMarkers(List<Entity> buildings, Entity iconPrefabEntity)
        {
            if (buildings.Count == 0)
            {
                return;
            }

            NotificationIconData notificationIconData = EntityManager.GetComponentData<NotificationIconData>(iconPrefabEntity);

            using NativeArray<Entity> markers = new NativeArray<Entity>(buildings.Count, Allocator.Temp);
            EntityManager.CreateEntity(notificationIconData.m_Archetype, markers);
            EntityManager.AddComponent<Owner>(markers);
            EntityManager.AddComponent<Game.Notifications.DisallowCluster>(markers);

            PrefabRef prefabRef = new PrefabRef(iconPrefabEntity);
            for (int i = 0; i < markers.Length; i++)
            {
                Entity marker = markers[i];
                Entity building = buildings[i];
                EntityManager.SetComponentData(marker, prefabRef);
                EntityManager.SetComponentData(marker, new Game.Notifications.Icon
                {
                    m_Priority = Game.Notifications.IconPriority.Info,
                    m_ClusterLayer = Game.Notifications.IconClusterLayer.Marker,
                    m_Flags = Game.Notifications.IconFlags.Unique | Game.Notifications.IconFlags.OnTop,
                    m_Location = GetMarkerLocation(building),
                });

                EntityManager.SetComponentData(marker, new Owner(building));
                m_Markers[building] = marker;
            }
        }

        // Whether the world still holds enough of this building to hang a marker over it.
        private bool IsMarkable(Entity building) =>
            EntityManager.Exists(building)
            && EntityManager.HasComponent<Game.Objects.Transform>(building)
            && !EntityManager.HasComponent<Deleted>(building)
            && !EntityManager.HasComponent<Temp>(building);

        // Roof height (building's own Y plus its prefab's local bounds top), not ground level
        private float3 GetMarkerLocation(Entity building)
        {
            Game.Objects.Transform transform = EntityManager.GetComponentData<Game.Objects.Transform>(building);
            float topY = transform.m_Position.y;
            if (EntityManager.HasComponent<PrefabRef>(building))
            {
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(building).m_Prefab;
                if (EntityManager.HasComponent<ObjectGeometryData>(prefab))
                {
                    topY += EntityManager.GetComponentData<ObjectGeometryData>(prefab).m_Bounds.max.y;
                }
            }
            return new float3(transform.m_Position.x, topY, transform.m_Position.z);
        }

        // Marks every marker in `markers` Deleted as a single batch
        private void DestroyMarkers(List<Entity> markers)
        {
            if (markers.Count == 0)
            {
                return;
            }

            using NativeList<Entity> existing = new NativeList<Entity>(markers.Count, Allocator.Temp);
            foreach (Entity marker in markers)
            {
                if (EntityManager.Exists(marker))
                {
                    existing.Add(marker);
                }
            }
            if (existing.Length > 0)
            {
                EntityManager.AddComponent<Deleted>(existing.AsArray());
            }
        }

        private void ClearAllMarkers()
        {
            m_PendingDestroyBuffer.Clear();
            m_PendingDestroyBuffer.AddRange(m_Markers.Values);
            DestroyMarkers(m_PendingDestroyBuffer);
            m_Markers.Clear();
        }

        // Where one service type's buildings come from.
        private readonly struct TypeTargets
        {
            // Every building of the type, before the per-building checks narrow it down.
            public readonly EntityQuery Query;

            // The components that make a building this type, any one of which is enough.
            public readonly ComponentType[] Markers;

            public TypeTargets(EntityQuery query, ComponentType[] markers)
            {
                Query = query;
                Markers = markers;
            }
        }
    }
}
