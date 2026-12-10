using DG.Tweening;
using TMPro;
using UnityEngine;


public class CatchAnimation : MonoBehaviour
{
    [Header("Fish")]
    [Tooltip("World-space scale of the fish sprite while it is shown")]
    [SerializeField] private float fishScale = 1f;
    [Tooltip("Where the fish ends up, relative to the player")]
    [SerializeField] private Vector2 headOffset = new Vector2(0f, 1.1f);
    [Tooltip("Extra height of the leap arc")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float jumpDuration = 0.5f;
    [Tooltip("Full spins while leaping")]
    [SerializeField] private int spins = 1;
    [SerializeField] private float holdDuration = 0.8f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float exitDuration = 0.25f;

    [Header("Label")]
    [Tooltip("Font for the name and value. Leave empty to use the game's outlined font (ms-paint-mouse OUTLINED).")]
    [SerializeField] private TMP_FontAsset labelFont;
    [Tooltip("Where the label sits, relative to the fish's final position")]
    [SerializeField] private Vector2 labelOffset = new Vector2(0f, -1.3f);
    [SerializeField] private float labelFontSize = 6f;

    [Header("Sorting")]
    [Tooltip("Sorting order added on top of the player's so the fish draws in front")]
    [SerializeField] private int sortingOffset = 10;

    private SpriteRenderer playerRenderer;

    private void Awake()
    {
        playerRenderer = GetComponent<SpriteRenderer>();

        if (labelFont == null)
            labelFont = Resources.Load<TMP_FontAsset>(DefaultFontPath);
    }

    private const string DefaultFontPath = "Fonts & Materials/ms-paint-mouse.regular SDF OUTLINED";

    public void Play(FishData fish, FishAppearance appearance, Vector3 waterPosition, Color nameColor)
    {
        Sprite sprite = appearance != null && appearance.sprite != null
            ? appearance.sprite
            : fish != null ? fish.sprite : null;

        if (sprite == null)
            return;

        string fishName = appearance != null && !string.IsNullOrEmpty(appearance.fishName)
            ? appearance.fishName
            : fish != null ? fish.fishName : "Fish";

        int value = GetSellPrice(fish);

        GameObject root = new GameObject("CaughtFishFX");
        CatchFollower follower = root.AddComponent<CatchFollower>();
        follower.target = transform;
        follower.offset = waterPosition - transform.position;

        GameObject fishObject = new GameObject("Fish");
        fishObject.transform.SetParent(root.transform, false);
        fishObject.transform.localScale = Vector3.zero;

        SpriteRenderer fishRenderer = fishObject.AddComponent<SpriteRenderer>();
        fishRenderer.sprite = sprite;

        if (playerRenderer != null)
        {
            fishRenderer.sortingLayerID = playerRenderer.sortingLayerID;
            fishRenderer.sortingOrder = playerRenderer.sortingOrder + sortingOffset;
        }

        Vector3 start = follower.offset;
        Vector3 end = headOffset;
        Vector3 fullScale = Vector3.one * fishScale;

        Sequence sequence = DOTween.Sequence().SetLink(root);

        sequence.Append(DOVirtual.Float(0f, 1f, jumpDuration, t =>
        {
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += Mathf.Sin(t * Mathf.PI) * jumpHeight;
            follower.offset = position;
        }).SetEase(Ease.OutQuad));

        sequence.Join(fishObject.transform
            .DOScale(fullScale, jumpDuration * 0.6f)
            .SetEase(Ease.OutBack));

        sequence.Join(fishObject.transform
            .DOLocalRotate(new Vector3(0f, 0f, -360f * spins), jumpDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.OutCubic));

        sequence.AppendCallback(() => SpawnLabel(root.transform, fishName, value, nameColor));

        sequence.Append(fishObject.transform
            .DOPunchScale(fullScale * 0.35f, 0.3f, 6, 0.6f));

        sequence.Append(fishObject.transform
            .DOLocalMoveY(bobHeight, holdDuration * 0.5f)
            .SetEase(Ease.InOutSine)
            .SetLoops(2, LoopType.Yoyo));

        sequence.Append(fishObject.transform
            .DOScale(Vector3.zero, exitDuration)
            .SetEase(Ease.InBack));

        sequence.Join(fishRenderer.DOFade(0f, exitDuration));

        sequence.OnComplete(() => Destroy(root));
    }

    private void SpawnLabel(Transform parent, string fishName, int value, Color nameColor)
    {
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = labelOffset;
        labelObject.transform.localScale = Vector3.zero;

        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();

        if (labelFont != null)
            label.font = labelFont;

        string nameHex = ColorUtility.ToHtmlStringRGB(nameColor);

        label.text = $"<color=#{nameHex}>{fishName}\n${value}</color>";
        label.fontSize = labelFontSize;
        label.alignment = TextAlignmentOptions.Top;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.rectTransform.sizeDelta = new Vector2(6f, 2f);

        if (playerRenderer != null)
        {
            label.sortingLayerID = playerRenderer.sortingLayerID;
            label.sortingOrder = playerRenderer.sortingOrder + sortingOffset + 1;
        }

        // Pop in, stay with the fish, then fade out with it.
        float visibleTime = 0.3f + holdDuration;

        DOTween.Sequence()
            .SetLink(labelObject)
            .Append(labelObject.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack))
            .AppendInterval(visibleTime - 0.2f)
            .Append(DOVirtual.Float(1f, 0f, exitDuration, a => label.alpha = a));
    }

    private static int GetSellPrice(FishData fish)
    {
        if (fish == null)
            return 0;

        int basePrice = Mathf.RoundToInt(fish.sellPrice);

        return EconomyManager.Instance != null
            ? EconomyManager.Instance.GetFishSellPrice(basePrice)
            : basePrice;
    }
}

public class CatchFollower : MonoBehaviour
{
    public Transform target;
    public Vector3 offset;

    private void LateUpdate()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = target.position + offset;
    }
}
