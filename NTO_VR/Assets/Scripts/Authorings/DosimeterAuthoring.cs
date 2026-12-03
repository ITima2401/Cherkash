using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;   
using UnityEngine;

public class DosimeterAuthoring : MonoBehaviour
{
    public float MaxDose = 100f;
    public float DosePerEnergy = 1f;

    class Baker : Baker<DosimeterAuthoring>
    {
        public override void Bake(DosimeterAuthoring a)
        {
            var e = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(e, new Dosimeter
            {
                MaxDose = a.MaxDose,
                DosePerEnergy = a.DosePerEnergy
            });
            AddComponent(e, new URPMaterialPropertyBaseColor
            {
                Value = new float4(0.2f, 0.9f, 0.2f, 1f)  
            });
        }
    }
}