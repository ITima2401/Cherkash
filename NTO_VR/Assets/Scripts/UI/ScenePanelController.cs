using System.Collections;
using TMPro;
using Unity.Scenes;
using UnityEngine;
using UnityEngine.UI;

public class ScenePanelController : MonoBehaviour
{
    public SubScene[] Scenes;
    public Transform ButtonContainer;
    public Button ButtonTemplate;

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
                label.text = scene.gameObject != null && scene.gameObject.scene.IsValid() ? scene.gameObject.scene.name : $"Scene {i}";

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

        StartCoroutine(AdoptFirstScene());
    }

    private IEnumerator AdoptFirstScene()
    {
        yield return null;

        if (Scenes == null) yield break;

        for (int i = 0; i < Scenes.Length; i++)
        {
            if (Scenes[i] == null) continue;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.LoadScene,
                SceneGuid = Scenes[i].SceneGUID,
            });
            yield break;
        }
    }
}