using Unity.Entities;
using UnityEngine;

public class MagneticFieldAuthoring : MonoBehaviour
{
    [Tooltip("—ила прит€жени€ к центру (отрицательна€ Ч отталкивание)")]
    public float Strength = 50f;

    class Baker : Baker<MagneticFieldAuthoring>
    {
        public override void Bake(MagneticFieldAuthoring a)
            => AddComponent(GetEntity(TransformUsageFlags.Dynamic),
                            new MagneticField { Strength = a.Strength });
    }
}
