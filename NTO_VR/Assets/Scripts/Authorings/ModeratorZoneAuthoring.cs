using Unity.Entities;
using UnityEngine;

public class ModeratorZoneAuthoring : MonoBehaviour
{
    public float Drag = 2f;

    class Baker : Baker<ModeratorZoneAuthoring>
    {
        public override void Bake(ModeratorZoneAuthoring a)
            => AddComponent(GetEntity(TransformUsageFlags.Dynamic),
                            new ModeratorZone { Drag = a.Drag });
    }
}
