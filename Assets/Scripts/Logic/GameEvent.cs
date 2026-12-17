using System;

namespace RikshaRace.Logic
{
    public enum PlayerAction
    {
        SteerLeft,
        SteerRight,
        Jump,
    }

    public enum GameEventType
    {
        Steered,
        Jumped,
        Hit,
        Repaired,
        Wrecked,
    }

    /// <summary>Something that happened during an update, for sound, effects and HUD.</summary>
    public readonly struct GameEvent : IEquatable<GameEvent>
    {
        private GameEvent(GameEventType type, int lane = 0, ObstacleKind kind = default, float damage = 0f)
        {
            Type = type;
            Lane = lane;
            Kind = kind;
            Damage = damage;
        }

        public GameEventType Type { get; }

        /// <summary>For <see cref="GameEventType.Steered"/>: the new target lane.</summary>
        public int Lane { get; }

        /// <summary>For <see cref="GameEventType.Hit"/>: what was hit.</summary>
        public ObstacleKind Kind { get; }

        /// <summary>For <see cref="GameEventType.Hit"/>: total damage after the hit.</summary>
        public float Damage { get; }

        public static GameEvent Steered(int lane) => new GameEvent(GameEventType.Steered, lane: lane);
        public static GameEvent Jumped => new GameEvent(GameEventType.Jumped);
        public static GameEvent Hit(ObstacleKind kind, float damage) => new GameEvent(GameEventType.Hit, kind: kind, damage: damage);
        public static GameEvent Repaired => new GameEvent(GameEventType.Repaired);
        public static GameEvent Wrecked => new GameEvent(GameEventType.Wrecked);

        public bool Equals(GameEvent other) =>
            Type == other.Type && Lane == other.Lane && Kind == other.Kind && Damage.Equals(other.Damage);

        public override bool Equals(object obj) => obj is GameEvent other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Type, Lane, Kind, Damage);

        public override string ToString() => $"{Type}(lane={Lane}, kind={Kind}, damage={Damage})";
    }
}
