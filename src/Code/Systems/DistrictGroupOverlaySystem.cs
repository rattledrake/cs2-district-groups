using System.Collections.Generic;
using System.Reflection;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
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
        // so the fill mesh can be forced to rebuild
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
            // this district's slice of m_BorderPositions
            public int BorderStart;
            public int BorderCount;
            // AABB over that slice, for frustum culling
            public Bounds BorderBounds;
            // raw node positions (fill root transform supplies the lift)
            public Vector3[] FillVertices;
            // flattened vanilla Game.Areas.Triangle indices; empty => ear-clip fallback     
            public int[] TriangleIndices;
            // content hash of node positions (count + folded math.hash)    
            public int PolygonHash;
            // whether the district carried a Geometry component at capture            
            public bool HasGeometry;
            // Geometry.m_SurfaceArea (0 if no Geometry component)
            public float SurfaceArea;
            // Geometry.m_CenterPosition (zero if no Geometry component)
            public float3 GeometryCenter;      
        }

        // Area-weighted member centroid of each visible group with >=1 Geometry-carrying member.
        private sealed class GroupSnapshot
        {
            public float3 Center;
        }

        private readonly Dictionary<Entity, DistrictSnapshot> m_DistrictSnapshots = new Dictionary<Entity, DistrictSnapshot>();
        private readonly Dictionary<Entity, GroupSnapshot> m_GroupSnapshots = new Dictionary<Entity, GroupSnapshot>();

        // Scratch for the cached border path's culling.
        private readonly Plane[] m_BorderFrustumPlanes = new Plane[6];

        // Every captured district's node ring, concatenated, with kOverlayHeightOffset already added to Y.
        private NativeList<float3> m_BorderPositions;

        // The border draw handed to a worker thread, held so the main thread can wait before rewriting
        // the positions it reads.
        private JobHandle m_BorderJobHandle;

        // Lighten() results keyed by raw group color
        private readonly Dictionary<Color, Color> m_LightenedColorCache = new Dictionary<Color, Color>();
        private int m_LightenedCacheSaturationPercent = -1;

        // Scratch for RebuildFillObjects' stale-key sweep.
        private readonly List<Entity> m_FillStaleDistrictsScratch = new List<Entity>();

        // What overlay-derived state needs rebuilding; bits are set by DetectChanges and
        // the explicit invalidation sites, cleared by each consumer after it rebuilds.
        [System.Flags]
        private enum OverlayDirtyFlags : byte
        {
            None = 0,
            Snapshot = 1 << 0,         // m_DistrictSnapshots + m_GroupSnapshots
            FillGeometry = 1 << 1,     // fill meshes (keyed diff against the snapshot)
            Labels = 1 << 2,           // the group name mesh (m_NameMesh)
            All = Snapshot | FillGeometry | Labels,
        }

        private OverlayDirtyFlags m_DirtyFlags = OverlayDirtyFlags.All; // All = never built

        // Last GroupCompositionVersion already folded into m_DirtyFlags; advanced only
        // inside DetectChanges, so drift during inactive frames is caught on reactivation.
        private int m_LastSeenCompositionVersion = -1;

        // Last DistrictGroupSystem.Version already folded into m_DirtyFlags; renames bump Version but
        // not GroupCompositionVersion, so labels (which show the current name) need this coarser gate
        // in addition to m_LastSeenCompositionVersion above.
        private int m_LastSeenVersion = -1;

        // Last DistrictGroupSystem.FocusedGroup already folded into m_DirtyFlags. Focus decides which
        // groups the snapshot even captures, and no version counter moves when it changes.
        private Entity m_LastSeenFocusedGroup = Entity.Null;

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

        // How many times the color cycle repeats across a multi-group district's fill.
        private const int kStripeRepeatCount = 4;

        // One entry per district with a fill mesh; keyed by district so a saturation-only change can
        // recolor an existing entry in place instead of destroying and recreating it.
        private struct FillEntry
        {
            public GameObject Object;
            public Mesh Mesh;
            public Texture2D Texture; // null for single-color districts (flat _UnlitColor tint, no texture)
            public MeshRenderer Renderer; // cached so recoloring doesn't need GetComponent
            public int PolygonHash; // DistrictSnapshot.PolygonHash the mesh was built from
            public List<Color> BuiltColors; // raw (pre-Lighten) group colors at build time
        }

        private GameObject m_FillRoot;
        private Material m_FillMaterial;
        private readonly Dictionary<Entity, FillEntry> m_FillEntries = new Dictionary<Entity, FillEntry>();

        // Last (clamped) saturation percent the fill meshes were actually built with
        // a Settings change has to be caught to trigger a rebuild
        private int m_FillBuiltSaturationPercent = -1;

        // Whether the fill material was last configured for transparency; a Settings change has to be
        // caught to reconfigure the material's blend state (set once at creation, otherwise unchanged).
        private bool m_FillBuiltTransparent;
        private bool m_FillActive;

        // Group names are drawn this much larger than vanilla district names
        private const float kLabelScale = 1.5f;

        // How far past the label anchors the name mesh bounds reach, since the GPU grows glyphs with camera distance
        private const float kLabelBoundsMargin = 4000f;

        // Vanilla's district name material, cloned once per font atlas into m_NameMaterials
        private Material m_NameTemplate;
        private readonly List<Material> m_NameMaterials = new List<Material>();

        // Every visible group's name in one static mesh, with one submesh per entry in m_NameMaterials
        private Mesh m_NameMesh;
        private readonly List<int> m_NameSubMeshVertexCounts = new List<int>();

        // Render queue offset last applied to the name materials; int.MinValue = never applied
        private int m_AppliedLabelQueueOffset = int.MinValue;

        // Set when vanilla's name material can't be found; logged once and not retried until the overlay is torn down
        private bool m_LabelsFailed;
        private bool m_LabelsActive;

        // Supplies the active camera for the border's frustum culling
        private CameraUpdateSystem m_CameraUpdateSystem;

        // Resolves the area type prefabs whose vanilla materials the native overlay clones
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_AreaTypePrefabQuery;

        // Its hideOverlay flag hides the native overlay along with vanilla's own
        private RenderingSystem m_RenderingSystem;

        private bool IsOverlayActive =>
            m_Visible && m_ShowOverlay && !m_GameScreenUISystem.isMenuActive &&
            m_GameScreenUISystem.activeScreen != GameScreenUISystem.GameScreen.FreeCamera;

        // Keeps the border/fill a hair above the terrain it's drawn on.
        private const float kOverlayHeightOffset = 0.3f;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_DefaultToolSystem = World.GetOrCreateSystemManaged<DefaultToolSystem>();
            m_GameScreenUISystem = World.GetOrCreateSystemManaged<GameScreenUISystem>();
            m_GroupSystem = World.GetOrCreateSystemManaged<DistrictGroupSystem>();
            m_CameraUpdateSystem = World.GetOrCreateSystemManaged<CameraUpdateSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_BorderPositions = new NativeList<float3>(Allocator.Persistent);
            ApplyAreasVisibility();

            m_RenderingSystem = World.GetOrCreateSystemManaged<RenderingSystem>();
            m_AreaTypePrefabQuery = GetEntityQuery(
                ComponentType.ReadOnly<Game.Prefabs.AreaTypeData>(),
                ComponentType.ReadOnly<PrefabData>());
            RenderPipelineManager.beginContextRendering += RenderNativeOverlay;

            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_AreaToolSystem = World.GetOrCreateSystemManaged<AreaToolSystem>();
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Combine(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
        }

        protected override void OnDestroy()
        {
            m_BorderJobHandle.Complete();
            m_BorderPositions.Dispose();
            m_ToolSystem.EventToolChanged = (System.Action<ToolBaseSystem>)System.Delegate.Remove(
                m_ToolSystem.EventToolChanged, (System.Action<ToolBaseSystem>)OnActiveToolChanged);
            if (m_DesaturationVolume != null)
            {
                DestroyDesaturationVolume();
            }
            DestroyFillRoot();
            RenderPipelineManager.beginContextRendering -= RenderNativeOverlay;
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
            m_BorderJobHandle.Complete();
            m_BorderPositions.Clear();
            m_DistrictSnapshots.Clear();
            m_GroupSnapshots.Clear();

            // The name mesh holds the previous city's names, so it must not draw before the first rebuild.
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
                UpdateFill(shouldSample);
                DrawGroupOverlays(shouldSample);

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
            int compositionVersion = m_GroupSystem.GroupCompositionVersion;
            if (compositionVersion != m_LastSeenCompositionVersion)
            {
                m_LastSeenCompositionVersion = compositionVersion;
                m_DirtyFlags |= OverlayDirtyFlags.All;
            }

            // Coarser than the composition version above - catches renames, which labels need to
            // reflect but which don't otherwise touch colors/fill/geometry.
            int version = m_GroupSystem.Version;
            if (version != m_LastSeenVersion)
            {
                m_LastSeenVersion = version;
                m_DirtyFlags |= OverlayDirtyFlags.Labels;
            }

            // Focus decides which groups the snapshot captures at all, so everything drawn from it goes stale.
            Entity focusedGroup = m_GroupSystem.FocusedGroup;
            if (focusedGroup != m_LastSeenFocusedGroup)
            {
                m_LastSeenFocusedGroup = focusedGroup;
                m_DirtyFlags |= OverlayDirtyFlags.All;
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
            kRequireAreasProperty?.SetValue(m_DefaultToolSystem,
                shouldShow ? AreaTypeMask.Districts : AreaTypeMask.None);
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

            // signal that the color cache and fill mesh both need to be rebuilt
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

            // A border draw scheduled on an earlier frame reads m_BorderPositions, and the rebuild below overwrites it.
            m_BorderJobHandle.Complete();
            m_BorderPositions.Clear();
            m_DistrictSnapshots.Clear();
            m_GroupSnapshots.Clear();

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

        // Copies everything the overlay needs from one district's ECS data
        private DistrictSnapshot CaptureDistrictSnapshot(Entity district)
        {
            DistrictSnapshot snapshot = new DistrictSnapshot { Colors = new List<Color>() };

            DynamicBuffer<Game.Areas.Node> nodes = EntityManager.GetBuffer<Game.Areas.Node>(district, isReadOnly: true);
            int nodeCount = nodes.Length;
            snapshot.FillVertices = new Vector3[nodeCount];
            snapshot.BorderStart = m_BorderPositions.Length;
            snapshot.BorderCount = nodeCount;

            float3 min = new float3(float.MaxValue);
            float3 max = new float3(float.MinValue);
            uint hash = (uint)nodeCount;
            for (int i = 0; i < nodeCount; i++)
            {
                float3 position = nodes[i].m_Position;
                float3 lifted = position + new float3(0f, kOverlayHeightOffset, 0f);
                m_BorderPositions.Add(lifted);
                snapshot.FillVertices[i] = new Vector3(position.x, position.y, position.z);
                min = math.min(min, lifted);
                max = math.max(max, lifted);
                hash = math.hash(new uint2(hash, math.hash(position)));
            }
            snapshot.PolygonHash = (int)hash;
            if (nodeCount > 0)
            {
                Bounds bounds = new Bounds();
                bounds.SetMinMax(new Vector3(min.x, min.y, min.z), new Vector3(max.x, max.y, max.z));
                snapshot.BorderBounds = bounds;
            }

            snapshot.TriangleIndices = ReadVanillaTriangles(district, snapshot.FillVertices);

            if (EntityManager.HasComponent<Geometry>(district))
            {
                Geometry geometry = EntityManager.GetComponentData<Geometry>(district);
                snapshot.HasGeometry = true;
                snapshot.SurfaceArea = geometry.m_SurfaceArea;
                snapshot.GeometryCenter = geometry.m_CenterPosition;
            }

            return snapshot;
        }

        // Flattens the district's Game.Areas.Triangle buffer into index triples matching the fill's own winding convention.
        private int[] ReadVanillaTriangles(Entity district, Vector3[] vertices)
        {
            if (!EntityManager.HasBuffer<Game.Areas.Triangle>(district))
            {
                return System.Array.Empty<int>();
            }

            DynamicBuffer<Game.Areas.Triangle> triangles = EntityManager.GetBuffer<Game.Areas.Triangle>(district, isReadOnly: true);
            if (triangles.Length == 0)
            {
                return System.Array.Empty<int>();
            }

            int[] indices = new int[triangles.Length * 3];
            for (int i = 0; i < triangles.Length; i++)
            {
                int3 triangle = triangles[i].m_Indices;
                if (triangle.x < 0 || triangle.x >= vertices.Length
                    || triangle.y < 0 || triangle.y >= vertices.Length
                    || triangle.z < 0 || triangle.z >= vertices.Length)
                {
                    return System.Array.Empty<int>();
                }
                indices[i * 3] = triangle.x;
                indices[i * 3 + 1] = triangle.y;
                indices[i * 3 + 2] = triangle.z;
            }

            // The game triangulates with uniform winding, but it may be the reverse of the fill's
            // convention (clockwise in the XZ plane, matching Triangulate/IsConvex). Check the
            // first non-degenerate triangle and swap two indices per triangle if reversed.
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]];
                Vector3 b = vertices[indices[i + 1]];
                Vector3 c = vertices[indices[i + 2]];
                float cross = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
                if (math.abs(cross) < 1e-3f)
                {
                    continue;
                }
                if (cross > 0f)
                {
                    for (int j = 0; j < indices.Length; j += 3)
                    {
                        int swap = indices[j + 1];
                        indices[j + 1] = indices[j + 2];
                        indices[j + 2] = swap;
                    }
                }
                break;
            }

            return indices;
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

            DestroyFillRoot();
            m_FillActive = false;

            DestroyLabelResources();
            m_LabelsActive = false;

            m_DistrictSnapshots.Clear();
            m_GroupSnapshots.Clear();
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
            // edits change polygons, terrain tools re-sample area node heights, and the cached
            // border would otherwise keep drawing the stale capture. User-paced, and the fill
            // diff no-ops on rows whose PolygonHash is unchanged.
            if (m_WasNonDefaultToolActive)
            {
                m_DirtyFlags |= OverlayDirtyFlags.All;
            }
            m_WasNonDefaultToolActive = tool != null && tool != m_DefaultToolSystem;
        }
    }
}
