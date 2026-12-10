using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections;

public class CutsceneManager : MonoBehaviour
{
    [Header("Cutscene")]
    [SerializeField] private PlayableDirector director;

    [Header("Scene Transition")]
    [SerializeField] private string destinationScene = "MainMenu";

    [Header("Music Fade")]
    [SerializeField] private AudioSource cutsceneMusic;
    [SerializeField] private float fadeDuration = 3f;

    private bool cutsceneEnded;

    private void OnEnable()
    {
        if (director != null)
            director.stopped += OnTimelineStopped;
    }

    private void Start()
    {
        if (director == null)
        {
            Debug.LogError("CutsceneManager: No PlayableDirector assigned!");
            return;
        }

        director.Play();
    }

    private void Update()
    {
        if (cutsceneEnded)
            return;

        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.spaceKey.wasPressedThisFrame ||
             Keyboard.current.enterKey.wasPressedThisFrame))
        {
            SkipCutscene();
        }
    }

    // Called when the Timeline naturally finishes
    private void OnTimelineStopped(PlayableDirector playableDirector)
    {
        EndCutscene();
    }

    public void SkipCutscene()
    {
        if (cutsceneEnded)
            return;

        cutsceneEnded = true;

        if (director != null)
            director.Stop();

        StartCoroutine(FadeOutAndLoad());
    }

    private void EndCutscene()
    {
        if (cutsceneEnded)
            return;

        cutsceneEnded = true;

        StartCoroutine(FadeOutAndLoad());
    }

    private IEnumerator FadeOutAndLoad()
    {
        if (cutsceneMusic != null && cutsceneMusic.isPlaying)
        {
            float startingVolume = cutsceneMusic.volume;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;

                float progress = elapsed / fadeDuration;

                cutsceneMusic.volume = Mathf.Lerp(
                    startingVolume,
                    0f,
                    progress
                );

                yield return null;
            }

            cutsceneMusic.volume = 0f;
            cutsceneMusic.Stop();
        }

        SceneManager.LoadScene(destinationScene);
    }

    private void OnDisable()
    {
        if (director != null)
            director.stopped -= OnTimelineStopped;
    }
}
