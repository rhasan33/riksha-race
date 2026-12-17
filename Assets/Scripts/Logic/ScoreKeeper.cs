using System;

namespace RikshaRace.Logic
{
    /// <summary>
    /// Points for a run. Distance earns points continuously; risky moves (near misses and
    /// jumping hazards) build a combo that raises a multiplier on everything; riding a stretch
    /// without a hit earns a clean-ride bonus. A hit resets the combo and the clean stretch.
    /// </summary>
    public sealed class ScoreKeeper
    {
        public const int NearMissPoints = 50;
        public const int JumpPoints = 75;
        public const int CleanRidePoints = 200;
        public const float CleanRideDistance = 250f;

        /// <summary>Seconds a combo survives without another risky move.</summary>
        public const float ComboWindow = 4f;

        /// <summary>Risky moves needed to raise the multiplier by one.</summary>
        public const int MovesPerMultiplier = 3;

        public const int MaxMultiplier = 5;

        private double points;
        private float comboTimer;

        public int Points => (int)points;
        public int Combo { get; private set; }
        public int Multiplier => Math.Min(MaxMultiplier, 1 + Combo / MovesPerMultiplier);

        /// <summary>Seconds left before the combo lapses; 0 when there is no combo.</summary>
        public float ComboTimeLeft => Combo > 0 ? comboTimer : 0f;

        /// <summary>Metres ridden since the last hit or clean-ride bonus.</summary>
        public float CleanDistance { get; private set; }

        /// <summary>Adds distance points and ages the combo. Returns a clean-ride bonus, or 0.</summary>
        public int Travel(float metres, float dt)
        {
            points += metres * Multiplier;
            if (Combo > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f)
                {
                    Combo = 0;
                    comboTimer = 0f;
                }
            }

            CleanDistance += metres;
            if (CleanDistance < CleanRideDistance) return 0;
            CleanDistance -= CleanRideDistance;
            var bonus = CleanRidePoints * Multiplier;
            points += bonus;
            return bonus;
        }

        /// <summary>Scores a risky move worth <paramref name="basePoints"/>; returns the points given.</summary>
        public int Award(int basePoints)
        {
            Combo++;
            comboTimer = ComboWindow;
            var given = basePoints * Multiplier;
            points += given;
            return given;
        }

        public void Hit()
        {
            Combo = 0;
            comboTimer = 0f;
            CleanDistance = 0f;
        }
    }
}
