using UnityEngine;

namespace HorrorTag.Movement
{
    /// Put this on any floor, wall or prop. Footstep/hand-slap audio (Section 2+)
    /// reads it so sounds change by surface. Objects without it count as Default.
    public enum SurfaceType { Default, Concrete, Metal, Wood, Grass, Dirt, Tile, Carpet, Glass, Water }

    public class SurfaceTag : MonoBehaviour
    {
        public SurfaceType surface = SurfaceType.Default;

        public static SurfaceType Of(Collider c)
        {
            if (c == null) return SurfaceType.Default;
            var tag = c.GetComponentInParent<SurfaceTag>();
            return tag != null ? tag.surface : SurfaceType.Default;
        }
    }
}
