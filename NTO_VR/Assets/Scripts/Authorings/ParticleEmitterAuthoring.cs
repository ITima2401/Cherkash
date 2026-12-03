using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Burst;
using UnityEngine;

public class ParticleEmitterAuthoring : MonoBehaviour
{
    [Header("Prefab & Mode")]
    public GameObject ParticlePrefab;
    public EmitterMode Mode = EmitterMode.Cone;

    [Header("Flow")]
    public float SpawnRate = 50f;
    public float MinSpeed = 5f;
    public float MaxSpeed = 10f;
    public float Scale = 0.2f;

    [Header("Spread / Lifetimes")]
    [Range(0f, 180f)] public float SpreadDegrees = 30f;
    [Range(0.01f, 15f)] public float BeamHalfAngleDegrees = 0.5f;
    public float MinParticleLifetime = 1f;
    public float MaxParticleLifetime = 3f;

    [Header("Limits (0 = unlimited)")]
    public int MaxSpawnsPerFrame = 32;

    class Baker : Baker<ParticleEmitterAuthoring>
    {
        public override void Bake(ParticleEmitterAuthoring authoring)
        {
            var emitterEntity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(emitterEntity, new ParticleEmitterData
            {
                ParticlePrefab = GetEntity(authoring.ParticlePrefab, TransformUsageFlags.Dynamic),
                Mode = authoring.Mode,
                SpawnRate = authoring.SpawnRate,
                Timer = 0f,
                MinSpeed = authoring.MinSpeed,
                MaxSpeed = authoring.MaxSpeed,
                Scale = authoring.Scale,
                SpreadAngle = math.radians(authoring.SpreadDegrees),
                BeamHalfAngle = math.radians(authoring.BeamHalfAngleDegrees),
                MinParticleLifetime = authoring.MinParticleLifetime,
                MaxParticleLifetime = authoring.MaxParticleLifetime,
                RandomSeed = (uint)UnityEngine.Random.Range(1, int.MaxValue),
                MaxSpawnsPerFrame = authoring.MaxSpawnsPerFrame,
                TotalSpawned = 0
            });

        }
    }
}
[WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
[UpdateInGroup(typeof(PostBakingSystemGroup))] 
public partial struct ParticlePrefabComponentsBakingSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        var em = state.EntityManager;
        var prefabs = new NativeParallelHashSet<Entity>(8, Allocator.Temp);

        foreach (var emitter in SystemAPI.Query<RefRO<ParticleEmitterData>>()
                                         .WithOptions(EntityQueryOptions.IncludePrefab))
        {
            if (emitter.ValueRO.ParticlePrefab != Entity.Null)
                prefabs.Add(emitter.ValueRO.ParticlePrefab);
        }

        foreach (var fis in SystemAPI.Query<RefRO<Fissionable>>()
                                     .WithOptions(EntityQueryOptions.IncludePrefab))
        {
            if (fis.ValueRO.ParticlePrefab != Entity.Null)
                prefabs.Add(fis.ValueRO.ParticlePrefab);
        }

        foreach (var prefab in prefabs)
        {
            if (!em.HasComponent<ParticleLifetime>(prefab))
                em.AddComponent<ParticleLifetime>(prefab);

            if (!em.HasComponent<ChargedParticle>(prefab))
                em.AddComponent<ChargedParticle>(prefab);

            if (!em.HasComponent<PhysicsVelocity>(prefab))
                em.AddComponent<PhysicsVelocity>(prefab);

            if (!em.HasBuffer<ActiveZone>(prefab))
                em.AddBuffer<ActiveZone>(prefab);

            if (em.HasComponent<PhysicsCollider>(prefab))
            {
                var collider = em.GetComponentData<PhysicsCollider>(prefab);
                if (collider.IsValid)
                {
                    unsafe
                    {
                        var clonedCollider = collider.Value.Value.Clone();

                        var filter = clonedCollider.Value.GetCollisionFilter();
                        filter.GroupIndex = -1;
                        clonedCollider.Value.SetCollisionFilter(filter);

                        if (clonedCollider.Value.Type == ColliderType.Sphere)
                        {
                            var sphere = (Unity.Physics.SphereCollider*)clonedCollider.GetUnsafePtr();
                            var mat = sphere->Material;
                            mat.CollisionResponse = CollisionResponsePolicy.CollideRaiseCollisionEvents;
                            sphere->Material = mat;
                        }

                        collider.Value = clonedCollider;
                        em.SetComponentData(prefab, collider);
                    }
                }
            }
        }

        prefabs.Dispose();
    }
}