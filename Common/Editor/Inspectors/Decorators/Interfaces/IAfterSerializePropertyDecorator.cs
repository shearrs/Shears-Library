using UnityEngine;

namespace Shears.Editor
{
    public interface IAfterSerializePropertyDecorator
    {
        public void DecorateAfter(AfterSerializePropertyContext context);
    }
}
