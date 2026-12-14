using System;
using JetBrains.Annotations;
using UnityEngine;

namespace Shears
{
    [MeansImplicitUse]
    [AttributeUsage(AttributeTargets.Method)]
    public class ButtonAttribute : PropertyAttribute
    {
        public string Title { get; }

        public ButtonAttribute(string title = null)
        {
            Title = title;
        }
    }
}
