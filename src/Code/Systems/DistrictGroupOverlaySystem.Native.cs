using System.Collections.Generic;
using Game.Areas;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistrictGroups
{
    public partial class DistrictGroupOverlaySystem
    {
        /*
            The game issues its own district name draws from the render pipeline's context callback,
            once per game camera, so ours are issued the same way to land in the same passes.
        */
        private void RenderNativeOverlay(ScriptableRenderContext context, List<Camera> cameras)
        {
            bool hasLabels = m_LabelsActive && m_NameMesh != null;
            if (!hasLabels || m_RenderingSystem.hideOverlay)
            {
                return;
            }

            foreach (Camera camera in cameras)
            {
                if (camera.cameraType != CameraType.Game)
                {
                    continue;
                }
                DrawGroupLabels(camera);
            }
        }

        // The loaded area type prefab of the given type, whose materials the native overlay clones
        private AreaTypePrefab FindAreaTypePrefab(AreaType type)
        {
            using NativeArray<Entity> entities = m_AreaTypePrefabQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                if (m_PrefabSystem.TryGetPrefab(entities[i], out AreaTypePrefab prefab) && prefab.m_Type == type)
                {
                    return prefab;
                }
            }
            return null;
        }
    }
}
