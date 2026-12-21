using System;
using System.Collections.Generic;
using UnityEngine;
using static Skyrage.FlightModel;

namespace Skyrage
{
    // Procedural blockout. Local +Z is the bow. Share meshes and materials across ships.
    internal sealed partial class CabinArt : IDisposable
    {
        const string Teal = "165052", Trim = "DB962C", Wood = "995733", Pine = "CD8850";
        const string Ink = "23333E", Ivory = "FCE4AD", Red = "B53729", Gold = "FFB23D";
        readonly Dictionary<string, Material> paint = new Dictionary<string, Material>();
        readonly Mesh box, disc, oval;
        readonly Shader shader;
        public readonly Transform Propeller, Lamp, Wheel;
        public readonly Transform[] Bays = new Transform[Blueprint.Count];
        public Transform Bay => Bays[Blueprint.Table];
        public readonly Transform Rival, Sky;
        readonly Transform fragments;
        readonly Transform[] debris = new Transform[Blueprint.Count];
        readonly Vector3[][] origins = new Vector3[Blueprint.Count][];
        readonly Light[] fixtures = new Light[Blueprint.Count];
        readonly List<Transform> landmarks = new List<Transform>();
        readonly List<Vector3> positions = new List<Vector3>();

        static Transform Group(Transform parent, string label, float x, float y, float z)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            return t;
        }

        // A polygonal solid of revolution. Duplicate vertices to keep the faces flat.
        static Mesh Lathe(int sides, int rings, bool round)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            Vector3 Point(int i, int j)
            {
                float a = i * Mathf.PI * 2 / sides;
                float b = (float)j / rings;
                float r = round ? Mathf.Sin(b * Mathf.PI) * .5f : .5f;
                float z = round ? -.5f * Mathf.Cos(b * Mathf.PI) : b - .5f;
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            }
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                indices.Add(vertices.Count);
                indices.Add(vertices.Count + 1);
                indices.Add(vertices.Count + 2);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
            }
            for (int i = 0; i < sides; ++i)
            {
                for (int j = 0; j < rings; ++j)
                {
                    var a = Point(i, j); var b = Point(i + 1, j);
                    var c = Point(i + 1, j + 1); var d = Point(i, j + 1);
                    if (!round || j > 0) Triangle(a, b, c);
                    if (!round || j < rings - 1) Triangle(a, c, d);
                }
                if (!round)
                {
                    Triangle(Vector3.back * .5f, Point(i + 1, 0), Point(i, 0));
                    Triangle(Vector3.forward * .5f, Point(i, rings), Point(i + 1, rings));
                }
            }
            var mesh = new Mesh { name = "Skyrage • facet" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        Material Paint(string tint)
        {
            if (paint.TryGetValue(tint, out var m)) return m;
            ColorUtility.TryParseHtmlString("#" + tint, out var color);
            m = new Material(shader) { name = tint, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", .08f);
            if (tint == Gold)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color.linear * 1.6f);
            }
            paint.Add(tint, m);
            return m;
        }

        Transform Piece(Transform p, string name, string tint, float x, float y, float z,
                        float w, float h, float d, Mesh shape = null)
        {
            var t = Group(p, name, x, y, z);
            t.localScale = new Vector3(w, h, d);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = shape ? shape : box;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Paint(tint);
            return t;
        }

        public CabinArt(Transform root, Transform ship, Shader lit)
        {
            shader = lit;
            // The primitive is a temporary source for Unity's built-in cube mesh.
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box = cube.GetComponent<MeshFilter>().sharedMesh;
            cube.SetActive(false);
            UnityEngine.Object.Destroy(cube);
            disc = Lathe(12, 1, false);
            oval = Lathe(12, 10, true);

            Envelope(ship, Trim);
            Hull(ship);
            AddHold(ship);
            fragments = Group(ship, "Debris", 0, 0, 0);
            for (int i = 0; i < Bays.Length; i++) BuildSection(ship, i);
            Fit(Blueprint.Starter);
            Table(Bay);
            Plant(Bay);
            Lamp = Group(Bay, "Pendant", 1.55f, 2.81f, -.7f);
            Piece(Lamp, "Cord", Ink, 0, -.2f, 0, .028f, .4f, .028f);
            Piece(Lamp, "Shade", Trim, 0, -.4f, 0, .38f, .09f, .38f);
            Piece(Lamp, "Glass", Gold, 0, -.55f, 0, .22f, .28f, .22f);
            fixtures[Blueprint.Table] = Bulb(Lamp, 0, -.77f, 0, 3.7f);
            for (int i = 0; i < Bays.Length; i++) PrepareDebris(i);
            fragments.gameObject.SetActive(false);
            Bulb(ship, -.65f, 2.37f, -2.9f, 4.6f);
            Wheel = Helm(ship);
            Propeller = Group(ship, "Propeller", 0, 1.3f, -5.95f);
            Piece(Propeller, "Hub", Trim, 0, 0, 0, .46f, .46f, .55f, disc);
            for (int i = 0; i < 3; ++i)
            {
                var spoke = Group(Propeller, "Rotor", 0, 0, 0);
                spoke.localRotation = Quaternion.Euler(0, 0, i * 120);
                Piece(spoke, "Blade", Pine, 0, .98f, 0, .36f, 1.85f, .13f);
            }
            Rival = Group(root, "Blue ship • scripted pass", 0, 0, 0);
            Enemy(Rival);
            Sky = Group(root, "Cloud banks & floating islands", 0, 0, 0);
            MakeSky();
        }

        static Light Bulb(Transform parent, float x, float y, float z, float range)
        {
            var l = Group(parent, "Amber", x, y, z).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1, .63f, .28f);
            l.range = range;
            l.intensity = 3.2f;
            return l;
        }

        void Envelope(Transform p, string accent)
        {
            Piece(p, "Envelope", Ivory, 0, 8, 0, 7.6f, 7.2f, 18, oval);
            foreach (int sign in new[] {-1, 1})
            {
                Piece(p, "Band", accent, 0, 8, sign * 2.72f, 7.31f, 6.93f, 1.05f, disc);
                Piece(p, "Strap", Ink, 0, 8, sign * 4.7f, 6.55f, 6.2f, .39f, disc);
                for (int side = -1; side <= 1; side += 2)
                    Piece(p, "Suspension", Ink, side * 2.32f, 4.5f, sign * 4.7f, .105f, 3.5f, .105f);
            }
            Piece(p, "Keel", accent, 0, 8, -7.8f, .25f, 6.1f, 2.4f);
            Piece(p, "Tail", accent, 0, 8, -7.6f, 7.6f, .25f, 2.7f);
        }

        void Enemy(Transform p)
        {
            const string blue = "305B9D";
            Envelope(p, blue);
            Piece(p, "Gondola", blue, 0, 1.38f, 0, 4.8f, 3, 10.6f);
            foreach (int side in new[] {-1, 1})
                for (int i = -2; i <= 2; ++i)
                    Piece(p, "Port", Gold, side * 2.42f, 1.6f, i * 1.92f, .06f, .89f, 1.28f);
            Piece(p, "Windshield", Ink, 0, 1.63f, 5.32f, 4.45f, 1.27f, .12f);
            Piece(p, "Deck", Wood, 0, -.18f, 0, 5.4f, .32f, 12);
        }

        void Floor(Transform p, float x0, float x1, float z0, float z1)
        {
            int count = Mathf.CeilToInt((z1 - z0) / .55f);
            float step = (z1 - z0) / count;
            for (int i = 0; i < count; ++i)
                Piece(p, "Plank", i % 3 == 0 ? "B5794A" : Pine, (x0 + x1) / 2, -.1f,
                      z0 + (i + .5f) * step, x1 - x0, .2f, step - .006f);
        }

        void Window(Transform p, int side, float z, float length)
        {
            float x = side * HalfWidth;
            Piece(p, "Panel", Teal, x, .41f, z, .15f, .88f, length);
            Piece(p, "Sill", Trim, x, .86f, z, .23f, .12f, length);
            Piece(p, "Lintel", Teal, x, 2.63f, z, .15f, .44f, length);
            Piece(p, "Frame", Trim, x, 1.62f, z - length / 2, .14f, 1.5f, .092f);
        }

        void Hull(Transform p)
        {
            Floor(p, -BayStart, BayStart, -HalfLength, HalfLength);
            Piece(p, "Ceiling", Teal, 0, 2.95f, 0, 5, .2f, 11);
            foreach (int side in new[] {-1, 1})
            {
                foreach (float z in new[] {-HalfLength, -BayHalfLength, BayHalfLength, HalfLength})
                {
                    Piece(p, "Post", Trim, side * HalfWidth, 1.4f, z, .21f, 3, .19f);
                    Piece(p, "Rivet", Ink, side * 2.28f, .86f, z, .09f, .09f, .09f);
                }
                Piece(p, "Rafter", Trim, 0, 2.79f, side * BayHalfLength, 4.9f, .15f, .18f);
                Piece(p, "Bow frame", Trim, side * 1.31f, 1.6f, HalfLength, .13f, 2.4f, .13f);
            }
            Piece(p, "Bow", Teal, 0, .36f, HalfLength, 4.8f, .8f, .15f);
            Piece(p, "Bow sill", Trim, 0, .8f, HalfLength, 4.8f, .12f, .22f);
            Piece(p, "Stern", Teal, 0, 1.4f, -HalfLength, 4.8f, 2.9f, .16f);
            Piece(p, "Hatch", "426864", 0, 1.11f, -5.26f, 1.65f, 2.25f, .11f);
            Piece(p, "Handle", Trim, .55f, 1.08f, -5.15f, .29f, .09f, .1f);
            Piece(p, "Rug", Red, 0, .008f, 0, 1.7f, .022f, 4.55f);
            foreach (int side in new[] {-1, 1})
                Piece(p, "Stripe", Ivory, side * .74f, .021f, 0, .06f, .008f, 4.55f);
        }

        void Table(Transform p)
        {
            Piece(p, "Table", Wood, TableX, .79f, 0, TableHalfX * 2, .12f, TableHalfZ * 2);
            foreach (int i in new[] {-1, 1})
                Piece(p, "Trestle", Wood, TableX, .37f, i * .77f, .86f, .74f, .1f);
            // Keep the handle, spout and lid attached to the tumbling kettle.
            var kettle = Group(p, "Red kettle", 1.78f, 1.08f, .28f);
            Piece(kettle, "Body", Red, 0, 0, 0, .54f, .53f, .54f, oval);
            Piece(kettle, "Lid", Red, 0, .24f, 0, .37f, .37f, .065f, disc).localRotation = Quaternion.Euler(90, 0, 0);
            Piece(kettle, "Knob", Ink, 0, .3f, 0, .085f, .08f, .085f);
            Piece(kettle, "Spout", Red, 0, .07f, .27f, .095f, .1f, .28f).localRotation = Quaternion.Euler(-36, 0, 0);
            Piece(kettle, "Grip", Red, 0, .04f, -.35f, .05f, .22f, .05f);
            for (int i = -1; i <= 1; i += 2)
                Piece(kettle, "Handle", Red, 0, .04f + i * .09f, -.28f, .05f, .05f, .16f);
            Piece(p, "Cup", Ivory, 1.4f, .98f, -.25f, .19f, .19f, .26f, disc).localRotation = Quaternion.Euler(90,0,0);
        }

        void Plant(Transform parent)
        {
            var pot = Group(parent, "Hanging fern", 2.04f, 2.18f, 1.06f);
            Piece(pot, "Cord", Ink, 0, .38f, 0, .024f, .73f, .024f);
            Piece(pot, "Enamel", Ivory, 0, 0, 0, .32f, .32f, .27f, disc).localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f;
                Piece(pot, "Leaf", i % 2 == 0 ? "589252" : "89AB48",
                      .19f * Mathf.Sin(a), .14f + .06f * Mathf.Cos(i), .19f * Mathf.Cos(a),
                      .18f, .09f, .42f, oval).localRotation = Quaternion.Euler(i * 9 - 22, a * Mathf.Rad2Deg, 0);
            }
        }

        Transform Helm(Transform p)
        {
            Piece(p, "Pedestal", Teal, 0, .58f, HelmZ, .55f, 1.16f, .5f);
            var wheel = Group(p, "Wheel", 0, 1.08f, HelmZ - .25f);
            Piece(wheel, "Axle", Trim, 0, 0, 0, .2f, .2f, .24f, disc);
            for (int i = 0; i < 12; i++)
            {
                var r = Group(wheel, "Joint", 0, 0, 0);
                r.localRotation = Quaternion.Euler(0, 0, i * 30);
                Piece(r, "Rim", Wood, 0, .43f, 0, .24f, .066f, .08f);
                if (i % 2 == 0) Piece(r, "Spoke", Pine, 0, .3f, 0, .056f, .58f, .056f);
            }
            return wheel;
        }

        void MakeSky()
        {
            var random = new System.Random(27);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int i = 0; i < 136; i++)
            {
                bool island = i < 94 && i % 9 == 0;
                var t = Group(Sky, island ? "Floating island" : "Cloud", 0, 0, 0);
                landmarks.Add(t);
                positions.Add(new Vector3(Next(-320, 320), i >= 94 ? Next(700, 1460) : (island ? Next(540, 595) : Next(480, 580)), Next(-320, 320)));
                if (island)
                {
                    Piece(t, "Rock", "596371", 0, -22, 0, 62, 68, 53, oval);
                    Piece(t, "Moss", "718D6C", 0, 3, 0, 67, 20, 59, oval);
                    Piece(t, "Beacon", Trim, 0, 18, 0, 3, 13, 3);
                    Piece(t, "Lens", Gold, 0, 25, 0, 4, 3, 4);
                }
                else
                {
                    Piece(t, "Cloud", "D6DFE8", 0, 0, 0, 120, 48, 90, oval);
                    Piece(t, "Cloud", "E4EDF5", -27, 10, 0, 60, 54, 53, oval);
                }
            }
        }

        void BuildSection(Transform ship, int id)
        {
            int side = Sections.Side(id);
            float start = Sections.Start(id), end = Sections.End(id);
            float z = (start + end) * .5f;
            var bay = Bays[id] = Group(ship, Sections.Label(id), 0, Sections.Height(id), 0);
            Floor(bay, side < 0 ? -HalfWidth : BayStart, side < 0 ? -BayStart : HalfWidth, start, end);
            Window(bay, side, z, end - start);
            if (id == Blueprint.Table) return;
            float y = Sections.IsLower(id) ? 2.32f : 2.56f;
            Piece(bay, "Cage", Ink, side * 2.18f, y, z, .28f, .19f, .46f);
            Piece(bay, "Lens", Gold, side * 2.02f, y, z, .055f, .13f, .37f);
            fixtures[id] = Bulb(bay, side * 1.91f, y - .12f, z, 2.55f);
            fixtures[id].intensity = 1.6f;
        }

        void PrepareDebris(int id)
        {
            var group = debris[id] = Group(fragments, Sections.Label(id), 0, Sections.Height(id), 0);
            var points = new List<Vector3>();
            foreach (Transform part in Bays[id])
            {
                if (part.name != "Plank" && part.name != "Red kettle" && part.name != "Sill") continue;
                UnityEngine.Object.Instantiate(part, group, false);
                points.Add(part.localPosition);
            }
            origins[id] = points.ToArray();
            group.gameObject.SetActive(false);
        }

        public void ShowDamage(FlightModel flight)
        {
            int id = flight.LastImpact;
            float age = flight.DebrisAge;
            bool visible = flight.Broken(id) && age >= 0 && age < 2.8f;
            for (int i = 0; i < Bays.Length; i++)
            {
                bool broken = flight.Broken(i);
                if (Bays[i].gameObject.activeSelf == broken) Bays[i].gameObject.SetActive(!broken);
                bool moving = visible && i == id;
                if (debris[i].gameObject.activeSelf != moving) debris[i].gameObject.SetActive(moving);
                bool online = flight.Powered(i);
                if (fixtures[i].enabled != online) fixtures[i].enabled = online;
            }
            if (fragments.gameObject.activeSelf != visible) fragments.gameObject.SetActive(visible);
            if (!visible) return;
            int side = Sections.Side(id);
            for (int i = 0; i < origins[id].Length; ++i)
            {
                var piece = debris[id].GetChild(i);
                var velocity = new Vector3(side * (2 + i % 4), 1 + i % 3, (i % 5 - 2) * .87f);
                piece.localPosition = origins[id][i] + age * velocity + Vector3.down * (4.9f * age * age);
                piece.localRotation = Quaternion.Euler((60 + i * 21) * age, 0, side * (i % 2 == 0 ? 97 : -112) * age);
            }
        }

        public void MoveSky(FlightModel f)
        {
            // Use a floating origin; the player's ship stays near world zero.
            for (int i = 0; i < landmarks.Count; ++i)
            {
                Vector3 v = positions[i];
                var offset = new Vector3(Wrap(v.x - f.East), v.y - f.Altitude, Wrap(v.z - f.North));
                landmarks[i].localPosition = offset;
                float edge = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.z));
                float scale = Mathf.Clamp01((320 - edge) / 55);
                if (i >= 94) scale *= Mathf.Clamp01((offset.magnitude - 48) / 100);
                landmarks[i].localScale = Vector3.one * Mathf.Max(.0001f, scale);
            }
        }

        public void Dispose()
        {
            foreach (var m in paint.Values) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(disc);
            UnityEngine.Object.Destroy(oval);
        }
    }
}
