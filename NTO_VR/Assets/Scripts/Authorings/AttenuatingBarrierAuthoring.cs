using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class AttenuatingBarrierAuthoring : MonoBehaviour
{
    public float MassAttenuation = 0.07f;

    public float Density = 2.3f;

    [Header("Толщина преграды")]
    public bool AutoCalculateThickness = true;
    public float UnitsToCentimeters = 100f;
    public float ManualThickness = 15f;

    class Baker : Baker<AttenuatingBarrierAuthoring>
    {
        public override void Bake(AttenuatingBarrierAuthoring a)
        {
            float finalThickness = a.ManualThickness;

            if (a.AutoCalculateThickness)
            {
                Vector3 worldScale = a.transform.lossyScale;
                Vector3 size = Vector3.one;

                var box = GetComponent<BoxCollider>();
                if (box != null)
                {
                    size = box.size;
                }
                float sizeX = math.abs(worldScale.x * size.x);
                float sizeY = math.abs(worldScale.y * size.y);
                float sizeZ = math.abs(worldScale.z * size.z);

                float minDimension = math.min(sizeX, math.min(sizeY, sizeZ));
                finalThickness = minDimension * a.UnitsToCentimeters;
            }

            AddComponent(GetEntity(TransformUsageFlags.Dynamic), new AttenuatingBarrier
            {
                MassAttenuation = a.MassAttenuation,
                Density = a.Density,
                Thickness = finalThickness
            });
        }
    }
}
