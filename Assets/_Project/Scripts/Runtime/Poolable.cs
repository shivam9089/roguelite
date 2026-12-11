using UnityEngine;

namespace Roguelite
{
    public class Poolable : MonoBehaviour
    {
        internal PrefabPool Owner;

        public void Release()
        {
            if (Owner != null) Owner.Return(this);
            else Destroy(gameObject);
        }
    }
}
