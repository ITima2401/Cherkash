using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

public class SpawnPanelController : MonoBehaviour
{
    public Transform SpawnPoint;

    public Button SpawnDosimeterButton;
    public Button SpawnOpaqueBarrierButton;      
    public Button SpawnAttenuatingBarrierButton;
    public Button SpawnMagnetButton;
    public Button SpawnModeratorButton;
    public Button SpawnMirrorButton;
    public Button SpawnFissionableButton;
    public Button SpawnEmitterButton;

    void Start()
    {
        if (SpawnPoint == null)
        {
            var go = new GameObject("SpawnPoint");
            go.transform.position = new Vector3(0, 2, 0); 
            SpawnPoint = go.transform;
        }

        SetupButton(SpawnDosimeterButton, SelectableType.Dosimeter);
        SetupButton(SpawnOpaqueBarrierButton, SelectableType.OpaqueBarrier);          
        SetupButton(SpawnAttenuatingBarrierButton, SelectableType.AttenuatingBarrier);
        SetupButton(SpawnMagnetButton, SelectableType.Magnet);
        SetupButton(SpawnModeratorButton, SelectableType.Moderator);
        SetupButton(SpawnMirrorButton, SelectableType.Mirror);
        SetupButton(SpawnFissionableButton, SelectableType.Fissionable);
        SetupButton(SpawnEmitterButton, SelectableType.Emitter);
    }

    private void SetupButton(Button btn, SelectableType type)
    {
        if (btn == null) return;
        btn.onClick.AddListener(() =>
        {
            Vector3 randomOffset = new Vector3(
                Random.Range(-0.5f, 0.5f),
                0,
                Random.Range(-0.5f, 0.5f));

            Vector3 pos = (SpawnPoint != null ? SpawnPoint.position : Vector3.zero) + randomOffset;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.SpawnEntity,
                IntParam = (int)type, 
                Vector = pos         
            });
        });
    }
}