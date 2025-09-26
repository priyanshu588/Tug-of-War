using UnityEngine;
using TMPro;
using DG.Tweening;
using Plavox.Scripts.Logging;

namespace Plavox.Games.TugOfWar
{
    public class RoundWinnerUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI roundWinnerText;
        [SerializeField] private CanvasGroup roundWinnerCanvasGroup;
        [SerializeField] private RectTransform roundWinnerRectTransform;

        [Header("Animation Settings")]
        [SerializeField] private float animationDuration = 0.5f;
        [SerializeField] private float displayDuration = 2f;
        [SerializeField] private float scaleAmount = 1.2f;

        [Header("Text Templates")]
        [SerializeField] private string localPlayerWinText = "YOU WON ROUND {0}!";
        [SerializeField] private string enemyPlayerWinText = "ENEMY WON ROUND {0}!";
        [SerializeField] private string roundTieText = "ROUND {0} TIED!";

        [Header("Logging")]
        [SerializeField] private MyLogger<RoundWinnerUI> logger;

        private GameController gameController;

        private void Awake()
        {
            logger.TryInit();
            D("RoundWinnerUI initialized");
            
            // Ensure the UI is hidden initially
            if (roundWinnerCanvasGroup != null)
            {
                roundWinnerCanvasGroup.alpha = 0f;
                roundWinnerCanvasGroup.interactable = false;
                roundWinnerCanvasGroup.blocksRaycasts = false;
            }
        }

        private void Start()
        {
            FindAndSubscribeToGameController();
        }

        private void FindAndSubscribeToGameController()
        {
            gameController = FindObjectOfType<GameController>();
            if (gameController != null)
            {
                gameController.OnRoundWinner += OnRoundWinner;
                D("Subscribed to GameController round winner events");
            }
            else
            {
                D("GameController not found, retrying in 0.5 seconds...");
                Invoke(nameof(FindAndSubscribeToGameController), 0.5f);
            }
        }

        private void OnRoundWinner(bool localPlayerWon)
        {
            if (gameController == null) return;

            int currentRound = gameController.GetCurrentRound();
            ShowRoundWinnerAnimation(localPlayerWon, currentRound);
        }

        private void ShowRoundWinnerAnimation(bool localPlayerWon, int roundNumber)
        {
            if (roundWinnerText == null || roundWinnerCanvasGroup == null)
            {
                D("UI references not set up properly");
                return;
            }

            // Set the text based on who won
            string winnerText;
            if (localPlayerWon)
            {
                winnerText = string.Format(localPlayerWinText, roundNumber);
                roundWinnerText.color = Color.green;
            }
            else
            {
                winnerText = string.Format(enemyPlayerWinText, roundNumber);
                roundWinnerText.color = Color.red;
            }

            roundWinnerText.text = winnerText;
            D($"Showing round winner: {winnerText}");

            // Kill any existing tweens to avoid conflicts
            roundWinnerCanvasGroup.DOKill();
            if (roundWinnerRectTransform != null)
                roundWinnerRectTransform.DOKill();

            // Reset transform state
            if (roundWinnerRectTransform != null)
            {
                roundWinnerRectTransform.localScale = Vector3.zero;
            }

            // Create the animation sequence
            Sequence sequence = DOTween.Sequence();

            // Fade in and scale up
            sequence.Append(roundWinnerCanvasGroup.DOFade(1f, animationDuration));
            if (roundWinnerRectTransform != null)
            {
                sequence.Join(roundWinnerRectTransform.DOScale(Vector3.one * scaleAmount, animationDuration));
            }

            // Bounce effect
            if (roundWinnerRectTransform != null)
            {
                sequence.Append(roundWinnerRectTransform.DOScale(Vector3.one, animationDuration * 0.5f).SetEase(Ease.OutBounce));
            }

            // Hold for display duration
            sequence.AppendInterval(displayDuration);

            // Fade out and scale down
            sequence.Append(roundWinnerCanvasGroup.DOFade(0f, animationDuration));
            if (roundWinnerRectTransform != null)
            {
                sequence.Join(roundWinnerRectTransform.DOScale(Vector3.zero, animationDuration));
            }

            sequence.OnComplete(() => D("Round winner animation completed"));
            sequence.Play();
        }

        // Public methods for external control
        public void ShowTieAnimation(int roundNumber)
        {
            if (roundWinnerText == null || roundWinnerCanvasGroup == null) return;

            roundWinnerText.text = string.Format(roundTieText, roundNumber);
            roundWinnerText.color = Color.yellow;

            ShowBasicAnimation();
        }

        private void ShowBasicAnimation()
        {
            if (roundWinnerCanvasGroup == null) return;

            roundWinnerCanvasGroup.DOKill();
            if (roundWinnerRectTransform != null)
                roundWinnerRectTransform.DOKill();

            Sequence sequence = DOTween.Sequence();
            sequence.Append(roundWinnerCanvasGroup.DOFade(1f, animationDuration));
            sequence.AppendInterval(displayDuration);
            sequence.Append(roundWinnerCanvasGroup.DOFade(0f, animationDuration));
            sequence.Play();
        }

        [ContextMenu("Test Local Win Animation")]
        private void TestLocalWinAnimation()
        {
            ShowRoundWinnerAnimation(true, 1);
        }

        [ContextMenu("Test Enemy Win Animation")]
        private void TestEnemyWinAnimation()
        {
            ShowRoundWinnerAnimation(false, 2);
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UnityEngine.Debug.Log($"[RoundWinnerUI] {msg}", this);
#endif
        }

        private void OnDestroy()
        {
            if (gameController != null)
            {
                gameController.OnRoundWinner -= OnRoundWinner;
            }
            
            // Clean up DOTween instances
            if (roundWinnerCanvasGroup != null)
                roundWinnerCanvasGroup.DOKill();
            
            if (roundWinnerRectTransform != null)
                roundWinnerRectTransform.DOKill();
        }
    }
}