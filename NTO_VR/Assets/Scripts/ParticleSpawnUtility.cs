using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

public static class ParticleSpawnUtility
{
    public static void SpawnParticle(
        ref EntityCommandBuffer ecb,
        DynamicBuffer<ParticlePoolBuffer> pool,
        Entity prefab,
        float3 position,
        float3 dir,
        float speed,
        float scale,
        float lifetime,
        float3 angular,
        ref Random random)
    {
        Entity particle;
        bool fromPool = pool.Length > 0;
        if (fromPool)
        {
            int idx = pool.Length - 1;
            particle = pool[idx].Entity;
            pool.RemoveAt(idx);
            ecb.RemoveComponent<Disabled>(particle);
        }
        else
        {
            particle = ecb.Instantiate(prefab);
        }

        ecb.AddComponent<ParticleActive>(particle);
        ecb.SetComponent(particle, LocalTransform.FromPositionRotationScale(
            position,
            quaternion.LookRotationSafe(dir, math.up()),
            scale));
        ecb.SetComponent(particle, new PhysicsVelocity
        {
            Linear = dir * speed,
            Angular = angular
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

    public static float3 SampleSphere(ref Random random)
    {
        float z = random.NextFloat(-1f, 1f);
        float phi = random.NextFloat(0f, 2f * math.PI);
        float s = math.sqrt(math.max(0f, 1f - z * z));
        return new float3(s * math.cos(phi), s * math.sin(phi), z);
    }
}