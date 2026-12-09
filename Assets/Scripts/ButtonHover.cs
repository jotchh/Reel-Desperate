
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

[RequireComponent(typeof(Button))]
public class ButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("Hover Animation")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float animationDuration = 0.15f;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioSource audioSource;

    private Button button;
    private Vector3 originalScale;
    private bool isHighlighted;

    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        button.onClick.AddListener(PlayClickSound);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Highlight();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RemoveHighlight();
    }

    public void OnSelect(BaseEventData eventData)
    {
        Highlight();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        RemoveHighlight();
    }

    private void Highlight()
    {
        if (!button.interactable || isHighlighted) return;

        isHighlighted = true;

        transform.DOKill();
        transform.DOScale(originalScale * hoverScale, animationDuration)
            .SetEase(Ease.OutBack);

        PlaySound(hoverSound);
    }

    private void RemoveHighlight()
    {
        if (!isHighlighted) return;

        isHighlighted = false;

        transform.DOKill();
        transform.DOScale(originalScale, animationDuration)
            .SetEase(Ease.OutQuad);
    }

    private void PlayClickSound()
    {
        PlaySound(clickSound);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null) return;

        audioSource.PlayOneShot(clip);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(PlayClickSound);

        transform.DOKill();
    }
}
