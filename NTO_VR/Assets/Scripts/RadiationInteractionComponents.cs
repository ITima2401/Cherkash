using Unity.Entities;
using Unity.Mathematics;

public struct OpaqueBarrier : IComponentData { }

public struct AttenuatingBarrier : IComponentData
{
    public float MassAttenuation; 
    public float Density;         
    public float Thickness;       
}


public struct ModeratorZone : IComponentData
{
    public float Drag; 
}

public struct MagneticField : IComponentData
{
    public float Strength; 
}

public struct Dosimeter : IComponentData
{
    public float AccumulatedDose;
    public float MaxDose;
    public float DosePerEnergy;
}

public struct Fissionable : IComponentData
{
    public float AccumulatedDose;
    public float ThresholdDose;
    public byte Activated;
    public Entity ParticlePrefab;

    public float SecondarySpawnRate;   
    public float EmissionTimer;
    public int TotalEmitted;
    public uint RandomSeed;

    public float MinSecondarySpeed;
    public float MaxSecondarySpeed;
    public float MinSecondaryLifetime;
    public float MaxSecondaryLifetime;
    public float SecondaryScale;
    public int MaxSpawnsPerFrame;      
    public float SecondarySpawnRadius;
}
public struct ParticleActive : IComponentData { }

public struct InModeratorZone : IComponentData { public float Drag; }
public struct InMagneticField : IComponentData
{
    public Entity MagnetEntity;
    public float Strength;
}


public struct ParticlePoolBuffer : IBufferElementData
{
    public Entity Entity;
}
public struct ActiveZone : IBufferElementData
{
    public Entity ZoneEntity;
}
