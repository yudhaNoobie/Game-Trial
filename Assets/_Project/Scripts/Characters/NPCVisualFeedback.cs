using GameTrial.Hypnosis;
using UnityEngine;

namespace GameTrial.Characters
{
    /// <summary>
    /// Binds imported character meshes to the existing NPC status tint / pose feedback.
    /// </summary>
    public sealed class NPCVisualFeedback : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer[] skinnedMeshes;
        [SerializeField] Renderer primaryTintRenderer;

        public SkinnedMeshRenderer[] SkinnedMeshes => skinnedMeshes;
        public Renderer PrimaryTintRenderer => primaryTintRenderer;

        public void BindSkinnedMeshes(SkinnedMeshRenderer[] meshes, Renderer tintRenderer)
        {
            skinnedMeshes = meshes;
            primaryTintRenderer = tintRenderer;

            NPCStatusVisuals visuals = GetComponent<NPCStatusVisuals>();
            if (visuals != null && tintRenderer != null)
            {
                visuals.BindTintRenderer(tintRenderer);
            }
        }
    }
}
