using UnityEngine;

namespace Shears.Graphics
{
    /// <summary>
    /// Enum for determining how an outline is drawn.
    /// </summary>
    public enum OutlineDrawMode
    {
        /// <summary>
        /// Always draw the outline no matter if it behind an object or not.
        /// </summary>
        Always,

        /// <summary>
        /// Only draw the outline for visible parts.
        /// </summary>
        Visible,

        /// <summary>
        /// Only draw the outline for hidden parts.
        /// </summary>
        Hidden,

        /// <summary>
        /// Draw a silhouette of the object for hidden parts.
        /// </summary>
        Silhouette,

        /// <summary>
        /// Draw a silhouette of the object for hidden parts as well as an outline for visible parts.
        /// </summary>
        SilhouetteAndOutline,
    }
}
