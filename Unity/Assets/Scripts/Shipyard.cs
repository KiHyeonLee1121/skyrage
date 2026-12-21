using UnityEngine;

namespace Skyrage
{
    internal sealed class Shipyard
    {
        const string SaveKey = "Skyrage.Plan.1";
        static readonly string[] Labels = { "Remove", "Bunk", "Drive", "Generator", "Lift", "Fern" };
        static readonly string[] Icons = { "+", "BED", "DRV", "GEN", "LFT", "POT" };
        static readonly string[] Effects = {
            "Clear slot and refund cost", "Twin bunks", "+4 m/s top speed", "Supply power",
            "+3 m/s vertical speed", "Uses decor credits only"
        };
        readonly Draft draft;
        readonly CabinArt art;
        Transform preview;
        Part brush = Part.Bunk;
        int selected;
        float angle = 28f, elevation = 53f, zoom = 1;
        Vector3 pan;
        bool lower, mirror;
        string message = "Select a part, then click a slot.";
        public Blueprint Plan => draft.Current;

        public Shipyard(CabinArt art, Blueprint plan)
        {
            this.art = art;
            draft = new Draft(plan);
            Refresh();
        }

        void Refresh()
        {
            CabinArt.Remove(preview);
            preview = art.Cutaway(Plan, lower, selected);
        }

        public void Close(Camera camera)
        {
            CabinArt.Remove(preview);
            if (camera) camera.orthographic = false;
        }

        public void UpdateCamera(Camera camera)
        {
            if (Input.GetMouseButton(1))
            {
                angle += Input.GetAxisRaw("Mouse X") * 3;
                elevation = Mathf.Clamp(elevation - Input.GetAxisRaw("Mouse Y") * 3, 12, 89);
            }
            zoom = Mathf.Clamp(zoom - .07f * Input.mouseScrollDelta.y, .5f, 1.5f);
            camera.orthographic = true;
            camera.orthographicSize = (lower ? 4.6f : 7.5f) * zoom;
            var t = camera.transform;
            t.rotation = Quaternion.Euler(elevation, angle, 0);
            float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            float z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            pan = Vector3.ClampMagnitude(pan + (t.right * x + t.up * z) * (Time.unscaledDeltaTime * 5), 6);
            if (Input.GetKeyDown(KeyCode.Home)) { pan = Vector3.zero; angle = 28; elevation = 53; zoom = 1; }
            t.position = preview.position + pan + new Vector3(0, .6f, lower ? -3.5f : 0) - t.forward * 22
                         - t.right * (camera.orthographicSize * camera.aspect * .33f);
        }

        static bool Button(float x, float y, float width, string label, bool active = false)
        {
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = active ? new Color(1f, .71f, .19f) : new Color(.53f, .73f, .79f);
            bool clicked = GUI.Button(new Rect(x, y, width, 30), label);
            GUI.backgroundColor = previous;
            return clicked;
        }

        void Load(string code)
        {
            string error = draft.Load(code);
            message = error ?? "Layout loaded";
            if (error == null) Refresh();
        }

        public void Draw(float width, float height, GUIStyle text, GUIStyle accent)
        {
            var b = Plan;
            GUI.Label(new Rect(20, 12, 350, 30), "SKYRAGE    /    SHIPYARD", accent);
            GUI.Label(new Rect(20, 49, 350, 28), $"CR  {b.Credits:N0}     DECOR  {b.Decor}     PWR  +{b.Power}", text);
            GUI.Label(new Rect(20, 75, 350, 28), $"FREE  {b.Payload} kg      SPD  {b.MaxSpeed}      LIFT  {b.Climb}", text);
            bool mainClick = Button(20, 111, 156, "Main deck", !lower);
            bool lowerClick = Button(184, 111, 156, "Lower deck", lower);
            if (mainClick || lowerClick)
            {
                lower = lowerClick;
                pan = Vector3.zero;
                selected = lower ? Blueprint.MainSlots : 0;
                Refresh();
            }
            for (int n = 0; n < Labels.Length; n++)
                if (Button(20 + n % 3 * 109, 154 + n / 3 * 34, 102, Labels[n], (int)brush == n))
                    brush = (Part)n;
            GUI.Label(new Rect(20, 224, 346, 27), Effects[(int)brush], text);
            GUI.Label(new Rect(20, 249, 346, 27),
                $"{Blueprint.Price(brush)} cr     {Blueprint.Weight(brush)} kg     {Blueprint.Watts(brush):+0;-0;0} pwr", text);

            int rows = lower ? 2 : 5;
            for (int row = 0; row < rows; row++)
            {
                int i = (lower ? Blueprint.MainSlots : 0) + 2 * (rows - 1 - row);
                float y = 286 + row * 34;
                string middle = row == rows - 1 ? "HATCH" : !lower && row == 0 ? "HELM" : "  |  ";
                GUI.Label(new Rect(157, y + 2, 75, 26), middle, text);
                for (int side = 0; side < 2; side++)
                {
                    int cell = i + side;
                    if (cell == Blueprint.Table)
                    {
                        GUI.Label(new Rect(247, y + 2, 108, 26), "TABLE", text);
                        continue;
                    }
                    if (!Button(20 + side * 201, y, 119, Icons[(int)b[cell]], cell == selected)) continue;
                    string error = draft.Edit(cell, brush, mirror);
                    message = error ?? "Layout updated";
                    if (error == null) { selected = cell; Refresh(); }
                }
            }

            if (Button(20, 468, 104, "Mirror", mirror)) mirror = !mirror;
            if (Button(130, 468, 102, "Undo") && draft.Undo()) { Refresh(); message = "Undone"; }
            if (Button(238, 468, 102, "Redo") && draft.Redo()) { Refresh(); message = "Redone"; }
            if (Button(20, 505, 75, "Save"))
            {
                try
                {
                    PlayerPrefs.SetString(SaveKey, Plan.Code);
                    PlayerPrefs.Save();
                    message = "Saved on this device";
                }
                catch (PlayerPrefsException) { message = "Cannot write local layout"; }
            }
            if (Button(101, 505, 75, "Load"))
            {
                if (PlayerPrefs.HasKey(SaveKey)) Load(PlayerPrefs.GetString(SaveKey));
                else message = "No saved layout";
            }
            if (Button(182, 505, 75, "Copy")) { GUIUtility.systemCopyBuffer = Plan.Code; message = "Code copied"; }
            if (Button(263, 505, 77, "Paste")) Load(GUIUtility.systemCopyBuffer?.Trim());
            if (Button(20, 542, 320, "Restore starter layout")) Load(Blueprint.Starter.Code);
            GUI.Label(new Rect(20, 585, 345, 44), message, text);
            GUI.Label(new Rect(391, 24, width - 405, 30), "RMB  Orbit      Scroll  Zoom      WASD  Pan      Home  Reset", text);
            GUI.Label(new Rect(391, height - 53, width - 405, 36), "ENTER   Test flight       /       ESC   Cancel", accent);
        }
    }
}
