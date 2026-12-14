using UnityEngine;

namespace Shears.Editor
{
    public interface IBeforeSerializeObjectDecorator
    {
        public void DecorateBefore(in BeforeSerializeObjectContext context);
    }
}
