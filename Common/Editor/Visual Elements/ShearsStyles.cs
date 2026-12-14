using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    /// <summary>
    /// Default editor styles for Shears Library inspectors and windows.
    /// </summary>
    public static class ShearsStyles
    {
        private const string StyleSheetPath = "Shears Library/Common Style Sheets";

        public static StyleSheet InspectorStyles =>
            Resources.Load<StyleSheet>($"{StyleSheetPath}/Inspector");

        public static readonly Color UnityLightGray = new(0.369f, 0.369f, 0.369f);

        public const string HeaderClass = "header";
        public const string DarkContainerClass = "darkContainer";
        public const string DarkFoldoutClass = "darkFoldout";
        public const string LightContainerClass = "lightContainer";
        public const string FocusableClass = "darkFocusable";
    }
}
