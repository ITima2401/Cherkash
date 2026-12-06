using Unity.Collections;
using Unity.Entities;

public struct SimulationSettings : IComponentData
{
    public byte Paused;
    public float TimeScale;
    public Hash128 CurrentSceneGuid;
}

// Живёт как SystemBase в World — переживает смену SubScene,
// доступна из Mono через World.DefaultGameObjectInjectionWorld.
public partial class CoreCommandBus : SystemBase
{
    public NativeQueue<CoreCommand> Queue;

    protected override void OnCreate()
    {
        Queue = new NativeQueue<CoreCommand>(Allocator.Persistent);
    }

    protected override void OnDestroy()
    {
        Queue.Dispose();
    }

    protected override void OnUpdate() { /* пассивный контейнер */ }
}