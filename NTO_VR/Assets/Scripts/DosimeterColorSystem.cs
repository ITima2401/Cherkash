using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct DosimeterColorSystem : ISystem
{
    private static readonly float3 Safe = new float3(0.2f, 0.9f, 0.2f);
    private static readonly float3 Warn = new float3(1.0f, 0.8f, 0.1f);
    private static readonly float3 Hot = new float3(1.0f, 0.15f, 0.1f);

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (dos, color) in
                 SystemAPI.Query<RefRO<Dosimeter>, RefRW<URPMaterialPropertyBaseColor>>())
        {
            float t = dos.ValueRO.MaxDose > 0f
                ? math.saturate(dos.ValueRO.AccumulatedDose / dos.ValueRO.MaxDose)
                : 0f;

            float3 rgb = math.lerp(
                math.lerp(Safe, Warn, math.saturate(t * 2f)),
                Hot,
                math.saturate((t - 0.5f) * 2f));

            color.ValueRW.Value = new float4(rgb, 1f);
        }
    }
}