using Unity.Entities;
using Unity.Mathematics;

public enum CoreCommandType : byte
{
    TogglePause,
    SetPaused,
    SetTimeScale,
    Restart,
    LoadScene,
    UpdateEmitter,
    RotateObject,
    MoveObject,
    SetMagneticStrength,
    SetDensity,
    SetScale,
    SetDosimeterMaxDose,
    SetFissionableThresholdDose,
    UpdateFissionableParams,
    SpawnEntity,
    DeleteEntity,
}

public struct CoreCommand
{
    public CoreCommandType Type;
    public Entity Target;
    public float3 Vector;
    public float ValueA;
    public float ValueB;
    public float ValueC;
    public float ValueD;   // добавлено для SecondarySpawnRadius и т.п.
    public int IntParam;
    public Hash128 SceneGuid;
}