using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct ParticleEmitterSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
        => state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<ParticlePoolBuffer>()) return;

        float dt = SystemAPI.Time.DeltaTime;
        var ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
                            .CreateCommandBuffer(state.WorldUnmanaged);
        var pool = SystemAPI.GetSingletonBuffer<ParticlePoolBuffer>();

        foreach (var (emitterRef, transform) in
                 SystemAPI.Query<RefRW<ParticleEmitterData>, RefRO<LocalToWorld>>())
        {
            ref var emitter = ref emitterRef.ValueRW;
            if (emitter.SpawnRate <= 0f || emitter.ParticlePrefab == Entity.Null) continue;

            emitter.Timer += dt;
            float interval = 1f / emitter.SpawnRate;
            var random = Random.CreateFromIndex(emitter.RandomSeed++);
            int spawnedThisFrame = 0;

            while (emitter.Timer >= interval)
            {
                if (emitter.MaxSpawnsPerFrame > 0 &&
                    spawnedThisFrame >= emitter.MaxSpawnsPerFrame) break;

                emitter.Timer -= interval;
                spawnedThisFrame++;
                emitter.TotalSpawned++;

                Entity particle;
                bool fromPool = pool.Length > 0;
                if (fromPool)
                {
                    int idx = pool.Length - 1;
                    particle = pool[idx].Entity;
                    pool.RemoveAt(idx);
                }
                else
                {
                    particle = ecb.Instantiate(emitter.ParticlePrefab);
                }

                float3 forward = transform.ValueRO.Forward;
                float3 dir = SampleDirection(ref random, emitter.Mode,
                                             forward, emitter.SpreadAngle,
                                             emitter.BeamHalfAngle);
                float speed = random.NextFloat(emitter.MinSpeed, emitter.MaxSpeed);
                float lifetime = random.NextFloat(emitter.MinParticleLifetime,
                                                  emitter.MaxParticleLifetime);

                if (fromPool)
                    ecb.RemoveComponent<Disabled>(particle);

                ecb.AddComponent<ParticleActive>(particle);
                ecb.SetComponent(particle, LocalTransform.FromPositionRotationScale(
                    transform.ValueRO.Position,
                    quaternion.LookRotationSafe(dir, math.up()),
                    emitter.Scale));
                ecb.SetComponent(particle, new PhysicsVelocity
                {
                    Linear = dir * speed,
                    Angular = random.NextFloat3(-5f, 5f)
                });
                ecb.SetComponent(particle, new ParticleLifetime
                {
                    RemainingTime = lifetime,
                    TotalTime = lifetime
                });
                ecb.SetComponent(particle, new ChargedParticle
                {
                    Charge = 1f,
                    Energy = speed,
                    CurrentEnergy = speed
                });
            }

            if (emitter.Timer > 1f) emitter.Timer = 1f;
        }
    }

    private static float3 SampleDirection(ref Random random, EmitterMode mode,
                                          float3 forward, float coneAngle, float beamAngle)
    {
        switch (mode)
        {
            case EmitterMode.Omni: return SampleSphere(ref random);
            case EmitterMode.Cone: return SampleCone(ref random, forward, coneAngle);
            case EmitterMode.Beam: return SampleCone(ref random, forward, beamAngle);
            default: return forward;
        }
    }

    private static float3 SampleSphere(ref Random random)
    {
        float z = random.NextFloat(-1f, 1f);
        float phi = random.NextFloat(0f, 2f * math.PI);
        float s = math.sqrt(math.max(0f, 1f - z * z));
        return new float3(s * math.cos(phi), s * math.sin(phi), z);
    }

    private static float3 SampleCone(ref Random random, float3 forward, float maxAngle)
    {
        float cosAngle = math.cos(maxAngle);
        float z = random.NextFloat(cosAngle, 1f);
        float phi = random.NextFloat(0f, 2f * math.PI);
        float sinTheta = math.sqrt(math.max(0f, 1f - z * z));
        float3 localDir = new float3(sinTheta * math.cos(phi),
                                     sinTheta * math.sin(phi), z);
        return math.mul(quaternion.LookRotationSafe(forward, math.up()), localDir);
    }
}
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(FixedStepSimulationSystemGroup))]
public partial struct ParticleLifetimeSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        var queueSystem = state.World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();
        queueSystem.WriteDependencies.Complete();
        foreach (var (lifetime, entity) in
                 SystemAPI.Query<RefRW<ParticleLifetime>>()
                          .WithAll<ParticleActive>()
                          .WithEntityAccess())
        {
            lifetime.ValueRW.RemainingTime = lifetime.ValueRO.RemainingTime - dt;
            if (!(lifetime.ValueRO.RemainingTime > 0f))
                queueSystem.Queue.Enqueue(entity);
        }
        var em = state.EntityManager;

        var prefabs = new NativeParallelHashSet<Entity>(8, Allocator.TempJob);
        try
        {
            foreach (var data in SystemAPI.Query<RefRO<ParticleEmitterData>>())
            {
                var p = data.ValueRO.ParticlePrefab;
                if (p != Entity.Null)
                    prefabs.Add(p);
            }

            foreach (var prefab in prefabs)
            {
                if (!em.HasComponent<ParticleLifetime>(prefab))
                    em.AddComponent<ParticleLifetime>(prefab);

                if (!em.HasComponent<ChargedParticle>(prefab))
                    em.AddComponent<ChargedParticle>(prefab);

                if (!em.HasComponent<PhysicsVelocity>(prefab))
                    em.AddComponent<PhysicsVelocity>(prefab);

                if (!em.HasComponent<PhysicsCollider>(prefab))
                    continue;
                if (!em.HasBuffer<ActiveZone>(prefab))
                    em.AddBuffer<ActiveZone>(prefab);

                var collider = em.GetComponentData<PhysicsCollider>(prefab);
                var filter = collider.Value.Value.GetCollisionFilter();

                if (filter.GroupIndex == -1)
                    continue;

                filter.GroupIndex = -1;
                collider.Value.Value.SetCollisionFilter(filter);
                em.SetComponentData(prefab, collider);
            }
        }
        finally
        {
            prefabs.Dispose();
        }
    }
}