using TMPro;
using Unity.Entities;
using Unity.Scenes;
using UnityEngine;
using UnityEngine.UI;

public class ScenePanelController : MonoBehaviour
{
    public SubScene[] Scenes;           // перетащить 3 сабсцены в инспекторе
    public Transform ButtonContainer;
    public Button ButtonTemplate;       // неактивный префаб кнопки

    void Start()
    {
        if (Scenes == null || ButtonTemplate == null || ButtonContainer == null)
        {
            Debug.LogWarning("ScenePanelController: назначь Scenes/Container/Template в инспекторе.");
            return;
        }

        ButtonTemplate.gameObject.SetActive(false);

        for (int i = 0; i < Scenes.Length; i++)
        {
            var scene = Scenes[i];
            if (scene == null) continue;

            var btn = Instantiate(ButtonTemplate, ButtonContainer);
            btn.gameObject.SetActive(true);

            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = scene.SceneAsset != null ? scene.SceneAsset.name : $"Scene {i}";

            var guid = scene.SceneGUID;
            btn.onClick.AddListener(() =>
            {
                UICommandBridge.Issue(new CoreCommand
                {
                    Type = CoreCommandType.LoadScene,
                    SceneGuid = guid,
                });
            });
        }
    }
}