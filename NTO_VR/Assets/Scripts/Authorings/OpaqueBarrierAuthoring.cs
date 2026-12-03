using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class OpaqueBarrierAuthoring : MonoBehaviour
{
    class Baker : Baker<OpaqueBarrierAuthoring>
    {
        public override void Bake(OpaqueBarrierAuthoring a)
            => AddComponent<OpaqueBarrier>(GetEntity(TransformUsageFlags.Dynamic));
    }
}


