using UnityEngine;
using UnityEngine.Serialization;

namespace Configs
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class ColliderEntityConfig : ScriptableObject
    {
        [FormerlySerializedAs("Collider")]
        public ColliderConfig HitBox;
        public ColliderConfig NavigationBox;
    }
}
