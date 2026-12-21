using System.Collections.Generic;
using Colossal.Mathematics;
using Game.Areas;
using Game.Prefabs;
using Game.Rendering;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistrictGroups
{
    public partial class DistrictGroupOverlaySystem
    {
        // Keeps the name mesh and its draw order current, and lets the render hook draw it
        private void UpdateGroupLabels(bool shouldSample)
        {
            bool labelsAreDirty = (m_DirtyFlags & OverlayDirtyFlags.Labels) != 0;
            if (RefreshClock.CanClean(RefreshPhase.OverlayLabels, labelsAreDirty))
            {
                RebuildNameMesh();
                m_DirtyFlags &= ~OverlayDirtyFlags.Labels;
            }

            int queueOffset = GetLabelQueueOffset();
            bool queueOffsetChanged = queueOffset != m_AppliedLabelQueueOffset;
            if (queueOffsetChanged)
            {
                foreach (Material material in m_NameMaterials)
                {
                    material.renderQueue = m_NameTemplate.renderQueue + queueOffset;
                }
                m_AppliedLabelQueueOffset = queueOffset;
                Mod.log.Debug($"Group label order applied; queue_offset:{queueOffset} material_count:{m_NameMaterials.Count}");
            }

            if (!m_LabelsActive)
            {
                m_LabelsActive = true;
                Mod.log.Debug("Group overlay labels toggled; active:True");
            }

            if (shouldSample)
            {
                Mod.log.Debug($"Group label sample; vertex_count:{(m_NameMesh != null ? m_NameMesh.vertexCount : 0)} submesh_count:{m_NameMaterials.Count} " +
                    $"scale_percent:{Mod.Settings?.OverlayGroupLabelScalePercent ?? Setting.kDefaultOverlayGroupLabelScalePercent}");
            }
        }

        private void DisableLabels()
        {
            m_LabelsActive = false;
            Mod.log.Debug("Group overlay labels toggled; active:False");
        }

        // Finds the District area type's own name material, which every group name material is cloned from
        private bool ResolveNameTemplate()
        {
            AreaTypePrefab districtType = FindAreaTypePrefab(AreaType.District);
            if (districtType == null || districtType.m_NameMaterial == null)
            {
                Mod.log.Warn("Group labels unavailable, no District area type name material found");
                return false;
            }

            m_NameTemplate = districtType.m_NameMaterial;
            Mod.log.Info($"Group name material resolved; shader:{m_NameTemplate.shader?.name ?? "<null>"} " +
                $"render_queue:{m_NameTemplate.renderQueue} keywords:{string.Join("|", m_NameTemplate.shaderKeywords)}");
            return true;
        }

        // Lays out every visible group's name through the game's shared TextMeshPro, the same way district names are laid out
        private void RebuildNameMesh()
        {
            bool debugLogging = Mod.log.isDebugEnabled;
            System.Diagnostics.Stopwatch stopwatch = debugLogging ? System.Diagnostics.Stopwatch.StartNew() : null;

            /*
                The game's TextMeshPro is shared with its own district name layout, which sets these same three
                values before every use, so setting them here leaves nothing for it to trip over.
            */
            TextMeshPro textMesh = m_OverlayRenderSystem.GetTextMesh();
            textMesh.rectTransform.sizeDelta = new Vector2(250f, 100f);
            textMesh.fontSize = 200f;
            textMesh.alignment = TextAlignmentOptions.Center;

            Color32 nameColor = ResolveNameColor();

            List<List<Vector3>> positions = new List<List<Vector3>>();
            List<List<Color32>> colors = new List<List<Color32>>();
            List<List<Vector2>> uv0 = new List<List<Vector2>>();
            List<List<Vector2>> uv1 = new List<List<Vector2>>();
            List<List<Vector3>> anchors = new List<List<Vector3>>();

            Bounds3 anchorBounds = new Bounds3(float.MaxValue, float.MinValue);
            m_LabelAnchors.Clear();
            int labelCount = 0;
            foreach (KeyValuePair<Entity, GroupSnapshot> row in m_GroupSnapshots)
            {
                Entity group = row.Key;

                // A group deletion bumps the composition version, this guard is same-frame disappearance insurance
                if (!EntityManager.Exists(group) || !EntityManager.HasComponent<DistrictGroupData>(group))
                {
                    continue;
                }

                // The name is deliberately read live so renames show up from a labels-only rebuild
                string name = EntityManager.GetComponentData<DistrictGroupData>(group).m_Name.ToString();
                float3 anchor = row.Value.Center;
                anchorBounds.min = math.min(anchorBounds.min, anchor);
                anchorBounds.max = math.max(anchorBounds.max, anchor);
                m_LabelAnchors.Add(anchor);
                labelCount++;

                TMP_TextInfo textInfo = textMesh.GetTextInfo(name);
                for (int k = 0; k < textInfo.meshInfo.Length; k++)
                {
                    TMP_MeshInfo meshInfo = textInfo.meshInfo[k];
                    if (meshInfo.vertexCount == 0)
                    {
                        continue;
                    }

                    int subMesh = GetNameMaterialIndex(meshInfo.material);
                    while (positions.Count <= subMesh)
                    {
                        positions.Add(new List<Vector3>());
                        colors.Add(new List<Color32>());
                        uv0.Add(new List<Vector2>());
                        uv1.Add(new List<Vector2>());
                        anchors.Add(new List<Vector3>());
                    }

                    for (int n = 0; n < meshInfo.vertexCount; n++)
                    {
                        Color32 glyphColor = meshInfo.colors32[n];
                        positions[subMesh].Add(meshInfo.vertices[n] * kLabelScale);
                        colors[subMesh].Add(new Color32(
                            (byte)(glyphColor.r * nameColor.r >> 8),
                            (byte)(glyphColor.g * nameColor.g >> 8),
                            (byte)(glyphColor.b * nameColor.b >> 8),
                            (byte)(glyphColor.a * nameColor.a >> 8)));
                        uv0[subMesh].Add(meshInfo.uvs0[n]);
                        uv1[subMesh].Add(meshInfo.uvs2[n]);
                        anchors[subMesh].Add(anchor);
                    }
                }
            }

            WriteNameMesh(positions, colors, uv0, uv1, anchors, anchorBounds);

            if (debugLogging)
            {
                stopwatch.Stop();
                Mod.log.Debug($"Group name mesh rebuilt; duration_ms:{stopwatch.Elapsed.TotalMilliseconds:F3} " +
                    $"label_count:{labelCount} vertex_count:{m_NameMesh.vertexCount} submesh_count:{m_NameMaterials.Count}");
            }
        }

        // One name material per font atlas, cloned from the template so each samples its own atlas
        private int GetNameMaterialIndex(Material glyphMaterial)
        {
            Texture atlas = glyphMaterial.mainTexture;
            for (int i = 0; i < m_NameMaterials.Count; i++)
            {
                if (m_NameMaterials[i].mainTexture == atlas)
                {
                    return i;
                }
            }

            Material material = new Material(m_NameTemplate) { name = $"DistrictGroupsName_{m_NameMaterials.Count}" };
            m_OverlayRenderSystem.CopyFontAtlasParameters(glyphMaterial, material);
            material.renderQueue = m_NameTemplate.renderQueue + GetLabelQueueOffset();
            m_NameMaterials.Add(material);
            return m_NameMaterials.Count - 1;
        }

        /*
            Vanilla's district names and ours share a shader and a render queue, so HDRP falls back to camera
            distance to order them, and the name mesh's huge bounds make that effectively arbitrary. The render
            queue is sorted first, so one step either side of vanilla's puts every group name consistently
            over or under every district name, and both steps stay inside HDRP's after-DRS transparent range.
        */
        private static int GetLabelQueueOffset()
        {
            Setting.GroupLabelOrder order = Mod.Settings?.OverlayGroupLabelOrder ?? Setting.kDefaultOverlayGroupLabelOrder;
            return order == Setting.GroupLabelOrder.BelowDistrictNames ? -1 : 1;
        }

        // The district prefab's own name color, which vanilla multiplies into every glyph
        private Color32 ResolveNameColor()
        {
            foreach (Entity district in m_DistrictSnapshots.Keys)
            {
                if (!EntityManager.Exists(district) || !EntityManager.HasComponent<PrefabRef>(district))
                {
                    continue;
                }
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(district).m_Prefab;
                if (EntityManager.HasComponent<AreaNameData>(prefab))
                {
                    return EntityManager.GetComponentData<AreaNameData>(prefab).m_Color;
                }
            }
            return AreaNameData.GetDefaults().m_Color;
        }

        private void WriteNameMesh(
            List<List<Vector3>> positions,
            List<List<Color32>> colors,
            List<List<Vector2>> uv0,
            List<List<Vector2>> uv1,
            List<List<Vector3>> anchors,
            Bounds3 anchorBounds)
        {
            if (m_NameMesh == null)
            {
                m_NameMesh = new Mesh { name = "DistrictGroupsNames" };
            }

            List<Vector3> allPositions = new List<Vector3>();
            List<Color32> allColors = new List<Color32>();
            List<Vector2> allUv0 = new List<Vector2>();
            List<Vector2> allUv1 = new List<Vector2>();
            List<Vector3> allAnchors = new List<Vector3>();
            m_NameSubMeshVertexCounts.Clear();
            for (int i = 0; i < m_NameMaterials.Count; i++)
            {
                bool hasVertices = i < positions.Count;
                m_NameSubMeshVertexCounts.Add(hasVertices ? positions[i].Count : 0);
                if (hasVertices)
                {
                    allPositions.AddRange(positions[i]);
                    allColors.AddRange(colors[i]);
                    allUv0.AddRange(uv0[i]);
                    allUv1.AddRange(uv1[i]);
                    allAnchors.AddRange(anchors[i]);
                }
            }

            // The shader reads uv1 as TMP's SDF scale data and uv2 as each glyph's world anchor
            Mesh mesh = m_NameMesh;
            mesh.Clear();
            mesh.indexFormat = allPositions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(allPositions);
            mesh.SetColors(allColors);
            mesh.SetUVs(0, allUv0);
            mesh.SetUVs(1, allUv1);
            mesh.subMeshCount = m_NameMaterials.Count;

            int baseVertex = 0;
            for (int i = 0; i < m_NameSubMeshVertexCounts.Count; i++)
            {
                int vertexCount = m_NameSubMeshVertexCounts[i];
                int[] indices = new int[(vertexCount >> 2) * 6];
                for (int quad = 0, index = 0; quad < vertexCount; quad += 4, index += 6)
                {
                    indices[index] = baseVertex + quad;
                    indices[index + 1] = baseVertex + quad + 1;
                    indices[index + 2] = baseVertex + quad + 2;
                    indices[index + 3] = baseVertex + quad + 2;
                    indices[index + 4] = baseVertex + quad + 3;
                    indices[index + 5] = baseVertex + quad;
                }
                mesh.SetTriangles(indices, i, calculateBounds: false);
                baseVertex += vertexCount;
            }

            m_NameAnchors = allAnchors;
            m_NameAnchorBounds = anchorBounds;

            /*
                Writing the anchors for the camera labels were last drawn from, rather than the true anchors,
                spares the next draw from uploading them all over again. Before any draw there's no camera yet,
                so the true anchors go in and the first draw pulls them.
            */
            if (m_HasLabelViewCamera)
            {
                WriteLabelViewAnchors(m_AppliedLabelViewCamera, ResolveLabelViewScale());
            }
            else
            {
                WriteLabelViewAnchors(Vector3.zero, 1f);
            }
        }

        // Vertices sit around the origin and are only moved to their anchors on the GPU, so bounds come from the anchors
        private void SetNameMeshBounds(Vector3 pivot, float viewScale)
        {
            Bounds3 anchorBounds = m_NameAnchorBounds;
            bool hasAnchors = math.all(anchorBounds.max >= anchorBounds.min);
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            if (hasAnchors)
            {
                float3 center = pivot;
                anchorBounds.min = center + (anchorBounds.min - center) / viewScale;
                anchorBounds.max = center + (anchorBounds.max - center) / viewScale;
                bounds = RenderingUtils.ToBounds(anchorBounds);
            }
            bounds.Expand(kLabelBoundsMargin * 2f);
            m_NameMesh.bounds = bounds;
        }

        /*
            Vanilla's name shader has no view distance setting. It measures each glyph's anchor against the
            camera, grows glyphs with that distance up to 2.1 km, then shrinks them away to nothing between
            6.0 km and 6.5 km. It reads the anchor before the draw matrix is applied, but places the glyph
            after it. So the anchors are pulled toward the camera by the group label scale, and the matrix
            scales everything back out around the camera by the same amount: names land where they belong
            while the shader sees them as closer, so they grow for longer and vanish further out by that scale.
        */
        private void ApplyLabelViewDistance(Camera camera)
        {
            float viewScale = ResolveLabelViewScale();
            Vector3 cameraPosition = camera.transform.position;
            m_HasLabelViewCamera = true;

            if (m_NameAnchors.Count == 0)
            {
                return;
            }

            bool scaleChanged = viewScale != m_AppliedLabelViewScale;
            bool isExtended = viewScale > 1f;
            bool needsWrite = scaleChanged || (isExtended && HasLabelViewCameraDrifted(cameraPosition, viewScale));
            if (!needsWrite)
            {
                return;
            }

            WriteLabelViewAnchors(cameraPosition, viewScale);
        }

        // Whether the camera has moved far enough from the one the anchors were written for that names would visibly mis-size
        private bool HasLabelViewCameraDrifted(Vector3 cameraPosition, float viewScale)
        {
            float drift = Vector3.Distance(cameraPosition, m_AppliedLabelViewCamera);
            if (drift == 0f)
            {
                return false;
            }

            /*
                The anchors and the draw matrix are always written for the same camera position, so names land
                in the right place whichever camera draws them. A stale position only skews the distance the
                shader sizes and fades glyphs by: off by drift × (1 − 1/scale), against a shader distance of
                true distance / scale. The nearest name suffers most, and since the camera can't have closed in
                on any name by more than it drifted, the nearest distance at write time less the drift bounds it.
            */
            float nearestDistance = m_AppliedLabelNearestDistance - drift;
            return drift * (viewScale - 1f) > nearestDistance * kLabelViewDistanceTolerance;
        }

        // Distance from a camera position to the nearest group name's true anchor
        private float GetNearestLabelDistance(Vector3 cameraPosition)
        {
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < m_LabelAnchors.Count; i++)
            {
                nearestDistance = math.min(nearestDistance, Vector3.Distance(cameraPosition, m_LabelAnchors[i]));
            }
            return nearestDistance;
        }

        // The group label scale setting as a multiplier, clamped to the range the setting allows
        private static float ResolveLabelViewScale()
        {
            int percent = Mod.Settings?.OverlayGroupLabelScalePercent ?? Setting.kDefaultOverlayGroupLabelScalePercent;
            return math.clamp(percent,
                Setting.kMinOverlayGroupLabelScalePercent,
                Setting.kMaxOverlayGroupLabelScalePercent) / 100f;
        }

        // Writes the mesh anchors, draw matrix and bounds for one camera position and group label scale
        private void WriteLabelViewAnchors(Vector3 cameraPosition, float viewScale)
        {
            if (viewScale > 1f)
            {
                float pull = 1f / viewScale;
                m_NameViewAnchors.Clear();
                for (int i = 0; i < m_NameAnchors.Count; i++)
                {
                    m_NameViewAnchors.Add(cameraPosition + (m_NameAnchors[i] - cameraPosition) * pull);
                }
                m_NameMesh.SetUVs(2, m_NameViewAnchors);
                m_NameMatrix = Matrix4x4.TRS(cameraPosition * (1f - viewScale), Quaternion.identity, Vector3.one * viewScale);
                SetNameMeshBounds(cameraPosition, viewScale);
                m_AppliedLabelNearestDistance = GetNearestLabelDistance(cameraPosition);
            }
            else
            {
                m_NameMesh.SetUVs(2, m_NameAnchors);
                m_NameMatrix = Matrix4x4.identity;
                SetNameMeshBounds(Vector3.zero, 1f);
            }

            m_AppliedLabelViewScale = viewScale;
            m_AppliedLabelViewCamera = cameraPosition;
        }

        // Draws each font atlas's slice of the name mesh for one camera
        private void DrawGroupLabels(Camera camera)
        {
            ApplyLabelViewDistance(camera);

            for (int i = 0; i < m_NameSubMeshVertexCounts.Count; i++)
            {
                if (m_NameSubMeshVertexCounts[i] == 0)
                {
                    continue;
                }
                Graphics.DrawMesh(m_NameMesh, m_NameMatrix, m_NameMaterials[i], 0, camera, i, null, castShadows: false, receiveShadows: false);
            }
        }

        // Drops the per-city names while keeping the materials, so nothing stale draws before the next rebuild
        private void ReleaseLabelData()
        {
            m_NameSubMeshVertexCounts.Clear();
            m_NameAnchors = new List<Vector3>();
            m_LabelAnchors.Clear();
            m_AppliedLabelViewScale = 1f;
            m_NameMatrix = Matrix4x4.identity;
            if (m_NameMesh != null)
            {
                m_NameMesh.Clear();
            }
        }

        private void DestroyLabelResources()
        {
            ReleaseLabelData();

            if (m_NameMesh != null)
            {
                Object.Destroy(m_NameMesh);
                m_NameMesh = null;
            }
            foreach (Material material in m_NameMaterials)
            {
                Object.Destroy(material);
            }
            m_NameMaterials.Clear();
            m_AppliedLabelQueueOffset = int.MinValue;

            // The template is vanilla's own prefab material, so it's only forgotten, never destroyed
            m_NameTemplate = null;
            m_LabelsFailed = false;
        }
    }
}
