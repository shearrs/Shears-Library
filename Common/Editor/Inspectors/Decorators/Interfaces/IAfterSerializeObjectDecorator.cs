using UnityEngine;

namespace Shears.Editor
{
    public interface IAfterSerializeObjectDecorator
    {
        public void DecorateAfter(in AfterSerializeObjectContext context);
    }
}
