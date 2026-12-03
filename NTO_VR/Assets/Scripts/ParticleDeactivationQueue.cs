using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

public partial class ParticleDeactivationQueue : SystemBase
{
    public NativeQueue<Entity> Queue;
    public NativeQueue<Entity>.ParallelWriter Writer;
    public JobHandle WriteDependencies;

    protected override void OnCreate()
    {
        Queue = new NativeQueue<Entity>(Allocator.Persistent);
        Writer = Queue.AsParallelWriter();
    }

    protected override void OnDestroy()
    {
        WriteDependencies.Complete();
        Queue.Dispose();
    }

    protected override void OnUpdate() { /* пусто — работаем как контейнер */ }
}
