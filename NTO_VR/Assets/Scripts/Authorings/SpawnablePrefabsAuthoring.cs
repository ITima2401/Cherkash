using Unity.Entities;
using UnityEngine;

public struct SpawnablePrefabs : IComponentData
{
    public Entity Dosimeter;
    public Entity OpaqueBarrier;
    public Entity AttenuatingBarrier;
    public Entity Magnet;
    public Entity Moderator;
    public Entity Mirror;
    public Entity Fissionable;
    public Entity Emitter;
}

public class SpawnablePrefabsAuthoring : MonoBehaviour
{
    public GameObject DosimeterPrefab;
    public GameObject OpaqueBarrierPrefab;
    public GameObject AttenuatingBarrierPrefab;
    public GameObject MagnetPrefab;
    public GameObject ModeratorPrefab;
    public GameObject MirrorPrefab;
    public GameObject FissionablePrefab;
    public GameObject EmitterPrefab;

    class Baker : Baker<SpawnablePrefabsAuthoring>
    {
        public override void Bake(SpawnablePrefabsAuthoring a)
        {
            var e = GetEntity(TransformUsageFlags.None);
            AddComponent(e, new SpawnablePrefabs
            {
                Dosimeter = a.DosimeterPrefab != null ? GetEntity(a.DosimeterPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                OpaqueBarrier = a.OpaqueBarrierPrefab != null ? GetEntity(a.OpaqueBarrierPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                AttenuatingBarrier = a.AttenuatingBarrierPrefab != null ? GetEntity(a.AttenuatingBarrierPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                Magnet = a.MagnetPrefab != null ? GetEntity(a.MagnetPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                Moderator = a.ModeratorPrefab != null ? GetEntity(a.ModeratorPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                Mirror = a.MirrorPrefab != null ? GetEntity(a.MirrorPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                Fissionable = a.FissionablePrefab != null ? GetEntity(a.FissionablePrefab, TransformUsageFlags.Dynamic) : Entity.Null,
                Emitter = a.EmitterPrefab != null ? GetEntity(a.EmitterPrefab, TransformUsageFlags.Dynamic) : Entity.Null,
            });
        }
    }
}