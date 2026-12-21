using System.Collections.Generic;
using System.Reflection;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DistrictGroups
{
    // draws each group's member-district boundaries and regions using its own intrinsic color
    public partial class DistrictGroupOverlaySystem : GameSystemBase
    {
        // Wall-clock (not game-speed-affected) cadence for OnUpdate timing
        // samples. NegativeInfinity forces the first OnUpdate after the
        // overlay becomes visible to always sample, even if the user
        // dismisses the overlay again before kSampleIntervalSeconds elapses.
        private const float kSampleIntervalSeconds = 4f;
        private float m_LastSampleTime = float.NegativeInfinity;

        private static readonly PropertyInfo kRequireAreasProperty =
            typeof(ToolBaseSystem).GetProperty(nameof(ToolBaseSystem.requireAreas));

        private OverlayRenderSystem m_OverlayRenderSystem;
        private DefaultToolSystem m_DefaultToolSystem;
        private GameScreenUISystem m_GameScreenUISystem;
        private DistrictGroupSystem m_GroupSystem;
        private bool m_Visible;
        public bool Visible => m_Visible;

        // Used to detect when the vanilla area tool (which edits a district's boundaries) closes,
        // so the fill can be forced to rebuild
        private ToolSystem m_ToolSystem;
        private AreaToolSystem m_AreaToolSystem;
        private bool m_WasAreaToolActive;
        public bool IsAreaToolActive => m_WasAreaToolActive;

        // Any non-default tool can mutate area geometry, so the snapshot is recaptured whenever one closes.
        private bool m_WasNonDefaultToolActive;

        // One row per district, captured once per Snapshot rebuild
        private sealed class DistrictSnapshot
        {
            // raw group colors, group-iteration order
            public List<Color> Colors;
            // whether the district carried a Geometry component at capture            
            public bool HasGeometry;
            // Geometry.m_SurfaceArea (0 if no Geometry component)
            public float SurfaceArea;
            // Geometry.m_CenterPosition (zero if no Geometry component)
            public float3 GeometryCenter;      
        }

        // Area-weighted member centroid of each visible group with >=1 Geometry-carrying member.
        private struct GroupSnapshot
        {
            public float3 Center;
        }

        private readonly Dictionary<Entity, DistrictSnapshot> m_DistrictSnapshots = new Dictionary<Entity, DistrictSnapshot>();
        private readonly Dictionary<Entity, GroupSnapshot> m_GroupSnapshots = new Dictionary<Entity, GroupSnapshot>();

        // District rows from earlier rebuilds, emptied and kept so the next rebuild can refill them
        private readonly Stack<DistrictSnapshot> m_SpareDistrictSnapshots = new Stack<DistrictSnapshot>();

        // What overlay-derived state needs rebuilding; bits are set by DetectChanges and
        // the explicit invalidation sites, cleared by each consumer after it rebuilds.
        [System.Flags]
        private enum OverlayDirtyFlags : byte
        {
            None = 0,
            Snapshot = 1 << 0,         // m_DistrictSnapshots + m_GroupSnapshots
            FillGeometry = 1 << 1,     // the fill and border triangles (m_FillTriangleBuffer)
            Labels = 1 << 2,           // the group name mesh (m_NameMesh)
            All = Snapshot | FillGeometry | Labels,
        }

        private OverlayDirtyFlags m_DirtyFlags = OverlayDirtyFlags.All; // All = never built

        // Upstream state already folded into m_DirtyFlags, checked only inside DetectChanges so
        // drift during inactive frames is caught on reactivation.
        private LastSeen<int> m_CompositionVersion;
        private LastSeen<int> m_NameVersion;
        private LastSeen<Entity> m_FocusedGroup;

        // District boundaries as a content hash, only tracked while the area tool is active.
        private LastSeen<int> m_BoundaryHash;

        // Master on/off for the border+fill overlay. In-session only, like m_TypeFilter below -
        // resets to the default each time the game starts.
        private bool m_ShowOverlay = true;
        public bool ShowOverlay => m_ShowOverlay;

        private bool m_AreasVisible;
        public bool AreasVisible => m_AreasVisible;

        // Defaults to Generic (0).
        private int m_TypeFilter = (int)GroupServiceType.Generic;
        public int TypeFilter => m_TypeFilter;

        // Full-screen desaturation Volume shown alongside the border overlay
        private Volume m_DesaturationVolume;
        private ColorAdjustments m_ColorAdjustments;
        private bool m_DesaturationActive;

        // Last saturation percent actually written to m_ColorAdjustments; int.MinValue = never written
        private int m_AppliedDesaturationPercent = int.MinValue;

        private const float kFillVibrancy = 0.75f;
        private const float kMinFillSaturationPercent = 35f;

        // World-space width of each color stripe across a multi-group district
        private const float kStripeWidth = 64f;

        // The stripes repeat along this XZ direction, diagonal so street grids rarely run parallel to them
        private static readonly float2 kStripeDirection = math.normalize(new float2(1f, 1f));

        // Vertical distance the border fades out over when the game's own outline settings can't be found
        private const float kDefaultBorderHeightFalloff = 16f;

        private static readonly int kAreaTriangleBufferId = Shader.PropertyToID("colossal_AreaTriangleBuffer");
        private static readonly int kAreaParametersId = Shader.PropertyToID("colossal_AreaParameters");

        // Clone of vanilla's district material, which draws both the fill and the border
        private Material m_FillMaterial;
        private float m_BorderHeightFalloff = kDefaultBorderHeightFalloff;

        // Every district's triangles, drawn as one instanced prism each; null when there's nothing to draw
        private ComputeBuffer m_FillTriangleBuffer;
        private GraphicsBuffer m_FillArgsBuffer;
        private Mesh m_FillVolumeMesh;
        private Bounds m_FillBounds;

        // Scratch for RebuildFillTriangles
        private readonly List<FillTriangleData> m_FillTriangles = new List<FillTriangleData>();

        // Scratch for the district being added, one entry per group color
        private readonly List<Vector4> m_FillColors = new List<Vector4>();
        private readonly List<Vector4> m_BorderColors = new List<Vector4>();

        // Scratch for the triangle being added, and for cutting it into stripes
        private readonly List<FillCorner> m_FillCorners = new List<FillCorner>(3);
        private readonly FillSide[] m_FillSides = new FillSide[3];
        private readonly List<FillCorner> m_StripeClipScratch = new List<FillCorner>(5);
        private readonly List<FillCorner> m_StripeCorners = new List<FillCorner>(5);

        // Settings the triangles were last built with; -1 = never built
        private int m_FillBuiltSaturationPercent = -1;
        private int m_FillBuiltBorderTransparency = -1;

        // Border width last written to the fill material; -1 = never written
        private int m_AppliedBorderWidth = -1;

        // Set when vanilla's district material can't be used; logged once and not retried until the overlay is torn down
        private bool m_FillFailed;
        private bool m_FillActive;

        // Group names are drawn this much larger than vanilla district names
        private const float kLabelScale = 1.5f;

        // How far past the label anchors the name mesh bounds reach, since the GPU grows glyphs with camera distance
        private const float kLabelBoundsMargin = 4000f;

        // Largest share of the nearest name's distance the shader may misjudge before the anchors are rewritten for the camera
        private const float kLabelViewDistanceTolerance = 0.01f;

        // Vanilla's district name material, cloned once per font atlas into m_NameMaterials
        private Material m_NameTemplate;
        private readonly List<Material> m_NameMaterials = new List<Material>();

        // Every visible group's name in one static mesh, with one submesh per entry in m_NameMaterials
        private Mesh m_NameMesh;
        private readonly List<int> m_NameSubMeshVertexCounts = new List<int>();

        // Each name vertex's true world anchor, in mesh order, and the bounds around them all
        private readonly List<Vector3> m_NameAnchors = new List<Vector3>();
        private Bounds3 m_NameAnchorBounds;

        // Reused by every name mesh rebuild to hold one submesh's indices at a time
        private readonly List<int> m_NameIndexScratch = new List<int>();

        // Each drawn group name's true world anchor, one per name rather than per vertex
        private readonly List<Vector3> m_LabelAnchors = new List<Vector3>();

        // Reused each frame to hold the anchors pulled toward the camera by the group label scale
        private readonly List<Vector3> m_NameViewAnchors = new List<Vector3>();

        // Group label scale and camera position the mesh anchors were last written for
        private float m_AppliedLabelViewScale = 1f;
        private Vector3 m_AppliedLabelViewCamera;
        private bool m_HasLabelViewCamera;

        // Distance from m_AppliedLabelViewCamera to the nearest group name, only kept while the group label scale is above 1x
        private float m_AppliedLabelNearestDistance;

        // Undoes the anchor pull so names draw where they belong; identity at a group label scale of 1x
        private Matrix4x4 m_NameMatrix = Matrix4x4.identity;

        // Render queue offset last applied to the name materials; int.MinValue = never applied
        private int m_AppliedLabelQueueOffset = int.MinValue;

        // Set when vanilla's name material can't be found; logged once and not retried until the overlay is torn down
        private bool m_LabelsFailed;
        private bool m_LabelsActive;

        // Resolves the area type prefabs whose vanilla materials the native overlay clones
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_AreaTypePrefabQuery;
        private EntityQuery m_AreaOutlineSettingsQuery;

        // Its hideOverlay flag hides the native overlay along with vanilla's own
        private RenderingSystem m_RenderingSystem;

        private bool IsOverlayActive =>
            m_Visible && m_ShowOverlay && !m_GameScreenUISystem.isMenuActive &&
            m_GameScreenUISystem.activeScreen != GameScreenUISystem.GameScreen.FreeCamera;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_DefaultToolSystem = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            m_GameScreenUISystem = World.GetOrCreateSystemManaged<GameScreenUISystem>();
            m_GroupSystem = World.GetOrCreateSystemManaged<DistrictGroupSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            ApplyAreasVisibility();

            m_RenderingSystem = World.GetOrCreateSystemManaged<RenderingSystem>();
            m_AreaTypePrefabQuery = GetEntityQuery(
                ComponentType.ReadOnly<Game.Prefabs.AreaTypeData>(),
                ComponentType.ReadOnly<PrefabData>());
            m_AreaOutlineSettingsQuery = GetEntityQuery(ComponentType.ReadOnly<AreaOutlineSettingsData>());
            RenderPipelineManager.beginContextRendering += RenderNativeOverlay;

            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_AreaToolSystem = World.GetOrCreateSystemManaged<AreaToolSystem>();
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Combine(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
        }

        protected override void OnDestroy()
        {
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Remove(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
            if (m_DesaturationVolume != null)
            {
                DestroyDesaturationVolume();
            }
            RenderPipelineManager.beginContextRendering -= RenderNativeOverlay;
            DestroyFillResources();
            DestroyLabelResources();
            base.OnDestroy();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);

            // We need to reset the overlay entirely in between cities because otherwise we'd display the last city's
            // cached overlay
            m_DirtyFlags = OverlayDirtyFlags.All;

            // Snapshot rows are keyed by the previous city's entities - drop them outright.
            ClearOverlaySnapshot();

            // These hold the previous city's geometry and names, so they must not draw before the first rebuild.
            ReleaseFillData();
            ReleaseLabelData();

            // the system doesn't get refreshed in between save-game loads, so we need to make sure we're in a clean enough state
            if (m_Visible)
            {
                m_Visible = false;
                ApplyAreasVisibility();
                Mod.log.Debug("Forcing group overlay closed on load");
            }
            if (m_DesaturationActive)
            {
                DisableDesaturation();
            }
            if (m_FillActive)
            {
                DisableFill();
            }
            if (m_LabelsActive)
            {
                DisableLabels();
            }
        }

        protected override void OnUpdate()
        {
            // we don't want to flood the logs with rendering breadcrumbs, so we sample instead
            bool debugLogging = Mod.log.isDebugEnabled;
            bool shouldSample = debugLogging &&
                UnityEngine.Time.realtimeSinceStartup - m_LastSampleTime >= kSampleIntervalSeconds;
            if (shouldSample)
            {
                m_LastSampleTime = UnityEngine.Time.realtimeSinceStartup;
            }

            bool active = IsOverlayActive && m_GroupSystem.HasGroups;
            if (active)
            {
                DetectChanges();
                EnsureOverlaySnapshot();
                UpdateDesaturation();

                bool fillResourcesMissing = m_FillMaterial == null && !m_FillFailed;
                if (fillResourcesMissing)
                {
                    m_FillFailed = !CreateFillResources();
                }
                if (!m_FillFailed)
                {
                    UpdateFill(shouldSample);
                }

                // A focused group is already unambiguous from its own border and fill, so its label would be redundant
                bool labelsEnabled = Mod.Settings?.OverlayEnableGroupLabels ?? Setting.kDefaultOverlayEnableGroupLabels;
                bool hasFocusedGroup = m_GroupSystem.FocusedGroup != Entity.Null;
                bool labelsWanted = labelsEnabled && !hasFocusedGroup;
                bool nameTemplateMissing = m_NameTemplate == null && !m_LabelsFailed;
                if (labelsWanted && nameTemplateMissing)
                {
                    m_LabelsFailed = !ResolveNameTemplate();
                }

                bool showLabels = labelsWanted && !m_LabelsFailed;
                if (showLabels)
                {
                    UpdateGroupLabels(shouldSample);
                }
                else if (m_LabelsActive)
                {
                    DisableLabels();
                }
            }
            else
            {
                if (m_DesaturationActive)
                {
                    DisableDesaturation();
                }
                if (m_FillActive)
                {
                    DisableFill();
                }
                if (m_LabelsActive)
                {
                    DisableLabels();
                }
            }
        }

        // Folds the upstream composition counter into dirty bits, consumers then only check/clear their own bit.
        private void DetectChanges()
        {
            if (m_CompositionVersion.Changed(m_GroupSystem.GroupCompositionVersion))
            {
                m_DirtyFlags |= OverlayDirtyFlags.All;
            }

            // Renames only change what the labels say, so they leave the snapshot and fill alone.
            if (m_NameVersion.Changed(m_GroupSystem.NameVersion))
            {
                m_DirtyFlags |= OverlayDirtyFlags.Labels;
            }

            // Focus decides which groups the snapshot captures at all, and no version counter moves when it changes.
            if (m_FocusedGroup.Changed(m_GroupSystem.FocusedGroup))
            {
                m_DirtyFlags |= OverlayDirtyFlags.All;
            }

            /*
                The area tool edits boundaries without bumping any version, so the fill has to look for itself to track the edit.
                It's the only tool that can move them while the overlay is up: the panel cancels other tools when it opens, and
                closes itself for any tool except the area and selection tools. Leaving any other tool recaptures the snapshot.
            */
            bool isAreaToolActive = m_ToolSystem.activeTool == m_AreaToolSystem;
            if (isAreaToolActive && m_BoundaryHash.Changed(HashDistrictBoundaries()))
            {
                m_DirtyFlags |= OverlayDirtyFlags.FillGeometry;
            }
        }

        // The UI panel drives visibility
        public void SetVisible(bool visible)
        {
            if (m_Visible == visible)
            {
                return;
            }
            bool wasActive = IsOverlayActive;
            m_Visible = visible;
            OnOverlayActiveChanged(wasActive);
            Mod.log.Debug($"Group overlay toggled; visible:{m_Visible}");
            ApplyAreasVisibility();
        }

        // The panel's own "Show group overlay" checkbox.
        public void SetShowOverlay(bool show)
        {
            if (m_ShowOverlay == show)
            {
                return;
            }
            bool wasActive = IsOverlayActive;
            m_ShowOverlay = show;
            OnOverlayActiveChanged(wasActive);
            Mod.log.Debug($"Show group overlay toggled; show:{m_ShowOverlay}");
        }

        private void OnOverlayActiveChanged(bool wasActive)
        {
            bool isActive = IsOverlayActive;
            if (isActive == wasActive)
            {
                return;
            }
            if (isActive)
            {
                m_LastSampleTime = float.NegativeInfinity;
            }
        }

        public void SetAreasVisible(bool visible)
        {
            if (m_AreasVisible == visible)
            {
                return;
            }
            m_AreasVisible = visible;
            Mod.log.Debug($"District areas checkbox toggled; visible:{m_AreasVisible}");
            ApplyAreasVisibility();
        }

        private void ApplyAreasVisibility()
        {
            bool shouldShow = m_Visible && m_AreasVisible;
            // Only the kind of district that groups of the filtered type can hold is worth showing.
            AreaTypeMask districtAreas = GroupServiceTypes.HoldsParkDistricts((GroupServiceType)m_TypeFilter)
                ? AreaTypeMask.OverlayDistricts
                : AreaTypeMask.Districts;
            kRequireAreasProperty?.SetValue(m_DefaultToolSystem,
                shouldShow ? districtAreas : AreaTypeMask.None);
        }

        public void SetTypeFilter(int type)
        {
            if (m_TypeFilter == type)
            {
                Mod.log.Debug($"Not changing overlay filter, same type; type:{type}");
                return;
            }

            Mod.log.Debug($"Setting overlay filter; type:{type}");
            m_TypeFilter = type;
            ApplyAreasVisibility();

            // signal that the snapshot and everything drawn from it need to be rebuilt
            m_DirtyFlags |= OverlayDirtyFlags.All;
        }

        // Rebuilds the shared snapshot every overlay subsystem consumes
        private void EnsureOverlaySnapshot()
        {
            bool snapshotIsDirty = (m_DirtyFlags & OverlayDirtyFlags.Snapshot) != 0;
            if (!RefreshClock.CanClean(RefreshPhase.OverlaySnapshot, snapshotIsDirty))
            {
                return;
            }

            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;

            ClearOverlaySnapshot();

            Entity focusedGroup = m_GroupSystem.FocusedGroup;
            bool hasFocusedGroup = focusedGroup != Entity.Null;
            using NativeArray<Entity> groups = m_GroupSystem.GetGroups(Allocator.Temp);
            for (int i = 0; i < groups.Length; i++)
            {
                // A focused group is drawn on its own, whatever its type and whatever the panel filters to.
                bool isFocusedGroup = groups[i] == focusedGroup;
                if (hasFocusedGroup && !isFocusedGroup)
                {
                    continue;
                }

                DistrictGroupData data = EntityManager.GetComponentData<DistrictGroupData>(groups[i]);
                bool matchesTypeFilter = m_TypeFilter < 0 || (int)data.m_Type == m_TypeFilter;
                if (!hasFocusedGroup && !matchesTypeFilter)
                {
                    continue;
                }

                float3 weightedSum = float3.zero;
                float totalArea = 0f;

                DynamicBuffer<DistrictGroupMember> members = EntityManager.GetBuffer<DistrictGroupMember>(groups[i], isReadOnly: true);
                foreach (DistrictGroupMember member in members)
                {
                    Entity district = member.m_District;
                    if (!EntityManager.Exists(district) || !EntityManager.HasBuffer<Game.Areas.Node>(district))
                    {
                        continue;
                    }
                    if (!m_DistrictSnapshots.TryGetValue(district, out DistrictSnapshot snapshot))
                    {
                        snapshot = CaptureDistrictSnapshot(district);
                        m_DistrictSnapshots[district] = snapshot;
                    }
                    snapshot.Colors.Add(data.m_Color);

                    // Area-weighted centroid; a Geometry-less district still gets colors but contributes 0.
                    if (snapshot.HasGeometry)
                    {
                        float area = math.max(snapshot.SurfaceArea, 0.01f); // guards a degenerate/zero-area district
                        weightedSum += snapshot.GeometryCenter * area;
                        totalArea += area;
                    }
                }

                if (totalArea > 0f)
                {
                    m_GroupSnapshots[groups[i]] = new GroupSnapshot { Center = weightedSum / totalArea };
                }
            }

            m_DirtyFlags &= ~OverlayDirtyFlags.Snapshot;

            if (debugLogging)
            {
                stopwatch.Stop();
                Mod.log.Debug($"Overlay snapshot rebuilt; duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3} " +
                    $"group_count:{groups.Length} district_count:{m_DistrictSnapshots.Count} " +
                    $"label_group_count:{m_GroupSnapshots.Count} focused_group:{focusedGroup}");
            }
        }

        // Copies everything the overlay needs from one district's ECS data, into a spare row when there is one
        private DistrictSnapshot CaptureDistrictSnapshot(Entity district)
        {
            DistrictSnapshot snapshot = m_SpareDistrictSnapshots.Count > 0
                ? m_SpareDistrictSnapshots.Pop()
                : new DistrictSnapshot { Colors = new List<Color>() };

            bool hasGeometry = EntityManager.HasComponent<Geometry>(district);
            Geometry geometry = hasGeometry ? EntityManager.GetComponentData<Geometry>(district) : default;
            snapshot.HasGeometry = hasGeometry;
            snapshot.SurfaceArea = geometry.m_SurfaceArea;
            snapshot.GeometryCenter = geometry.m_CenterPosition;

            return snapshot;
        }

        // Empties the snapshot, keeping its district rows aside for the next rebuild to reuse
        private void ClearOverlaySnapshot()
        {
            foreach (DistrictSnapshot snapshot in m_DistrictSnapshots.Values)
            {
                snapshot.Colors.Clear();
                m_SpareDistrictSnapshots.Push(snapshot);
            }
            m_DistrictSnapshots.Clear();
            m_GroupSnapshots.Clear();
        }

        // Tears down every runtime asset the overlay owns and forces the panel closed.
        public void RemoveAllData()
        {
            Mod.log.Info("Removing all group overlay state from the world");

            if (m_Visible)
            {
                m_Visible = false;
                ApplyAreasVisibility();
            }

            if (m_DesaturationVolume != null)
            {
                DestroyDesaturationVolume();
            }
            m_DesaturationActive = false;

            DestroyFillResources();
            m_FillActive = false;

            DestroyLabelResources();
            m_LabelsActive = false;

            ClearOverlaySnapshot();
            m_SpareDistrictSnapshots.Clear();
            m_DirtyFlags = OverlayDirtyFlags.All;

            Mod.log.Info("Finished removing all group overlay state from the world");
        }

        // Handle that the district area tool was closed
        private void OnActiveToolChanged(ToolBaseSystem tool)
        {
            bool isAreaToolActive = tool == m_AreaToolSystem;
            if (m_WasAreaToolActive && !isAreaToolActive)
            {
                Mod.log.Debug("Area tool closed, forcing fill and label rebuild");
                m_DirtyFlags |= OverlayDirtyFlags.FillGeometry | OverlayDirtyFlags.Labels;
            }
            m_WasAreaToolActive = isAreaToolActive;

            // Any transition away from a non-default tool recaptures the whole snapshot: area-tool
            // edits change polygons, and terrain tools re-sample area node heights.
            if (m_WasNonDefaultToolActive)
            {
                m_DirtyFlags |= OverlayDirtyFlags.All;
            }
            m_WasNonDefaultToolActive = tool != null && tool != m_DefaultToolSystem;
        }
    }
}
