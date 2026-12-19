namespace RikshaRace.Logic
{
    /// <summary>Gameplay numbers in one place. Distances are metres, times are seconds.</summary>
    public static class Tuning
    {
        public const int LaneCount = 3;

        public const float StartSpeed = 10f;
        public const float MaxSpeed = 24f;
        public const float Acceleration = 0.12f;

        /// <summary>Race throttle, metres per second squared. Brake is about three times the coast rate.</summary>
        public const float PedalAcceleration = 6f;
        public const float CoastDeceleration = 1.5f;
        public const float BrakeDeceleration = 5f;

        /// <summary>Coasting never slows below this; hard braking never below <see cref="BrakeFloorSpeed"/>.</summary>
        public const float CoastFloorSpeed = 6f;
        public const float BrakeFloorSpeed = 2f;

        /// <summary>Slipstream: top speed and pull are this much higher while tucked in behind a rival.</summary>
        public const float DraftBoost = 1.1f;
        public const float DraftTime = 1f;
        public const float DraftRange = 14f;

        public const float LaneSwitchSpeed = 6f;
        public const float JumpDuration = 0.75f;
        public const float JumpHeight = 1.6f;

        public const float MaxDamage = 100f;
        public const float InvulnerableAfterHit = 1.0f;
        public const float HitSlowdownFactor = 0.6f;
        public const float HitSlowdownTime = 1.2f;

        /// <summary>The rickshaw spans this many metres along the road, centred on x = 0.</summary>
        public const float RickshawLength = 2.6f;

        public const float SpawnAhead = 70f;
        public const float DespawnBehind = -12f;
        public const float FirstSpawnDistance = 2f;
        public const float MaxGap = 20f;
        public const float MinGap = 8f;
        public const float GapJitter = 6f;
        public const float RepairChance = 0.06f;
        public const float RepairAmount = 20f;

        /// <summary>Seconds of play before difficulty reaches its maximum.</summary>
        public const float TimeToMaxDifficulty = 120f;
    }
}
