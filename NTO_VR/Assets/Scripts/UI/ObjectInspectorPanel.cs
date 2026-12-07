using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;

public class ObjectInspectorPanel : MonoBehaviour
{
    public GameObject RootPanel;
    public TMP_Text TitleText;

    [Header("Scale")]
    public Slider ScaleSlider;
    public TMP_Text ScaleLabel;

    [Header("Density / Drag")]
    public GameObject DensityRow;
    public Slider DensitySlider;
    public TMP_Text DensityLabel;

    [Header("Magnet Strength")]
    public GameObject MagnetRow;
    public Slider MagnetSlider;
    public TMP_Text MagnetLabel;

    [Header("Dosimeter")]
    public GameObject DosimeterRow;
    public Slider DosimeterMaxDoseSlider;
    public TMP_Text DosimeterMaxDoseLabel;
    public TMP_Text DosimeterCurrentDoseLabel;

    [Header("Actions")]
    public Button DeleteButton; 

    [Header("Fissionable")]
    public GameObject FissionableRow; 
    public Slider FissionThresholdSlider;
    public TMP_Text FissionThresholdLabel;
    public Slider FissionSpawnRateSlider;
    public TMP_Text FissionSpawnRateLabel;
    public Slider FissionSpeedSlider;
    public TMP_Text FissionSpeedLabel;
    public Button FissionApplyButton;
    public TMP_Text FissionCurrentDoseLabel;

    [Header("Emitter")]
    public GameObject EmitterRow;
    public TMP_Dropdown EmitterModeDropdown; 
    public Slider EmitterSpawnRateSlider;
    public TMP_Text EmitterSpawnRateLabel;
    public Slider EmitterSpeedSlider;
    public TMP_Text EmitterSpeedLabel;
    public Slider EmitterSpreadSlider;
    public TMP_Text EmitterSpreadLabel;
    public Button EmitterApplyButton;
    private Entity _target;
    private bool _suppressEvents;

    void Start()
    {
        Hide();

        if (DeleteButton != null)
        {
            DeleteButton.onClick.AddListener(() =>
            {
                if (_target != Entity.Null)
                {
                    UICommandBridge.Issue(new CoreCommand
                    {
                        Type = CoreCommandType.DeleteEntity,
                        Target = _target
                    });
                    Hide(); 
                }
            });
        }

        ScaleSlider.onValueChanged.AddListener(v =>
        {
            ScaleLabel.text = $"{v:F2}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetScale, Target = _target, ValueA = v });
        });

        DensitySlider.onValueChanged.AddListener(v =>
        {
            DensityLabel.text = $"{v:F2}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetDensity, Target = _target, ValueA = v });
        });

        MagnetSlider.onValueChanged.AddListener(v =>
        {
            MagnetLabel.text = $"{v:F1}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetMagneticStrength, Target = _target, ValueA = v });
        });

        DosimeterMaxDoseSlider.onValueChanged.AddListener(v =>
        {
            DosimeterMaxDoseLabel.text = $"{v:F0}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetDosimeterMaxDose, Target = _target, ValueA = v });
        });

        FissionThresholdSlider.onValueChanged.AddListener(v =>
        {
            FissionThresholdLabel.text = $"{v:F0}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetFissionableThresholdDose, Target = _target, ValueA = v });
        });

        FissionSpawnRateSlider.onValueChanged.AddListener(v => FissionSpawnRateLabel.text = $"{v:F0} /s");
        FissionSpeedSlider.onValueChanged.AddListener(v => FissionSpeedLabel.text = $"{v:F1}");

        FissionApplyButton.onClick.AddListener(() =>
        {
            if (_suppressEvents || _target == Entity.Null) return;

            float speed = FissionSpeedSlider.value;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.UpdateFissionableParams,
                Target = _target,
                Vector = new float3(
                    FissionSpawnRateSlider.value,
                    speed * 0.8f,  
                    speed * 1.2f), 
            });
        });
        EmitterSpawnRateSlider.onValueChanged.AddListener(v => EmitterSpawnRateLabel.text = $"{v:F0} /s");
        EmitterSpeedSlider.onValueChanged.AddListener(v => EmitterSpeedLabel.text = $"{v:F1}");
        EmitterSpreadSlider.onValueChanged.AddListener(v => EmitterSpreadLabel.text = $"{v:F0}°");

        EmitterApplyButton.onClick.AddListener(() =>
        {
            if (_suppressEvents || _target == Entity.Null) return;

            float speed = EmitterSpeedSlider.value;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.UpdateEmitter,
                Target = _target,
                IntParam = EmitterModeDropdown.value,
                Vector = new float3(
                    EmitterSpawnRateSlider.value,
                    speed * 0.8f,
                    speed * 1.2f),
                ValueA = EmitterSpreadSlider.value * Mathf.Deg2Rad,
            });
        });

    }

    void Update()
    {
        if (_target == Entity.Null) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return;
        var em = world.EntityManager;
        if (!em.Exists(_target))
        {
            Hide();
            return;
        }

        if (em.HasComponent<Dosimeter>(_target))
        {
            var dos = em.GetComponentData<Dosimeter>(_target);
            if (DosimeterCurrentDoseLabel != null)
                DosimeterCurrentDoseLabel.text = $"Dose: {dos.AccumulatedDose:F1} / {dos.MaxDose:F1}";
        }

        if (em.HasComponent<Fissionable>(_target))
        {
            var fis = em.GetComponentData<Fissionable>(_target);
            if (FissionCurrentDoseLabel != null)
            {
                FissionCurrentDoseLabel.text = $"Dose: \n {fis.AccumulatedDose:F1} / {fis.ThresholdDose:F1}";
            }
        }
    }

    public void BindEntity(Entity entity, EntityManager em)
    {
        _target = entity;
        _suppressEvents = true;
        RootPanel.SetActive(true);

        var tr = em.GetComponentData<LocalTransform>(entity);
        ScaleSlider.value = tr.Scale;
        ScaleLabel.text = $"{tr.Scale:F2}";

        bool hasDensity = em.HasComponent<AttenuatingBarrier>(entity);
        bool hasMod = em.HasComponent<ModeratorZone>(entity);
        DensityRow.SetActive(hasDensity || hasMod);
        if (hasDensity)
        {
            float d = em.GetComponentData<AttenuatingBarrier>(entity).Density;
            DensitySlider.value = d;
            DensityLabel.text = $"{d:F2}";
            TitleText.text = "Attenuating Barrier";
        }
        else if (hasMod)
        {
            float drag = em.GetComponentData<ModeratorZone>(entity).Drag;
            DensitySlider.value = drag;
            DensityLabel.text = $"{drag:F2}";
            TitleText.text = "Moderator Zone";
        }

        bool hasMagnet = em.HasComponent<MagneticField>(entity);
        MagnetRow.SetActive(hasMagnet);
        if (hasMagnet)
        {
            float s = em.GetComponentData<MagneticField>(entity).Strength;
            MagnetSlider.value = s;
            MagnetLabel.text = $"{s:F1}";
            TitleText.text = "Electromagnet";
        }
        bool hasDosimeter = em.HasComponent<Dosimeter>(entity);
        DosimeterRow.SetActive(hasDosimeter);
        if (hasDosimeter)
        {
            var dos = em.GetComponentData<Dosimeter>(entity);
            DosimeterMaxDoseSlider.value = dos.MaxDose;
            DosimeterMaxDoseLabel.text = $"{dos.MaxDose:F0}";
            TitleText.text = "Dosimeter";
        }
        bool hasFissionable = em.HasComponent<Fissionable>(entity);
        FissionableRow.SetActive(hasFissionable);
        if (hasFissionable)
        {
            var fis = em.GetComponentData<Fissionable>(entity);

            FissionThresholdSlider.value = fis.ThresholdDose;
            FissionThresholdLabel.text = $"{fis.ThresholdDose:F0}";

            FissionSpawnRateSlider.value = fis.SecondarySpawnRate;
            FissionSpawnRateLabel.text = $"{fis.SecondarySpawnRate:F0} /s";

            float avgSpeed = (fis.MinSecondarySpeed + fis.MaxSecondarySpeed) * 0.5f;
            FissionSpeedSlider.value = avgSpeed;
            FissionSpeedLabel.text = $"{avgSpeed:F1}";

            TitleText.text = fis.Activated != 0 ? "Fissionable (ACTIVATED)" : "Fissionable";
        }

        bool hasEmitter = em.HasComponent<ParticleEmitterData>(entity);
        EmitterRow.SetActive(hasEmitter);
        if (hasEmitter)
        {
            var emitter = em.GetComponentData<ParticleEmitterData>(entity);

            EmitterModeDropdown.value = (int)emitter.Mode;

            EmitterSpawnRateSlider.value = emitter.SpawnRate;
            EmitterSpawnRateLabel.text = $"{emitter.SpawnRate:F0} /s";

            float avgSpeed = (emitter.MinSpeed + emitter.MaxSpeed) * 0.5f;
            EmitterSpeedSlider.value = avgSpeed;
            EmitterSpeedLabel.text = $"{avgSpeed:F1}";

            EmitterSpreadSlider.value = emitter.SpreadAngle * Mathf.Rad2Deg;
            EmitterSpreadLabel.text = $"{EmitterSpreadSlider.value:F0}°";

            TitleText.text = "Particle Emitter";
        }

        bool hasOpaque = em.HasComponent<OpaqueBarrier>(entity);
        if (hasOpaque)
        {
            TitleText.text = "Opaque Barrier";
        }
        if (!hasDensity && !hasMod && !hasMagnet && !hasDosimeter && !hasFissionable && !hasOpaque && !hasEmitter)
            TitleText.text = "Scene Object";
        if (!hasDensity && !hasMod && !hasMagnet && !hasDosimeter && !hasFissionable)
            TitleText.text = "Scene Object";

        _suppressEvents = false;
    }

    public void Hide()
    {
        _target = Entity.Null;
        if (RootPanel != null) RootPanel.SetActive(false);
    }
}