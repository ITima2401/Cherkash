using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

public class SpawnPanelController : MonoBehaviour
{
    [Header("Точка спавна (куда появляются объекты)")]
    public Transform SpawnPoint;

    [Header("Кнопки спавна")]
    public Button SpawnDosimeterButton;
    public Button SpawnBarrierButton;
    public Button SpawnOpaqueBarrierButton;      // Новый
    public Button SpawnAttenuatingBarrierButton; // Новый
    public Button SpawnMagnetButton;
    public Button SpawnModeratorButton;
    public Button SpawnMirrorButton;
    public Button SpawnFissionableButton;

    void Start()
    {
        if (SpawnPoint == null)
        {
            var go = new GameObject("SpawnPoint");
            go.transform.position = new Vector3(0, 2, 0); // По умолчанию спавним над центром
            SpawnPoint = go.transform;
        }

        SetupButton(SpawnDosimeterButton, SelectableType.Dosimeter);
        SetupButton(SpawnBarrierButton, SelectableType.Barrier);
        SetupButton(SpawnOpaqueBarrierButton, SelectableType.OpaqueBarrier);           // Новый
        SetupButton(SpawnAttenuatingBarrierButton, SelectableType.AttenuatingBarrier); // Новый
        SetupButton(SpawnMagnetButton, SelectableType.Magnet);
        SetupButton(SpawnModeratorButton, SelectableType.Moderator);
        SetupButton(SpawnMirrorButton, SelectableType.Mirror);
        SetupButton(SpawnFissionableButton, SelectableType.Fissionable);
    }

    private void SetupButton(Button btn, SelectableType type)
    {
        if (btn == null) return;
        btn.onClick.AddListener(() =>
        {
            // Добавляем случайное смещение, чтобы объекты не спавнились друг в друге
            Vector3 randomOffset = new Vector3(
                Random.Range(-0.5f, 0.5f),
                0,
                Random.Range(-0.5f, 0.5f));

            Vector3 pos = (SpawnPoint != null ? SpawnPoint.position : Vector3.zero) + randomOffset;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.SpawnEntity,
                IntParam = (int)type, // Передаем тип объекта
                Vector = pos          // Передаем позицию
            });
        });
    }
}