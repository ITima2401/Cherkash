using Unity.Entities;
using UnityEngine;
public enum SelectableType : byte
{
    Other = 0,
    Barrier = 1,
    Magnet = 2,
    Moderator = 3,
    Dosimeter = 4,
    Mirror = 5,
    Fissionable = 6,
    OpaqueBarrier = 7,
    AttenuatingBarrier = 8,
    Emitter = 9
}
public struct SelectableObject : IComponentData
{
    public SelectableType Type;
}

public class SelectableAuthoring : MonoBehaviour
{
    public SelectableType Type = SelectableType.Other;

    class Baker : Baker<SelectableAuthoring>
    {
        public override void Bake(SelectableAuthoring authoring)
        {
            var e = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(e, new SelectableObject { Type = authoring.Type });
        }
    }
}
