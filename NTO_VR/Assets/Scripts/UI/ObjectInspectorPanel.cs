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

    [Header("Fissionable")]
    public GameObject FissionableRow; 

    [Header("Actions")]
    public Button DeleteButton; // Добавь кнопку "Delete" в UI

    // Настройка порога
    public Slider FissionThresholdSlider;
    public TMP_Text FissionThresholdLabel;

    // Настройка вторичного эмиттера (как в EmitterPanelController)
    public Slider FissionSpawnRateSlider;
    public TMP_Text FissionSpawnRateLabel;
    public Slider FissionSpeedSlider;
    public TMP_Text FissionSpeedLabel;
    public Button FissionApplyButton;

    // Вывод текущей дозы
    public TMP_Text FissionCurrentDoseLabel;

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
                    Hide(); // Скрываем панель после удаления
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

        // ----- Dosimeter -----
        DosimeterMaxDoseSlider.onValueChanged.AddListener(v =>
        {
            DosimeterMaxDoseLabel.text = $"{v:F0}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetDosimeterMaxDose, Target = _target, ValueA = v });
        });

        // ----- Fissionable (Порог) -----
        FissionThresholdSlider.onValueChanged.AddListener(v =>
        {
            FissionThresholdLabel.text = $"{v:F0}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand { Type = CoreCommandType.SetFissionableThresholdDose, Target = _target, ValueA = v });
        });

        // ----- Fissionable (Эмиттер) - только обновление лейблов -----
        FissionSpawnRateSlider.onValueChanged.AddListener(v => FissionSpawnRateLabel.text = $"{v:F0} /s");
        FissionSpeedSlider.onValueChanged.AddListener(v => FissionSpeedLabel.text = $"{v:F1}");

        // ----- Fissionable (Эмиттер) - Apply -----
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
                    speed * 0.8f,  // MinSecondarySpeed
                    speed * 1.2f), // MaxSecondarySpeed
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
                string state = fis.Activated != 0 ? " [ACTIVATED]" : "";
                FissionCurrentDoseLabel.text = $"Dose: {fis.AccumulatedDose:F1} / {fis.ThresholdDose:F1}{state}";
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

        // Density / Moderator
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

        // Magnet
        bool hasMagnet = em.HasComponent<MagneticField>(entity);
        MagnetRow.SetActive(hasMagnet);
        if (hasMagnet)
        {
            float s = em.GetComponentData<MagneticField>(entity).Strength;
            MagnetSlider.value = s;
            MagnetLabel.text = $"{s:F1}";
            TitleText.text = "Electromagnet";
        }

        // Dosimeter
        bool hasDosimeter = em.HasComponent<Dosimeter>(entity);
        DosimeterRow.SetActive(hasDosimeter);
        if (hasDosimeter)
        {
            var dos = em.GetComponentData<Dosimeter>(entity);
            DosimeterMaxDoseSlider.value = dos.MaxDose;
            DosimeterMaxDoseLabel.text = $"{dos.MaxDose:F0}";
            TitleText.text = "Dosimeter";
        }

        // Fissionable
        bool hasFissionable = em.HasComponent<Fissionable>(entity);
        FissionableRow.SetActive(hasFissionable);
        if (hasFissionable)
        {
            var fis = em.GetComponentData<Fissionable>(entity);

            // Порог
            FissionThresholdSlider.value = fis.ThresholdDose;
            FissionThresholdLabel.text = $"{fis.ThresholdDose:F0}";

            // Эмиттер
            FissionSpawnRateSlider.value = fis.SecondarySpawnRate;
            FissionSpawnRateLabel.text = $"{fis.SecondarySpawnRate:F0} /s";

            // Восстанавливаем среднюю скорость для слайдера
            float avgSpeed = (fis.MinSecondarySpeed + fis.MaxSecondarySpeed) * 0.5f;
            FissionSpeedSlider.value = avgSpeed;
            FissionSpeedLabel.text = $"{avgSpeed:F1}";

            TitleText.text = fis.Activated != 0 ? "Fissionable (ACTIVATED)" : "Fissionable";
        }

        bool hasOpaque = em.HasComponent<OpaqueBarrier>(entity);
        if (hasOpaque)
        {
            TitleText.text = "Opaque Barrier";
        }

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