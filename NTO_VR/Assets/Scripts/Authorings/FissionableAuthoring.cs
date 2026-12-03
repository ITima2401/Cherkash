using Unity.Entities;
using UnityEngine;

public class FissionableAuthoring : MonoBehaviour
{
    public GameObject ParticlePrefab;
    public float ThresholdDose = 100f;
    public float SecondarySpawnRate = 20f;

    [Header("Secondary particles")]
    public float MinSecondarySpeed = 5f;
    public float MaxSecondarySpeed = 10f;
    public float MinSecondaryLifetime = 1f;
    public float MaxSecondaryLifetime = 3f;
    public float SecondaryScale = 0.2f;
    public int MaxSpawnsPerFrame = 16;
    [Header("Secondary spawn")]
    [Tooltip("Радиус сферы, на которой появляются вторичные частицы. " +
         "Должен быть больше габарита коллайдера fissionable, " +
         "чтобы частицы не спавнились внутри него.")]
    public float SecondarySpawnRadius = 0.6f;

    class Baker : Baker<FissionableAuthoring>
    {
        public override void Bake(FissionableAuthoring a)
        {
            AddComponent(GetEntity(TransformUsageFlags.Dynamic), new Fissionable
            {
                ThresholdDose = a.ThresholdDose,
                SecondarySpawnRate = a.SecondarySpawnRate,
                Activated = 0,
                ParticlePrefab = a.ParticlePrefab != null
                    ? GetEntity(a.ParticlePrefab, TransformUsageFlags.Dynamic)
                    : Entity.Null,

                EmissionTimer = 0f,
                TotalEmitted = 0,
                RandomSeed = (uint)UnityEngine.Random.Range(1, int.MaxValue),
                MinSecondarySpeed = a.MinSecondarySpeed,
                MaxSecondarySpeed = a.MaxSecondarySpeed,
                MinSecondaryLifetime = a.MinSecondaryLifetime,
                MaxSecondaryLifetime = a.MaxSecondaryLifetime,
                SecondaryScale = a.SecondaryScale,
                MaxSpawnsPerFrame = a.MaxSpawnsPerFrame,
                SecondarySpawnRadius = a.SecondarySpawnRadius,
            });
        }
    }
}