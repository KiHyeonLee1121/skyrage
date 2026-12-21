using UnityEngine;
using UnityEngine.Rendering;

namespace Skyrage
{
    [DisallowMultipleComponent]
    public sealed class SkyFlight : MonoBehaviour
    {
        [SerializeField] Shader cabinShader = null;
        FlightModel flight = new FlightModel();
        CabinArt art;
        Transform ship;
        Camera view;
        CabinSound soundscape;
        float yaw, pitch, clock, shake;
        bool started, paused, exterior, wasFalling;
        GUIStyle small, title, accent;

        void Awake()
        {
            if (!cabinShader || !GraphicsSettings.currentRenderPipeline)
            {
                Debug.LogError("Open the project in Unity 6, run SKYRAGE > Prepare flight, then enter Play again.");
                enabled = false;
                return;
            }

            ship = new GameObject("Marigold").transform;
            ship.SetParent(transform, false);
            art = new CabinArt(transform, ship, cabinShader);
            view = new GameObject("Pilot view").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();
            view.nearClipPlane = .045f;
            view.farClipPlane = 1300;
            view.fieldOfView = 74;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.46f, .71f, .87f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = view.backgroundColor;
            RenderSettings.fogDensity = .0031f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.58f, .62f, .68f);
            var sun = new GameObject("Afternoon sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(31, -56, 0);
            sun.type = LightType.Directional;
            sun.color = new Color(1, .86f, .68f);
            sun.intensity = 1.24f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            soundscape = gameObject.AddComponent<CabinSound>();
            Pose(0);
        }

        static int Key(KeyCode key) => Input.GetKey(key) ? 1 : 0;

        void Pause(bool value)
        {
            paused = value;
            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
            soundscape.Muted = value;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && started) Pause(true);
        }

        void Update()
        {
            float dt = Mathf.Min(1f, Time.deltaTime);
            if (!started)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
                {
                    started = true;
                    Pause(false);
                }
                else
                {
                    clock += dt;
                    flight.Step(dt, 0, 0, 0, 0);
                    Pose(dt);
                    return;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape)) Pause(!paused);
            if (paused)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return)) Pause(false);
                return;
            }
            clock += dt;
            if (Input.GetKeyDown(KeyCode.V) && !flight.Falling) exterior = !exterior;
            if (!exterior)
            {
                yaw = (yaw + Input.GetAxisRaw("Mouse X") * 2.1f) % 360;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.1f, -82, 83);
                if (Input.GetKeyDown(KeyCode.E) && flight.ToggleHelm()) yaw = pitch = 0;
                if (Input.GetKeyDown(KeyCode.F) && !flight.Falling)
                {
                    yaw = Mathf.Atan2(FlightModel.HalfWidth - flight.X, -flight.Z) * Mathf.Rad2Deg;
                    pitch = 9;
                }
            }
            if (Input.GetKeyDown(KeyCode.B)) flight.StartEncounter();
            if (Input.GetKeyDown(KeyCode.R) && flight.Repair()) shake = 0;
            Advance(dt, exterior ? 0 : Key(KeyCode.D) - Key(KeyCode.A),
                        exterior ? 0 : Key(KeyCode.W) - Key(KeyCode.S),
                        exterior ? 0 : Key(KeyCode.Space) - Key(KeyCode.LeftControl));
        }

        void Advance(float dt, float lateral, float forward, float lift)
        {
            bool intact = !flight.Breached;
            flight.Step(dt, lateral, forward, lift, yaw);
            if (intact && flight.Breached)
            {
                shake = .48f;
                soundscape.Impact();
            }
            if (wasFalling && !flight.Falling) yaw = pitch = 0;
            wasFalling = flight.Falling;
            Pose(dt);
        }

        void Pose(float dt)
        {
            ship.localPosition = new Vector3(0, .17f * Mathf.Sin(clock * .83f), 0);
            ship.localRotation = Quaternion.Euler(.55f * Mathf.Sin(clock), flight.Heading,
                                                  flight.Bank + .9f * Mathf.Sin(clock * .65f));
            art.MoveSky(flight);
            art.ShowDamage(flight.Breached, Mathf.Max(0, flight.EncounterTime - FlightModel.Warning));
            art.Wheel.localRotation = Quaternion.Euler(0, 0, flight.Bank * 13);
            art.Lamp.localRotation = Quaternion.Euler(0, 0, -flight.Bank * 1.35f + 3 * Mathf.Sin(clock));
            art.Propeller.Rotate(0, 0, dt * (90 + 29 * flight.Speed));
            art.Rival.gameObject.SetActive(flight.ShowRival);
            if (art.Rival.gameObject.activeSelf)
            {
                float t = flight.EncounterTime - FlightModel.Warning;
                // Leave clearance for the 18 m observation orbit and the rival envelope.
                art.Rival.position = ship.TransformPoint(26 + t * t * 1.65f, -2 + Mathf.Sin(t), 1 + t * 3);
                art.Rival.rotation = ship.rotation * Quaternion.Euler(0, 16, -4);
            }
            shake = Mathf.Max(0, shake - dt);
            if (!started || exterior)
            {
                float orbit = started ? clock * .24f : 1.05f + .29f * Mathf.Sin(clock * .19f);
                view.transform.position = ship.TransformPoint(18 * Mathf.Sin(orbit), 7, 18 * Mathf.Cos(orbit));
                view.transform.LookAt(ship.TransformPoint(0, 5, 0));
            }
            else
            {
                float drop = 6 * flight.FallTime * flight.FallTime;
                float bump = shake * .12f * Mathf.Sin(clock * 81);
                view.transform.position = ship.TransformPoint(flight.X, 1.57f - drop + bump, flight.Z);
                view.transform.rotation = ship.rotation * Quaternion.Euler(pitch + bump * 32, yaw, bump * 55);
            }
            soundscape.SetMix(flight.Speed, exterior || flight.Breached);
        }

        GUIStyle Style(int size, Color color)
        {
            var s = new GUIStyle(GUI.skin.label) {fontSize = size, fontStyle = FontStyle.Bold};
            s.normal.textColor = color;
            return s;
        }

        static void Panel(Rect rect)
        {
            GUI.color = new Color(.035f, .09f, .13f, .85f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (!view) return;
            if (small == null)
            {
                small = Style(16, Color.white);
                accent = Style(19, new Color(1, .78f, .31f));
                title = Style(44, Color.white);
            }
            float s = Mathf.Max(.01f, Mathf.Min(Screen.width / 1100f, Screen.height / 640f));
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s, h = Screen.height / s;
            if (!started || paused)
            {
                Panel(new Rect(38, h / 2 - 94, 352, 188));
                GUI.Label(new Rect(61, h / 2 - 77, 330, 30), "01    /    FLIGHT TEST", accent);
                GUI.Label(new Rect(59, h / 2 - 48, 330, 64), paused ? "PAUSED" : "SKYRAGE", title);
                GUI.Label(new Rect(61, h / 2 + 40, 330, 34), paused ? "ENTER   Resume" : "ENTER   Board the airship", small);
            }
            else
            {
                if (!exterior && !flight.Falling) GUI.DrawTexture(new Rect(w / 2 - 2, h / 2 - 2, 4, 4), Texture2D.whiteTexture);
                Panel(new Rect(24, 22, 365, 76));
                GUI.Label(new Rect(39, 31, 350, 28), exterior ? "EXTERIOR" : flight.Piloting ? "HELM" : "AUTO   /   CABIN", accent);
                GUI.Label(new Rect(39, 61, 350, 28), $"{flight.Altitude:0} m     {flight.Speed:0.0} m/s     HDG  {Mathf.RoundToInt(flight.Heading)%360:000}", small);
                string status = flight.Falling ? "OVERBOARD  /  Returning to cabin"
                    : flight.Countdown > 0 ? $"STARBOARD   /   Impact in {flight.Countdown:0.0}s"
                    : flight.Breached && !flight.CanRepair ? "Move away from the edge to restore the table"
                    : flight.Breached ? "DECK OPEN   /   R  Restore section"
                    : flight.Piloting ? "E  Release helm  /  Hold course"
                    : flight.NearHelm ? "E  Take helm" : "Walk forward to the wheel";
                if (exterior && flight.Countdown == 0 && !flight.Breached) status = "V  Return to cabin";
                Panel(new Rect(24, h - 90, 890, 69));
                GUI.Label(new Rect(39, h - 83, 750, 28), status, accent);
                string controls = exterior ? "Orbit camera"
                    : flight.Piloting ? "W/S  Speed    A/D  Turn    Space/Ctrl  Altitude    E  Exit    F  Window"
                    : "WASD  Walk    Mouse  Look    F  Face window";
                if (!flight.Breached && !flight.ShowRival) controls += "     B  Flyby";
                if (!flight.Falling) controls += "     V  View";
                GUI.Label(new Rect(39, h - 55, 875, 27), controls + "     Esc  Pause", small);
            }
            GUI.matrix = previous;
        }

#if UNITY_EDITOR
        // Run only on the title screen, before taking control of the ship.
        [ContextMenu("Check flight scene")]
        void CheckFlightScene()
        {
            if (!Application.isPlaying || started || !view || !enabled)
            {
                Debug.LogWarning("Start Play and run this check before boarding.");
                return;
            }

            void Require(bool condition, string label)
            {
                if (!condition) throw new System.InvalidOperationException("Flight check: " + label);
            }

            var kettle = art.Bay.Find("Red kettle");
            var bulb = art.Lamp.GetComponentInChildren<Light>(true);
            var debris = ship.Find("Debris");
            Require(cabinShader.isSupported && view.isActiveAndEnabled, "URP shader or camera");
            Require(kettle && bulb && debris, "Missing scene objects");
            Require(soundscape.GetComponents<AudioSource>().Length == 3, "Sound channels");
            var original = flight;
            flight = new FlightModel();
            try
            {
                Require(flight.StartEncounter(), "Cannot start encounter");
                for (int i = 0; i < 120; i++) Advance(1f / 60, 0, 0, 0);
                Require(art.Rival.gameObject.activeInHierarchy && bulb.isActiveAndEnabled, "Approach");
                for (int i = 0; i < 60; i++) Advance(1f / 60, 0, 0, 0);
                Require(flight.Breached && !kettle.gameObject.activeInHierarchy
                    && !bulb.isActiveAndEnabled && debris.gameObject.activeInHierarchy, "Impact");
                Require(flight.Repair(), "Cannot repair");
                Pose(0);
                Require(kettle.gameObject.activeInHierarchy && bulb.isActiveAndEnabled
                    && !debris.gameObject.activeInHierarchy && !art.Rival.gameObject.activeInHierarchy, "Restore");
            }
            finally
            {
                flight = original;
                shake = 0;
                Pose(0);
            }
            Debug.Log("SKYRAGE: flight scene check passed.");
        }
#endif

        void OnDestroy()
        {
            art?.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
