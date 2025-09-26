using System;
using Fusion;
using Plavox.Scripts;
using Plavox.Scripts.Extensions;
using Plavox.Scripts.Layers;
using Plavox.Scripts.Logging;
using Plavox.Scripts.Tags;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Plavox.Games.TugOfWar
{
    /// <summary>
    /// Human player controller for Tug of War game.
    /// Handles player input, visual feedback, and game interaction.
    /// Inherits from TugOfWarEntityBase for common functionality.
    /// </summary>
    public class Player : TugOfWarEntityBase
    {
        [Header("Player Settings")] [SerializeField]
        private bool isLocal = true;

        [Header("Player Sprites")] [SerializeField]
        private SpriteRenderer playerSpriteRenderer;

        [SerializeField] private Sprite localPlayerSprite;
        [SerializeField] private Sprite enemyPlayerSprite;

        private RopeController ropeController;

        /// <summary>
        /// Called when object ownership is established and initialization is complete.
        /// Sets up player-specific visual configuration and determines position.
        /// </summary>
        /// <param name="isMine">Whether this client owns this player instance</param>
        protected override void OnInitialized(bool isMine)
        {
            ropeController = FindFirstObjectByType<RopeController>();
            if (!ropeController)
            {
                D("[Player] ropeController not found in the scene!");
            }

            gameController = FindFirstObjectByType<GameController>();
            if (!gameController)
            {
                D("[Player] gameController not found in the scene!");
            }

            D($"Player OnInitialized called with isMine: {isMine}");
            DeterminePlayerPosition();
            SetupVisuals();

            D($"IsMine property: {IsMine}");
            D($"IsObjectInitialized: {IsObjectInitialized}");
        }

        protected override void Awake()
        {
            base.Awake(); // CRITICAL: Call base.Awake() to set up ownership subscription

            D("[Player] Player Awake called");
        }

        /// <summary>
        /// Determine if this player should be top or bottom based on game state.
        /// </summary>
        private void DeterminePlayerPosition()
        {
            // Check if this is a bot game
            if (GameManager.isAgainstBot)
            {
                // In bot mode, local player is always bottom, bot is top
                isLocal = GameManager.IsLocalPlayer(gameObject.name) || IsMine;
            }
            else
            {
                // In multiplayer mode, determine based on server/client
                isLocal = IsMine;
            }

            D($"Player position determined: isLocal={isLocal}");
        }

        private void SetupVisuals()
        {
            D($"Setting up visuals for isLocal: {isLocal}");

            // Set up parent and positioning
            var ropeController = FindFirstObjectByType<RopeController>();
            if (ropeController && ropeController.MovingObject)
            {
                transform.SetParent(ropeController.MovingObject);
            }

            // Set scale and position based on local/enemy
            if (isLocal)
            {
                gameObject.SetPlavoxTag(PlavoxTag.Player);
                gameObject.SetPlavoxLayer(PlavoxLayer.LocalPlayer); // Top is always enemy
                // Local player (bottom)
                transform.localPosition = new Vector3(0f, -2.9f, 0);
                transform.localScale = Vector3.one;
                //transform.localScale = new Vector3(0.75f, 0.75f, 0);
            }
            else
            {
                gameObject.SetPlavoxTag(PlavoxTag.Player);
                gameObject.SetPlavoxLayer(PlavoxLayer.EnemyPlayer); // Bottom is always local
                // Enemy player (top)
                transform.localPosition = new Vector3(0f, 2.9f, 0);
                transform.localScale = Vector3.one;
                //transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                //transform.localScale = new Vector3(0.75f, 0.75f, 0);
            }

            // Set appropriate sprite based on player type
            SetPlayerSprite();

            D($"Setting up visuals for isLocal: {transform.localPosition}");
        }

        /// <summary>
        /// Set the appropriate sprite based on whether this is a local or enemy player
        /// </summary>
        private void SetPlayerSprite()
        {
            if (playerSpriteRenderer == null)
            {
                D("WARNING: playerSpriteRenderer is null, cannot set sprite!");
                return;
            }

            if (isLocal)
            {
                if (localPlayerSprite != null)
                {
                    playerSpriteRenderer.sprite = localPlayerSprite;
                    D("Set local player sprite");
                }
                else
                {
                    D("WARNING: localPlayerSprite is not assigned!");
                }
            }
            else
            {
                if (enemyPlayerSprite != null)
                {
                    playerSpriteRenderer.sprite = enemyPlayerSprite;
                    D("Set enemy player sprite");
                }
                else
                {
                    D("WARNING: enemyPlayerSprite is not assigned!");
                }
            }
        }

        public void Update()
        {
            if (!IsObjectInitialized || !isLocal) return;

            // Check if game is in progress before allowing input
            if (!IsGameInProgress()) return;

            if (Input.GetMouseButtonDown(0))
            {
                RPC_PerformPull();
            }
        }
        
        /// <summary>
        /// Check if the game is currently in progress and allows player input
        /// </summary>
        private bool IsGameInProgress()
        {
            if (gameController == null)
            {
                D("WARNING: gameController is null, cannot check game state!");
                return false;
            }

            if (!gameController.IsReady())
            {
                D("Game controller not ready, input disabled");
                return false;
            }

            var gameState = gameController.GetGameState();
            bool isInProgress = gameState == GameController.GameState.GameInProgress;
    
            if (!isInProgress)
            {
                D($"Game not in progress, current state: {gameState}, input disabled");
            }

            return isInProgress;
        }

        /// <summary>
        /// Called when the game starts.
        /// Sets up visual state for game beginning.
        /// </summary>
        protected override void OnGameStart()
        {
            if (!IsObjectInitialized)
            {
                D("WARNING: OnGameStart called but object not initialized yet!");
                return;
            }

            //PlayIdleAnimation();
            //SetDefaultLayer();
            D("Game started - player ready");
        }

        /// <summary>
        /// Called when the game ends.
        /// Handles end-of-game visual feedback.
        /// </summary>
        protected override void OnGameEnd()
        {
            if (!IsObjectInitialized)
            {
                D("WARNING: OnGameEnd called but object not initialized yet!");
                return;
            }

            D("Game ended");
            PlayGameEndAnimation();
        }

        [Rpc(RpcSources.All, RpcTargets.All)]
        private void RPC_PerformPull()
        {
            if (!canPull || Time.time - lastPullTime < pullCooldown)
                return;

            lastPullTime = Time.time;
            D($"Performing pull with force: {pullForce}");

            // Play visual/audio effects based on player position, not ownership
            // Check if this is the bottom player (local player position)
            bool isBottomPlayer = transform.localPosition.y < 0; // Bottom player has negative Y position
            
            if (isBottomPlayer)
            {
                // Play effects on local player (bottom player)
                PlayYellSound();
                //PlayerYellingParticle();
            }
            else
            {
                // Play effects on enemy player (top player)
                PlayYellSound();
                //PlayerYellingParticle();
            }

            // Determine force direction based on player position
            // Local player (bottom) pulls with negative force
            // Enemy player (top) pulls with positive force
            float forceDirection = isLocal ? -pullForce : pullForce;

            D($"Player pull: isLocal={isLocal}, forceDirection={forceDirection}");

            // Notify rope controller with correct force direction
            if (ropeController != null)
            {
                ropeController.PullRequest(forceDirection);
            }
            else
            {
                D("WARNING: RopeController is null, cannot perform pull!");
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

            // Determine if this player won
            bool playerWon = false;
            if (isLocal)
            {
                playerWon = gameController.GetLocalPlayerScore() > gameController.GetEnemyPlayerScore();
            }
            else
            {
                playerWon = gameController.GetEnemyPlayerScore() > gameController.GetLocalPlayerScore();
            }

            // Play appropriate animation
            if (playerWon)
            {
                //SortLayerInWin();
                //PlayWinAnimation();
            }
        }
    }
}