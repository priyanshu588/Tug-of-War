using System.Collections;
using System.Collections.Generic;
using Plavox.Scripts;
using Plavox.Scripts.Logging;
using UnityEngine;

namespace Plavox.Games.TugOfWar
{
    /// <summary>
    /// Rope controller that manages the visual representation of the tug of war rope.
    /// Handles rope position updates and visual effects.
    /// </summary>
    public class RopeController : MonoBehaviour
    {
        public static RopeController I;

        [Header("Game Objects")]
        [SerializeField] private Transform moveObject;
        [SerializeField] private Transform indicator;
        [SerializeField] private Transform topBanner;
        [SerializeField] private Transform botBanner;

        [Header("Game Settings")]
        [SerializeField] private float lerpSpeed = 5f;
        [SerializeField] private float tangentAmount = 0.1f;
        [SerializeField] private float pullForceToPositionRound = 0.01f;

        [Header("Logging")]
        [SerializeField] private MyLogger<RopeController> logger;
        
        private GameController gameController;
        private float targetPosition;

        private void Awake()
        {
            I = this;
            logger.TryInit();
        }

        private void Start()
        {
            // Find game controller
            gameController = FindObjectOfType<GameController>();
            if (gameController == null)
            {
                D("GameController not found, retrying in 0.5 seconds...");
                Invoke(nameof(FindGameController), 0.5f);
            }
        }

        private void FindGameController()
        {
            gameController = FindObjectOfType<GameController>();
            if (gameController == null)
            {
                D("WARNING: GameController still not found!");
            }
        }

        private void Update()
        {
            if (!gameController || !gameController.IsReady()) return;
            
            // Update position from game controller
            targetPosition = gameController.GetRopePosition();
            
            

            // Update visual position
            UpdateVisualPosition(targetPosition);
        }
        
        public Transform MovingObject => moveObject;
        
        private void UpdateVisualPosition(float targetPosition)
        {
            if (moveObject != null)
            {
                Vector3 targetPos = new Vector3(moveObject.position.x, targetPosition, moveObject.position.z);
                moveObject.position = Vector3.Lerp(moveObject.position, targetPos, lerpSpeed * Time.deltaTime);
            }
        }

        public void ResetGame()
        {
            D("Resetting rope position");
            if (moveObject != null)
            {
                moveObject.position = new Vector3(moveObject.position.x, 0f, moveObject.position.z);
            }
        }
        
        public void PullRequest(float force)
        {
            // Since this is a regular MonoBehaviour, we can process immediately
            ProcessPullRequest(force);
        }
        
        /// <summary>
        /// Process a pull request directly (no RPC needed since this is not networked)
        /// </summary>
        private void ProcessPullRequest(float force)
        {
            // Determine if this is a local or enemy pull based on the force direction
            // Positive force = enemy pull, negative force = local pull
            bool isLocal = force < 0;
            int pullForce = Mathf.Abs(Mathf.RoundToInt(force));
            
            string playerType = isLocal ? "LOCAL (bottom)" : "ENEMY (top)";
            D($"[RopeController] Pull request: force={force}, player={playerType}, pullForce={pullForce}");
            
            // Notify game controller
            if (gameController != null && gameController.IsReady())
            {
                gameController.OnEntityPull(isLocal, pullForce);
            }
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UnityEngine.Debug.Log($"[RopeController] {msg}", this);
#endif
        }
    }
}