using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Enemies;
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Level;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.UI;
using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Точка входа: при запуске любой сцены создает камеру, мир, игрока и интерфейс.
    /// Отвечает за перезапуск забега.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        private const float KillHeight = -25f;
        private static readonly Color BackgroundColor = new Color(0.55f, 0.72f, 0.78f);
        private static readonly Color PlayerColor = new Color(0.85f, 0.6f, 0.35f);

        private Transform worldRoot;
        private CameraFollow cameraFollow;

        /// <summary>Единственный экземпляр.</summary>
        public static GameBootstrap Instance { get; private set; }
        /// <summary>Текущий персонаж игрока.</summary>
        public PlayerController Player { get; private set; }
        /// <summary>Атрибуты и уровень текущего персонажа.</summary>
        public PlayerAttributes PlayerAttributes { get; private set; }
        /// <summary>Оружие текущего персонажа.</summary>
        public PlayerWeapon PlayerWeapon { get; private set; }

        /// <summary>Игрок погиб.</summary>
        public event Action PlayerDied;

        private RunData run;
        private int eraIndex;
        private Transform eraRoot;
        private LevelUpMenu levelMenu;
        private bool advanceRequested;

        /// <summary>Текущая эпоха.</summary>
        public EraData CurrentEra => run.eras[eraIndex];
        /// <summary>Здоровье текущего босса.</summary>
        public Health Boss { get; private set; }
        /// <summary>Финальный босс побеждён.</summary>
        public bool Won { get; private set; }
        /// <summary>Открыто меню паузы.</summary>
        public bool Paused { get; private set; }
        /// <summary>Забег окончен.</summary>
        public bool IsFinished => Won || (Player != null && Player.Health.IsDead);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null || FindAnyObjectByType<GameBootstrap>() != null)
                return;
            new GameObject("[Game]").AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SetupCamera();
            gameObject.AddComponent<GameHud>();
            levelMenu = gameObject.AddComponent<LevelUpMenu>();
            run = Resources.Load<RunData>("Run");
            if (run == null || run.eras == null || run.eras.Length == 0)
            {
                Debug.LogError("Resources/Run must define at least one era.", this);
                return;
            }
            RestartRun();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (Player == null)
                return;

            if (!IsFinished && Player.transform.position.y < KillHeight)
                Player.Health.Kill();

            if (IsFinished)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    RestartRun();
                return;
            }

            if (advanceRequested)
            {
                advanceRequested = false;
                eraIndex++;
                BuildEra();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (levelMenu.IsOpen)
                    levelMenu.SetOpen(false);
                else
                    SetPaused(!Paused);
            }
            else if (!Paused && Input.GetKeyDown(KeyCode.Tab))
                levelMenu.SetOpen(!levelMenu.IsOpen);
        }

        /// <summary>Начинает забег заново: пересоздает мир и игрока.</summary>
        public void RestartRun()
        {
            Won = false;
            Paused = false;
            advanceRequested = false;
            levelMenu.SetOpen(false);
            Time.timeScale = 1f;
            eraIndex = 0;
            DamagePopups.Clear();
            if (worldRoot != null)
            {
                worldRoot.gameObject.SetActive(false);
                Destroy(worldRoot.gameObject);
            }
            worldRoot = new GameObject("Run").transform;
            eraRoot = null;
            Player = SpawnPlayer(Vector2.zero);
            BuildEra();
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;

            cameraFollow = cam.GetComponent<CameraFollow>();
            if (cameraFollow == null)
                cameraFollow = cam.gameObject.AddComponent<CameraFollow>();
        }

        /// <summary>Открывает или закрывает меню паузы.</summary>
        public void SetPaused(bool paused)
        {
            if (IsFinished || levelMenu.IsOpen)
                return;
            Paused = paused;
            Time.timeScale = Paused ? 0f : 1f;
        }

        private void BuildEra()
        {
            if (eraRoot != null)
            {
                eraRoot.gameObject.SetActive(false);
                Destroy(eraRoot.gameObject);
            }
            DamagePopups.Clear();
            EraData era = CurrentEra;
            eraRoot = new GameObject(era.displayName).transform;
            eraRoot.SetParent(worldRoot, false);
            var builder = eraRoot.gameObject.AddComponent<LevelBuilder>();
            var enemyMarkers = new List<Vector2>();
            Vector2 spawn = builder.Build(era, enemyMarkers, out Vector2 bossPoint, out Vector2 exitPoint);

            Player.Teleport(spawn);
            PlayerWeapon.ProjectileParent = eraRoot;
            for (int i = 0; i < enemyMarkers.Count; i++)
                EnemyAgent.Spawn(eraRoot, enemyMarkers[i], era.enemies[i % era.enemies.Length], Player.Health);

            LevelExit exit = builder.CreateExit(Player.transform, exitPoint);
            exit.Entered += () => advanceRequested = true;
            Boss = EnemyAgent.Spawn(eraRoot, bossPoint, era.boss, Player.Health);
            Boss.Died += () =>
            {
                if (Player.Health.IsDead)
                    return;
                if (eraIndex + 1 < run.eras.Length)
                    exit.Unlock();
                else
                {
                    Won = true;
                    Time.timeScale = 0f;
                }
            };
            cameraFollow.SetTarget(Player.transform, true);
        }

        private PlayerController SpawnPlayer(Vector2 position)
        {
            var go = new GameObject("Player") { tag = "Player" };
            go.transform.SetParent(worldRoot, false);
            go.transform.position = position;

            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.8f, 1.6f);
            capsule.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

            var controller = go.AddComponent<PlayerController>();

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            visual.localScale = new Vector3(0.8f, 1.6f, 1f);
            var bodyRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SpriteFactory.Square;
            bodyRenderer.color = PlayerColor;

            // Глаз показывает, куда смотрит персонаж
            var eye = new GameObject("Eye").transform;
            eye.SetParent(visual, false);
            eye.localPosition = new Vector3(0.25f, 0.3f, 0f);
            eye.localScale = new Vector3(0.2f, 0.1f, 1f);
            var eyeRenderer = eye.gameObject.AddComponent<SpriteRenderer>();
            eyeRenderer.sprite = SpriteFactory.Square;
            eyeRenderer.color = Color.black;
            eyeRenderer.sortingOrder = 1;

            controller.SetVisual(visual);
            go.AddComponent<DamageFlash>().Init(bodyRenderer, controller.Health);
            PlayerAttributes = go.AddComponent<PlayerAttributes>();
            PlayerWeapon = go.AddComponent<PlayerWeapon>();
            controller.Health.Died += () =>
            {
                levelMenu.SetOpen(false);
                Time.timeScale = 0f;
                PlayerDied?.Invoke();
            };
            return controller;
        }
    }
}
