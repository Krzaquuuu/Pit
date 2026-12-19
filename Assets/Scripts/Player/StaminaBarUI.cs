using UnityEngine;
using UnityEngine.UI;

namespace Pit.Player
{
    /// <summary>
    /// Prosty testowy pasek staminy (UI).
    /// Płynnie interpoluje fillAmount, zmienia kolor przy niskiej staminie
    /// i ukrywa się przez CanvasGroup.alpha, gdy stamina jest pełna przez określony czas.
    /// </summary>
    public class StaminaBarUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SimplePlayerController playerController;
        [SerializeField] private Image fillImage;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Animation")]
        [SerializeField] private float fillLerpSpeed = 10f;
        [SerializeField] private float colorLerpSpeed = 8f;

        [Header("Colors")]
        [SerializeField, Range(0f, 1f)] private float lowStaminaThreshold = 0.25f;
        [SerializeField] private Color fullColor = new Color(0.25f, 0.85f, 0.35f, 1f);
        [SerializeField] private Color midColor = new Color(0.95f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color lowColor = new Color(0.9f, 0.22f, 0.2f, 1f);

        [Header("Auto Hide")]
        [SerializeField] private float hideDelayWhenFull = 1.5f;
        [SerializeField] private float fadeSpeed = 4f;

        [Header("Low Stamina Vignette / Overlay")]
        [SerializeField] private Image vignetteOverlay;
        [SerializeField, Range(0f, 1f)] private float vignetteStartThreshold = 0.3f;
        [SerializeField, Range(0f, 1f)] private float vignetteMaxAlpha = 0.55f;
        [SerializeField] private Color vignetteColor = Color.black;
        [SerializeField] private float vignetteLerpSpeed = 6f;

        private float _fullTimer;
        private float _displayedFill = 1f;
        private float _currentVignetteAlpha;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<SimplePlayerController>();
            }

            if (fillImage == null)
            {
                fillImage = GetComponent<Image>();
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (playerController == null)
            {
                Debug.LogWarning(
                    $"{nameof(StaminaBarUI)} na obiekcie '{name}' nie znalazł {nameof(SimplePlayerController)} w scenie.",
                    this);
            }

            if (fillImage != null)
            {
                if (fillImage.type != Image.Type.Filled)
                {
                    Debug.LogWarning(
                        $"{nameof(StaminaBarUI)}: Image na '{fillImage.name}' nie ma ustawionego Type = Filled — fillAmount nie będzie widoczny.",
                        this);
                }

                _displayedFill = fillImage.fillAmount;
            }

            if (vignetteOverlay != null)
            {
                vignetteOverlay.raycastTarget = false;
                Color c = vignetteColor;
                c.a = 0f;
                vignetteOverlay.color = c;
            }
        }

        private void Update()
        {
            if (playerController == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float max = playerController.MaxStamina;
            float targetNormalized = max > 0f ? Mathf.Clamp01(playerController.CurrentStamina / max) : 0f;

            UpdateFillAndColor(targetNormalized, dt);
            UpdateVisibility(targetNormalized, dt);
            UpdateVignette(targetNormalized, dt);
        }

        private void UpdateFillAndColor(float targetNormalized, float dt)
        {
            if (fillImage == null)
            {
                return;
            }

            _displayedFill = Mathf.Lerp(_displayedFill, targetNormalized, dt * fillLerpSpeed);
            fillImage.fillAmount = _displayedFill;

            Color targetColor = EvaluateStaminaColor(targetNormalized);
            fillImage.color = Color.Lerp(fillImage.color, targetColor, dt * colorLerpSpeed);
        }

        private Color EvaluateStaminaColor(float normalized)
        {
            if (normalized <= lowStaminaThreshold)
            {
                return lowColor;
            }

            float midThreshold = Mathf.Min(1f, lowStaminaThreshold * 2f);
            if (normalized <= midThreshold)
            {
                float t = Mathf.InverseLerp(lowStaminaThreshold, midThreshold, normalized);
                return Color.Lerp(lowColor, midColor, t);
            }

            float highT = Mathf.InverseLerp(midThreshold, 1f, normalized);
            return Color.Lerp(midColor, fullColor, highT);
        }

        private void UpdateVisibility(float targetNormalized, float dt)
        {
            if (canvasGroup == null)
            {
                return;
            }

            if (targetNormalized >= 0.999f)
            {
                _fullTimer += dt;
            }
            else
            {
                _fullTimer = 0f;
            }

            float targetAlpha = _fullTimer >= hideDelayWhenFull ? 0f : 1f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, dt * fadeSpeed);
        }

        private void UpdateVignette(float targetNormalized, float dt)
        {
            if (vignetteOverlay == null)
            {
                return;
            }

            float targetAlpha = 0f;
            if (targetNormalized < vignetteStartThreshold && vignetteStartThreshold > 0.001f)
            {
                float intensity = 1f - Mathf.Clamp01(targetNormalized / vignetteStartThreshold);
                targetAlpha = intensity * vignetteMaxAlpha;
            }

            _currentVignetteAlpha = Mathf.Lerp(_currentVignetteAlpha, targetAlpha, dt * vignetteLerpSpeed);

            Color color = vignetteColor;
            color.a = _currentVignetteAlpha;
            vignetteOverlay.color = color;
        }
    }
}
