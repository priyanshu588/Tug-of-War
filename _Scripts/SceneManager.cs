using System.Collections;
using Plavox.Scripts;
using Plavox.Scripts.Scenes;
using Plavox.Scripts.Tags;
using Plavox.Scripts.Layers;
using Plavox.Scripts.Extensions;
using UnityEngine;

namespace Plavox.Games.TugOfWar
{
    public class SceneManager : PlavoxSceneManager<SceneManager>
    {
        public const PlavoxTag
            TAG_ROPE = PlavoxTag.EntityA,
            TAG_PLAYER = PlavoxTag.Player,
            TAG_INDICATOR = PlavoxTag.EntityB;

        public const PlavoxLayer
            LAYER_LOCAL = PlavoxLayer.PhysicsAware_LocalPlayer,
            LAYER_ENEMY = PlavoxLayer.PhysicsAware_EnemyPlayer;

        [Header("Game Objects")]
        [SerializeField] private Transform moveObjects;
        [SerializeField] private Transform indicator;
        [SerializeField] private Transform topBanner;
        [SerializeField] private Transform botBanner;
        
        [Header("UI References")]
        [SerializeField] private CountdownUI countdownUI;
       
        [Header("Game Settings")]
        [SerializeField] private float lerpSpeed = 5f;
        [SerializeField] private float tangentAmount = 0.1f;

        private RopeController ropeController;

        protected override IEnumerator Async_PrepareScene()
        {
            // Wait for rope controller to be initialized
            while (ropeController == null)
            {
                ropeController = FindObjectOfType<RopeController>();
                yield return null;
            }

          

            // Setup game objects with Plavox tags and layers
            SetupGameObjects();

            yield break;
        }

        private void SetupPlayers()
        {
           
        }

        private void SetupGameObjects()
        {
            // Setup rope indicator
            if (indicator != null)
            {
                indicator.gameObject.SetPlavoxTag(TAG_INDICATOR);
            }

            // Setup banners
            if (topBanner != null)
            {
                topBanner.gameObject.SetPlavoxTag(TAG_ROPE);
            }
            if (botBanner != null)
            {
                botBanner.gameObject.SetPlavoxTag(TAG_ROPE);
            }
            
            // Setup countdown UI
            if (countdownUI == null)
            {
                countdownUI = FindFirstObjectByType<CountdownUI>();
                if (countdownUI != null)
                {
                    D("Found CountdownUI component");
                }
                else
                {
                    D("CountdownUI component not found - countdown will not be displayed");
                }
            }
        }

        private void D(string msg)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UnityEngine.Debug.Log($"[SceneManager] {msg}", this);
#endif
        }
    }
}
