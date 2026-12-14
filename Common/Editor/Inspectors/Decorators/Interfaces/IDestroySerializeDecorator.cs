using UnityEngine;

namespace Shears.Editor
{
    public interface IDestroySerializeDecorator
    {
        public void DecorateOnDestroy(Object target);
    }
}
