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
        Shipyard yard;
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
            if (!focused && started && yard == null) Pause(true);
        }

        void ExitYard(bool launch)
        {
            if (launch)
            {
                flight = new FlightModel(yard.Plan);
                art.Fit(flight.Layout);
                started = true;
                exterior = wasFalling = false;
                yaw = pitch = shake = 0;
            }
            yard.Close(view);
            yard = null;
            Cursor.lockState = started ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !started;
            paused = false;
            soundscape.Muted = false;
            Pose(0);
        }

        void Update()
        {
            float dt = Mathf.Min(1f, Time.deltaTime);
            if (yard != null)
            {
                if (Input.GetKeyDown(KeyCode.Return)) ExitYard(true);
                else if (Input.GetKeyDown(KeyCode.Escape)) ExitYard(false);
                else yard.UpdateCamera(view);
                return;
            }
            if (!paused && Input.GetKeyDown(KeyCode.G))
            {
                yard = new Shipyard(art, flight.Layout);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                soundscape.Muted = true;
                yard.UpdateCamera(view);
                return;
            }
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
            if (Input.GetKeyDown(KeyCode.C)) flight.CycleSection();
            if (!exterior)
            {
                yaw = (yaw + Input.GetAxisRaw("Mouse X") * 2.1f) % 360;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.1f, -82, 83);
                if (Input.GetKeyDown(KeyCode.Q) && flight.SwitchDeck()) yaw = pitch = 0;
                if (Input.GetKeyDown(KeyCode.E) && flight.ToggleHelm()) yaw = pitch = 0;
                if (Input.GetKeyDown(KeyCode.F) && !flight.Falling)
                {
                    int id = flight.Selected;
                    float dx = Sections.Side(id) * FlightModel.HalfWidth - flight.X;
                    float dz = Blueprint.Z(id) - flight.Z;
                    float dy = .42f + (flight.Lower ? Blueprint.LowerY : 0) - Sections.Height(id);
                    yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    pitch = Mathf.Clamp(Mathf.Atan2(dy, Mathf.Sqrt(dx*dx + dz*dz)) * Mathf.Rad2Deg, -82, 83);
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
            int previousDamage = flight.DamageMask;
            flight.Step(dt, lateral, forward, lift, yaw);
            if (previousDamage != flight.DamageMask)
            {
                shake = .48f;
                soundscape.Impact(Sections.Side(flight.ImpactSection) * .45f * Mathf.Cos(yaw * Mathf.Deg2Rad));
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
            art.ShowDamage(flight);
            art.Wheel.localRotation = Quaternion.Euler(0, 0, flight.Bank * 13);
            art.Lamp.localRotation = Quaternion.Euler(0, 0, -flight.Bank * 1.35f + 3 * Mathf.Sin(clock));
            art.Propeller.Rotate(0, 0, dt * (90 + 29 * flight.Speed));
            art.Rival.gameObject.SetActive(flight.ShowRival);
            if (art.Rival.gameObject.activeSelf)
            {
                float t = flight.EncounterTime - FlightModel.Warning;
                // Leave clearance for the 18 m observation orbit and the rival envelope.
                int id = flight.ImpactSection;
                art.Rival.position = ship.TransformPoint(Sections.Side(id) * (26 + t * t * 1.65f),
                    Sections.Height(id) - 2 + Mathf.Sin(t), Blueprint.Z(id) + 1 + t * 3);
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
                view.transform.position = ship.TransformPoint(flight.X, 1.57f - drop + bump + (flight.Lower ? Blueprint.LowerY : 0), flight.Z);
                view.transform.rotation = ship.rotation * Quaternion.Euler(pitch + bump * 32, yaw, bump * 55);
            }
            float exposure = flight.WindExposure(out float pan);
            soundscape.SetMix(flight.Speed, exterior || flight.Falling ? 1 : exposure,
                exterior ? 0 : pan * Mathf.Cos(yaw * Mathf.Deg2Rad));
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
            if (yard != null)
            {
                Panel(new Rect(0, 0, 365, h));
                Panel(new Rect(375, 16, 620, 44));
                Panel(new Rect(375, h - 67, 477, 58));
                yard.Draw(w, h, small, accent);
            }
            else if (!started || paused)
            {
                Panel(new Rect(38, h / 2 - 94, 352, 188));
                GUI.Label(new Rect(61, h / 2 - 77, 330, 30), "03    /    HULL TEST", accent);
                GUI.Label(new Rect(59, h / 2 - 48, 330, 64), paused ? "PAUSED" : "SKYRAGE", title);
                GUI.Label(new Rect(61, h / 2 + 40, 330, 34), paused ? "ENTER   Resume" : "ENTER   Board      G   Shipyard", small);
            }
            else
            {
                if (!exterior && !flight.Falling) GUI.DrawTexture(new Rect(w / 2 - 2, h / 2 - 2, 4, 4), Texture2D.whiteTexture);
                Panel(new Rect(24, 22, 365, 76));
                GUI.Label(new Rect(39, 31, 350, 28), exterior ? "EXTERIOR" : flight.Piloting ? "HELM" : flight.Lower ? "AUTO   /   LOWER DECK" : "AUTO   /   CABIN", accent);
                GUI.Label(new Rect(39, 61, 350, 28), $"{flight.Altitude:0} m     {flight.Speed:0.0} m/s     HDG  {Mathf.RoundToInt(flight.Heading)%360:000}", small);
                DrawSections(w);
                string status = flight.Falling ? "FALLING"
                    : flight.Countdown > 0 ? $"{Sections.Label(flight.ImpactSection)}   /   Impact in {flight.Countdown:0.0}s"
                    : flight.Broken(flight.Selected) && !flight.CanRepair ? "Step clear of the furniture before restoring this section"
                    : flight.Broken(flight.Selected) ? "OPEN   /   R  Restore selected section"
                    : exterior ? "V  Return to cabin"
                    : flight.Piloting ? "E  Release helm  /  Hold course"
                    : flight.ByHatch ? (flight.Lower ? "Q  Climb to main deck" : "Q  Lower deck   /   Walk forward for helm")
                    : flight.Lower ? "Return to the aft ladder"
                    : flight.NearHelm ? "E  Take helm" : "Walk forward to the wheel";
                Panel(new Rect(24, h - 90, 992, 69));
                GUI.Label(new Rect(39, h - 83, 965, 28), status, accent);
                string controls = exterior ? "Orbit camera"
                    : flight.Piloting ? "W/S  Speed    A/D  Turn    Space/Ctrl  Altitude    E  Exit"
                    : "WASD  Walk    Mouse  Look    Q  Aft ladder";
                if (!exterior) controls += "    F  Focus";
                if (!flight.Falling) controls += "    V  View";
                GUI.Label(new Rect(39, h - 55, 970, 27), controls + "    G  Yard    Esc  Pause", small);
            }
            GUI.matrix = previous;
        }

        void DrawSections(float w)
        {
            float left = w - 283;
            int id = flight.Selected;
            Panel(new Rect(left, 22, 259, 203));
            GUI.Label(new Rect(left + 13, 30, 242, 28), Sections.Label(id), accent);
            string fitting = id == Blueprint.Table ? "Galley" :
                flight.Layout[id] == Part.Empty ? "Window" : flight.Layout[id].ToString();
            string state = flight.Broken(id) ? "OPEN" : flight.Countdown > 0 ? "WARNING" :
                flight.Powered(id) ? "INTACT" : "NO POWER";
            GUI.Label(new Rect(left + 13, 59, 230, 25), fitting + "   /   " + state, small);
            // Port above starboard. Both decks run aft to bow from left to right.
            for (int i = 0; i < Blueprint.Count; i++)
            {
                float x = left + 15 + i % Blueprint.MainSlots / 2 * 31 + (Sections.IsLower(i) ? 166 : 0);
                float y = 94 + (i % 2) * 21;
                if (i == id) GUI.DrawTexture(new Rect(x - 3, y - 3, 31, 21), Texture2D.whiteTexture);
                GUI.color = flight.Broken(i) ? new Color(.95f, .28f, .19f)
                    : i == id && flight.Countdown > 0 ? new Color(1, .7f, .2f)
                    : flight.Powered(i) ? new Color(.28f, .71f, .64f) : Color.gray;
                GUI.DrawTexture(new Rect(x, y, 25, 15), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(left + 13, 137, 235, 26), $"Open  {flight.DamageCount}     Offline  {flight.Offline}", small);
            string hint = flight.Countdown > 0 ? "Impact pending" : flight.Broken(id) ? "R  Restore" : "B  Flyby";
            GUI.Label(new Rect(left + 13, 170, 239, 28), "C  Next     " + hint, small);
        }

#if UNITY_EDITOR
        // Run only on the title screen, before taking control of the ship.
        [ContextMenu("Check flight scene")]
        void CheckFlightScene()
        {
            if (!Application.isPlaying || started || yard != null || !view || !enabled)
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
                Require(flight.SelectSection(0) && flight.StartEncounter(), "Port encounter");
                for (int i = 0; i < 180; i++) Advance(1f / 60, 0, 0, 0);
                var bunk = art.Bays[0].Find("Fittings/Bunk");
                Require(bunk && !bunk.gameObject.activeInHierarchy && flight.DamageCount == 2, "Port bunk");
                Require(flight.Repair(), "Cannot restore port");
                Pose(0);
                Require(bunk.gameObject.activeInHierarchy && !bulb.isActiveAndEnabled, "Independent repairs");
                Require(flight.SelectSection(Blueprint.Table) && flight.Repair(), "Cannot repair");
                for (int i = 0; i < Blueprint.Count; i++)
                {
                    Require(flight.SelectSection(i) && flight.StartEncounter(), "Section " + i);
                    for (int t = 0; t < 3; t++) Advance(1, 0, 0, 0);
                    Require(!art.Bays[i].gameObject.activeSelf && debris.gameObject.activeSelf, "Missing breach " + i);
                    Require(flight.Repair(), "Restore section " + i);
                    Pose(0);
                    Require(art.Bays[i].gameObject.activeSelf && !debris.gameObject.activeSelf, "Stale debris " + i);
                }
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
            if (yard != null) yard.Close(view);
            art?.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
