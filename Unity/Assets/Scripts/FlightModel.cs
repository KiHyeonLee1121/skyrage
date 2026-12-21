using System;

namespace Skyrage
{
    // X is starboard, Z is forward. All walkable geometry lives in ship space.
    // No moving rigidbody or world-space camera corrections are needed.
    public sealed class FlightModel
    {
        public const float HalfWidth = 2.4f, HalfLength = 5.4f, Radius = .27f;
        public const float BayStart = .95f, BayHalfLength = 1.5f;
        public const float MinAltitude = 650, MaxAltitude = 1350;
        public const float Warning = 3f, Recovery = 1.35f;
        public const float HelmZ = 4.4f;
        public const float WorldSpan = 640;
        public const float TableX = 1.72f, TableHalfX = .58f, TableHalfZ = .98f;
        public const float LowerEnd = -1.6f;
        public Blueprint Layout { get; }
        public FlightModel(Blueprint layout = null) => Layout = layout ?? Blueprint.Starter;
        public bool Lower { get; private set; }
        public bool ByHatch => !Piloting && !Falling && Z < -3.45f && Math.Abs(X) < .8f;

        public bool SwitchDeck()
        {
            if (!ByHatch) return false;
            Lower = !Lower;
            X = 0;
            Z = -3.8f;
            return true;
        }

        public float X { get; private set; }
        public float Z { get; private set; } = -3.8f;
        public float Heading { get; private set; }
        public float Speed { get; private set; } = 11;
        public float Altitude { get; private set; } = 940;
        public float East { get; private set; }
        public float North { get; private set; }
        public float Bank { get; private set; }
        public bool Piloting { get; private set; }
        public bool Breached { get; private set; }
        // The warning, impact and flyby use one clock. An idle encounter has no clock.
        double encounter = -1;
        public float Countdown => encounter < 0 ? 0 : (float)Math.Max(0, Warning - encounter);
        public float EncounterTime => (float)encounter;
        public bool ShowRival => encounter >= 0 && encounter < 16;
        public bool CanRepair => Breached && !Falling && !Inside(X, Z, TableX, 0, TableHalfX, TableHalfZ);
        public bool OverGap => !Lower && Breached && X > BayStart && Math.Abs(Z) < BayHalfLength;
        public float FallTime { get; private set; }
        public bool Falling => FallTime > 0;
        public bool NearHelm => !Lower && !Falling && Math.Abs(X) <= .85f && Z > HelmZ - 1.75f && Z < HelmZ;

        public bool ToggleHelm()
        {
            if (!Piloting && !NearHelm) return false;
            Piloting = !Piloting;
            X = 0;
            Z = HelmZ - 1;
            return true;
        }

        public bool StartEncounter()
        {
            if (encounter >= 0) return false;
            encounter = 0;
            return true;
        }

        public bool Repair()
        {
            if (!CanRepair) return false;
            encounter = -1;
            Breached = false;
            return true;
        }

        public static float Wrap(float value)
        {
            return value - WorldSpan * (float)Math.Floor(value / WorldSpan + .5f);
        }

        static bool Inside(float x, float z, float cx, float cz, float hx, float hz)
        {
            return Math.Abs(x - cx) < hx + Radius && Math.Abs(z - cz) < hz + Radius;
        }

        bool Blocked(float x, float z)
        {
            return Math.Abs(x) > HalfWidth - Radius || Math.Abs(z) > HalfLength - Radius
                || (z < -5.08f + Radius && Math.Abs(x) < .42f + Radius)
                || (Lower && z > LowerEnd - Radius)
                || Layout.Blocked(x, z, Lower)
                || Inside(x, z, 0, HelmZ, .62f, .32f)
                || (!Breached && Inside(x, z, TableX, 0, TableHalfX, TableHalfZ));
        }

        static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(value, max));

        // Short steps prevent tunnelling through the floor gap at low frame rates.
        public void Step(float seconds, float lateral, float forward, float lift, float lookYaw)
        {
            if (seconds <= 0 || seconds > 1 || float.IsNaN(seconds)) return;
            int steps = (int)Math.Ceiling(seconds * 90);
            float dt = seconds / steps;
            float angle = lookYaw * (float)Math.PI / 180;
            float norm = Math.Max(1, (float)Math.Sqrt(lateral * lateral + forward * forward));
            float dx = (float)(lateral * Math.Cos(angle) + forward * Math.Sin(angle)) / norm;
            float dz = (float)(forward * Math.Cos(angle) - lateral * Math.Sin(angle)) / norm;
            for (int i = 0; i < steps; i++)
            {
                float turn = Piloting ? lateral : 0;
                if (Piloting)
                {
                    Speed = Clamp(Speed + forward * 7 * dt, 0, Layout.MaxSpeed);
                    Altitude = Clamp(Altitude + lift * Layout.Climb * dt, MinAltitude, MaxAltitude);
                }
                if (turn != 0)
                {
                    Heading = (Heading + turn * 36 * dt) % 360;
                    if (Heading < 0) Heading += 360;
                }
                Bank += (-turn * 6 - Bank) * (3 * dt);
                double radians = Heading * Math.PI / 180;
                East = Wrap(East + Speed * dt * (float)Math.Sin(radians));
                North = Wrap(North + Speed * dt * (float)Math.Cos(radians));
                if (encounter >= 0 && encounter < 16)
                {
                    encounter += dt;
                    if (!Breached && encounter >= Warning - .000001)
                    {
                        encounter = Math.Max(Warning, encounter);
                        Breached = true;
                    }
                }

                if (Piloting) continue;
                if (Falling)
                {
                    FallTime += dt;
                    if (FallTime >= Recovery)
                    {
                        X = 0;
                        Z = -3.8f;
                        FallTime = 0;
                        // Finish the flight step without walking on the old input after respawn.
                        dx = dz = 0;
                    }
                    continue;
                }
                if (!Blocked(X + dx * dt * 3.4f, Z)) X += dx * dt * 3.4f;
                if (!Blocked(X, Z + dz * dt * 3.4f)) Z += dz * dt * 3.4f;
                if (OverGap) FallTime = dt;
            }
        }
    }
}
