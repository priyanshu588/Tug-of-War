using System.Collections;
using Plavox.Scripts;
using Plavox.Scripts.Extensions;
using Plavox.Scripts.Layers;
using Plavox.Scripts.Logging;
using Plavox.Scripts.Tags;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Plavox.Games.TugOfWar
{
    /// <summary>
    /// AI bot controller for Tug of War game.
    /// Handles automatic pulling behavior and visual feedback.
    /// Inherits from TugOfWarEntityBase for common functionality.
    /// </summary>
    public class Bot : TugOfWarEntityBase
    {
        [Header("Bot Settings")]
        [SerializeField] private float minDelay = 0.1f;
        [SerializeField] private float maxDelay = 0.5f;

        [Header("Bot Sprite")]
        [SerializeField] private Sprite botSprite;

        private RopeController ropeController;

        private Coroutine botCoroutine;
        private bool isActive = false;

        protected override void Awake()
        {
            base.Awake(); // CRITICAL: Call base.Awake() to set up ownership subscription
            D("Bot Awake called");
        }

        /// <summary>
        /// Called when object ownership is established and initialization is complete.
        /// Sets up bot-specific configuration and determines position.
        /// </summary>
        /// <param name="isMine">Whether this client owns this bot instance</param>
        protected override void OnInitialized(bool isMine)
        {
            D($"Bot OnInitialized called with isMine: {isMine}");
            
            //Setup RopeController
            ropeController = FindFirstObjectByType<RopeController>();
            if (!ropeController) D("[Bot] ropeController not found in the scene!");
            
            DetermineBotPosition();
            SetupVisuals();
            
            D($"IsMine property: {IsMine}");
            D($"IsObjectInitialized: {IsObjectInitialized}");
        }

        /// <summary>
        /// Determine if this bot should be top or bottom based on game state.
        /// </summary>
        private void DetermineBotPosition()
        {
            // Bot is always the enemy player (top position)
            D("Bot position determined: Enemy (top)");
        }

        private void SetupVisuals()
        {
            gameObject.SetPlavoxTag(PlavoxTag.Bot);
            gameObject.SetPlavoxLayer(PlavoxLayer.EnemyPlayer); // Top is always enemy
            
            // Set up parent and positioning
            var ropeController = FindFirstObjectByType<RopeController>();
            if (ropeController && ropeController.MovingObject)
            {
                transform.SetParent(ropeController.MovingObject);
            }
            
            // Bot is always top (enemy position)
            transform.localScale = Vector3.one;
            transform.localPosition = new Vector3(0f, 2.9f, 0);
            
            
            D($"Bot setup complete at position: {transform.localPosition}");
        }
        
        /// <summary>
        /// Called when the game starts.
        /// Starts the bot's automatic pulling behavior.
        /// </summary>
        protected override void OnGameStart()
        {
            if (!IsObjectInitialized)
            {
                D("WARNING: OnGameStart called but bot not initialized yet!");
                return;
            }
            
            D("Game started - bot ready");
            //PlayIdleAnimation();
            //SetDefaultLayer();
            StartBotBehavior();
        }

        /// <summary>
        /// Called when the game ends.
        /// Stops bot behavior and handles end-of-game visual feedback.
        /// </summary>
        protected override void OnGameEnd()
        {
            if (!IsObjectInitialized)
            {
                D("WARNING: OnGameEnd called but bot not initialized yet!");
                return;
            }
            
            D("Game ended - stopping bot behavior");
            StopBotBehavior();
            PlayGameEndAnimation();
        }

        /// <summary>
        /// Start the bot's automatic pulling behavior.
        /// </summary>
        private void StartBotBehavior()
        {
            if (botCoroutine != null)
            {
                StopCoroutine(botCoroutine);
            }
            
            isActive = true;
            botCoroutine = StartCoroutine(BotPullingCoroutine());
            D("Bot behavior started");
        }

        /// <summary>
        /// Stop the bot's automatic pulling behavior.
        /// </summary>
        private void StopBotBehavior()
        {
            isActive = false;
            if (botCoroutine != null)
            {
                StopCoroutine(botCoroutine);
                botCoroutine = null;
            }
            D("Bot behavior stopped");
        }

        /// <summary>
        /// Coroutine that handles the bot's automatic pulling behavior.
        /// Creates more human-like timing behavior with random delays.
        /// </summary>
        private IEnumerator BotPullingCoroutine()
        {
            while (isActive && gameController != null)
            {
                // Check if game is still in progress
                if (gameController.GetGameState() != GameController.GameState.GameInProgress)
                {
                    yield return new WaitForSeconds(0.1f);
                    continue;
                }

                // Random delay between pulls
                float delay = Random.Range(minDelay, maxDelay);
                yield return new WaitForSeconds(delay);

                if (isActive)
                {
                    D("Bot performing pull");
                    PerformPull();
                }
            }
        }

        /// <summary>
        /// Play appropriate end animation based on game result.
        /// </summary>
        private void PlayGameEndAnimation()
        {
            if (gameController == null)
            {
                D("WARNING: gameController is null in PlayGameEndAnimation!");
                return;
            }

            // Determine if bot won
            bool botWon = gameController.GetEnemyPlayerScore() > gameController.GetLocalPlayerScore();

            // Play appropriate animation
            if (botWon)
            {
                //SortLayerInWin();
                //PlayWinAnimation();
            }
        }

        /// <summary>
        /// Override PerformPull to add bot-specific behavior.
        /// </summary>
        protected override void PerformPull()
        {
            if (!canPull || Time.time - lastPullTime < pullCooldown)
                return;

            lastPullTime = Time.time;
            D($"Bot performing pull with force: {pullForce}");

            // Play pull animation
            //PlayPullAnimation();

            // Play sound effect
            PlayYellSound();

            // Show yell particles
            PlayerYellingParticle();

            // Notify rope controller with positive force (enemy pull)
            if(!ropeController) ropeController = FindFirstObjectByType<RopeController>();
            if (ropeController != null)
            {
                ropeController.PullRequest(pullForce); // Positive force for enemy pull
            }
            else
            {
                D("[Bot] ropeController not found in the scene!");
            }
        }

        // Editor-only debug methods
#if UNITY_EDITOR
        [ContextMenu("Debug / Start Bot Behavior")]
        private void DebugStartBotBehavior()
        {
            StartBotBehavior();
        }

        [ContextMenu("Debug / Stop Bot Behavior")]
        private void DebugStopBotBehavior()
        {
            StopBotBehavior();
        }

        [ContextMenu("Debug / Test Bot Pull")]
        private void DebugTestBotPull()
        {
            PerformPull();
        }
#endif
    }
}