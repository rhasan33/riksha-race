using System;

namespace RikshaRace.Logic
{
    /// <summary>Tallies what happened in one run, for the results screen.</summary>
    public sealed class RunStats
    {
        public int NearMisses { get; private set; }
        public int Jumps { get; private set; }
        public int CleanRides { get; private set; }
        public int Hits { get; private set; }
        public int Repairs { get; private set; }
        public int BestMultiplier { get; private set; } = 1;

        /// <summary>Counts an event; <paramref name="multiplier"/> is the score multiplier after it.</summary>
        public void Record(GameEvent e, int multiplier)
        {
            switch (e.Type)
            {
                case GameEventType.NearMiss: NearMisses++; break;
                case GameEventType.JumpedOver: Jumps++; break;
                case GameEventType.CleanRide: CleanRides++; break;
                case GameEventType.Hit: Hits++; break;
                case GameEventType.Repaired: Repairs++; break;
            }

            BestMultiplier = Math.Max(BestMultiplier, multiplier);
        }
    }
}
