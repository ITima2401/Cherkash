using Unity.Entities;
using UnityEngine;


public class ParticlePoolAuthoring : MonoBehaviour
{
    class Baker : Baker<ParticlePoolAuthoring>
    {
        public override void Bake(ParticlePoolAuthoring a)
            => AddBuffer<ParticlePoolBuffer>(GetEntity(TransformUsageFlags.None));
    }
}