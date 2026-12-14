using System;
using UnityEngine;

namespace Shears
{
    [AttributeUsage(AttributeTargets.Field)]
    public class PlaceholderAttribute : PropertyAttribute
    {
        public enum Mode
        {
            Literal,
            Property,
        }

        public string Value { get; }
        public Mode PlaceholderMode { get; }

        public PlaceholderAttribute(string value, Mode mode = Mode.Literal)
        {
            Value = value;
            PlaceholderMode = mode;
        }
    }
}
