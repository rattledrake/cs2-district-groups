using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace DistrictGroups
{
    // "District selection mode": lets the user click districts in the world to
    // add/remove them from a group's member list, mirroring vanilla's own
    // "Select operating districts" tool on service buildings
    //
    // The vanilla tool only knows how to write into an operating district buffer on
    // whatever entity is set as its selectionOwner. Rather than attach that
    // buffer to our persisted group entities, give the tool a disposable scratch
    // entity, and mirror its buffer contents into the real group's DistrictGroupMember
    public partial class DistrictGroupSelectionSystem : GameSystemBase
    {
        private ToolSystem m_ToolSystem;
        private DefaultToolSystem m_DefaultToolSystem;
        private SelectionToolSystem m_SelectionToolSystem;
        private DistrictGroupSystem m_GroupSystem;
        // Building prefabs that name the kinds of overlay district they can serve.
        private EntityQuery m_OverlayServicePrefabQuery;

        // Needs to be recreated fresh for every selection session
        private Entity m_ScratchEntity = Entity.Null;
        private Entity m_SelectingGroup = Entity.Null;
        public Entity SelectingGroup => m_SelectingGroup;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_DefaultToolSystem = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            m_SelectionToolSystem = World.GetOrCreateSystemManaged<SelectionToolSystem>();
            m_GroupSystem = World.GetOrCreateSystemManaged<DistrictGroupSystem>();
            m_OverlayServicePrefabQuery = GetEntityQuery(ComponentType.ReadOnly<ServiceOverlayDistrictData>());

            // if the player switches to a different tool, just toggle off
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Combine(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
        }

        protected override void OnDestroy()
        {
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Remove(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
            base.OnDestroy();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);

            // the system doesn't get refreshed in between save-game loads, so we need to make sure we're in a clean state
            if (m_SelectingGroup != Entity.Null)
            {
                Mod.log.Debug($"Clearing in-progress district selection on load; group:{m_SelectingGroup}");
                m_SelectingGroup = Entity.Null;
            }
            DestroyScratchEntity();
        }

        private void OnActiveToolChanged(ToolBaseSystem tool)
        {
            bool stillOurs = tool == m_SelectionToolSystem && m_SelectionToolSystem.selectionOwner == m_ScratchEntity;
            if (m_SelectingGroup != Entity.Null && !stillOurs)
            {
                FinalizeSelection(m_SelectingGroup);
                m_SelectingGroup = Entity.Null;
                DestroyScratchEntity();
            }
        }

        public void ToggleSelection(Entity group)
        {
            if (m_SelectingGroup == group)
            {
                Mod.log.Debug($"Stopping district selection; group:{group}");
                StopSelection(group);
                Mod.log.Debug($"Finished stopping district selection; group:{group}");
                return;
            }

            if (m_SelectingGroup != Entity.Null)
            {
                Mod.log.Debug($"Toggling off other group's district selection; group:{m_SelectingGroup}");
                StopSelection(m_SelectingGroup);
            }

            Mod.log.Debug($"Starting district selection; group:{group}");
            m_SelectingGroup = group;
            CreateScratchEntity(group);
            SeedScratchFromGroup(group);
            m_SelectionToolSystem.selectionOwner = m_ScratchEntity;
            m_SelectionToolSystem.selectionType = SelectionType.ServiceDistrict;
            m_ToolSystem.activeTool = m_SelectionToolSystem;
            Mod.log.Debug($"Finished starting district selection; group:{group}");
        }

        // Keeps the in-progress selection tool in sync when a member is removed through a path
        // other than the tool itself
        public void NotifyMemberRemoved(Entity group)
        {
            if (m_SelectingGroup != group)
            {
                return;
            }

            Mod.log.Debug($"Refreshing in-progress selection tool state after external member removal; group:{group}");
            SeedScratchFromGroup(group);
            m_SelectionToolSystem.requestSelectionUpdate = true;
        }

        // Fully stop selection mode for a group
        private void StopSelection(Entity group)
        {
            FinalizeSelection(group);
            m_SelectingGroup = Entity.Null;
            m_ToolSystem.activeTool = m_DefaultToolSystem;
            m_SelectionToolSystem.selectionOwner = Entity.Null;
            DestroyScratchEntity();
        }

        private void CreateScratchEntity(Entity group)
        {
            /*
                The vanilla tool lets the player pick only the kinds of district its owner has a buffer for, so the
                one buffer added here is what keeps park districts and city districts out of each other's groups.

                For park districts it also looks up which kinds the owner's prefab can serve and drops every pick
                without a match, so the scratch entity has to borrow the prefab of a building that serves them.
            */
            m_ScratchEntity = EntityManager.CreateEntity();
            GroupServiceType type = EntityManager.GetComponentData<DistrictGroupData>(group).m_Type;
            if (GroupServiceTypes.HoldsParkDistricts(type))
            {
                EntityManager.AddBuffer<ServiceOverlayDistrict>(m_ScratchEntity);
                EntityManager.AddComponentData(m_ScratchEntity, new PrefabRef(FindParkServicePrefab()));
            }
            else
            {
                EntityManager.AddBuffer<ServiceDistrict>(m_ScratchEntity);
            }
            EntityManager.SetName(m_ScratchEntity, "DistrictGroups scratch selection owner");
        }

        // Any building prefab that can serve park districts, or Entity.Null when the game has none loaded.
        private Entity FindParkServicePrefab()
        {
            using NativeArray<Entity> prefabs = m_OverlayServicePrefabQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity prefab in prefabs)
            {
                ServiceOverlayDistrictData data = EntityManager.GetComponentData<ServiceOverlayDistrictData>(prefab);
                if ((data.m_TypeMask & OverlayDistrictTypeMask.LeisureDistricts) != 0)
                {
                    return prefab;
                }
            }

            Mod.log.Warn($"No building prefab serves park districts, so none can be selected; candidate_count:{prefabs.Length}");
            return Entity.Null;
        }

        private void DestroyScratchEntity()
        {
            if (EntityManager.Exists(m_ScratchEntity))
            {
                EntityManager.DestroyEntity(m_ScratchEntity);
            }
            m_ScratchEntity = Entity.Null;
        }

        protected override void OnUpdate()
        {
            if (m_SelectingGroup == Entity.Null)
            {
                return;
            }

            if (!EntityManager.Exists(m_SelectingGroup))
            {
                Mod.log.Debug($"Selected group no longer exists, stopping district selection; group:{m_SelectingGroup}");
                StopSelection(m_SelectingGroup);
                Mod.log.Debug("Finished stopping district selection after group deletion;");
                return;
            }

            ArchetypeChunk chunk = EntityManager.GetChunk(m_ScratchEntity);
            BufferTypeHandle<ServiceDistrict> cityHandle = GetBufferTypeHandle<ServiceDistrict>(isReadOnly: true);
            BufferTypeHandle<ServiceOverlayDistrict> parkHandle = GetBufferTypeHandle<ServiceOverlayDistrict>(isReadOnly: true);
            bool changed = chunk.Has(ref parkHandle)
                ? chunk.DidChange(ref parkHandle, LastSystemVersion)
                : chunk.DidChange(ref cityHandle, LastSystemVersion);
            if (!changed)
            {
                return;
            }

            SyncScratchIntoGroup(m_SelectingGroup);
        }

        // Show existing member districts as already highlighted
        private void SeedScratchFromGroup(Entity group)
        {
            DynamicBuffer<Entity> scratch = GetScratchDistricts(isReadOnly: false);
            scratch.Clear();
            DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(group, isReadOnly: true);
            foreach (DistrictGroupMember member in members)
            {
                scratch.Add(member.m_District);
            }
        }

        // The districts picked so far, read through whichever buffer the scratch entity was given.
        private DynamicBuffer<Entity> GetScratchDistricts(bool isReadOnly) =>
            EntityManager.HasBuffer<ServiceOverlayDistrict>(m_ScratchEntity)
                ? EntityManager.GetBuffer<ServiceOverlayDistrict>(m_ScratchEntity, isReadOnly).Reinterpret<Entity>()
                : EntityManager.GetBuffer<ServiceDistrict>(m_ScratchEntity, isReadOnly).Reinterpret<Entity>();

        // Forward data events one-way into the target group.
        private void SyncScratchIntoGroup(Entity group)
        {
            if (!EntityManager.Exists(group))
            {
                return;
            }

            m_GroupSystem.SetMembers(group, GetScratchDistricts(isReadOnly: true).AsNativeArray());
        }

        // Final catch-up sync, then push the result down to assigned buildings exactly once.
        private void FinalizeSelection(Entity group)
        {
            SyncScratchIntoGroup(group);
            if (EntityManager.Exists(group))
            {
                Mod.log.Debug($"Expanding district selection changes to assigned buildings; group:{group}");
                m_GroupSystem.ReexpandGroup(group);
                Mod.log.Debug($"Finished expanding district selection changes; group:{group}");
            }
        }
    }
}
