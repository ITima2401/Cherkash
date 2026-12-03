using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(FixedStepSimulationSystemGroup))]
public partial struct FissionableEmissionSystem : ISystem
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

        foreach (var (fisRef, transform) in
                 SystemAPI.Query<RefRW<Fissionable>, RefRO<LocalToWorld>>())
        {
            ref var fis = ref fisRef.ValueRW;

            if (fis.Activated == 0) continue;
            if (fis.SecondarySpawnRate <= 0f) continue;
            if (fis.ParticlePrefab == Entity.Null) continue;

            fis.EmissionTimer += dt;
            float interval = 1f / fis.SecondarySpawnRate;
            var random = Random.CreateFromIndex(fis.RandomSeed++);

            int spawnedThisFrame = 0;
            while (fis.EmissionTimer >= interval)
            {
                if (fis.MaxSpawnsPerFrame > 0 &&
                    spawnedThisFrame >= fis.MaxSpawnsPerFrame) break;

                fis.EmissionTimer -= interval;
                spawnedThisFrame++;
                fis.TotalEmitted++;

                float3 dir = ParticleSpawnUtility.SampleSphere(ref random);
                float3 spawnPos = transform.ValueRO.Position + dir * fis.SecondarySpawnRadius; float speed = random.NextFloat(fis.MinSecondarySpeed, fis.MaxSecondarySpeed);
                float lifetime = random.NextFloat(fis.MinSecondaryLifetime, fis.MaxSecondaryLifetime);
                float3 angular = random.NextFloat3(-5f, 5f);

                ParticleSpawnUtility.SpawnParticle(
                    ref ecb, pool, fis.ParticlePrefab,
                    spawnPos,                 
                    dir, speed,
                    fis.SecondaryScale, lifetime, angular, ref random);
            }

            if (fis.EmissionTimer > 1f) fis.EmissionTimer = 1f;
        }
    }
}