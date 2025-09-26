using System.Collections;
using Plavox.Scripts;
using Plavox.Scripts.Logging;
using UnityEngine;
using TMPro;

namespace Plavox.Games.TugOfWar
{
    public class CountdownUI : MonoBehaviour
    {
         [Header("UI References")] 
        [SerializeField] private TextMeshProUGUI countdownText, roundText;
        [SerializeField] private GameObject countdownPanel;

        [Header("Animation Settings")] 
        [SerializeField] private float countdownScale = 2f;
        [SerializeField] private float startRotation = -15f;
        [SerializeField] private float endRotation = 0f;

        [Header("Logging")] 
        [SerializeField] private MyLogger<CountdownUI> logger;

        private GameController gameController;
        private Coroutine countdownCoroutine;
        private bool isGameInProgress = false;

        // Events
        public System.Action OnCountdownFinished;

        private void Awake()
        {
            logger.TryInit();
            D("CountdownUI initialized");
        }

        private void Start()
        {
            FindAndSubscribeToGameController();
            InitializeUI();
        }

        private void FindAndSubscribeToGameController()
        {
            gameController = FindObjectOfType<GameController>();
            if (gameController != null)
            {
                gameController.OnGameStart += OnGameStart;
                gameController.OnGameEnd += OnGameEnd;
                gameController.OnRoundStart += OnRoundStart;
                gameController.OnRoundEnd += OnRoundEnd;
                D("Subscribed to GameController events");
            }
            else
            {
                D("GameController not found, retrying in 0.5 seconds...");
                Invoke(nameof(FindAndSubscribeToGameController), 0.5f);
            }
        }

        private void InitializeUI()
        {
            if (countdownPanel != null)
                countdownPanel.SetActive(false);
        }

        private void OnGameStart()
        {
            D("Game started");
        }

        private void OnRoundStart()
        {
            D($"Round {gameController.GetCurrentRound()} started - starting countdown");
            StartCountdown();
        }

        private void OnRoundEnd()
        {
            D($"Round {gameController.GetCurrentRound()} ended");
            // Round winner UI will handle the display now
        }

        private void OnGameEnd()
        {
            D("Game ended - hiding timer");
            isGameInProgress = false;
        }

        private void StartCountdown()
        {
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
            }

            countdownCoroutine = StartCoroutine(CountdownSequence());
        }

        private IEnumerator CountdownSequence()
        {
            // Show countdown panel
            if (countdownPanel != null)
                countdownPanel.SetActive(true);

            // Wait for game to be ready
            while (gameController == null || !gameController.IsReady())
            {
                yield return null;
            }

            // Wait for game state to be RoundStarting
            while (gameController.GetGameState() != GameController.GameState.RoundStarting)
            {
                yield return null;
            }

            D("Starting countdown sequence: 3, 2, 1");

            float countdownTime = Mathf.CeilToInt(gameController.GetGameTimeRemaining() ?? 0f); 
            
            for (int i = (int)countdownTime; i >= 1; i--)
            {
                yield return StartCoroutine(ShowCountdownNumberWithAnimation(i));
            }

            // Hide countdown
            if (countdownPanel != null)
                countdownPanel.SetActive(false);

            isGameInProgress = true;
            OnCountdownFinished?.Invoke();
            D("Countdown finished - game timer active");
        }
        private IEnumerator ShowCountdownNumberWithAnimation(int number, string customText = null)
        {
            if (countdownText == null) yield break;

            countdownText.text = customText ?? number.ToString();
            Vector3 originalScale = Vector3.one;

            countdownText.transform.localScale = originalScale * countdownScale;
            countdownText.transform.localRotation = Quaternion.Euler(0, 0, startRotation);

            float elapsed = 0f;
            float duration = 1f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);

                float currentScale = Mathf.Lerp(countdownScale, 1f, easedProgress);
                countdownText.transform.localScale = originalScale * currentScale;

                float currentRotation = Mathf.Lerp(startRotation, endRotation, easedProgress);
                countdownText.transform.localRotation = Quaternion.Euler(0, 0, currentRotation);

                yield return null;
            }

            countdownText.transform.localScale = originalScale;
            countdownText.transform.localRotation = Quaternion.Euler(0, 0, endRotation);
        }

        public void SetCountdownText(TextMeshProUGUI text)
        {
            countdownText = text;
        }

        public void SetCountdownPanel(GameObject panel)
        {
            countdownPanel = panel;
        }

        public void SetRoundText(TextMeshProUGUI text) // Added
        {
            roundText = text;
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (logger != null) logger.Log(msg);
            else UnityEngine.Debug.Log($"[CountdownUI] {msg}", this);
#endif
        }

        private void OnDestroy()
        {
            if (gameController != null)
            {
                gameController.OnGameStart -= OnGameStart;
                gameController.OnGameEnd -= OnGameEnd;
                gameController.OnRoundStart -= OnRoundStart;
                gameController.OnRoundEnd -= OnRoundEnd;
            }
        }
    }
}