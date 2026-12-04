using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(InitializationSystemGroup))]
[UpdateAfter(typeof(CoreCommandExecutionSystem))]
public partial class ObjectManipulationSystem : SystemBase
{
    protected override void OnUpdate()
    {
        // Note: если команды обрабатываются в CoreCommandExecutionSystem,
        // лучше перенести эти case прямо в switch внутри CoreCommandExecutionSystem.OnUpdate(),
        // чтобы не конкурировать за чтение одной очереди CoreCommandBus!
    }

    public void ExecuteManipulationCommand(in CoreCommand cmd)
    {
        if (cmd.Target == Entity.Null || !EntityManager.Exists(cmd.Target))
            return;

        switch (cmd.Type)
        {
            case CoreCommandType.MoveObject:
                if (EntityManager.HasComponent<LocalTransform>(cmd.Target))
                {
                    var tr = EntityManager.GetComponentData<LocalTransform>(cmd.Target);
                    tr.Position = cmd.Vector;
                    EntityManager.SetComponentData(cmd.Target, tr);
                }
                break;

            case CoreCommandType.SetMagneticStrength:
                if (EntityManager.HasComponent<MagneticField>(cmd.Target))
                {
                    var mag = EntityManager.GetComponentData<MagneticField>(cmd.Target);
                    mag.Strength = cmd.ValueA;
                    EntityManager.SetComponentData(cmd.Target, mag);
                }
                break;

            case CoreCommandType.SetDensity:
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
                break;

            case CoreCommandType.SetScale:
                if (EntityManager.HasComponent<LocalTransform>(cmd.Target))
                {
                    var tr = EntityManager.GetComponentData<LocalTransform>(cmd.Target);
                    tr.Scale = math.max(0.1f, cmd.ValueA);
                    EntityManager.SetComponentData(cmd.Target, tr);

                    // Если это ослабляющий барьер, можно пропорционально обновить толщину
                    if (EntityManager.HasComponent<AttenuatingBarrier>(cmd.Target))
                    {
                        var bar = EntityManager.GetComponentData<AttenuatingBarrier>(cmd.Target);
                        bar.Thickness = tr.Scale;
                        EntityManager.SetComponentData(cmd.Target, bar);
                    }
                }
                break;
        }
    }
}
