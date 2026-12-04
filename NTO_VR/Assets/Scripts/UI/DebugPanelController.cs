using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

public class DebugPanelController : MonoBehaviour
{
    [Header("Text")]
    public TMP_Text FpsText;
    public TMP_Text CpuText;
    public TMP_Text GpuText;
    public TMP_Text ParticlesText;
    public TMP_Text ObjectsText;

    [Header("Controls")]
    public Button PauseButton;
    public TMP_Text PauseLabel;
    public Slider SpeedSlider;
    public TMP_Text SpeedLabel;
    public Button RestartButton;

    private ProfilerRecorder _mainThread;
    private ProfilerRecorder _gpu;
    private float _smoothedFps = 60f;
    private float _nextStatsAt;
    private bool _paused;

    void OnEnable()
    {
        _mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
        _gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 15);

        PauseButton.onClick.AddListener(() =>
        {
            _paused = !_paused;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.TogglePause });
            PauseLabel.text = _paused ? "Resume" : "Pause";
        });

        SpeedSlider.value = 1f;
        SpeedLabel.text = "1.00x";
        SpeedSlider.onValueChanged.AddListener(v =>
        {
            SpeedLabel.text = $"{v:F2}x";
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetTimeScale, ValueA = v });
        });

        RestartButton.onClick.AddListener(() =>
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.Restart }));
    }

    void OnDisable()
    {
        _mainThread.Dispose();
        _gpu.Dispose();
    }

    void Update()
    {
        // FPS считаем всегда, даже в паузе — unscaledDeltaTime.
        _smoothedFps = Mathf.Lerp(_smoothedFps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.1f);
        FpsText.text = $"FPS: {_smoothedFps:F0}";

        if (Time.unscaledTime < _nextStatsAt) return;
        _nextStatsAt = Time.unscaledTime + 0.25f;

        // В редакторе ProfilerRecorder даёт реальные числа.
        // В билде без ENABLE_PROFILER может возвращать 0 — не баг.
        if (_mainThread.Valid) CpuText.text = $"CPU: {_mainThread.LastValue / 1_000_000f:F2} ms";
        if (_gpu.Valid) GpuText.text = $"GPU: {_gpu.LastValue / 1_000_000f:F2} ms";

        ParticlesText.text = $"Particles: {UIWorldStats.CountActiveParticles()}";
        ObjectsText.text = $"Objects: {UIWorldStats.CountPhysicsObjects()}";
    }
}