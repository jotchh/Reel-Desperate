
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TitleAnimation : MonoBehaviour
{
    [Header("Animation Frames")]
    [SerializeField] private Sprite[] titleFrames;

    [Header("Animation Settings")]
    [SerializeField] private float frameDuration = 0.4f;

    private Image titleImage;

    private void Awake()
    {
        titleImage = GetComponent<Image>();
    }

    private void Start()
    {
        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        int currentFrame = 0;

        while (true)
        {
            titleImage.sprite = titleFrames[currentFrame];

            currentFrame = (currentFrame + 1) % titleFrames.Length;

            yield return new WaitForSeconds(frameDuration);
        }
    }
}
