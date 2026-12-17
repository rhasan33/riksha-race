namespace RikshaRace.Logic
{
    /// <summary>Where the best score is kept between sessions.</summary>
    public interface IScoreStore
    {
        int Load();
        void Save(int score);
    }

    /// <summary>Tracks the best score and persists new records.</summary>
    public sealed class HighScore
    {
        private readonly IScoreStore store;

        public HighScore(IScoreStore store)
        {
            this.store = store;
            Best = store.Load();
        }

        public int Best { get; private set; }

        /// <summary>Records <paramref name="score"/>; returns true if it is a new best.</summary>
        public bool Submit(int score)
        {
            if (score <= Best) return false;
            Best = score;
            store.Save(score);
            return true;
        }
    }
}
