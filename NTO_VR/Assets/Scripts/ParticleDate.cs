using Unity.Entities;
using Unity.Mathematics;

public enum EmitterMode : byte
{
    Omni = 0,   
    Cone = 1,   
    Beam = 2    
}

public struct ParticleEmitterData : IComponentData
{
    public Entity ParticlePrefab;
    public EmitterMode Mode;

    public float SpawnRate;       
    public float Timer;          

    public float MinSpeed;
    public float MaxSpeed;
    public float Scale;

    public float SpreadAngle;     
    public float BeamHalfAngle;   

    public float MinParticleLifetime;
    public float MaxParticleLifetime;
    public uint RandomSeed;

    public int MaxSpawnsPerFrame;

    
    public int TotalSpawned;
}

public struct ParticleLifetime : IComponentData
{
    public float RemainingTime;
    public float TotalTime;
}

public struct ChargedParticle : IComponentData
{
    public float Charge;
    public float Energy;
    public float CurrentEnergy;
}