using System.Collections.Generic;
using System.Reflection;
using Colossal.Mathematics;
using Game.Areas;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace DistrictGroups
{
    public partial class DistrictGroupOverlaySystem
    {
        /*
            The game's area shader reads one of these per triangle from a structured buffer. The game's own
            declaration is private, so this one has to match it field for field, and it's checked against the
            original by reflection before anything is drawn.
        */
        private struct FillTriangleData
        {
            public Vector3 m_APos;
            public Vector3 m_BPos;
            public Vector3 m_CPos;
            public Vector2 m_APrevXZ;
            public Vector2 m_BPrevXZ;
            public Vector2 m_CPrevXZ;
            public Vector2 m_ANextXZ;
            public Vector2 m_BNextXZ;
            public Vector2 m_CNextXZ;
            public Vector2 m_YMinMax;
            public Vector4 m_FillColor;
            public Vector4 m_EdgeColor;
            public float m_Highlight;
        }

        // One triangle corner, with the outline segments the shader draws its border along
        private struct FillCorner
        {
            public float3 m_Position;
            public float2 m_PrevXZ;
            public float2 m_NextXZ;

            // Which side of the uncut triangle the edge leaving this corner lies on; -1 is a stripe cut
            public int m_Side;
        }

        // One side of an uncut triangle, and the outline segment it covers when it lies on the district's outline
        private struct FillSide
        {
            public bool m_IsOutline;
            public float2 m_FromXZ;
            public float2 m_ToXZ;
        }

        // Keeps the fill and border current with the snapshot and settings, and lets the render hook draw them
        private void UpdateFill(bool shouldSample)
        {
            int borderWidth = Mod.Settings?.OverlayBorderWidth ?? Setting.kDefaultOverlayBorderWidth;
            bool borderWidthChanged = borderWidth != m_AppliedBorderWidth;
            if (borderWidthChanged)
            {
                ApplyBorderWidth(borderWidth);
                m_AppliedBorderWidth = borderWidth;
            }

            int saturation = Mathf.Clamp(
                Mod.Settings?.OverlayFillSaturationPercent ?? Setting.kDefaultOverlayFillSaturationPercent,
                0,
                100);
            int borderTransparency = Mathf.Clamp(
                Mod.Settings?.OverlayBorderTransparency ?? Setting.kDefaultOverlayBorderTransparency,
                0,
                100);
            bool useTransparency = Mod.Settings?.OverlayFillUseTransparency ?? Setting.kDefaultOverlayFillUseTransparency;

            bool geometryDirty = (m_DirtyFlags & OverlayDirtyFlags.FillGeometry) != 0;
            bool colorsDirty = saturation != m_FillBuiltSaturationPercent
                || borderTransparency != m_FillBuiltBorderTransparency
                || useTransparency != m_FillBuiltTransparent;
            if (RefreshClock.CanClean(RefreshPhase.OverlayFill, geometryDirty || colorsDirty))
            {
                RebuildFillTriangles(saturation, borderTransparency, useTransparency);
                m_DirtyFlags &= ~OverlayDirtyFlags.FillGeometry;
                m_FillBuiltSaturationPercent = saturation;
                m_FillBuiltBorderTransparency = borderTransparency;
                m_FillBuiltTransparent = useTransparency;
            }

            if (!m_FillActive)
            {
                m_FillActive = true;
                Mod.log.Debug("Group overlay fill toggled; active:True");
            }

            if (shouldSample)
            {
                int triangleCount = m_FillTriangleBuffer?.count ?? 0;
                Mod.log.Debug($"Overlay fill sample; triangle_count:{triangleCount} " +
                    $"buffer_bytes:{(long)triangleCount * UnsafeUtility.SizeOf<FillTriangleData>()}");
            }
        }

        private void DisableFill()
        {
            m_FillActive = false;
            Mod.log.Debug("Group overlay fill toggled; active:False");
        }

        // Clones the District area type's own material, and creates the mesh and arguments it's drawn with
        private bool CreateFillResources()
        {
            if (!TriangleLayoutMatches())
            {
                return false;
            }

            AreaTypePrefab districtType = FindAreaTypePrefab(AreaType.District);
            if (districtType == null || districtType.m_Material == null)
            {
                Mod.log.Warn("Group fill unavailable, no District area type material found");
                return false;
            }

            bool hasOutlineSettings = !m_AreaOutlineSettingsQuery.IsEmptyIgnoreFilter;
            m_BorderHeightFalloff = hasOutlineSettings
                ? m_AreaOutlineSettingsQuery.GetSingleton<AreaOutlineSettingsData>().m_OutlineHeightFalloff
                : kDefaultBorderHeightFalloff;

            m_FillMaterial = new Material(districtType.m_Material) { name = "DistrictGroupsFillMaterial" };
            m_FillVolumeMesh = CreateFillVolumeMesh();
            m_FillArgsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);

            Mod.log.Info($"Group fill material ready; shader:{m_FillMaterial.shader?.name ?? "<null>"} " +
                $"render_queue:{m_FillMaterial.renderQueue} keywords:{string.Join("|", m_FillMaterial.shaderKeywords)} " +
                $"height_falloff:{m_BorderHeightFalloff} outline_settings_found:{hasOutlineSettings}");
            return true;
        }

        // Whether FillTriangleData still lines up with the game's private copy
        private static bool TriangleLayoutMatches()
        {
            System.Type vanillaType = typeof(AreaBufferSystem).GetNestedType("AreaTriangleData", BindingFlags.NonPublic);
            if (vanillaType == null)
            {
                Mod.log.Warn("Group fill unavailable, vanilla triangle struct not found");
                return false;
            }

            FieldInfo[] vanillaFields = vanillaType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            FieldInfo[] ownFields = typeof(FillTriangleData).GetFields(BindingFlags.Instance | BindingFlags.Public);
            int vanillaSize = UnsafeUtility.SizeOf(vanillaType);
            int ownSize = UnsafeUtility.SizeOf<FillTriangleData>();

            bool matches = vanillaFields.Length == ownFields.Length && vanillaSize == ownSize;
            for (int i = 0; matches && i < vanillaFields.Length; i++)
            {
                matches = vanillaFields[i].Name == ownFields[i].Name && vanillaFields[i].FieldType == ownFields[i].FieldType;
            }

            if (!matches)
            {
                string vanillaLayout = string.Join("|", System.Array.ConvertAll(vanillaFields, f => $"{f.Name}:{f.FieldType.Name}"));
                Mod.log.Warn($"Group fill unavailable, vanilla triangle layout changed; vanilla_size:{vanillaSize} own_size:{ownSize} vanilla_fields:{vanillaLayout}");
            }
            return matches;
        }

        /*
            The shader takes the border width in meters as its second parameter. The first is always an eighth
            of it and the last is always 1 for the game's own districts, so both are kept that way.
        */
        private void ApplyBorderWidth(float width)
        {
            m_FillMaterial.SetVector(kAreaParametersId, new Vector4(width * 0.125f, width, m_BorderHeightFalloff, 1f));
            Mod.log.Debug($"Group border width applied; width:{width}");
        }

        // Collects every snapshot district's triangles in its groups' colors, and uploads them for drawing
        private void RebuildFillTriangles(int saturationSetting, int borderTransparency, bool useTransparency)
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;

            float saturation = MapFillSaturationPercent(saturationSetting) / 100f;
            float borderOpacity = 1f - borderTransparency / 100f;
            Bounds3 bounds = new Bounds3(float.MaxValue, float.MinValue);
            m_FillTriangles.Clear();

            int districtCount = 0;
            int mixedCount = 0;
            foreach (KeyValuePair<Entity, DistrictSnapshot> row in m_DistrictSnapshots)
            {
                // A cached district can still die between snapshot rebuilds
                Entity district = row.Key;
                bool isReadable = EntityManager.Exists(district)
                    && !EntityManager.HasComponent<Deleted>(district)
                    && EntityManager.HasBuffer<Game.Areas.Node>(district)
                    && EntityManager.HasBuffer<Game.Areas.Triangle>(district)
                    && EntityManager.HasComponent<PrefabRef>(district);
                if (!isReadable)
                {
                    continue;
                }

                // The district prefab supplies the alphas and height margin, so a group's fill sits on the terrain the way a vanilla district does
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(district).m_Prefab;
                float snapDistance = EntityManager.HasComponent<AreaGeometryData>(prefab)
                    ? EntityManager.GetComponentData<AreaGeometryData>(prefab).m_SnapDistance
                    : 0f;
                Game.Prefabs.AreaColorData prefabColors = EntityManager.HasComponent<Game.Prefabs.AreaColorData>(prefab)
                    ? EntityManager.GetComponentData<Game.Prefabs.AreaColorData>(prefab)
                    : Game.Prefabs.AreaColorData.GetDefaults();
                float fillAlpha = useTransparency ? ((Color)prefabColors.m_FillColor).a : 1f;
                float borderAlpha = ((Color)prefabColors.m_EdgeColor).a * borderOpacity;

                m_FillColors.Clear();
                m_BorderColors.Clear();
                foreach (Color groupColor in row.Value.Colors)
                {
                    Color fillColor = Lighten(groupColor, saturation, kFillVibrancy);
                    fillColor.a = fillAlpha;
                    Color borderColor = groupColor;
                    borderColor.a = borderAlpha;
                    m_FillColors.Add(fillColor.linear);
                    m_BorderColors.Add(borderColor.linear);
                }

                AddDistrictTriangles(
                    EntityManager.GetBuffer<Game.Areas.Node>(district, isReadOnly: true),
                    EntityManager.GetBuffer<Game.Areas.Triangle>(district, isReadOnly: true),
                    snapDistance * 2f,
                    ref bounds);
                districtCount++;
                mixedCount += m_FillColors.Count > 1 ? 1 : 0;
            }

            UploadFillTriangles(bounds);

            if (debugLogging)
            {
                stopwatch.Stop();
                Mod.log.Debug($"Group overlay, rebuilt fill triangles; duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3} " +
                    $"district_count:{districtCount} mixed_count:{mixedCount} triangle_count:{m_FillTriangles.Count} " +
                    $"saturation_setting:{saturationSetting} border_transparency:{borderTransparency} use_transparency:{useTransparency}");
            }
        }

        // Adds one district's triangles, cut into stripes when it has more than one color
        private void AddDistrictTriangles(
            DynamicBuffer<Game.Areas.Node> nodes,
            DynamicBuffer<Game.Areas.Triangle> triangles,
            float heightMargin,
            ref Bounds3 bounds)
        {
            int last = nodes.Length - 1;
            bool isMixed = m_FillColors.Count > 1;
            for (int i = 0; i < triangles.Length; i++)
            {
                int3 indices = triangles[i].m_Indices;
                bool inRange = math.all(indices >= 0) && math.all(indices <= last);
                if (!inRange)
                {
                    continue;
                }

                m_FillCorners.Clear();
                for (int corner = 0; corner < 3; corner++)
                {
                    int node = indices[corner];
                    m_FillSides[corner] = GetFillSide(nodes, node, indices[(corner + 1) % 3]);
                    m_FillCorners.Add(new FillCorner
                    {
                        m_Position = nodes[node].m_Position,
                        m_PrevXZ = nodes[node == 0 ? last : node - 1].m_Position.xz,
                        m_NextXZ = nodes[node == last ? 0 : node + 1].m_Position.xz,
                        m_Side = corner,
                    });
                }

                Bounds1 heightRange = triangles[i].m_HeightRange;
                heightRange.min -= heightMargin;
                heightRange.max += heightMargin;
                if (isMixed)
                {
                    AddStripedTriangle(heightRange, ref bounds);
                }
                else
                {
                    AddFillTriangle(m_FillCorners[0], m_FillCorners[1], m_FillCorners[2], heightRange, 0, ref bounds);
                }
            }
        }

        // Cuts the triangle in m_FillCorners along world-space stripes, cycling through the district's colors
        private void AddStripedTriangle(Bounds1 heightRange, ref Bounds3 bounds)
        {
            float3 projections = new float3(
                math.dot(m_FillCorners[0].m_Position.xz, kStripeDirection),
                math.dot(m_FillCorners[1].m_Position.xz, kStripeDirection),
                math.dot(m_FillCorners[2].m_Position.xz, kStripeDirection));
            int firstStripe = (int)math.floor(math.cmin(projections) / kStripeWidth);
            int lastStripe = (int)math.floor(math.cmax(projections) / kStripeWidth);
            int colorCount = m_FillColors.Count;

            for (int stripe = firstStripe; stripe <= lastStripe; stripe++)
            {
                ClipToStripeEdge(m_FillCorners, m_StripeClipScratch, stripe * kStripeWidth, keepAbove: true);
                ClipToStripeEdge(m_StripeClipScratch, m_StripeCorners, (stripe + 1) * kStripeWidth, keepAbove: false);

                // Stripes are numbered in world space, so neighboring districts with the same groups line up
                int colorIndex = ((stripe % colorCount) + colorCount) % colorCount;
                for (int i = 1; i < m_StripeCorners.Count - 1; i++)
                {
                    AddFillTriangle(m_StripeCorners[0], m_StripeCorners[i], m_StripeCorners[i + 1], heightRange, colorIndex, ref bounds);
                }
            }
        }

        // The outline segment a triangle side covers, which it only does when it joins two consecutive nodes of the ring
        private static FillSide GetFillSide(DynamicBuffer<Game.Areas.Node> nodes, int a, int b)
        {
            bool isForward = b == (a + 1) % nodes.Length;
            bool isBackward = a == (b + 1) % nodes.Length;
            if (!isForward && !isBackward)
            {
                return default;
            }

            return new FillSide
            {
                m_IsOutline = true,
                m_FromXZ = nodes[isForward ? a : b].m_Position.xz,
                m_ToXZ = nodes[isForward ? b : a].m_Position.xz,
            };
        }

        /*
            The shader draws the border along each corner's prev->corner and corner->next segments, and draws
            none for a corner whose prev and next are its own position. A cut on the outline therefore reports
            the outline segment it sits on, so the border carries on through it, and a cut inside the district
            reports itself, so no border appears between stripes.
        */
        private void ClipToStripeEdge(List<FillCorner> input, List<FillCorner> output, float edge, bool keepAbove)
        {
            output.Clear();
            float sign = keepAbove ? 1f : -1f;
            for (int i = 0; i < input.Count; i++)
            {
                FillCorner current = input[i];
                FillCorner next = input[(i + 1) % input.Count];
                float currentDistance = (math.dot(current.m_Position.xz, kStripeDirection) - edge) * sign;
                float nextDistance = (math.dot(next.m_Position.xz, kStripeDirection) - edge) * sign;
                bool currentInside = currentDistance >= 0f;
                bool nextInside = nextDistance >= 0f;

                if (currentInside)
                {
                    output.Add(current);
                }
                if (currentInside == nextInside)
                {
                    continue;
                }

                float3 position = math.lerp(current.m_Position, next.m_Position, currentDistance / (currentDistance - nextDistance));
                bool onOutline = current.m_Side >= 0 && m_FillSides[current.m_Side].m_IsOutline;
                output.Add(new FillCorner
                {
                    m_Position = position,
                    m_PrevXZ = onOutline ? m_FillSides[current.m_Side].m_FromXZ : position.xz,
                    m_NextXZ = onOutline ? m_FillSides[current.m_Side].m_ToXZ : position.xz,

                    // Leaving the stripe, the next edge runs along the cut; entering it, along the rest of this side
                    m_Side = currentInside ? -1 : current.m_Side,
                });
            }
        }

        private void AddFillTriangle(
            FillCorner a,
            FillCorner b,
            FillCorner c,
            Bounds1 heightRange,
            int colorIndex,
            ref Bounds3 bounds)
        {
            float2 ab = b.m_Position.xz - a.m_Position.xz;
            float2 ac = c.m_Position.xz - a.m_Position.xz;
            bool isDegenerate = math.abs(ab.x * ac.y - ab.y * ac.x) < 1e-4f;
            if (isDegenerate)
            {
                return;
            }

            Bounds3 triangleBounds = MathUtils.Bounds(new Triangle3(a.m_Position, b.m_Position, c.m_Position));
            triangleBounds.min.y += heightRange.min;
            triangleBounds.max.y += heightRange.max;
            bounds |= triangleBounds;

            m_FillTriangles.Add(new FillTriangleData
            {
                m_APos = a.m_Position,
                m_BPos = b.m_Position,
                m_CPos = c.m_Position,
                m_APrevXZ = a.m_PrevXZ,
                m_BPrevXZ = b.m_PrevXZ,
                m_CPrevXZ = c.m_PrevXZ,
                m_ANextXZ = a.m_NextXZ,
                m_BNextXZ = b.m_NextXZ,
                m_CNextXZ = c.m_NextXZ,
                m_YMinMax = new Vector2(triangleBounds.min.y, triangleBounds.max.y),
                m_FillColor = m_FillColors[colorIndex],
                m_EdgeColor = m_BorderColors[colorIndex],
                m_Highlight = 0f,
            });
        }

        // Copies the collected triangles to the GPU, leaving no buffer at all when there's nothing to draw
        private void UploadFillTriangles(Bounds3 bounds)
        {
            int count = m_FillTriangles.Count;
            bool sizeChanged = m_FillTriangleBuffer != null && m_FillTriangleBuffer.count != count;
            if (sizeChanged)
            {
                m_FillTriangleBuffer.Release();
                m_FillTriangleBuffer = null;
            }
            if (count == 0)
            {
                return;
            }

            if (m_FillTriangleBuffer == null)
            {
                m_FillTriangleBuffer = new ComputeBuffer(count, UnsafeUtility.SizeOf<FillTriangleData>());
            }
            m_FillTriangleBuffer.SetData(m_FillTriangles);
            m_FillBounds = RenderingUtils.ToBounds(bounds);

            m_FillArgsBuffer.SetData(new[]
            {
                new GraphicsBuffer.IndirectDrawIndexedArgs
                {
                    indexCountPerInstance = m_FillVolumeMesh.GetIndexCount(0),
                    instanceCount = (uint)count,
                    startIndex = m_FillVolumeMesh.GetIndexStart(0),
                    baseVertexIndex = m_FillVolumeMesh.GetBaseVertex(0),
                },
            });
        }

        // The unit prism instanced once per triangle, which the shader stretches over that triangle's height range
        private static Mesh CreateFillVolumeMesh()
        {
            return new Mesh
            {
                name = "DistrictGroupsFillVolume",
                vertices = new[]
                {
                    new Vector3(0f, 0f, 0f),
                    new Vector3(0f, 0f, 1f),
                    new Vector3(1f, 0f, 0f),
                    new Vector3(0f, 1f, 0f),
                    new Vector3(0f, 1f, 1f),
                    new Vector3(1f, 1f, 0f),
                },
                triangles = new[]
                {
                    0, 2, 1,
                    3, 4, 5,
                    3, 0, 4,
                    4, 0, 1,
                    4, 1, 5,
                    5, 1, 2,
                    5, 2, 3,
                    3, 2, 0,
                },
            };
        }

        // Draws every district's fill and border for one camera
        private void DrawGroupFill(Camera camera)
        {
            RenderParams renderParams = new RenderParams(m_FillMaterial)
            {
                worldBounds = m_FillBounds,
                camera = camera,
            };
            Graphics.RenderMeshIndirect(in renderParams, m_FillVolumeMesh, m_FillArgsBuffer, 1, 0);
        }

        // Content hash of every snapshot district's live node ring
        private int HashDistrictBoundaries()
        {
            uint hash = 0;
            foreach (Entity district in m_DistrictSnapshots.Keys)
            {
                if (!EntityManager.Exists(district) || !EntityManager.HasBuffer<Game.Areas.Node>(district))
                {
                    continue;
                }

                DynamicBuffer<Game.Areas.Node> nodes = EntityManager.GetBuffer<Game.Areas.Node>(district, isReadOnly: true);
                hash = math.hash(new uint2(hash, (uint)nodes.Length));
                for (int i = 0; i < nodes.Length; i++)
                {
                    hash = math.hash(new uint2(hash, math.hash(nodes[i].m_Position)));
                }
            }
            return (int)hash;
        }

        // Linearly maps the user-facing 0-100% slider onto an actual [kMinFillSaturationPercent, 100] saturation percent
        private static float MapFillSaturationPercent(int displayPercent)
        {
            float t = Mathf.Clamp(displayPercent, 0, 100) / 100f;
            return Mathf.Lerp(kMinFillSaturationPercent, 100f, t);
        }

        // Desaturates and scales vibrancy towards white, so the fill reads as "a lighter" version of the group's color next to the border
        private static Color Lighten(Color color, float desaturation, float vibrancy)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            s *= desaturation;
            v = Mathf.Min(1f, v * vibrancy);
            Color lightened = Color.HSVToRGB(h, s, v);
            lightened.a = color.a;
            return lightened;
        }

        // Drops the per-city triangles while keeping the material, so nothing stale draws before the next rebuild
        private void ReleaseFillData()
        {
            m_FillTriangles.Clear();
            m_FillTriangleBuffer?.Release();
            m_FillTriangleBuffer = null;
        }

        private void DestroyFillResources()
        {
            ReleaseFillData();

            m_FillArgsBuffer?.Release();
            m_FillArgsBuffer = null;

            if (m_FillMaterial != null)
            {
                Object.Destroy(m_FillMaterial);
                m_FillMaterial = null;
            }
            if (m_FillVolumeMesh != null)
            {
                Object.Destroy(m_FillVolumeMesh);
                m_FillVolumeMesh = null;
            }
            m_AppliedBorderWidth = -1;
            m_FillFailed = false;
        }
    }
}
