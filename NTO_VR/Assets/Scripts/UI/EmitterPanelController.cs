using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EmitterPanelController : MonoBehaviour
{
    public TMP_Dropdown ModeDropdown;      // Options: Omni / Cone / Beam (порядок важен!)
    public Slider SpawnRateSlider;         // 0..200
    public TMP_Text SpawnRateLabel;
    public Slider SpeedSlider;             // 1..30
    public TMP_Text SpeedLabel;
    public Slider SpreadSlider;            // 0..180 (градусы, для Cone)
    public TMP_Text SpreadLabel;
    public Button ApplyButton;

    void OnEnable()
    {
        SpawnRateSlider.onValueChanged.AddListener(v => SpawnRateLabel.text = $"{v:F0} /s");
        SpeedSlider.onValueChanged.AddListener(v => SpeedLabel.text = $"{v:F1}");
        SpreadSlider.onValueChanged.AddListener(v => SpreadLabel.text = $"{v:F0}°");
        ApplyButton.onClick.AddListener(Apply);
    }

    void OnDisable()
    {
        SpawnRateSlider.onValueChanged.RemoveAllListeners();
        SpeedSlider.onValueChanged.RemoveAllListeners();
        SpreadSlider.onValueChanged.RemoveAllListeners();
        ApplyButton.onClick.RemoveAllListeners();
    }

    private void Apply()
    {
        float speed = SpeedSlider.value;
        UICommandBridge.Issue(new CoreCommand
        {
            Type = CoreCommandType.UpdateEmitter,
            IntParam = ModeDropdown.value,               // 0=Omni,1=Cone,2=Beam
            Vector = new Unity.Mathematics.float3(
                SpawnRateSlider.value,
                speed * 0.8f,
                speed * 1.2f),
            ValueA = SpreadSlider.value * Mathf.Deg2Rad,
        });
    }
}