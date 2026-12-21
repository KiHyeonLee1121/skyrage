using UnityEngine;
using static Skyrage.FlightModel;

namespace Skyrage
{
    internal sealed partial class CabinArt
    {
        Transform fittings;
        public static void Remove(Transform root)
        {
            if (!root) return;
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        void AddHold(Transform ship)
        {
            var p = Group(ship, "Lower deck", 0, Blueprint.LowerY, 0);
            Floor(p, -HalfWidth, HalfWidth, -HalfLength, LowerEnd);
            foreach (int sign in new[] { -1, 1 })
                Window(p, sign, (LowerEnd - HalfLength) / 2, HalfLength + LowerEnd);
            foreach (float z in new[] { -HalfLength, LowerEnd })
            {
                Piece(p, "Bulkhead", Teal, 0, 1.31f, z, 4.8f, 2.65f, .15f);
                Piece(p, "Brace", Trim, 0, .87f, z, 4.8f, .12f, .22f);
            }
            foreach (var deck in new[] { p, ship })
            {
                for (int i = 0; i < 7; i++)
                    Piece(deck, "Rung", Trim, 0, .21f + i * .30f, -5.08f, .79f, .065f, .075f);
                foreach (int side in new[] { -1, 1 })
                    Piece(deck, "Ladder", Ink, side * .38f, 1.12f, -5.08f, .06f, 2.24f, .07f);
            }
            Piece(p, "Overhead", Gold, 0, 2.52f, -3.5f, .86f, .07f, .25f);
            Bulb(p, 0, 2.27f, -3.5f, 4.5f);
        }

        public void Fit(Transform ship, Blueprint plan)
        {
            Remove(fittings);
            fittings = Group(ship, "Fittings", 0, 0, 0);
            for (int i = 0; i < Blueprint.Count; i++)
                Module(fittings, plan[i], i, i < Blueprint.MainSlots ? 0 : Blueprint.LowerY);
        }

        void Module(Transform parent, Part part, int cell, float y)
        {
            if (part == Part.Empty) return;
            var p = Group(parent, part.ToString(), Blueprint.X(cell), y, Blueprint.Z(cell));
            if (Blueprint.X(cell) < 0) p.localRotation = Quaternion.Euler(0, 180, 0);
            if (part == Part.Bunk)
            {
                foreach (float level in new[] {.35f, 1.54f})
                {
                    Piece(p, "Frame", Wood, 0, level, 0, 1.18f, .18f, 1.4f);
                    Piece(p, "Blanket", "477B75", 0, level + .14f, 0, 1.1f, .18f, 1.35f);
                    Piece(p, "Pillow", Ivory, 0, level + .26f, .46f, .84f, .14f, .39f);
                }
                foreach (int side in new[] {-1,1})
                    Piece(p, "Post", Wood, .52f, 1, side * .63f, .12f, 2, .12f);
                return;
            }
            Piece(p, "Base", Ink, 0, .11f, 0, 1.18f, .22f, 1.4f);
            switch (part)
            {
                case Part.Drive:
                    Piece(p, "Motor", "347C89", 0, .74f, 0, 1, 1, 1.35f, disc);
                    foreach (float z in new[] {-.42f,.42f})
                        Piece(p, "Band", Trim, 0, .74f, z, 1.06f, 1.06f, .12f, disc);
                    break;
                case Part.Generator:
                    Piece(p, "Generator", Trim, 0, .85f, 0, 1.06f, 1.26f, 1.33f);
                    for (int j = 0; j < 5; j++)
                        Piece(p, "Vent", Ink, -.54f, .56f + j * .14f, 0, .05f, .06f, .91f);
                    Piece(p, "Indicator", Gold, 0, 1.49f, 0, .52f, .1f, .26f);
                    break;
                case Part.Lift:
                    foreach (float z in new[] {-.34f,.34f})
                    {
                        Piece(p, "Air cell", "9AC8BA", 0, 1, z, .65f, .65f, 1.55f, disc).localRotation = Quaternion.Euler(90, 0, 0);
                        Piece(p, "Cap", Ink, 0, 1.81f, z, .34f, .13f, .34f);
                    }
                    break;
                case Part.Fern:
                    Piece(p, "Planter", Wood, 0, .49f, 0, 1.15f, .55f, 1.36f);
                    for (int j = -2; j <= 2; j++)
                        Piece(p, "Leaves", j % 2 == 0 ? "537D53" : "8AA955", 0, 1.01f, j * .2f,
                            .62f, .74f, .36f, oval).localRotation = Quaternion.Euler(j * 14, 0, j * 18);
                    break;
            }
        }

        // Preview uses the same module meshes and coordinates as the live cabin.
        public Transform Cutaway(Blueprint plan, bool lower, int selection)
        {
            var deck = Group(null, "Layout preview", 0, 2000, 0);
            float end = lower ? LowerEnd : HalfLength;
            Floor(deck, -HalfWidth, HalfWidth, -HalfLength, end);
            if (!lower)
            {
                Helm(deck);
                Table(deck);
                Piece(deck, "Rug", Red, 0, .02f, 0, 1.44f, .03f, 4.55f);
            }
            Piece(deck, "Hatch", Trim, 0, .03f, -4.35f, 1.16f, .05f, .96f);
            for (int i = lower ? Blueprint.MainSlots : 0; i < (lower ? Blueprint.Count : Blueprint.MainSlots); i++)
            {
                Piece(deck, "Slot", i == selection ? Gold : i == Blueprint.Table ? Wood : Teal,
                      Blueprint.X(i), .018f, Blueprint.Z(i), 1.39f, .03f, 1.57f);
                Module(deck, plan[i], i, .04f);
            }
            return deck;
        }
    }
}
