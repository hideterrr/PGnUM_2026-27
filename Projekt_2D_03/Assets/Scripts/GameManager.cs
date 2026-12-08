using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Central game loop controller:
    /// - Starts/restarts randomized 2D levels via LevelGenerator
    /// - Tracks timer, collected Golden Fish, lives, and Best Time in PlayerPrefs
    /// - Handles Win and Game Over states
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private LevelGenerator levelGenerator;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private CameraFollow2D cameraFollow;
        [SerializeField] private GameHUD hud;

        [Header("HUD Sprites")]
        [SerializeField] private Sprite heartSprite;
        [SerializeField] private Sprite fishSprite;

        [Header("Rules")]
        [SerializeField] private int maxLives = 3;

        private const string BestTimeKey = "ArcticPenguin_BestTime";

        private AudioSource _audioSource;
        private int _lives;
        private int _collected;
        private int _totalResources;
        private float _elapsedTime;
        private float _bestTime;
        private bool _isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            _bestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
            if (hud != null)
            {
                hud.Initialize(heartSprite, fishSprite, StartNewRun, player);
            }
            StartNewRun();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                StartNewRun();
                return;
            }

            if (!_isPlaying) return;

            _elapsedTime += Time.deltaTime;
            if (hud != null)
            {
                hud.UpdateTimer(_elapsedTime, _bestTime);
                if (player != null && levelGenerator != null)
                {
                    hud.UpdateMinimap(levelGenerator, player.transform.position);
                }
            }
        }

        public void StartNewRun()
        {
            _lives = maxLives;
            _collected = 0;
            _elapsedTime = 0f;
            _isPlaying = true;

            if (levelGenerator != null)
            {
                _totalResources = levelGenerator.GenerateLevel();
            }

            if (player != null && levelGenerator != null)
            {
                player.ResetState(levelGenerator.SafeSpawnPosition);
            }

            if (cameraFollow != null && levelGenerator != null)
            {
                cameraFollow.SetMapSize(levelGenerator.MapWidth, levelGenerator.MapHeight);
                if (player != null)
                {
                    cameraFollow.SetTarget(player.transform);
                }
            }

            if (hud != null)
            {
                hud.HideEndPanel();
                hud.SetJoystickVisible(true);
                hud.UpdateLives(_lives, maxLives);
                hud.UpdateFishCount(_collected, _totalResources);
                hud.UpdateTimer(_elapsedTime, _bestTime);
                hud.BuildMinimapBase(levelGenerator);
                if (player != null)
                {
                    hud.UpdateMinimap(levelGenerator, player.transform.position);
                }
            }
        }

        public void CollectResource(GameObject fishObj)
        {
            if (!_isPlaying) return;

            _collected++;
            SoundFX.PlayCollect(_audioSource);

            if (hud != null)
            {
                hud.UpdateFishCount(_collected, _totalResources);
            }

            if (_collected >= _totalResources)
            {
                WinGame();
            }
        }

        public void HandleHazardHit()
        {
            if (!_isPlaying || player == null || player.IsInvulnerable) return;

            _lives = Mathf.Max(0, _lives - 1);
            SoundFX.PlayHurt(_audioSource);

            if (hud != null)
            {
                hud.UpdateLives(_lives, maxLives);
            }

            bool isGameOver = _lives <= 0;
            Vector3 safePos = levelGenerator != null ? levelGenerator.SafeSpawnPosition : Vector3.zero;
            player.PlayHitAndRespawn(safePos, isGameOver);

            if (isGameOver)
            {
                LoseGame();
            }
        }

        private void WinGame()
        {
            _isPlaying = false;
            if (player != null) player.SetCanMove(false);

            if (_bestTime <= 0f || _elapsedTime < _bestTime)
            {
                _bestTime = _elapsedTime;
                PlayerPrefs.SetFloat(BestTimeKey, _bestTime);
                PlayerPrefs.Save();
            }

            SoundFX.PlayWin(_audioSource);
            if (hud != null)
            {
                hud.SetJoystickVisible(false);
                hud.UpdateTimer(_elapsedTime, _bestTime);
                hud.ShowEndPanel(true, _elapsedTime, _bestTime, _collected, _totalResources);
            }
        }

        private void LoseGame()
        {
            _isPlaying = false;
            SoundFX.PlayLose(_audioSource);
            if (hud != null)
            {
                hud.SetJoystickVisible(false);
                hud.ShowEndPanel(false, _elapsedTime, _bestTime, _collected, _totalResources);
            }
        }
    }
}
