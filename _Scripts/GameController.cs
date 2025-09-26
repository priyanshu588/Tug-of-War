using System.Collections;
using System.Linq;
using Fusion;
using Plavox.Scripts;
using Plavox.Scripts.Logging;
using UnityEngine;

namespace Plavox.Games.TugOfWar
{
    public class GameController : NetworkBehaviour
    {
        [Header("Game Settings")]
        [SerializeField] private float gameDuration = 60f;
        [SerializeField] private float ropeCenterPosition = 0f;
        [SerializeField] private float ropeWinThreshold = 5f;
        [SerializeField] private float ropeLerpSpeed = 5f;
        [SerializeField] private float pullForceMultiplier = 0.1f;
        [SerializeField] private int totalRounds = 5;

        [Header("Debugging")]
        [SerializeField] private bool verboseLogs = true;
        private string _tag;

        // Networked state
        [Networked] public float RopePosition { get; set; }
        [Networked] public int LocalPlayerScore { get; set; }
        [Networked] public int EnemyPlayerScore { get; set; }
        [Networked] public int CurrentRound { get; set; }
        [Networked] public int LocalPlayerRoundsWon { get; set; }
        [Networked] public int EnemyPlayerRoundsWon { get; set; }
        [Networked] public GameState CurrentGameState { get; set; }
        [Networked] public TickTimer GameTimer { get; set; }
        [Networked] public TickTimer RoundResetTimer { get; set; }
        [Networked] public bool GameInitialized { get; set; }
        [Networked] public bool LocalPlayerWonLastRound { get; set; } // Added: Track who won the last round

        // Local state
        private bool serverInitialized;
        private bool versusBot;
        private Bot aiBot;
        private RopeController ropeController;
        private float initial_RopePosition;

        // Events
        public System.Action OnGameStart;
        public System.Action OnGameEnd;
        public System.Action OnRoundStart;
        public System.Action OnRoundEnd;
        public System.Action<bool> OnRoundWinner; // Added: bool isLocalWinner
        public System.Action<bool, int> OnEntityPullEvent;

        public enum GameState
        {
            GameStarting,
            RoundStarting,
            GameInProgress,
            RoundEnded,
            GameEnded
        }

        private void Awake()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _tag = $"[GameController:{GetInstanceID()}]";
#endif
        }

        public override void Spawned()
        {
            base.Spawned();
            D($"Spawned. StateAuthority={Object.HasStateAuthority} serverInitialized={serverInitialized}");
            
            if (Object.HasStateAuthority && !serverInitialized)
            {
                serverInitialized = true;
                aiBot = FindObjectOfType<Bot>();
                ropeController = FindObjectOfType<RopeController>();
                D("Server initialized, waiting for GameStartVotes...");
            }
        }

        private void Start()
        {
            GameManager.onGameStart.SubscribeOrInvoke(OnGameManagerGameStart);
            D("Subscribed to GameManager.onGameStart");
        }

        private void OnGameManagerGameStart()
        {
            D("GameManager.onGameStart triggered - starting game initialization");
            if (Object.HasStateAuthority)
            {
                StartCoroutine(Server_InitializeGame());
            }
            else
            {
                Setup_Camera();
            }
     
            initial_RopePosition = RopePosition;
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;

            switch (CurrentGameState)
            {
                case GameState.GameStarting:
                    if (GameTimer.Expired(Runner))
                    {
                        Server_StartRound();
                    }
                    break;

                case GameState.RoundStarting:
                    if (GameTimer.Expired(Runner))
                    {
                        Server_StartGameplay();
                    }
                    break;

                case GameState.GameInProgress:
                    if (GameTimer.Expired(Runner))
                    {
                        D("Round timer expired → ending round");
                        Server_EndRound(false); // Timeout
                    }
                    else
                    {
                        Server_CheckWinConditions();
                    }
                    break;

                case GameState.RoundEnded:
                    if (RoundResetTimer.Expired(Runner))
                    {
                        Server_StartNextRound();
                    }
                    break;

                case GameState.GameEnded:
                    // Game is over, do nothing
                    break;
            }
        }

        private void Setup_Camera()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.rotation = Quaternion.Euler(
                    mainCam.transform.rotation.eulerAngles.x,
                    mainCam.transform.rotation.eulerAngles.y,
                    mainCam.transform.rotation.eulerAngles.z + 180f
                );
            }
            else
            {
                Debug.LogWarning("Main Camera not found.");
            }
        }

        private IEnumerator Server_InitializeGame()
        {
            D("Initializing game after both players are ready...");
            yield return null;

            var count = Runner?.ActivePlayers.Count() ?? 0;
            versusBot = count <= 1;

            // Initialize game state
            LocalPlayerScore = 0;
            EnemyPlayerScore = 0;
            LocalPlayerRoundsWon = 0;
            EnemyPlayerRoundsWon = 0;
            CurrentRound = 0;
            CurrentGameState = GameState.GameStarting;
            GameInitialized = true;

            GameTimer = TickTimer.CreateFromSeconds(Runner, 3f); // 3 second initial countdown
            D($"GameStarting for 3s, versusBot={versusBot}, players={count}, totalRounds={totalRounds}");

            RPC_OnGameStart();
        }

        private void Server_StartRound()
        {
            CurrentRound++;
            RopePosition = ropeCenterPosition; // Reset rope to center
            CurrentGameState = GameState.RoundStarting;
            GameTimer = TickTimer.CreateFromSeconds(Runner, 2f); // 2 second round start countdown
            
            D($"Starting round {CurrentRound}/{totalRounds}");
            RPC_OnRoundStart();
        }

        private void Server_StartGameplay()
        {
            CurrentGameState = GameState.GameInProgress;
            GameTimer = TickTimer.CreateFromSeconds(Runner, gameDuration);
            D($"Round {CurrentRound} gameplay started for {gameDuration}s");
        }

        private void Server_CheckWinConditions()
        {
            if (RopePosition >= ropeWinThreshold)
            {
                // Enemy player wins the round
                EnemyPlayerScore++;
                EnemyPlayerRoundsWon++;
                D($"Enemy player wins round {CurrentRound}! Rope position: {RopePosition}");
                Server_EndRound(true);
            }
            else if (RopePosition <= -ropeWinThreshold)
            {
                // Local player wins the round
                LocalPlayerScore++;
                LocalPlayerRoundsWon++;
                D($"Local player wins round {CurrentRound}! Rope position: {RopePosition}");
                Server_EndRound(true);
            }
        }

        private void Server_EndRound(bool immediate)
        {
            CurrentGameState = GameState.RoundEnded;
            
            // Determine round winner
            bool localWonRound = false;
            if (immediate)
            {
                if (RopePosition >= ropeWinThreshold)
                {
                    //EnemyPlayerScore++; // Networked - all clients see this
                    EnemyPlayerRoundsWon++;
                    localWonRound = false;
                    LocalPlayerWonLastRound = false;
                    D($"Enemy wins round {CurrentRound}");
                }
                else if (RopePosition <= -ropeWinThreshold)
                {
                    //LocalPlayerScore++; // Networked - all clients see this
                    LocalPlayerRoundsWon++;
                    localWonRound = true;
                    LocalPlayerWonLastRound = true;
                    D($"Local wins round {CurrentRound}");
                }
            }

            D($"Round {CurrentRound} ended. Winner: {(localWonRound ? "Local" : "Enemy")}");
            RPC_OnRoundEnd(localWonRound);

            // Check if all rounds are completed
            if (CurrentRound >= totalRounds)
            {
                Server_EndGame();
            }
            else
            {
                // Wait 3 seconds before starting next round
                RoundResetTimer = TickTimer.CreateFromSeconds(Runner, 3f);
            }
        }

        private void Server_StartNextRound()
        {
            D($"Starting next round: {CurrentRound + 1}/{totalRounds}");
            Server_StartRound();
        }

        private void Server_EndGame()
        {
            CurrentGameState = GameState.GameEnded;
            
            string winner;
            if (LocalPlayerRoundsWon > EnemyPlayerRoundsWon)
            {
                winner = GameManager.localPlavoxId;
            }
            else if (EnemyPlayerRoundsWon > LocalPlayerRoundsWon)
            {
                winner = GameManager.enemyPlavoxId;
            }
            else
            {
                winner = "tie"; // Handle tie if needed
            }

            D($"Game Over! Final: Local {LocalPlayerRoundsWon} - Enemy {EnemyPlayerRoundsWon}. Winner: {winner}");
            RPC_OnGameEnd();
            GameManager.I.EndGame(winner);
        }

        public void OnEntityPull(bool isLocal, int pullForce)
        {
            if (CurrentGameState != GameState.GameInProgress) return;

            D($"Entity pull: isLocal={isLocal}, force={pullForce}");

            if (isLocal)
            {
                RopePosition -= pullForce * pullForceMultiplier;
            }
            else
            {
                RopePosition += pullForce * pullForceMultiplier;
            }

            RopePosition = Mathf.Clamp(RopePosition, -ropeWinThreshold, ropeWinThreshold);
            D($"Rope position updated to: {RopePosition}");
        }

        // Public getters for views
        public float GetRopePosition() => RopePosition;
        public GameState GetGameState() => CurrentGameState;
        public int GetLocalPlayerScore() => LocalPlayerScore;
        public int GetEnemyPlayerScore() => EnemyPlayerScore;
        public int GetCurrentRound() => CurrentRound; // Added
        public int GetTotalRounds() => totalRounds; // Added
        public int GetLocalPlayerRoundsWon() => LocalPlayerRoundsWon; // Added
        public int GetEnemyPlayerRoundsWon() => EnemyPlayerRoundsWon; // Added
        public float? GetGameTimeRemaining() => GameTimer.RemainingTime(Runner);
        
        public bool IsReady()
        {
            return Object != null && Object.IsValid && GameInitialized;
        }

        // RPCs for UI updates
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnGameStart()
        {
            OnGameStart?.Invoke();
            D("RPC: Game started");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnRoundStart() // Added
        {
            OnRoundStart?.Invoke();
            D("RPC: Round started");
        }

       [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnRoundEnd(bool localPlayerWon) // Modified: Added parameter
        {
            OnRoundEnd?.Invoke();
            OnRoundWinner?.Invoke(localPlayerWon); // Added: Fire round winner event
            D($"RPC: Round ended. Local player won: {localPlayerWon}");
        }
        
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnGameEnd()
        {
            OnGameEnd?.Invoke();
            D("RPC: Game ended");
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (verboseLogs) UnityEngine.Debug.Log($"{_tag} {msg}", this);
#endif
        }
    }
}