using System.Collections;
using System.Collections.Generic;
using Plavox.Scripts;
using Plavox.Scripts.Logging;
using UnityEngine;

namespace Plavox.Games.TugOfWar
{
    /// <summary>
    /// Base class for all Tug of War entities (Player, Bot) with common functionality.
    /// Follows the same pattern as RPSEntityBase from Stone Paper Scissor game.
    /// </summary>
    public abstract class TugOfWarEntityBase : OwnedNetworkBehaviour
    {
        [Header("Visual Components")]
        //[SerializeField] protected SpriteRenderer playerSpriteRenderer;
        //[SerializeField] protected Animator animator;

        [Header("Pull Settings")]
        [SerializeField] protected int pullForce = 1;
        [SerializeField] protected float pullCooldown = 0.1f;

        [Header("Visual Effects")]
        [SerializeField] protected AudioClip yellSfxClip;
        [SerializeField] protected List<SpriteRenderer> yellParticlesList;

        [Header("Sorting Order")] 
        private int upperLayer = 1;
        private int defaultLayer = 0;
        
        [Header("Logging")]
        [SerializeField] protected MyLogger<TugOfWarEntityBase> logger;
        [SerializeField] protected bool verboseLogs = true;
        protected string _tag;

        protected GameController gameController;
        protected float lastPullTime = 0f;
        protected bool canPull = true;

        protected override void Awake()
        {
            base.Awake(); // CRITICAL: Call base.Awake() to set up the ownership subscription
            logger.TryInit();
            
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _tag = $"[{GetType().Name}:{GetInstanceID()}]";
#endif
            D("TugOfWarEntityBase Awake called");
        }

        protected override void OnInitialized(bool isMine)
        {
            D($"TugOfWarEntityBase OnInitialized called with isMine: {isMine}");
            // Base implementation - derived classes should call base.OnInitialized(isMine) if they override this
        }

        protected virtual void Start()
        {
            D("Start called");
            SubscribeToGameEvents();
        }
        
        protected virtual void SubscribeToGameEvents()
        {
            D("Attempting to subscribe to game events...");
            
            gameController = FindObjectOfType<GameController>();
            if (gameController != null)
            {
                gameController.OnGameStart += OnGameStart;
                gameController.OnGameEnd += OnGameEnd;
                D("Successfully subscribed to game events");
            }
            else
            {
                D("GameController not found, retrying in 0.5 seconds...");
                Invoke(nameof(SubscribeToGameEvents), 0.5f);
            }
        }

        /// <summary>
        /// Perform a pull action with cooldown and visual effects.
        /// </summary>
        protected virtual void PerformPull()
        {
            if (!canPull || Time.time - lastPullTime < pullCooldown)
                return;

            lastPullTime = Time.time;
            D($"Performing pull with force: {pullForce}");

            // Play pull animation
            //PlayPullAnimation();

            // Play sound effect
            PlayYellSound();

            // Spawn particle effect
            PlayerYellingParticle();

            // Notify game controller
            if (gameController != null)
            {
                gameController.OnEntityPullEvent?.Invoke(IsMine, pullForce);
            }
        }

        /// <summary>
        /// Play the pull animation.
        /// </summary>
        /*protected virtual void PlayPullAnimation()
        {
            if (animator) 
            {
                animator.SetTrigger(pullAnimationTrigger);
                D("Playing pull animation");
            }
            else
            {
                D("WARNING: Animator is null, cannot play pull animation!");
            }
        }*/

        /// <summary>
        /// Play win animation.
        /// </summary>
        /*protected virtual void PlayWinAnimation()
        {
            if (animator) 
            {
                animator.SetTrigger(winAnimationTrigger);
                D("Playing win animation");
            }
            else
            {
                D("WARNING: Animator is null, cannot play win animation!");
            }
        }*/

        /// <summary>
        /// Play idle animation.
        /// </summary>
        /*protected virtual void PlayIdleAnimation()
        {
            if (animator) 
            {
                animator.SetTrigger(idleAnimationTrigger);
                D("Playing idle animation");
            }
            else
            {
                D("WARNING: Animator is null, cannot play idle animation!");
            }
        }*/

        /// <summary>
        /// Sort Layer When Win
        /// </summary>
        /*protected virtual void SortLayerInWin()
        {
            if (playerSpriteRenderer) 
            {
                playerSpriteRenderer.sortingOrder = upperLayer;
                D("Sort sprite layer");
            }
            else
            {
                D("WARNING: playerSpriteRenderer is null!");
            }
        }*/

        /// <summary>
        /// Sort Default Layer 
        /// </summary>
        /*protected virtual void SetDefaultLayer()
        {
            if (playerSpriteRenderer) 
            {
                playerSpriteRenderer.sortingOrder = defaultLayer;
                D("Set Default layer");
            }
            else
            {
                D("WARNING: playerSpriteRenderer is null!");
            }
        }*/

        /// <summary>
        /// Play yell sound effect.
        /// </summary>
        protected virtual void PlayYellSound()
        {
            if (yellSfxClip != null)
            {
                // Use Plavox SoundManager if available
                if (SoundManager.I != null)
                {
                    SoundManager.I.PlaySFX(yellSfxClip);
                }
                else
                {
                    AudioSource.PlayClipAtPoint(yellSfxClip, transform.position);
                }
                D("Playing yell sound");
            }
        }

        /// <summary>
        /// Spawn yell particle effect.
        /// </summary>
        protected virtual void PlayerYellingParticle()
        {
            var tempYellParticles = new List<SpriteRenderer>(yellParticlesList);

            foreach (var item in tempYellParticles) item.enabled = false;

            var yellSpawnCount = Random.Range(1, 4);
            for (var i = 0; i < yellSpawnCount; i++)
            {
                var randomYellParticleIndex = Random.Range(0, tempYellParticles.Count);
                var randomYellParticleSprite = tempYellParticles[randomYellParticleIndex];

                randomYellParticleSprite.enabled = true;
                StartCoroutine(DisableRandomYell(randomYellParticleSprite));

                tempYellParticles.RemoveAt(randomYellParticleIndex);
            }
        }
        
        private IEnumerator DisableRandomYell(SpriteRenderer thisRandomYell)
        {
            yield return new WaitForSeconds(0.5f);
            thisRandomYell.enabled = false;
        }

        // Abstract methods that derived classes must implement
        protected abstract void OnGameStart();
        protected abstract void OnGameEnd();

        protected virtual void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (verboseLogs) UnityEngine.Debug.Log($"{_tag} {msg}", this);
#endif
        }

        protected virtual void OnDestroy()
        {
            if (gameController != null)
            {
                gameController.OnGameStart -= OnGameStart;
                gameController.OnGameEnd -= OnGameEnd;
            }
        }
    }
}
