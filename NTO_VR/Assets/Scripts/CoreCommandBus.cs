using Unity.Collections;
using Unity.Entities;

public struct SimulationSettings : IComponentData
{
    public byte Paused;
    public float TimeScale;
    public Hash128 CurrentSceneGuid;
}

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

    protected override void OnUpdate() {}
}