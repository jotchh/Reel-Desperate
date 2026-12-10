
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public enum PlayerState
{
    Alive,
    Fishing,
    Dead
}

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerFishing))]
[RequireComponent(typeof(PlayerAnimation))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }

    public PlayerState CurrentState { get; private set; } = PlayerState.Alive;

    [Header("Explosion")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] explosionFrames;
    [SerializeField] private float frameDuration = 0.08f;
    [SerializeField] private float explosionScale = 2.5f;
    [SerializeField] private float scaleDuration = 0.4f;

    [Header("Testing")]
    [SerializeField] private bool enableExplosionTest = true;

    [Header("Explosion Audio")]
    [SerializeField] private AudioSource explosionAudio;
    [SerializeField] private AudioClip explosionSound;

    [Header("Movement Settings")]
    [SerializeField] private RigidbodyConstraints2D aliveConstraints =
        RigidbodyConstraints2D.FreezeRotation;

    private PlayerMovement movement;
    private PlayerFishing fishing;
    private PlayerAnimation playerAnimation;
    private Rigidbody2D rb;

    private PlayerInput input;
    private InputAction testExplosionAction;

    private Sequence explosionSequence;
    private Vector3 originalVisualScale;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        movement = GetComponent<PlayerMovement>();
        fishing = GetComponent<PlayerFishing>();
        playerAnimation = GetComponent<PlayerAnimation>();
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            originalVisualScale = spriteRenderer.transform.localScale;

        // Set up testing input.
        input = new PlayerInput();
        testExplosionAction = input.Player.TestExplosion;
    }

    private void OnEnable()
    {
        if (input == null || !enableExplosionTest)
            return;

        testExplosionAction.performed += OnTestExplosion;
        input.Player.Enable();
    }

    private void OnDisable()
    {
        if (input == null || !enableExplosionTest)
            return;

        testExplosionAction.performed -= OnTestExplosion;
        input.Player.Disable();
    }

    public void SetState(PlayerState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        if (newState == PlayerState.Alive)
        {
            // Restore normal movement.
            if (rb != null)
            {
                rb.constraints = aliveConstraints;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }
        else
        {
            // Stop movement while fishing or dead.
            movement.StopMovement();

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeAll;
            }
        }

        if (newState == PlayerState.Dead)
        {
            Debug.Log("Player exploded!");

            fishing.EndFishingForDay();

            if (explosionAudio != null && explosionSound != null)
            {
                explosionAudio.PlayOneShot(explosionSound);
            }

            PlayExplosion();
        }
    }

    private void PlayExplosion()
    {
        if (spriteRenderer == null ||
            explosionFrames == null ||
            explosionFrames.Length == 0)
        {
            Debug.LogWarning("Explosion sprites are missing!");
            return;
        }

        explosionSequence?.Kill();
        spriteRenderer.transform.DOKill();

        // Reset visual scale.
        spriteRenderer.transform.localScale = originalVisualScale;

        // Play explosion animation.
        explosionSequence = DOTween.Sequence();

        foreach (Sprite frame in explosionFrames)
        {
            Sprite currentFrame = frame;

            explosionSequence.AppendCallback(() =>
            {
                spriteRenderer.sprite = currentFrame;
            });

            explosionSequence.AppendInterval(frameDuration);
        }

        // Grow only the visual child.
        spriteRenderer.transform
            .DOScale(originalVisualScale * explosionScale, scaleDuration)
            .SetEase(Ease.OutBack);

        explosionSequence.OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }

    private void OnTestExplosion(InputAction.CallbackContext context)
    {
        if (CurrentState == PlayerState.Dead)
            return;

        Debug.Log("TEST: Triggering player explosion!");

        SetState(PlayerState.Dead);
    }

    private void OnDestroy()
    {
        explosionSequence?.Kill();

        if (spriteRenderer != null)
            spriteRenderer.transform.DOKill();

        if (input != null)
            input.Dispose();

        if (Instance == this)
            Instance = null;
    }
}
