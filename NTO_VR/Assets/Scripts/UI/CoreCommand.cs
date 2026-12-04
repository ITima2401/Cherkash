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
    // Ниже — день 2 часть 2 (selection/drag). Пока не обрабатываются.
    MoveObject,
    SetMagneticStrength,
    SetDensity,
    SetScale,
}

public struct CoreCommand
{
    public CoreCommandType Type;
    public Entity Target;       // null = "найти автоматически"
    public float3 Vector;       // зависит от Type
    public float ValueA;
    public float ValueB;
    public float ValueC;
    public int IntParam;        // режим эмиттера, индекс и т.п.
    public Hash128 SceneGuid;   // только для LoadScene
}