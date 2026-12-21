using System;

namespace Skyrage
{
    // Section IDs match SR1 module slots. The galley is the only fixed slot.
    public static class Sections
    {
        static readonly float[] Edges = {
            -FlightModel.HalfLength, -3.4f, -FlightModel.BayHalfLength,
            FlightModel.BayHalfLength, 3.4f, FlightModel.HalfLength
        };

        public static bool IsLower(int id) => id >= Blueprint.MainSlots;
        public static int Side(int id) => (id & 1) == 0 ? -1 : 1;
        public static float Start(int id) => Edges[id % Blueprint.MainSlots / 2];
        public static float End(int id) => Edges[id % Blueprint.MainSlots / 2 + 1];
        public static float Height(int id) => IsLower(id) ? Blueprint.LowerY : 0;
        public static string Label(int id) => (IsLower(id) ? "LOWER" : "MAIN")
            + (Side(id) < 0 ? " PORT " : " STARBOARD ") + (id % Blueprint.MainSlots / 2 + 1);

        public static int At(float x, float z, bool lower)
        {
            if (Math.Abs(x) <= FlightModel.BayStart || z < Edges[0]
                || (lower ? z >= FlightModel.LowerEnd : z > FlightModel.HalfLength)) return -1;
            int row = 0;
            while (row < Edges.Length - 2 && z >= Edges[row + 1]) row++;
            return (lower ? Blueprint.MainSlots : 0) + row * 2 + (x > 0 ? 1 : 0);
        }
    }

    public sealed partial class FlightModel
    {
        public int Selected { get; private set; } = Blueprint.Table;
        public int ImpactSection { get; private set; } = Blueprint.Table;
        // Keep debris in flight even if the next approach starts immediately.
        public int LastImpact { get; private set; } = -1;
        public float DebrisAge { get; private set; }
        public int DamageMask { get; private set; }
        public int DamageCount { get; private set; }
        public bool Breached => DamageMask != 0;
        public bool Broken(int id) => (uint)id < Blueprint.Count && (DamageMask & (1 << id)) != 0;
        public bool OverGap => Broken(Sections.At(X, Z, Lower));
        public bool CanRepair => Broken(Selected) && !Falling && Countdown == 0 &&
            (Lower != Sections.IsLower(Selected) || !Layout.Occupies(Selected, X, Z));
        public int MaxSpeed { get; private set; }
        public int Climb { get; private set; }
        public int Offline { get; private set; }
        public bool Powered(int id) => (powered & (1 << id)) != 0;
        int powered;

        public bool SelectSection(int id)
        {
            if ((uint)id >= Blueprint.Count || Countdown > 0 || Falling) return false;
            Selected = id;
            return true;
        }

        public void CycleSection()
        {
            int first = Lower ? Blueprint.MainSlots : 0;
            int last = Lower ? Blueprint.Count : Blueprint.MainSlots;
            SelectSection(Selected < first || Selected + 1 >= last ? first : Selected + 1);
        }

        public bool StartEncounter()
        {
            if (Falling || Countdown > 0 || Broken(Selected)) return false;
            ImpactSection = Selected;
            encounter = 0;
            return true;
        }

        void Impact()
        {
            LastImpact = ImpactSection;
            DebrisAge = 0;
            DamageMask |= 1 << ImpactSection;
            DamageCount++;
            UpdateEquipment();
        }

        public bool Repair()
        {
            if (!CanRepair) return false;
            DamageMask &= ~(1 << Selected);
            DamageCount--;
            if (Selected == ImpactSection) encounter = -1;
            UpdateEquipment();
            return true;
        }

        // Allocate surviving generation in a stable order. The base hull always flies.
        void UpdateEquipment()
        {
            int power = Blueprint.BasePower;
            MaxSpeed = Blueprint.BaseSpeed;
            Climb = Blueprint.BaseClimb;
            Offline = powered = 0;
            for (int i = 0; i < Blueprint.Count; i++)
                if (!Broken(i) && Layout[i] == Part.Generator) power += Blueprint.Watts(Layout[i]);
            for (int i = 0; i < Blueprint.Count; i++)
            {
                if (Broken(i)) continue;
                var part = Layout[i];
                int draw = Math.Max(0, -Blueprint.Watts(part));
                if (draw > power) { Offline++; continue; }
                power -= draw;
                powered |= 1 << i;
                if (part == Part.Drive) MaxSpeed += Blueprint.DriveBonus;
                if (part == Part.Lift) Climb += Blueprint.LiftBonus;
            }
            Speed = Math.Min(Speed, MaxSpeed);
        }

        public float WindExposure(out float pan)
        {
            float strongest = 0;
            pan = 0;
            for (int i = 0; i < Blueprint.Count; i++)
            {
                if (!Broken(i)) continue;
                float x = Blueprint.X(i) - X, z = Blueprint.Z(i) - Z;
                float gain = (Lower == Sections.IsLower(i) ? 1 : .22f) / (1 + .08f * (x*x + z*z));
                if (gain <= strongest) continue;
                strongest = gain;
                pan = Sections.Side(i) * .45f;
            }
            return Math.Min(1, strongest + .04f * DamageCount);
        }

        // Catch a fall through an aft main-deck opening unless both floors are missing.
        bool LandBelow()
        {
            if (Lower || Z >= LowerEnd || FallTime * FallTime * 6 < -Blueprint.LowerY) return false;
            int below = Sections.At(X, Z, true);
            if (below < 0 || Broken(below)) return false;
            Lower = true;
            Z = Math.Min(Z, LowerEnd - Radius);
            if (Blocked(X, Z)) X = 0;
            return true;
        }
    }
}
