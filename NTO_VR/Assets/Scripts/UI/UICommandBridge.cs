using Unity.Entities;

// Единственный мост между Mono-UI и ECS. Без экземпляров,
// без MonoBehaviour-связок. Если этот файл скомпилируется — UI может говорить с ядром.
public static class UICommandBridge
{
    public static void Issue(in CoreCommand cmd)
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return;
        var bus = world.GetOrCreateSystemManaged<CoreCommandBus>();
        bus.Queue.Enqueue(cmd);
    }
}

public static class UIWorldStats
{
    public static int CountActiveParticles()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return 0;
        var q = world.EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<ParticleLifetime>(),
            ComponentType.ReadOnly<ParticleActive>());
        int n = q.CalculateEntityCount();
        q.Dispose();
        return n;
    }

    public static int CountPhysicsObjects()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return 0;
        var q = world.EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<Unity.Physics.PhysicsCollider>());
        int n = q.CalculateEntityCount();
        q.Dispose();
        return n;
    }
}