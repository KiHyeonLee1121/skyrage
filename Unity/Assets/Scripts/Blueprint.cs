using System;
using System.Collections.Generic;

namespace Skyrage
{
    public enum Part { Empty, Bunk, Drive, Generator, Lift, Fern }

    // Immutable snapshots. Rows run aft to bow; odd indices are starboard.
    public sealed class Blueprint
    {
        public const int MainSlots = 10, Count = 14, Table = 5;
        public const int BasePower = 4, BaseSpeed = 26, BaseClimb = 14, DriveBonus = 4, LiftBonus = 3;
        public const int Budget = 10000, DecorBudget = 600, Capacity = 1200;
        public const float Offset = 1.71f, HalfX = .59f, HalfZ = .70f, LowerY = -2.8f;
        const string Prefix = "SR1-";
        const string Codes = ".BDGLF";
        static readonly float[] Rows = { -4.25f, -2.55f, 0, 2.55f, 4.25f };
        static readonly int[] Cost = {0, 400, 1750, 900, 1200, 150};
        static readonly int[] Mass = {0, 75, 280, 230, 120, 0};
        static readonly int[] Supply = {0, 0, -3, 5, -2, 0};
        public static readonly Blueprint Starter = new Blueprint("B.............");
        readonly string cells;
        public int Credits { get; } = Budget - 4000;
        public int Decor { get; } = DecorBudget;
        public int Payload { get; } = Capacity;
        public int Power { get; } = BasePower;
        public int MaxSpeed { get; } = BaseSpeed;
        public int Climb { get; } = BaseClimb;
        public string Code => Prefix + cells;
        public Part this[int index] => (Part)Codes.IndexOf(cells[index]);
        public static float X(int index) => (index & 1) == 0 ? -Offset : Offset;
        public static float Z(int index) => Rows[index % MainSlots / 2];
        public static int Price(Part part) => Cost[(int)part];
        public static int Weight(Part part) => Mass[(int)part];
        public static int Watts(Part part) => Supply[(int)part];

        Blueprint(string layout)
        {
            cells = layout;
            for (int i = 0; i < Count; i++)
            {
                var part = this[i];
                if (part == Part.Fern) Decor -= Price(part);
                else Credits -= Price(part);
                Payload -= Weight(part);
                Power += Watts(part);
                if (part == Part.Drive) MaxSpeed += DriveBonus;
                if (part == Part.Lift) Climb += LiftBonus;
            }
        }

        // Same validation for edits, local saves and pasted codes.
        public static string Parse(string code, out Blueprint result)
        {
            result = null;
            if (code == null || code.Length != Prefix.Length + Count ||
                !code.StartsWith(Prefix, StringComparison.Ordinal)) return "Invalid SR1 code";
            var layout = code.Substring(Prefix.Length);
            foreach (char part in layout)
                if (Codes.IndexOf(part) < 0) return "Unknown module";
            if (layout[Table] != '.') return "Fixed test bay";
            var candidate = new Blueprint(layout);
            if (candidate.Credits < 0) return "Over budget";
            if (candidate.Decor < 0) return "Decor budget exceeded";
            if (candidate.Payload < 0) return "Too heavy";
            if (candidate.Power < 0) return "Insufficient power";
            result = candidate;
            return null;
        }

        public string Place(int cell, Part part, bool mirror, out Blueprint next)
        {
            next = null;
            if ((uint)cell >= Count || (uint)part >= Codes.Length) return "Invalid selection";
            if (cell == Table || (mirror && (cell ^ 1) == Table)) return "Fixed test bay";
            var draft = cells.ToCharArray();
            draft[cell] = Codes[(int)part];
            if (mirror) draft[cell ^ 1] = draft[cell];
            return Parse(Prefix + new string(draft), out next);
        }

        public bool Occupies(int i, float x, float z)
        {
            if (i == Table)
                return Math.Abs(x - FlightModel.TableX) < FlightModel.TableHalfX + FlightModel.Radius &&
                       Math.Abs(z) < FlightModel.TableHalfZ + FlightModel.Radius;
            return this[i] != Part.Empty && Math.Abs(x - X(i)) < HalfX + FlightModel.Radius &&
                   Math.Abs(z - Z(i)) < HalfZ + FlightModel.Radius;
        }

        public bool Blocked(float x, float z, bool lower, int damageMask = 0)
        {
            for (int i = lower ? MainSlots : 0; i < (lower ? Count : MainSlots); i++)
                if ((damageMask & (1 << i)) == 0 && Occupies(i, x, z)) return true;
            return false;
        }
    }

    public sealed class Draft
    {
        readonly List<Blueprint> versions = new List<Blueprint>();
        int cursor;
        public Blueprint Current => versions[cursor];
        public Draft(Blueprint start) => versions.Add(start);
        public bool Undo() { if (cursor == 0) return false; cursor--; return true; }
        public bool Redo() { if (cursor + 1 == versions.Count) return false; cursor++; return true; }

        public string Edit(int slot, Part part, bool mirror)
        {
            string error = Current.Place(slot, part, mirror, out var next);
            return error ?? Push(next);
        }

        public string Load(string code)
        {
            string error = Blueprint.Parse(code, out var next);
            return error ?? Push(next);
        }

        string Push(Blueprint next)
        {
            if (next.Code == Current.Code) return null;
            versions.RemoveRange(cursor + 1, versions.Count - cursor - 1);
            versions.Add(next);
            if (versions.Count > 65) versions.RemoveAt(0);
            cursor = versions.Count - 1;
            return null;
        }
    }
}
