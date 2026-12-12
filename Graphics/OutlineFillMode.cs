using UnityEngine;

namespace Shears.Graphics
{
    /// <summary>
    /// Mode for deciding how an outline fill is blended.
    /// </summary>
    public enum OutlineFillMode
    {
        /// <summary>
        /// Blend the fill additively. This usually brightens the image.
        /// </summary>
        Add,

        /// <summary>
        /// Blend the fill with traditional alpha. This usually darkens the image.
        /// </summary>
        Blend,
    }
}
