using Unity.Collections;
using Unity.Entities;
using Unity.Scenes;
using Unity.Transforms;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class CoreCommandExecutionSystem : SystemBase
{
    private Entity _currentSubSceneEntity;

    private int _pendingSceneOpFrame = -1;
    private Unity.Entities.Hash128 _pendingSceneGuid;
    private bool _pendingIsRestart;

    protected override void OnCreate()
    {
        if (!SystemAPI.HasSingleton<SimulationSettings>())
        {
            var e = EntityManager.CreateEntity(typeof(SimulationSettings));
            EntityManager.SetComponentData(e, new SimulationSettings
            {
                Paused = 0,
                TimeScale = 1f,
                CurrentSceneGuid = default
            });
        }
    }

    protected override void OnUpdate()
    {
        if (_pendingSceneOpFrame >= 0 && UnityEngine.Time.frameCount >= _pendingSceneOpFrame)
        {
            var guid = _pendingSceneGuid;
            bool isRestart = _pendingIsRestart;
            _pendingSceneOpFrame = -1;
            _pendingSceneGuid = default;
            _pendingIsRestart = false;

            if (isRestart)
                RestartSimulation(guid);
            else
                LoadSubScene(guid);
        }

        var bus = World.GetOrCreateSystemManaged<CoreCommandBus>();
        if (bus.Queue.IsEmpty()) return;

        var settingsEntity = SystemAPI.GetSingletonEntity<SimulationSettings>();
        var settings = EntityManager.GetComponentData<SimulationSettings>(settingsEntity);

        while (bus.Queue.TryDequeue(out var cmd))
        {
            if (_pendingSceneOpFrame >= 0)
            {
                if (cmd.Type == CoreCommandType.UpdateEmitter) continue;
                if (cmd.Type == CoreCommandType.UpdateFissionableParams) continue;
            }

            switch (cmd.Type)
            {
                case CoreCommandType.SpawnEntity:
                    SpawnObject(cmd);
                    break;

                case CoreCommandType.DeleteEntity:
                    DeleteEntityWithHierarchy(cmd.Target);
                    break;

                case CoreCommandType.SetDosimeterMaxDose:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Dosimeter>(cmd.Target))
                    {
                        var dos = EntityManager.GetComponentData<Dosimeter>(cmd.Target);
                        dos.MaxDose = cmd.ValueA;
                        EntityManager.SetComponentData(cmd.Target, dos);
                    }
                    break;

                case CoreCommandType.SetFissionableThresholdDose:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Fissionable>(cmd.Target))
                    {
                        var fis = EntityManager.GetComponentData<Fissionable>(cmd.Target);
                        fis.ThresholdDose = cmd.ValueA;
                        EntityManager.SetComponentData(cmd.Target, fis);
                    }
                    break;

                case CoreCommandType.UpdateFissionableParams:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Fissionable>(cmd.Target))
                    {
                        var fis = EntityManager.GetComponentData<Fissionable>(cmd.Target);
                        fis.SecondarySpawnRate = cmd.Vector.x;
                        fis.MinSecondarySpeed = cmd.Vector.y;
                        fis.MaxSecondarySpeed = cmd.Vector.z;
                        EntityManager.SetComponentData(cmd.Target, fis);
                    }
                    break;

                case CoreCommandType.RotateObject:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Unity.Transforms.LocalTransform>(cmd.Target))
                    {
                        var tr = EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(cmd.Target);
                        tr.Rotation = new Unity.Mathematics.quaternion(
                            cmd.Vector.x, cmd.Vector.y, cmd.Vector.z, cmd.ValueA);
                        EntityManager.SetComponentData(cmd.Target, tr);
                    }
                    break;

                case CoreCommandType.MoveObject:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Unity.Transforms.LocalTransform>(cmd.Target))
                    {
                        var tr = EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(cmd.Target);
                        tr.Position = cmd.Vector;
                        EntityManager.SetComponentData(cmd.Target, tr);
                    }
                    break;

                case CoreCommandType.SetMagneticStrength:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<MagneticField>(cmd.Target))
                    {
                        var mag = EntityManager.GetComponentData<MagneticField>(cmd.Target);
                        mag.Strength = cmd.ValueA;
                        EntityManager.SetComponentData(cmd.Target, mag);
                    }
                    break;

                case CoreCommandType.SetDensity:
                    if (cmd.Target != Entity.Null)
                    {
                        if (EntityManager.HasComponent<AttenuatingBarrier>(cmd.Target))
                        {
                            var bar = EntityManager.GetComponentData<AttenuatingBarrier>(cmd.Target);
                            bar.Density = cmd.ValueA;
                            EntityManager.SetComponentData(cmd.Target, bar);
                        }
                        else if (EntityManager.HasComponent<ModeratorZone>(cmd.Target))
                        {
                            var mod = EntityManager.GetComponentData<ModeratorZone>(cmd.Target);
                            mod.Drag = cmd.ValueA;
                            EntityManager.SetComponentData(cmd.Target, mod);
                        }
                    }
                    break;

                case CoreCommandType.SetScale:
                    if (cmd.Target != Entity.Null && EntityManager.HasComponent<Unity.Transforms.LocalTransform>(cmd.Target))
                    {
                        var tr = EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(cmd.Target);
                        float oldScale = Unity.Mathematics.math.max(0.01f, tr.Scale);
                        float newScale = Unity.Mathematics.math.max(0.1f, cmd.ValueA);
                        float ratio = newScale / oldScale;

                        tr.Scale = newScale;
                        EntityManager.SetComponentData(cmd.Target, tr);

                        if (EntityManager.HasComponent<AttenuatingBarrier>(cmd.Target))
                        {
                            var bar = EntityManager.GetComponentData<AttenuatingBarrier>(cmd.Target);
                            bar.Thickness *= ratio;
                            EntityManager.SetComponentData(cmd.Target, bar);
                        }
                    }
                    break;

                case CoreCommandType.TogglePause:
                    settings.Paused = (byte)(settings.Paused == 0 ? 1 : 0);
                    ApplyTimeAndSimulationState(settings);
                    break;

                case CoreCommandType.SetPaused:
                    settings.Paused = (byte)(cmd.IntParam != 0 ? 1 : 0);
                    ApplyTimeAndSimulationState(settings);
                    break;

                case CoreCommandType.SetTimeScale:
                    settings.TimeScale = cmd.ValueA;
                    ApplyTimeAndSimulationState(settings);
                    break;

                case CoreCommandType.UpdateEmitter:
                    UpdateEmitters(cmd);
                    break;

                case CoreCommandType.LoadScene:
                    settings.CurrentSceneGuid = cmd.SceneGuid;
                    PrepareForSceneChange();
                    _pendingSceneGuid = cmd.SceneGuid;
                    _pendingSceneOpFrame = UnityEngine.Time.frameCount + 2;
                    _pendingIsRestart = false;
                    break;

                case CoreCommandType.Restart:
                    PrepareForSceneChange();
                    _pendingSceneGuid = settings.CurrentSceneGuid;
                    _pendingSceneOpFrame = UnityEngine.Time.frameCount + 2;
                    _pendingIsRestart = true;
                    break;
            }
        }

        EntityManager.SetComponentData(settingsEntity, settings);
    }

    private void PrepareForSceneChange()
    {
        var emitterQuery = EntityManager.CreateEntityQuery(typeof(ParticleEmitterData));
        using (var emitters = emitterQuery.ToEntityArray(Allocator.Temp))
        {
            for (int i = 0; i < emitters.Length; i++)
            {
                var e = emitters[i];
                if (!EntityManager.Exists(e)) continue;
                var d = EntityManager.GetComponentData<ParticleEmitterData>(e);
                d.SpawnRate = 0f;
                EntityManager.SetComponentData(e, d);
            }
        }
        emitterQuery.Dispose();

        var fisQuery = EntityManager.CreateEntityQuery(typeof(Fissionable));
        using (var fiss = fisQuery.ToEntityArray(Allocator.Temp))
        {
            for (int i = 0; i < fiss.Length; i++)
            {
                var e = fiss[i];
                if (!EntityManager.Exists(e)) continue;
                var d = EntityManager.GetComponentData<Fissionable>(e);
                d.SecondarySpawnRate = 0f;
                d.Activated = 0;
                EntityManager.SetComponentData(e, d);
            }
        }
        fisQuery.Dispose();
    }

    private void LoadSubScene(Unity.Entities.Hash128 guid)
    {
        if (!guid.IsValid) return;

        if (TryFindLoadedScene(guid, out var existing))
        {
            if (_currentSubSceneEntity == existing) return;

            if (_currentSubSceneEntity == Entity.Null)
            {
                _currentSubSceneEntity = existing;
                return;
            }
        }

        ClearAllActiveParticles();
        UnloadAllScenes();

        _currentSubSceneEntity = SceneSystem.LoadSceneAsync(World.Unmanaged, guid);
    }

    private void RestartSimulation(Unity.Entities.Hash128 currentGuid)
    {
        ClearAllActiveParticles();

        foreach (var dos in SystemAPI.Query<RefRW<Dosimeter>>())
            dos.ValueRW.AccumulatedDose = 0f;

        foreach (var fis in SystemAPI.Query<RefRW<Fissionable>>())
        {
            fis.ValueRW.AccumulatedDose = 0f;
            fis.ValueRW.Activated = 0;
            fis.ValueRW.EmissionTimer = 0f;
            fis.ValueRW.TotalEmitted = 0;
        }

        UnloadAllScenes();

        if (currentGuid.IsValid)
            _currentSubSceneEntity = SceneSystem.LoadSceneAsync(World.Unmanaged, currentGuid);
    }

    private bool TryFindLoadedScene(Unity.Entities.Hash128 guid, out Entity sceneEntity)
    {
        sceneEntity = Entity.Null;

        var qb = new EntityQueryBuilder(Allocator.Temp).WithAll<SceneReference>();
        var q = qb.Build(EntityManager);
        using (var scenes = q.ToEntityArray(Allocator.Temp))
        {
            for (int i = 0; i < scenes.Length; i++)
            {
                var e = scenes[i];
                if (!EntityManager.Exists(e)) continue;
                if (EntityManager.GetComponentData<SceneReference>(e).SceneGUID == guid)
                {
                    sceneEntity = e;
                    return true;
                }
            }
        }
        return false;
    }

    private void UnloadAllScenes()
    {
        var qb = new EntityQueryBuilder(Allocator.Temp).WithAll<SceneReference>();
        var q = qb.Build(EntityManager);
        using (var scenes = q.ToEntityArray(Allocator.Temp))
        {
            for (int i = 0; i < scenes.Length; i++)
            {
                var e = scenes[i];
                if (!EntityManager.Exists(e)) continue;
                SceneSystem.UnloadScene(World.Unmanaged, e,
                    SceneSystem.UnloadParameters.DestroyMetaEntities);
            }
        }
        _currentSubSceneEntity = Entity.Null;
    }
    private void DeleteEntityWithHierarchy(Entity entity)
    {
        if (entity == Entity.Null || !EntityManager.Exists(entity)) return;

        Entity root = entity;
        while (EntityManager.HasComponent<Parent>(root))
        {
            var parent = EntityManager.GetComponentData<Parent>(root);
            root = parent.Value;
            if (!EntityManager.Exists(root)) break;
        }

        if (!EntityManager.Exists(root)) return;

        if (EntityManager.HasBuffer<LinkedEntityGroup>(root))
        {
            EntityManager.DestroyEntity(root);
            return;
        }

        DestroyRecursive(root);
    }

    private void DestroyRecursive(Entity entity)
    {
        if (!EntityManager.Exists(entity)) return;

        if (EntityManager.HasBuffer<Child>(entity))
        {
            var children = EntityManager.GetBuffer<Child>(entity);
            var childrenArray = children.ToNativeArray(Allocator.Temp);
            foreach (var child in childrenArray)
                DestroyRecursive(child.Value);
            childrenArray.Dispose();
        }

        if (EntityManager.Exists(entity))
            EntityManager.DestroyEntity(entity);
    }

    private void SpawnObject(in CoreCommand cmd)
    {
        if (!SystemAPI.HasSingleton<SpawnablePrefabs>())
        {
            UnityEngine.Debug.LogWarning("SpawnablePrefabs не найден на сцене! Добавь SpawnablePrefabsAuthoring.");
            return;
        }

        var prefabs = SystemAPI.GetSingleton<SpawnablePrefabs>();
        Entity prefabToSpawn = Entity.Null;

        switch ((SelectableType)cmd.IntParam)
        {
            case SelectableType.Dosimeter: prefabToSpawn = prefabs.Dosimeter; break;
            case SelectableType.OpaqueBarrier: prefabToSpawn = prefabs.OpaqueBarrier; break;
            case SelectableType.AttenuatingBarrier: prefabToSpawn = prefabs.AttenuatingBarrier; break;
            case SelectableType.Magnet: prefabToSpawn = prefabs.Magnet; break;
            case SelectableType.Moderator: prefabToSpawn = prefabs.Moderator; break;
            case SelectableType.Mirror: prefabToSpawn = prefabs.Mirror; break;
            case SelectableType.Fissionable: prefabToSpawn = prefabs.Fissionable; break;
            case SelectableType.Emitter: prefabToSpawn = prefabs.Emitter; break;
        }

        if (prefabToSpawn == Entity.Null) return;
        if (!EntityManager.Exists(prefabToSpawn)) return;

        var newEntity = EntityManager.Instantiate(prefabToSpawn);

        if (EntityManager.HasComponent<Unity.Transforms.LocalTransform>(newEntity))
        {
            var tr = EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(newEntity);
            tr.Position = cmd.Vector;
            EntityManager.SetComponentData(newEntity, tr);
        }
    }

    private void ApplyTimeAndSimulationState(SimulationSettings settings)
    {
        bool isPaused = settings.Paused != 0;

        var simGroup = World.GetExistingSystemManaged<SimulationSystemGroup>();
        if (simGroup != null)
            simGroup.Enabled = !isPaused;

        UnityEngine.Time.timeScale = isPaused ? 0f : settings.TimeScale;
    }

    private void UpdateEmitters(in CoreCommand cmd)
    {
        if (cmd.Target != Entity.Null)
        {
            if (EntityManager.HasComponent<ParticleEmitterData>(cmd.Target))
            {
                var emitter = EntityManager.GetComponentData<ParticleEmitterData>(cmd.Target);
                emitter.Mode = (EmitterMode)cmd.IntParam;
                emitter.SpawnRate = cmd.Vector.x;
                emitter.MinSpeed = cmd.Vector.y;
                emitter.MaxSpeed = cmd.Vector.z;
                emitter.SpreadAngle = cmd.ValueA;
                EntityManager.SetComponentData(cmd.Target, emitter);
            }
        }
        else
        {
            foreach (var emitter in SystemAPI.Query<RefRW<ParticleEmitterData>>())
            {
                emitter.ValueRW.Mode = (EmitterMode)cmd.IntParam;
                emitter.ValueRW.SpawnRate = cmd.Vector.x;
                emitter.ValueRW.MinSpeed = cmd.Vector.y;
                emitter.ValueRW.MaxSpeed = cmd.Vector.z;
                emitter.ValueRW.SpreadAngle = cmd.ValueA;
            }
        }
    }
    private void ClearAllActiveParticles()
    {
        var queueSystem = World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();
        queueSystem.WriteDependencies.Complete();
        while (queueSystem.Queue.TryDequeue(out _)) { }

        var query = SystemAPI.QueryBuilder().WithAll<ParticleActive>().Build();
        EntityManager.DestroyEntity(query);

        if (SystemAPI.HasSingleton<ParticlePoolBuffer>())
            SystemAPI.GetSingletonBuffer<ParticlePoolBuffer>().Clear();
    }
}