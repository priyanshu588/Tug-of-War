using Plavox.Scripts;
using Plavox.Scripts.Logging;
using UnityEngine;
using TMPro;

namespace Plavox.Games.TugOfWar
{
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager I;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI localPlayerScoreText;
        [SerializeField] private TextMeshProUGUI enemyPlayerScoreText;
        [SerializeField] private TextMeshProUGUI gameStatusText;
        [SerializeField] private TextMeshProUGUI roundInfoText;

        [Header("Logging")]
        [SerializeField] private MyLogger<ScoreManager> logger;

        // Events (you can keep this if other systems need it)
        public System.Action<int, int> OnScoresChanged;

        private GameController gameController;

        private void Awake()
        {
            I = this;
            logger.TryInit();
            D("ScoreManager initialized");
        }

        private void Start()
        {
            SubscribeToGameController();
            UpdateScoreDisplay();
        }

        private void SubscribeToGameController()
        {
            gameController = FindObjectOfType<GameController>();
            if (gameController != null)
            {
                gameController.OnGameStart += OnGameStart;
                gameController.OnGameEnd += OnGameEnd;
                gameController.OnRoundStart += OnRoundStart;
                gameController.OnRoundEnd += OnRoundEnd;
                gameController.OnRoundWinner += OnRoundWinner; // Add this!
                D("Subscribed to GameController events");
            }
            else
            {
                D("GameController not found, retrying in 0.5 seconds...");
                Invoke(nameof(SubscribeToGameController), 0.5f);
            }
        }

        private void OnGameStart()
        {
            D("Game started");
            UpdateScoreDisplay(); // Refresh display
            UpdateRoundInfo();
        }

        private void OnRoundStart()
        {
            UpdateRoundInfo();
        }

        private void OnRoundEnd()
        {
            UpdateScoreDisplay(); // Refresh when round ends
            UpdateRoundInfo();
        }

        private void OnRoundWinner(bool localPlayerWon) // Add this method
        {
            UpdateScoreDisplay(); // Refresh scores when winner is determined
        }

        private void OnGameEnd()
        {
            D("Game ended");
            UpdateScoreDisplay();
            UpdateRoundInfo();
        }

        private void UpdateRoundInfo()
        {
            if (roundInfoText != null && gameController != null)
            {
                roundInfoText.text = $"Round {gameController.GetCurrentRound()}/{gameController.GetTotalRounds()}";
            }
        }

        // REMOVE all these methods - they're no longer needed:
        // public void SetScores(int localScore, int enemyScore)
        // public void ResetScores()
        // public int GetLocalPlayerScore()
        // public int GetEnemyPlayerScore()
        // public int GetScoreDifference()
        // public bool IsTied()
        // public bool IsLocalPlayerWinning()
        // public bool IsEnemyPlayerWinning()

        private void UpdateScoreDisplay()
        {
            if (gameController == null) return;
        
            // Get scores directly from GameController (networked source)
            int localScore = gameController.GetLocalPlayerScore();
            int enemyScore = gameController.GetEnemyPlayerScore();

            if (localPlayerScoreText != null)
            {
                localPlayerScoreText.text = localScore.ToString();
            }

            if (enemyPlayerScoreText != null)
            {
                enemyPlayerScoreText.text = enemyScore.ToString();
            }

            if (gameStatusText != null)
            {
                int localRoundsWon = gameController.GetLocalPlayerRoundsWon();
                int enemyRoundsWon = gameController.GetEnemyPlayerRoundsWon();
                
                if (localRoundsWon > enemyRoundsWon)
                {
                    //gameStatusText.text = $"{localRoundsWon}-{enemyRoundsWon}";
                    gameStatusText.text = $"";
                    gameStatusText.color = Color.green;
                }
                else if (enemyRoundsWon > localRoundsWon)
                {
                    //gameStatusText.text = $"{localRoundsWon}-{enemyRoundsWon}";
                    gameStatusText.text = $"";
                    gameStatusText.color = Color.red;
                }
                else
                {
                    //gameStatusText.text = $"{localRoundsWon}-{enemyRoundsWon}";
                    gameStatusText.text = $"";
                    gameStatusText.color = Color.yellow;
                }
            }

            // Notify other systems if needed
            OnScoresChanged?.Invoke(localScore, enemyScore);
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UnityEngine.Debug.Log($"[ScoreManager] {msg}", this);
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
                gameController.OnRoundWinner -= OnRoundWinner;
            }
        }
    }
}