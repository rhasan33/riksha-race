using System.Collections.Generic;
using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The one component in the scene. Builds the street and models, runs the
    /// <see cref="RaceSession"/> (stage menu, races against rival rickshaws, results) and
    /// keeps the 3D views in step with it.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public MaterialLibrary materials;

        [Tooltip("Optional real 3D models; anything missing uses the built-in models.")]
        public ModelLibrary realModels;

        [Tooltip("One clip per Sfx value, in enum order: Bell, Horn, Crash, Jump, Repair, GameOver.")]
        public AudioClip[] soundEffects;

        public AudioClip music;

        private RaceSession session;
        private Race viewedRace;
        private readonly GameWorld idleWorld = new GameWorld();
        private GameWorld viewedWorld;
        private Models models;
        private Street street;
        private Crowd crowd;
        private Herd herd;
        private RivalPack rivals;
        private CameraRig cameraRig;
        private Effects effects;
        private RickshawModel rickshaw;
        private RaceHud hud;
        private AudioSource sfxSource;
        private readonly SwipeDetector swipes = new SwipeDetector();
        private readonly HashSet<int> pedalFingers = new HashSet<int>();
        private int swipeFinger = -1;
        private bool mouseOnPedal;

        /// <summary>Holds the pedal down without a touch, for demos and automated captures.</summary>
        [System.NonSerialized] public bool HoldPedal;
        private readonly Dictionary<Obstacle, GameObject> views = new Dictionary<Obstacle, GameObject>();
        private readonly Dictionary<ObstacleKind, Stack<GameObject>> pool = new Dictionary<ObstacleKind, Stack<GameObject>>();
        private readonly List<Obstacle> stale = new List<Obstacle>();
        private Transform traffic;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            models = new Models(materials, realModels);
            street = new Street(materials, transform, realModels);
            crowd = new Crowd(realModels, street, transform);
            herd = new Herd(realModels, transform);
            rivals = new RivalPack(models, materials, transform);
            traffic = Parts.Group("Traffic", transform).transform;
            rickshaw = models.Rickshaw(transform);
            effects = new Effects(materials, transform);
            cameraRig = new CameraRig(Camera.main);
            hud = gameObject.AddComponent<RaceHud>();

            sfxSource = gameObject.AddComponent<AudioSource>();
            var musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.volume = 0.35f;
            if (music != null) musicSource.Play();

            session = new RaceSession(new StageProgress(new PlayerPrefsStageStore()));
            hud.Session = session;
        }

        private void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            ReadInput();

            var frame = session.Update(dt);
            hud.OnFrame(frame);
            foreach (var sfx in frame.Sounds) Play(sfx);
            if (World != viewedWorld || session.Race != viewedRace) ResetViews();
            SyncViews(dt);
            foreach (var e in frame.WorldEvents) React(e);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) session?.Pause();
        }

        /// <summary>
        /// Fingers on the pedal buttons hold the throttle or brake for as long as they stay down;
        /// any other finger swipes to steer and jump, and taps the HUD's buttons.
        /// </summary>
        private void ReadInput()
        {
            var gas = false;
            var brake = false;
            for (var i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (Racing && hud.PedalAt(t.position) != Pedal.None) pedalFingers.Add(t.fingerId);
                    else if (swipeFinger < 0)
                    {
                        swipeFinger = t.fingerId;
                        swipes.TouchDown(t.position.x, t.position.y, Time.unscaledTime);
                    }
                }

                var ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (pedalFingers.Contains(t.fingerId))
                {
                    // sliding a thumb from one pedal to the other swaps them
                    var pedal = hud.PedalAt(t.position);
                    if (!ended) { gas |= pedal == Pedal.Accelerate; brake |= pedal == Pedal.Brake; }
                    if (ended) pedalFingers.Remove(t.fingerId);
                    continue;
                }

                if (t.fingerId != swipeFinger || !ended) continue;
                swipeFinger = -1;
                if (t.phase == TouchPhase.Canceled || hud.TapAt(t.position)) continue;
                var action = swipes.TouchUp(t.position.x, t.position.y, Time.unscaledTime, Screen.width);
                if (action.HasValue) session.Input(action.Value);
            }

            if (Input.touchCount == 0)
            {
                pedalFingers.Clear();
                swipeFinger = -1;
                var mouse = (Vector2)Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) mouseOnPedal = Racing && hud.PedalAt(mouse) != Pedal.None;
                if (Input.GetMouseButton(0) && mouseOnPedal)
                {
                    var pedal = hud.PedalAt(mouse);
                    gas |= pedal == Pedal.Accelerate;
                    brake |= pedal == Pedal.Brake;
                }
                else if (Input.GetMouseButtonDown(0)) swipes.TouchDown(mouse.x, mouse.y, Time.unscaledTime);
                else if (Input.GetMouseButtonUp(0) && !mouseOnPedal && !hud.TapAt(mouse))
                {
                    var action = swipes.TouchUp(mouse.x, mouse.y, Time.unscaledTime, Screen.width);
                    if (action.HasValue) session.Input(action.Value);
                }
            }

            // keyboard: W or up to pedal, S or down to brake, space to jump
            gas |= Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || HoldPedal;
            brake |= Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            session.SetPedals(gas, brake);

            // Escape is also the Android back button.
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) session.TogglePause();
            if (Input.GetKeyDown(KeyCode.Return) && !session.NextStage()) session.Start();
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) session.Input(PlayerAction.SteerLeft);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) session.Input(PlayerAction.SteerRight);
            if (Input.GetKeyDown(KeyCode.Space)) session.Input(PlayerAction.Jump);
        }

        /// <summary>The world on screen: the race's, or an empty road behind the stage menu.</summary>
        private GameWorld World => session.Race?.World ?? idleWorld;

        private bool Racing => session.Flow == RaceFlow.Racing;

        private void ResetViews()
        {
            foreach (var pair in views) Release(pair.Key.Kind, pair.Value);
            views.Clear();
            street.Reset();
            crowd.Reset();
            herd.Reset();
            effects.Clear();
            cameraRig.Reset();
            viewedWorld = World;
            viewedRace = session.Race;
            rivals.Begin(session.Race);
        }

        private void SyncViews(float dt)
        {
            var world = World;
            var r = world.Rickshaw;
            var z = world.Distance;

            rickshaw.transform.position = new Vector3(Street.LaneX(r.LanePosition), 0, z - Tuning.RickshawLength / 2f);
            var lean = r.Lane - r.LanePosition;
            var blink = r.IsInvulnerable && !r.IsWrecked && Mathf.FloorToInt(r.InvulnerableFor * 14f) % 2 == 1;
            var pedalling = Racing ? world.Speed : 0f;
            rickshaw.Sprint = Racing && world.Accelerating ? 1f : 0f;
            rickshaw.Braking = Racing && world.Braking ? 1f : 0f;
            rickshaw.Animate(pedalling, r.Height, lean, r.IsWrecked, !blink, dt);
            if (Racing && world.Braking && r.Height <= 0f)
            {
                var back = rickshaw.transform.position + new Vector3(0, 0.1f, 0.4f);
                effects.BrakeDust(back + Vector3.left * 0.6f, back + Vector3.right * 0.6f, Mathf.Clamp01(world.Speed / 12f), dt);
            }

            stale.Clear();
            foreach (var pair in views)
                if (!Contains(world.Obstacles, pair.Key)) stale.Add(pair.Key);
            foreach (var o in stale)
            {
                Release(o.Kind, views[o]);
                views.Remove(o);
            }

            foreach (var o in world.Obstacles)
            {
                if (!views.TryGetValue(o, out var view))
                {
                    view = Acquire(o.Kind);
                    views[o] = view;
                }

                view.transform.position = new Vector3(Street.LaneX(o.Lane), 0, z + o.X);
                // collected pickups vanish; hit things stay where they are
                view.SetActive(!(o.Consumed && o.Spec.IsPickup));
            }

            street.Follow(z);
            crowd.Update(z, Racing ? world.Speed : 0f, dt);
            herd.Update(z, Racing ? world.Speed : 0f, dt);
            if (rivals.Update(z, Street.LaneX(r.LanePosition), dt)) Play(Sfx.Bell);
            var speedFraction = Mathf.InverseLerp(Tuning.StartSpeed, Tuning.MaxSpeed, world.Speed);
            cameraRig.Follow(new Vector3(Street.LaneX(r.LanePosition), 0, z), speedFraction, dt);
            if (Racing) effects.SpeedLines(Camera.main.transform, speedFraction, world.Speed, dt);
            effects.Smoke(rickshaw.transform.position + new Vector3(0, 1.2f + r.Height, 0), r.DamageFraction, dt);
        }

        private static bool Contains(IReadOnlyList<Obstacle> list, Obstacle o)
        {
            for (var i = 0; i < list.Count; i++)
                if (ReferenceEquals(list[i], o)) return true;
            return false;
        }

        private GameObject Acquire(ObstacleKind kind)
        {
            if (pool.TryGetValue(kind, out var stack) && stack.Count > 0)
            {
                var go = stack.Pop();
                go.SetActive(true);
                return go;
            }

            return models.Build(kind, traffic);
        }

        private void Release(ObstacleKind kind, GameObject go)
        {
            go.SetActive(false);
            if (!pool.TryGetValue(kind, out var stack)) pool[kind] = stack = new Stack<GameObject>();
            stack.Push(go);
        }

        private void React(GameEvent e)
        {
            var at = rickshaw.transform.position + new Vector3(0, 1f, Tuning.RickshawLength);
            switch (e.Type)
            {
                case GameEventType.Hit when e.Kind == ObstacleKind.Puddle || e.Kind == ObstacleKind.Pothole:
                    // water: a splash from each wheel as it runs through, the front one first
                    cameraRig.AddShake(ObstacleSpec.Of(e.Kind).Damage / 80f);
                    var strength = Mathf.Clamp01(World.Speed / 14f);
                    var wheels = rickshaw.transform.position;
                    effects.Splash(wheels + new Vector3(0, 0.15f, Tuning.RickshawLength * 0.9f), strength);
                    effects.Splash(wheels + new Vector3(-0.6f, 0.15f, 0.45f), strength);
                    effects.Splash(wheels + new Vector3(0.6f, 0.15f, 0.45f), strength);
                    Vibrate();
                    break;
                case GameEventType.Hit:
                    cameraRig.AddShake(ObstacleSpec.Of(e.Kind).Damage / 50f);
                    effects.Sparks(at, 30);
                    Vibrate();
                    break;
                case GameEventType.Wrecked:
                    cameraRig.AddShake(1f);
                    effects.Sparks(at, 80);
                    Vibrate();
                    break;
            }
        }

        private static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        private void Play(Sfx sfx)
        {
            var i = (int)sfx;
            if (soundEffects == null || i >= soundEffects.Length || soundEffects[i] == null) return;
            var volume = sfx == Sfx.Horn ? 0.5f : sfx == Sfx.Bell ? 0.4f : 0.85f;
            sfxSource.PlayOneShot(soundEffects[i], volume);
        }
    }
}
