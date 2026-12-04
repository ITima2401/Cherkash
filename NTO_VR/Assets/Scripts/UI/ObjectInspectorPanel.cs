using TMPro;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;

public class ObjectInspectorPanel : MonoBehaviour
{
    public GameObject RootPanel;
    public TMP_Text TitleText;

    [Header("Scale (для всех объектов)")]
    public Slider ScaleSlider;
    public TMP_Text ScaleLabel;

    [Header("Density / Drag (для барьеров и замедлителей)")]
    public GameObject DensityRow;
    public Slider DensitySlider;
    public TMP_Text DensityLabel;

    [Header("Magnet Strength (для магнитов)")]
    public GameObject MagnetRow;
    public Slider MagnetSlider;
    public TMP_Text MagnetLabel;

    private Entity _target;
    private bool _suppressEvents;

    void Start()
    {
        Hide();

        ScaleSlider.onValueChanged.AddListener(v =>
        {
            ScaleLabel.text = $"{v:F2}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.SetScale,
                Target = _target,
                ValueA = v
            });
        });

        DensitySlider.onValueChanged.AddListener(v =>
        {
            DensityLabel.text = $"{v:F2}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.SetDensity,
                Target = _target,
                ValueA = v
            });
        });

        MagnetSlider.onValueChanged.AddListener(v =>
        {
            MagnetLabel.text = $"{v:F1}";
            if (_suppressEvents || _target == Entity.Null) return;
            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.SetMagneticStrength,
                Target = _target,
                ValueA = v
            });
        });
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

        if (!hasDensity && !hasMod && !hasMagnet)
            TitleText.text = "Scene Object";

        _suppressEvents = false;
    }

    public void Hide()
    {
        _target = Entity.Null;
        if (RootPanel != null) RootPanel.SetActive(false);
    }
}
