using System;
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
        private static readonly Color BackgroundColor = new Color(0.15f, 0.16f, 0.22f);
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
        private LevelBuilder level;
        private PlayerEvolution evolution;
        private LevelUpMenu levelMenu;
        private bool advanceRequested;

        /// <summary>Текущая эпоха.</summary>
        public EraData CurrentEra => run.eras[eraIndex];
        internal int EraNumber => eraIndex + 1;
        internal int EraCount => run.eras.Length;
        internal bool AtTitle { get; private set; }
        internal Sprite TitleSkin => run.eras[0].playerSkins is { Length: > 0 } skins ? skins[0] : null;
        internal float EraStartedAt { get; private set; }
        /// <summary>Подпись участка, в котором находится игрок.</summary>
        public string RoomLabel => level == null || Player == null ? string.Empty :
            level.RoomLabelAt(Player.transform.position.x);
        /// <summary>Здоровье текущего босса.</summary>
        public Health Boss { get; private set; }
        internal PlayerEvolution Evolution => evolution;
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
            gameObject.AddComponent<GameAudio>();
            gameObject.AddComponent<GameHud>();
            levelMenu = gameObject.AddComponent<LevelUpMenu>();
            run = Resources.Load<RunData>("Run");
            if (run == null || run.eras == null || run.eras.Length == 0)
            {
                Debug.LogError("Resources/Run must define at least one era.", this);
                return;
            }
            ShowTitle();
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
            if (AtTitle)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    RestartRun();
                return;
            }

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
            ClearRun();
            AtTitle = false;
            Time.timeScale = 1f;
            worldRoot = new GameObject("Run").transform;
            Player = SpawnPlayer(Vector2.zero);
            BuildEra();
        }

        /// <summary>Завершает текущий забег и возвращает к стартовому экрану.</summary>
        public void ShowTitle()
        {
            ClearRun();
            AtTitle = true;
            Time.timeScale = 0f;
        }

        private void ClearRun()
        {
            Won = false;
            Paused = false;
            advanceRequested = false;
            eraIndex = 0;
            levelMenu.SetOpen(false);
            DamagePopups.Clear();
            if (worldRoot != null)
            {
                worldRoot.gameObject.SetActive(false);
                Destroy(worldRoot.gameObject);
            }
            worldRoot = null;
            eraRoot = null;
            level = null;
            Boss = null;
            Player = null;
            PlayerAttributes = null;
            PlayerWeapon = null;
            evolution = null;
            cameraFollow.SetTarget(null, false);
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }

            if (FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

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
            if (AtTitle || IsFinished || levelMenu.IsOpen)
                return;
            GameAudio.Play("Click");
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
            level = eraRoot.gameObject.AddComponent<LevelBuilder>();
            Vector2 spawn = level.Build(era, out Vector2 bossPoint, out Vector2 exitPoint);

            Player.Teleport(spawn);
            evolution.SetEraSkins(era.playerSkins);
            PlayerWeapon.SetEra(EraNumber);
            EraStartedAt = Time.time;
            if (eraIndex > 0)
            {
                Player.Health.Heal(era.arrivalHealing);
                GameAudio.Play("Gate");
            }
            PlayerWeapon.ProjectileParent = eraRoot;
            level.SpawnEncounters(era, Player.Health);

            LevelExit exit = level.CreateExit(Player.transform, exitPoint);
            exit.Entered += () => advanceRequested = true;
            Boss = EnemyAgent.Spawn(eraRoot, bossPoint, era.boss, Player.Health, bossArena: level.BossArena);
            Boss.Died += () =>
            {
                if (Player.Health.IsDead)
                    return;
                if (eraIndex + 1 < run.eras.Length)
                    exit.Unlock();
                else
                {
                    Won = true;
                    GameAudio.Play("Win");
                    Time.timeScale = 0f;
                }
            };
            cameraFollow.SetTarget(Player.transform, true);
        }

        internal static void FitSprite(Transform visual, Sprite sprite, Vector2 size)
        {
            Vector3 bounds = sprite.bounds.size;
            visual.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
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
            var bodyRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SpriteArt.Load("Gatherer", SpriteFactory.Square);
            FitSprite(visual, bodyRenderer.sprite, new Vector2(1f, 1.62f));
            bodyRenderer.color = bodyRenderer.sprite == SpriteFactory.Square ? PlayerColor : Color.white;
            bodyRenderer.sortingOrder = 2;

            controller.SetVisual(visual);
            go.AddComponent<DamageFlash>().Init(bodyRenderer, controller.Health);
            PlayerAttributes = go.AddComponent<PlayerAttributes>();
            evolution = go.AddComponent<PlayerEvolution>();
            evolution.Init(PlayerAttributes, bodyRenderer);
            controller.Health.Damaged += _ => GameAudio.Play("Hurt");
            PlayerWeapon = go.AddComponent<PlayerWeapon>();
            PlayerWeapon.SetWeaponVisual(visual);
            controller.Health.Died += () =>
            {
                GameAudio.Play("Death");
                levelMenu.SetOpen(false);
                Time.timeScale = 0f;
                PlayerDied?.Invoke();
            };
            return controller;
        }
    }
}
