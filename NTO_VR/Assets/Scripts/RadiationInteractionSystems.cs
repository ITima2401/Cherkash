using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;

[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateAfter(typeof(PhysicsSystemGroup))]
public partial struct RadiationCollisionDispatchSystem : ISystem
{
    public void OnCreate(ref SystemState state)
        => state.RequireForUpdate<SimulationSingleton>();

    public void OnUpdate(ref SystemState state)
    {
        var queueSystem = state.World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();

        var job = new RadiationCollisionJob
        {
            DeactivateWriter = queueSystem.Writer,
            OpaqueLookup = SystemAPI.GetComponentLookup<OpaqueBarrier>(true),
            DosimeterLookup = SystemAPI.GetComponentLookup<Dosimeter>(false),
            FissionableLookup = SystemAPI.GetComponentLookup<Fissionable>(false),
            EnergyLookup = SystemAPI.GetComponentLookup<ChargedParticle>(false),
            VelocityLookup = SystemAPI.GetComponentLookup<PhysicsVelocity>(false),
        };

        var handle = job.Schedule(
            SystemAPI.GetSingleton<SimulationSingleton>(), state.Dependency);

        state.Dependency = handle;
        queueSystem.WriteDependencies = JobHandle.CombineDependencies(
            queueSystem.WriteDependencies, handle);
    }
}

[BurstCompile]
public struct RadiationCollisionJob : ICollisionEventsJob
{
    public NativeQueue<Entity>.ParallelWriter DeactivateWriter;

    [ReadOnly] public ComponentLookup<OpaqueBarrier> OpaqueLookup;
    [NativeDisableContainerSafetyRestriction]
    public ComponentLookup<Dosimeter> DosimeterLookup;
    [NativeDisableContainerSafetyRestriction]
    public ComponentLookup<Fissionable> FissionableLookup;
    [NativeDisableContainerSafetyRestriction]
    public ComponentLookup<ChargedParticle> EnergyLookup;
    [NativeDisableContainerSafetyRestriction]
    public ComponentLookup<PhysicsVelocity> VelocityLookup;

    public void Execute(CollisionEvent ev)
    {
        Entity particle, other;
        if (EnergyLookup.HasComponent(ev.EntityA)) { particle = ev.EntityA; other = ev.EntityB; }
        else if (EnergyLookup.HasComponent(ev.EntityB)) { particle = ev.EntityB; other = ev.EntityA; }
        else return;

        if (OpaqueLookup.HasComponent(other))
        {
            DeactivateWriter.Enqueue(particle);
            return;
        }
        if (DosimeterLookup.HasComponent(other))
        {
            var dos = DosimeterLookup[other];
            dos.AccumulatedDose = math.min(dos.MaxDose,
                dos.AccumulatedDose + EnergyLookup[particle].CurrentEnergy * dos.DosePerEnergy);
            DosimeterLookup[other] = dos;
            DeactivateWriter.Enqueue(particle);
            return;
        }

        if (FissionableLookup.HasComponent(other))
        {
            var fis = FissionableLookup[other];
            fis.AccumulatedDose = math.min(fis.ThresholdDose,
                fis.AccumulatedDose + EnergyLookup[particle].CurrentEnergy * 0.01f);
            if (fis.ThresholdDose > 0f && fis.AccumulatedDose >= fis.ThresholdDose && fis.Activated == 0)
                fis.Activated = 1;
            FissionableLookup[other] = fis;
            DeactivateWriter.Enqueue(particle);
        }
    }
}

[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateAfter(typeof(PhysicsSystemGroup))]
public partial class RadiationTriggerEventsSystem : SystemBase
{
    private NativeHashSet<EntityPair> _activeNow;
    private NativeHashSet<EntityPair> _activePrev;
    private NativeQueue<EntityPair> _triggerQueue;
    private ComponentLookup<ChargedParticle> _energyLookup;
    private ComponentLookup<ParticleActive> _activeParticleLookup;
    private ComponentLookup<ModeratorZone> _moderatorLookup;
    private ComponentLookup<MagneticField> _magnetLookup;
    private ComponentLookup<AttenuatingBarrier> _attenuatingLookup;

    protected override void OnCreate()
    {
        _activeNow = new NativeHashSet<EntityPair>(512, Allocator.Persistent);
        _activePrev = new NativeHashSet<EntityPair>(512, Allocator.Persistent);
        _triggerQueue = new NativeQueue<EntityPair>(Allocator.Persistent);

        _energyLookup = GetComponentLookup<ChargedParticle>(false);
        _activeParticleLookup = GetComponentLookup<ParticleActive>(true);
        _moderatorLookup = GetComponentLookup<ModeratorZone>(true);
        _magnetLookup = GetComponentLookup<MagneticField>(true);
        _attenuatingLookup = GetComponentLookup<AttenuatingBarrier>(true);

        RequireForUpdate<SimulationSingleton>();
    }

    protected override void OnDestroy()
    {
        _activeNow.Dispose();
        _activePrev.Dispose();
        _triggerQueue.Dispose();
    }

    protected override void OnUpdate()
    {
        _energyLookup.Update(this);
        _activeParticleLookup.Update(this);
        _moderatorLookup.Update(this);
        _magnetLookup.Update(this);
        _attenuatingLookup.Update(this);

        _activeNow.Clear();
        _triggerQueue.Clear();

        var collect = new CollectTriggersJob
        {
            TriggerQueue = _triggerQueue.AsParallelWriter(),
            EnergyLookup = _energyLookup,
            ActiveParticleLookup = _activeParticleLookup,
        };
        Dependency = collect.Schedule(GetSingleton<SimulationSingleton>(), Dependency);
        Dependency.Complete();

        while (_triggerQueue.TryDequeue(out var pair))
        {
            _activeNow.Add(pair);
        }

        var queueSystem = World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();
        queueSystem.WriteDependencies.Complete();

        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var pair in _activeNow)
            if (!_activePrev.Contains(pair))
                ApplyEnter(ecb, queueSystem.Queue, pair.Particle, pair.Zone);

        foreach (var pair in _activePrev)
            if (!_activeNow.Contains(pair))
                ApplyExit(ecb, pair.Particle, pair.Zone);

        ecb.Playback(EntityManager);
        ecb.Dispose();

        (_activePrev, _activeNow) = (_activeNow, _activePrev);
    }

    private void ApplyEnter(EntityCommandBuffer ecb, NativeQueue<Entity> deactivateQueue, Entity particle, Entity zone)
    {
        if (!EntityManager.Exists(particle) || !EntityManager.HasBuffer<ActiveZone>(particle))
            return;

        if (_attenuatingLookup.HasComponent(zone) && _energyLookup.HasComponent(particle))
        {
            var barrier = _attenuatingLookup[zone];
            var energy = _energyLookup[particle];

            energy.CurrentEnergy *= math.exp(
                -barrier.MassAttenuation * barrier.Density * barrier.Thickness);
            _energyLookup[particle] = energy;

            if (energy.CurrentEnergy <= 0.01f)
            {
                deactivateQueue.Enqueue(particle);
                return;
            }
        }

        bool hasModerator = false, hasMagnet = false;
        var buf = EntityManager.GetBuffer<ActiveZone>(particle);
        foreach (var az in buf)
        {
            if (_moderatorLookup.HasComponent(az.ZoneEntity)) hasModerator = true;
            if (_magnetLookup.HasComponent(az.ZoneEntity)) hasMagnet = true;
        }

        ecb.AppendToBuffer(particle, new ActiveZone { ZoneEntity = zone });

        if (_moderatorLookup.HasComponent(zone) && !hasModerator)
            ecb.AddComponent(particle, new InModeratorZone { Drag = _moderatorLookup[zone].Drag });
        if (_magnetLookup.HasComponent(zone) && !hasMagnet)
        {
            ecb.AddComponent(particle, new InMagneticField
            {
                MagnetEntity = zone,
                Strength = _magnetLookup[zone].Strength
            });
        }
    }

    private void ApplyExit(EntityCommandBuffer ecb, Entity particle, Entity zone)
    {
        if (!EntityManager.Exists(particle) || !_activeParticleLookup.HasComponent(particle) || !EntityManager.HasBuffer<ActiveZone>(particle))
            return;

        var buf = EntityManager.GetBuffer<ActiveZone>(particle);
        int removeIdx = -1;
        int moderatorCount = 0, magnetCount = 0;
        for (int i = 0; i < buf.Length; i++)
        {
            if (buf[i].ZoneEntity == zone) { removeIdx = i; continue; }
            if (_moderatorLookup.HasComponent(buf[i].ZoneEntity)) moderatorCount++;
            if (_magnetLookup.HasComponent(buf[i].ZoneEntity)) magnetCount++;
        }
        if (removeIdx >= 0) buf.RemoveAt(removeIdx);

        if (_moderatorLookup.HasComponent(zone) && moderatorCount == 0
            && EntityManager.HasComponent<InModeratorZone>(particle))
            ecb.RemoveComponent<InModeratorZone>(particle);

        if (_magnetLookup.HasComponent(zone) && magnetCount == 0
            && EntityManager.HasComponent<InMagneticField>(particle))
            ecb.RemoveComponent<InMagneticField>(particle);
    }
}

[BurstCompile]
public struct CollectTriggersJob : ITriggerEventsJob
{
    public NativeQueue<EntityPair>.ParallelWriter TriggerQueue;
    [ReadOnly] public ComponentLookup<ChargedParticle> EnergyLookup;
    [ReadOnly] public ComponentLookup<ParticleActive> ActiveParticleLookup;

    public void Execute(TriggerEvent ev)
    {
        Entity particle, zone;
        if (EnergyLookup.HasComponent(ev.EntityA) && ActiveParticleLookup.HasComponent(ev.EntityA))
        { particle = ev.EntityA; zone = ev.EntityB; }
        else if (EnergyLookup.HasComponent(ev.EntityB) && ActiveParticleLookup.HasComponent(ev.EntityB))
        { particle = ev.EntityB; zone = ev.EntityA; }
        else return;

        TriggerQueue.Enqueue(new EntityPair(particle, zone));
    }
}
public struct EntityPair : System.IEquatable<EntityPair>
{
    public Entity Particle;
    public Entity Zone;
    public EntityPair(Entity particle, Entity zone) { Particle = particle; Zone = zone; }
    public bool Equals(EntityPair other) => Particle == other.Particle && Zone == other.Zone;
    public override int GetHashCode() => Particle.GetHashCode() ^ (Zone.GetHashCode() * 397);
}


[BurstCompile]
[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateBefore(typeof(PhysicsSystemGroup))]
public partial struct LorentzForceSystem : ISystem
{
    [ReadOnly] private ComponentLookup<LocalToWorld> _transformLookup;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _transformLookup = state.GetComponentLookup<LocalToWorld>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _transformLookup.Update(ref state);
        float dt = SystemAPI.Time.DeltaTime;

        foreach (var (vel, transform, charged, field) in
                 SystemAPI.Query<RefRW<PhysicsVelocity>,
                                 RefRO<LocalToWorld>,
                                 RefRO<ChargedParticle>,
                                 RefRO<InMagneticField>>()
                          .WithAll<ParticleActive>())
        {
            Entity magnetEntity = field.ValueRO.MagnetEntity;
            if (!_transformLookup.HasComponent(magnetEntity)) continue;

            float3 magnetPos = _transformLookup[magnetEntity].Position;
            float3 particlePos = transform.ValueRO.Position;

            float3 toMagnet = magnetPos - particlePos;
            float distSq = math.lengthsq(toMagnet);

            if (distSq > 0.05f)
            {
                float3 dir = math.normalize(toMagnet);
                float3 a = dir * (charged.ValueRO.Charge * field.ValueRO.Strength / distSq);
                vel.ValueRW.Linear += a * dt;
            }
        }
    }
}

[BurstCompile]
[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateBefore(typeof(PhysicsSystemGroup))]
public partial struct ModeratorDragSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        foreach (var (vel, zone) in
                 SystemAPI.Query<RefRW<PhysicsVelocity>, RefRO<InModeratorZone>>()
                          .WithAll<ParticleActive>())
        {
            vel.ValueRW.Linear *= math.exp(-zone.ValueRO.Drag * dt);
        }
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(FixedStepSimulationSystemGroup))]
[UpdateAfter(typeof(ParticleLifetimeSystem))]
public partial struct ParticleReaperSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        var queueSystem = state.World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();
        queueSystem.WriteDependencies.Complete();

        if (!SystemAPI.HasSingleton<ParticlePoolBuffer>())
        {
            while (queueSystem.Queue.TryDequeue(out _)) { }
            return;
        }

        var em = state.EntityManager;
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        var dedupe = new NativeParallelHashSet<Entity>(16, Allocator.Temp);
        var deactivatedEntities = new NativeList<Entity>(16, Allocator.Temp);

        try
        {
            while (queueSystem.Queue.TryDequeue(out var e))
            {
                if (!dedupe.Add(e)) continue;
                if (!em.HasComponent<ParticleActive>(e)) continue;

                ecb.RemoveComponent<ParticleActive>(e);
                if (em.HasComponent<InModeratorZone>(e)) ecb.RemoveComponent<InModeratorZone>(e);
                if (em.HasComponent<InMagneticField>(e)) ecb.RemoveComponent<InMagneticField>(e);
                if (em.HasBuffer<ActiveZone>(e)) em.GetBuffer<ActiveZone>(e).Clear();

                ecb.AddComponent<Disabled>(e);
                ecb.SetComponent(e, new PhysicsVelocity { Linear = float3.zero, Angular = float3.zero });

                deactivatedEntities.Add(e);
            }

            ecb.Playback(em);

            if (deactivatedEntities.Length > 0)
            {
                var pool = SystemAPI.GetSingletonBuffer<ParticlePoolBuffer>();
                for (int i = 0; i < deactivatedEntities.Length; i++)
                {
                    pool.Add(new ParticlePoolBuffer { Entity = deactivatedEntities[i] });
                }
            }
        }
        finally
        {
            ecb.Dispose();
            dedupe.Dispose();
            deactivatedEntities.Dispose();
        }
    }
}