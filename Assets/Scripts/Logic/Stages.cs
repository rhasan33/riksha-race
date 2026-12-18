using System.Collections.Generic;

namespace RikshaRace.Logic
{
    /// <summary>Which road set a stage is dressed with. The game maps these to street art.</summary>
    public enum RoadTheme
    {
        Khilgaon,
        Lakeside,
        ShopStreet,
    }

    /// <summary>One race course: how long it is, who races, and how fast the rivals are.</summary>
    public sealed class StageDef
    {
        public StageDef(string name, RoadTheme theme, float length, int rivalCount, float rivalPace)
        {
            Name = name;
            Theme = theme;
            Length = length;
            RivalCount = rivalCount;
            RivalPace = rivalPace;
        }

        public string Name { get; }
        public RoadTheme Theme { get; }

        /// <summary>Metres from the start line to the finish line.</summary>
        public float Length { get; }

        public int RivalCount { get; }

        /// <summary>Rival speed as a fraction of the player's cruising speed; higher is harder.</summary>
        public float RivalPace { get; }
    }

    public static class Stages
    {
        public static readonly IReadOnlyList<StageDef> All = new[]
        {
            new StageDef("Khilgaon", RoadTheme.Khilgaon, 1200f, 4, 0.82f),
            new StageDef("Hatirjheel", RoadTheme.Lakeside, 1600f, 5, 0.90f),
            new StageDef("Old Dhaka Bazaar", RoadTheme.ShopStreet, 2000f, 6, 0.97f),
        };
    }
}
