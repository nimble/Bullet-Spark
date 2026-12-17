using System.Collections.Generic;
using UnityEngine;

namespace BulletSpark
{
    public sealed class RelayGame : MonoBehaviour
    {
        [Header("Original geometry and shaders included in this scene")]
        [SerializeField] TextAsset deckModel, droneModel, gauntletModel;
        [SerializeField] Shader prism, afterglow;

        static readonly Vector3 Spawn = new Vector3(0,0,-14);
        static readonly Vector3[] Stations =
        {
            new Vector3(0,1.65f,-3.2f), new Vector3(6.4f,2,-5), new Vector3(-6.4f,2,-5),
            new Vector3(-4.5f,2.5f,7), new Vector3(4.5f,2.5f,7)
        };
        const int DeckMask = 1 << 0;
        const string BestKey = "relay.best.v1";
        const string FireDragKey = "relay.fireDragLooks.v1";

        sealed class Drone
        {
            public Transform Body, Bubble;
            public Material Finish;
            public Vector3 Drift;
            public float Rest, Next, Flare;
            public int Life;
        }
        sealed class Glint
        {
            public Transform Node;
            public Vector3 Speed;
            public float Time;
        }

        readonly Drone[] drones = new Drone[Stations.Length];
        readonly Glint[] glints = new Glint[24];
        readonly List<Object> owned = new List<Object>();
        readonly RunState run = new RunState();
        DeckControls controls;
        CharacterController pilot;
        Camera eye;
        Transform cuff, beam;
        AudioSource audioOut;
        AudioClip zap, ping, burst, alert, start;
        PulseHud hud;
        Frame frame;
        Phase phase;
        Material originalSky;
        bool sound, fireDragLooks;
        int best, sensitivity, points, sparkIndex;
        float yaw, pitch, step, elapsed, hit, hurt, popup, flash;
        Vector3 velocity;

        T Own<T>(T asset) where T : Object
        {
            owned.Add(asset);
            return asset;
        }

        static Transform Node(string label, Transform parent)
        {
            Transform node = new GameObject(label).transform;
            node.SetParent(parent, false);
            return node;
        }

        static Transform Model(string label, Transform parent, Mesh mesh, Material paint)
        {
            var node = Node(label,parent);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return node;
        }

        void Awake()
        {
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
                Application.targetFrameRate = 60;
            }
            best = PlayerPrefs.GetInt(BestKey,0);
            sensitivity = Mathf.Clamp(PlayerPrefs.GetInt("relay.look",100),50,200);
            sound = PlayerPrefs.GetInt("relay.sound",1) != 0;
            fireDragLooks = PlayerPrefs.GetInt(FireDragKey,1) != 0;
            frame = ViewFrame();
            controls = new DeckControls();
            hud = new PulseHud();
            originalSky = RenderSettings.skybox;
            RenderSettings.skybox = Own(new Material(afterglow));
            var deckPaint = Own(new Material(prism));
            var deck = Node("Skyline Relay",transform);
            Model("Deck panels",deck,Own(Forms.Read(deckModel,deck.gameObject)),deckPaint);

            pilot = Node("Pilot",transform).gameObject.AddComponent<CharacterController>();
            pilot.gameObject.layer = 2; // Ignore Raycast: our static world queries only use layer 0.
            pilot.height = 1.82f;
            pilot.center = new Vector3(0,.91f,0);
            pilot.radius = .39f;
            pilot.stepOffset = .15f;
            pilot.minMoveDistance = 0;
            eye = Node("Relay Camera",pilot.transform).gameObject.AddComponent<Camera>();
            eye.tag = "MainCamera";
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.fieldOfView = 62;
            eye.nearClipPlane = .045f;
            eye.farClipPlane = 150;
            eye.transform.localPosition = Vector3.up*1.65f;
            eye.gameObject.AddComponent<AudioListener>();
            audioOut = eye.gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake = false;
            zap = Tone(760,140,.125f);
            ping = Tone(900,1490,.065f);
            burst = Tone(580,1890,.24f);
            alert = Tone(220,65,.29f);
            start = Tone(360,820,.2f);
            var shell = Own(new Material(prism));
            shell.SetFloat("_View",1);
            cuff = Model("Pulse gauntlet",eye.transform,Own(Forms.Read(gauntletModel)),shell);
            beam = Model("Pulse streak",transform,Own(Forms.Effect("+90FEFF",false)),deckPaint);
            var enemyShape = Own(Forms.Read(droneModel));
            var orb = Own(Forms.Effect("+FF526B",true));
            for (int i=0; i<drones.Length; i++)
            {
                var drone = drones[i] = new Drone();
                drone.Finish = Own(new Material(prism));
                drone.Body = Model("Relay drone "+(i+1), transform, enemyShape, drone.Finish);
                drone.Bubble = Model("Static bubble "+(i+1),transform,orb,deckPaint);
                drone.Bubble.localScale = Vector3.one*.56f;
            }
            var chip = Own(Forms.Effect("+FFCA55",false));
            for (int i=0; i<glints.Length; ++i)
                glints[i] = new Glint { Node = Model("Glint",transform,chip,deckPaint) };
            ResetWorld();
            SetPhase(Phase.Title);
        }

        AudioClip Tone(float from, float to, float length)
        {
            const int rate = 22050;
            int count = (int)(rate*length);
            var clip = Own(AudioClip.Create("Relay tone",count,1,rate,false));
            var data = new float[count];
            float angle = 0;
            for (int i=0; i<count; ++i)
            {
                float t = (float)i/count;
                angle += Mathf.Lerp(from,to,t)*Mathf.PI*2/rate;
                data[i] = .28f * Mathf.Min(1,t*40) * (1-t) * (Mathf.Sin(angle) + .21f*Mathf.Sin(angle*2));
            }
            clip.SetData(data,0);
            return clip;
        }

        void Play(AudioClip clip)
        {
            if (sound) audioOut.PlayOneShot(clip);
        }

        void ResetWorld()
        {
            run.Reset();
            pilot.enabled = false;
            pilot.transform.SetPositionAndRotation(Spawn,Quaternion.identity);
            pilot.enabled = true;
            eye.transform.localRotation = Quaternion.identity;
            eye.transform.localPosition = Vector3.up*1.65f;
            velocity = Vector3.zero;
            elapsed = yaw = pitch = step = hit = hurt = popup = flash = 0;
            cuff.localPosition = Vector3.zero;
            beam.gameObject.SetActive(false);
            foreach (var g in glints)
            {
                g.Time = 0;
                g.Node.gameObject.SetActive(false);
            }
            for (int i=0; i<drones.Length; ++i)
            {
                var d = drones[i];
                d.Body.gameObject.SetActive(true);
                d.Bubble.gameObject.SetActive(false);
                d.Body.position = Stations[i];
                d.Body.rotation = Quaternion.identity;
                d.Body.localScale = Vector3.one;
                d.Life = 3;
                d.Rest = d.Flare = 0;
                d.Next = 3 + 1.6f*i;
                d.Finish.SetFloat("_Flash",0);
            }
        }

        void SetPhase(Phase state)
        {
            phase = state;
            controls.Release();
            bool playing = state == Phase.Playing;
            cuff.gameObject.SetActive(playing);
            bool lockMouse = playing && !controls.TouchMode;
            Cursor.lockState = lockMouse ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockMouse;
            if (!playing)
            {
                beam.gameObject.SetActive(false);
                audioOut.Stop();
            }
            if (state == Phase.Result && run.Score > best)
            {
                best = run.Score;
                PlayerPrefs.SetInt(BestKey,best);
                PlayerPrefs.Save();
            }
        }

        static Frame ViewFrame()
        {
            var safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1)
                safe = new Rect(0,0,Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height));
            return new Frame(safe);
        }

        void Update()
        {
            frame = ViewFrame();
            var action = controls.Read(frame, phase == Phase.Playing, fireDragLooks);
            if (action != Command.None)
            {
                switch (action)
                {
                    case Command.Pause: SetPhase(Phase.Paused); break;
                    case Command.Play:
                        if (phase != Phase.Paused) ResetWorld();
                        SetPhase(Phase.Playing);
                        Play(start);
                        break;
                    case Command.Slower:
                    case Command.Faster:
                        sensitivity = Mathf.Clamp(sensitivity+(action==Command.Faster ? 10 : -10),50,200);
                        PlayerPrefs.SetInt("relay.look",sensitivity);
                        break;
                    case Command.Sound:
                        sound = !sound;
                        PlayerPrefs.SetInt("relay.sound", sound ? 1 : 0);
                        Play(ping);
                        break;
                    case Command.FireDrag:
                        fireDragLooks = !fireDragLooks;
                        PlayerPrefs.SetInt(FireDragKey,fireDragLooks ? 1 : 0);
                        PlayerPrefs.Save();
                        Play(ping);
                        break;
                }
                return;
            }
            if (phase == Phase.Title)
            {
                float t = Time.unscaledTime;
                eye.transform.localRotation = Quaternion.Euler(-6,-15 + 3*Mathf.Sin(t*.3f),0);
                for (int i=0; i<drones.Length; ++i)
                    drones[i].Body.position = Stations[i]+Vector3.up*(.16f*Mathf.Sin(t*1.7f+i));
                return;
            }
            if (phase != Phase.Playing) return;
            float dt = Mathf.Min(Time.deltaTime,.1f);
            elapsed += dt;
            run.Step(dt);
            if (run.Over) { SetPhase(Phase.Result); return; }

            hit = Mathf.Max(0,hit-dt);
            hurt = Mathf.Max(0,hurt-3.6f*dt);
            popup = Mathf.Max(0,popup-1.95f*dt);
            flash = Mathf.Max(0,flash-12*dt);
            if (flash <= .28f && beam.gameObject.activeSelf) beam.gameObject.SetActive(false);
            Move(dt);
            for (int i=0; i<drones.Length; ++i) TickDrone(i,dt);
            if (run.Over) { SetPhase(Phase.Result); return; }
            if (controls.Firing && run.Pulse()) Pulse();
            TickGlints(dt);
            cuff.localPosition = new Vector3(.009f*Mathf.Sin(step),.007f*Mathf.Sin(step*2),-.036f*flash);
        }

        void Move(float dt)
        {
            Vector2 look = controls.Look * (sensitivity * .01f);
            yaw = Mathf.Repeat(yaw+look.x,360);
            pitch = Mathf.Clamp(pitch-look.y,-72,72);
            pilot.transform.rotation = Quaternion.Euler(0,yaw,0);
            eye.transform.localRotation = Quaternion.Euler(pitch,0,0);
            var move = controls.Movement;
            var target = pilot.transform.TransformDirection(new Vector3(move.x,0,move.y))*6.7f;
            velocity = Vector3.MoveTowards(velocity,target,48*dt);
            // The sealed arena is planar, without ramps or jumps.
            pilot.Move(velocity*dt);
            step += velocity.magnitude*dt*1.65f;
        }

        void TickDrone(int i, float dt)
        {
            Drone d = drones[i];
            if (d.Bubble.gameObject.activeSelf)
            {
                Vector3 from = d.Bubble.position;
                Vector3 to = from + d.Drift*dt;
                if (Physics.Linecast(from,to,DeckMask) || to.y < 0 || (to-Stations[i]).sqrMagnitude > 48*48)
                    d.Bubble.gameObject.SetActive(false);
                else
                {
                    d.Bubble.position = to;
                    Vector3 body = pilot.transform.position;
                    if ((to - (body + Vector3.up*Mathf.Clamp(to.y,.45f,1.5f))).sqrMagnitude < .67f*.67f)
                    {
                        d.Bubble.gameObject.SetActive(false);
                        if (run.Disrupt()) { hurt = 1; Play(alert); }
                    }
                }
            }
            if (d.Rest > 0)
            {
                d.Rest -= dt;
                if (d.Rest > 0) return;
                d.Life = 3;
                d.Next = 2.4f;
                d.Body.gameObject.SetActive(true);
            }
            float t = Mathf.Max(0,elapsed-1.2f);
            float phaseT = t * (.87f + i*.087f);
            d.Body.position = Stations[i] + new Vector3(1.52f*Mathf.Sin(phaseT), .37f*Mathf.Sin(phaseT*1.48f), .42f*Mathf.Sin(phaseT*.73f));
            Vector3 away = d.Body.position-eye.transform.position;
            if (away.sqrMagnitude > .001f) d.Body.rotation = Quaternion.LookRotation(away);
            d.Flare = Mathf.Max(0,d.Flare-8*dt);
            d.Next -= dt;
            bool charged = d.Next<.65f;
            float blink = charged ? .18f+.14f*Mathf.Cos(t*23) : 0;
            d.Finish.SetFloat("_Flash",Mathf.Max(d.Flare,blink));
            d.Body.localScale = Vector3.one * (1 + blink*.37f);
            if (d.Next>0 || d.Bubble.gameObject.activeSelf) return;
            var destination = pilot.transform.position + Vector3.up*1.16f;
            if ((destination-d.Body.position).sqrMagnitude < 9 || Physics.Linecast(d.Body.position,destination,DeckMask))
            {
                d.Next = 1.2f;
                return;
            }
            d.Bubble.gameObject.SetActive(true);
            d.Bubble.position = d.Body.position;
            d.Drift = (destination-d.Body.position).normalized*(5+3*run.Progress);
            d.Next = 9f - 3f*run.Progress + i*.23f;
        }

        void Pulse()
        {
            flash = 1;
            Play(zap);
            var origin = eye.transform.position;
            var direction = eye.transform.forward;
            float end = Physics.Raycast(origin,direction,out RaycastHit wall,72f,DeckMask) ? wall.distance : 72f;
            Drone target = null;
            foreach (var d in drones)
            {
                if (d.Rest>0) continue;
                Vector3 delta = d.Body.position-origin;
                float depth = Vector3.Dot(delta,direction);
                if (depth<=0 || depth>=end || (delta-depth*direction).sqrMagnitude > .86f*.86f) continue;
                target = d;
                end = depth;
            }
            Vector3 startPoint = cuff.TransformPoint(new Vector3(.186f,-.176f,.745f));
            Vector3 impact = origin + direction*end;
            Vector3 path = impact-startPoint;
            beam.gameObject.SetActive(true);
            beam.position = (startPoint+impact)*.5f;
            beam.rotation = Quaternion.LookRotation(path);
            beam.localScale = new Vector3(.029f,.029f,path.magnitude);
            if (target == null) return;
            hit = .13f;
            target.Flare = 1;
            target.Life--;
            int bonus = run.Hit(target.Life<=0);
            Scatter(impact, target.Life<=0 ? 13 : 4);
            if (target.Life>0) { Play(ping); return; }
            points = bonus;
            popup = 1;
            target.Body.gameObject.SetActive(false);
            target.Rest = 2.5f - run.Progress;
            Play(burst);
        }

        void Scatter(Vector3 at, int count)
        {
            for (int i=0; i<count; ++i)
            {
                var g = glints[sparkIndex];
                sparkIndex = (sparkIndex+1)%glints.Length;
                g.Node.gameObject.SetActive(true);
                g.Node.position = at;
                g.Speed = Random.onUnitSphere*Random.Range(2f,5f);
                g.Node.rotation = Random.rotation;
                g.Time = .34f;
            }
        }

        void TickGlints(float dt)
        {
            foreach (var g in glints)
            {
                if (g.Time<=0) continue;
                g.Time -= dt;
                if (g.Time<=0) { g.Node.gameObject.SetActive(false); continue; }
                g.Node.position += g.Speed*dt;
                g.Node.localScale = new Vector3(.24f,.24f,.66f)*g.Time;
                g.Speed += Vector3.down*(dt*9);
            }
        }

        void OnEnable() => UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
        void OnDisable() => UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
        void OnGUI() => hud?.Paint(frame,phase,run,controls,best,sensitivity,sound,fireDragLooks,hit,hurt,points,popup);
        void OnApplicationFocus(bool focused)
        {
            if (!focused && phase==Phase.Playing) SetPhase(Phase.Paused);
        }
        void OnApplicationPause(bool suspended)
        {
            if (suspended && phase==Phase.Playing) SetPhase(Phase.Paused);
        }
        void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RenderSettings.skybox = originalSky;
            hud?.Dispose();
            foreach (Object asset in owned) if (asset) Destroy(asset);
        }
    }
}
