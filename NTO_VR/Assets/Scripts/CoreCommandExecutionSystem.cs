using Unity.Collections;
using Unity.Entities;
using Unity.Scenes;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class CoreCommandExecutionSystem : SystemBase
{
    private Entity _currentSubSceneEntity;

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
        var bus = World.GetOrCreateSystemManaged<CoreCommandBus>();
        if (bus.Queue.IsEmpty()) return;

        var settingsEntity = SystemAPI.GetSingletonEntity<SimulationSettings>();
        var settings = EntityManager.GetComponentData<SimulationSettings>(settingsEntity);

        while (bus.Queue.TryDequeue(out var cmd))
        {
            switch (cmd.Type)
            {
                case CoreCommandType.SpawnEntity:
                    SpawnObject(cmd);
                    break;

                case CoreCommandType.DeleteEntity:
                    if (cmd.Target != Entity.Null && EntityManager.Exists(cmd.Target))
                    {
                        EntityManager.DestroyEntity(cmd.Target);
                    }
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

                        // Обновляем только те параметры, которые есть в UI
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
                            cmd.Vector.x,
                            cmd.Vector.y,
                            cmd.Vector.z,
                            cmd.ValueA);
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

                        // Пропорционально меняем толщину ослабляющего барьера (в см)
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
                    LoadSubScene(cmd.SceneGuid);
                    break;

                case CoreCommandType.Restart:
                    RestartSimulation(settings.CurrentSceneGuid);
                    break;
            }
        }

        EntityManager.SetComponentData(settingsEntity, settings);
    }
    private void SpawnObject(in CoreCommand cmd)
    {
        // Ищем компонент с префабами в мире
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
        }

        if (prefabToSpawn == Entity.Null) return;

        // Создаем сущность
        var newEntity = EntityManager.Instantiate(prefabToSpawn);

        // Ставим её в нужную позицию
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

        // Останавливаем или запускаем группу симуляции
        var simGroup = World.GetExistingSystemManaged<SimulationSystemGroup>();
        if (simGroup != null)
            simGroup.Enabled = !isPaused;

        // Управляем скоростью времени
        UnityEngine.Time.timeScale = isPaused ? 0f : settings.TimeScale;
    }

    private void UpdateEmitters(in CoreCommand cmd)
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

    private void LoadSubScene(Unity.Entities.Hash128 guid)
    {
        if (!guid.IsValid) return;

        ClearAllActiveParticles();

        if (_currentSubSceneEntity != Entity.Null && EntityManager.Exists(_currentSubSceneEntity))
        {
            SceneSystem.UnloadScene(World.Unmanaged, _currentSubSceneEntity,
                SceneSystem.UnloadParameters.DestroyMetaEntities);
        }

        _currentSubSceneEntity = SceneSystem.LoadSceneAsync(World.Unmanaged, guid);
    }

    private void RestartSimulation(Unity.Entities.Hash128 currentGuid)
    {
        ClearAllActiveParticles();

        // Сбрасываем накопленную дозу у дозиметров и делящихся стержней
        foreach (var dos in SystemAPI.Query<RefRW<Dosimeter>>())
            dos.ValueRW.AccumulatedDose = 0f;

        foreach (var fis in SystemAPI.Query<RefRW<Fissionable>>())
        {
            fis.ValueRW.AccumulatedDose = 0f;
            fis.ValueRW.Activated = 0;
            fis.ValueRW.EmissionTimer = 0f;
            fis.ValueRW.TotalEmitted = 0;
        }

        // Если была загружена сабсцена — перезагружаем её
        if (currentGuid.IsValid)
            LoadSubScene(currentGuid);
    }

    private void ClearAllActiveParticles()
    {
        var queueSystem = World.GetOrCreateSystemManaged<ParticleDeactivationQueue>();
        queueSystem.WriteDependencies.Complete();

        var query = SystemAPI.QueryBuilder().WithAll<ParticleActive>().Build();
        var entities = query.ToEntityArray(Allocator.Temp);
        for (int i = 0; i < entities.Length; i++)
        {
            queueSystem.Queue.Enqueue(entities[i]);
        }
        entities.Dispose();
    }
}
