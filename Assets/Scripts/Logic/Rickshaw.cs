using System;

namespace RikshaRace.Logic
{
    /// <summary>The player's rickshaw: lane position, jumping and damage.</summary>
    public sealed class Rickshaw
    {
        private float jumpTime = -1f;

        public Rickshaw(int laneCount = Tuning.LaneCount)
        {
            LaneCount = laneCount;
            Lane = laneCount / 2;
            LanePosition = Lane;
        }

        public int LaneCount { get; }

        /// <summary>The lane the rickshaw is steering towards. Lane 0 is the leftmost.</summary>
        public int Lane { get; private set; }

        /// <summary>Continuous lane position, used for smooth movement between lanes.</summary>
        public float LanePosition { get; private set; }

        /// <summary>The lane the rickshaw physically occupies right now.</summary>
        public int OccupiedLane => (int)Math.Round(LanePosition, MidpointRounding.AwayFromZero);

        public bool IsAirborne => jumpTime >= 0f;

        /// <summary>Height above the road in metres; a parabola over the jump.</summary>
        public float Height
        {
            get
            {
                if (!IsAirborne) return 0f;
                var t = jumpTime / Tuning.JumpDuration;
                return 4f * Tuning.JumpHeight * t * (1f - t);
            }
        }

        public float Damage { get; private set; }
        public bool IsWrecked => Damage >= Tuning.MaxDamage;
        public float DamageFraction => Math.Min(Damage / Tuning.MaxDamage, 1f);

        public float InvulnerableFor { get; private set; }
        public bool IsInvulnerable => InvulnerableFor > 0f;

        /// <summary>Steers one lane right (+1) or left (-1). Returns false at the edge of the road.</summary>
        public bool Steer(int direction)
        {
            if (direction != 1 && direction != -1)
                throw new ArgumentOutOfRangeException(nameof(direction), "direction must be 1 or -1");
            var target = Lane + direction;
            if (target < 0 || target >= LaneCount) return false;
            Lane = target;
            return true;
        }

        /// <summary>Starts a jump. Returns false if already in the air.</summary>
        public bool Jump()
        {
            if (IsAirborne) return false;
            jumpTime = 0f;
            return true;
        }

        public void Update(float dt)
        {
            var diff = Lane - LanePosition;
            var step = Tuning.LaneSwitchSpeed * dt;
            LanePosition = Math.Abs(diff) <= step ? Lane : LanePosition + step * Math.Sign(diff);

            if (IsAirborne)
            {
                jumpTime += dt;
                if (jumpTime >= Tuning.JumpDuration) jumpTime = -1f;
            }

            if (InvulnerableFor > 0f) InvulnerableFor = Math.Max(0f, InvulnerableFor - dt);
        }

        /// <summary>Applies damage unless recently hit. Returns true if damage was taken.</summary>
        public bool TakeDamage(float amount)
        {
            if (IsInvulnerable || IsWrecked) return false;
            Damage = Math.Min(Tuning.MaxDamage, Damage + amount);
            InvulnerableFor = Tuning.InvulnerableAfterHit;
            return true;
        }

        public void Repair(float amount)
        {
            Damage = Math.Max(0f, Damage - amount);
        }
    }
}
