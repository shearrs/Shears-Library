using UnityEngine;

namespace Shears
{
    [System.Serializable]
    public class ReferenceWrapper<T>
    {
        [SerializeReference]
        private T value;

        public T Value { get; set; }

        public ReferenceWrapper(T value = default)
        {
            this.value = value;
        }
    }
}
