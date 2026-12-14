using UnityEngine;

namespace Shears.Editor
{
    public interface IEnableSerializeDecorator
    {
        public void DecorateOnEnable(Object target);
    }
}
