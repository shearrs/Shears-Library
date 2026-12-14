using UnityEngine;

namespace Shears.Editor
{
    public interface IBeforeSerializePropertyDecorator
    {
        public void DecorateBefore(in BeforeSerializePropertyContext context);
    }
}
