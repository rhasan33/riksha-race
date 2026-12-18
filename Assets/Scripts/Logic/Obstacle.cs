using System.Collections.Generic;
using System.Linq;

namespace RikshaRace.Logic
{
    public enum ObstacleKind
    {
        Bus,
        Cng,
        Rickshaw,
        Cow,
        Pothole,
        Puddle,
        RepairKit,
        Goat,
        Dog,
        Handcart,
        RubbishPile,
    }

    /// <summary>
    /// Fixed properties of each kind of thing on the road. <see cref="OwnSpeed"/> is how fast
    /// the thing itself travels in the player's direction: slower traffic is overtaken, parked
    /// things approach at full speed.
    /// </summary>
    public sealed class ObstacleSpec
    {
        private static readonly Dictionary<ObstacleKind, ObstacleSpec> Specs = new Dictionary<ObstacleKind, ObstacleSpec>
        {
            { ObstacleKind.Bus, new ObstacleSpec(damage: 45f, length: 10f, ownSpeed: 6f, jumpable: false) },
            { ObstacleKind.Cng, new ObstacleSpec(damage: 25f, length: 2.8f, ownSpeed: 8f, jumpable: false) },
            { ObstacleKind.Rickshaw, new ObstacleSpec(damage: 15f, length: 2.6f, ownSpeed: 4f, jumpable: false) },
            { ObstacleKind.Cow, new ObstacleSpec(damage: 20f, length: 2.2f, ownSpeed: 0f, jumpable: true) },
            { ObstacleKind.Pothole, new ObstacleSpec(damage: 15f, length: 1.4f, ownSpeed: 0f, jumpable: true) },
            { ObstacleKind.Puddle, new ObstacleSpec(damage: 8f, length: 2.2f, ownSpeed: 0f, jumpable: true) },
            { ObstacleKind.RepairKit, new ObstacleSpec(damage: 0f, length: 1f, ownSpeed: 0f, jumpable: false, isPickup: true) },
            { ObstacleKind.Goat, new ObstacleSpec(damage: 12f, length: 1.2f, ownSpeed: 0f, jumpable: true) },
            { ObstacleKind.Dog, new ObstacleSpec(damage: 6f, length: 1f, ownSpeed: 0f, jumpable: true) },
            { ObstacleKind.Handcart, new ObstacleSpec(damage: 20f, length: 2.4f, ownSpeed: 1.5f, jumpable: false) },
            { ObstacleKind.RubbishPile, new ObstacleSpec(damage: 10f, length: 1.6f, ownSpeed: 0f, jumpable: true) },
        };

        private ObstacleSpec(float damage, float length, float ownSpeed, bool jumpable, bool isPickup = false)
        {
            Damage = damage;
            Length = length;
            OwnSpeed = ownSpeed;
            Jumpable = jumpable;
            IsPickup = isPickup;
        }

        public float Damage { get; }
        public float Length { get; }
        public float OwnSpeed { get; }
        public bool Jumpable { get; }
        public bool IsPickup { get; }
        public bool IsVehicle => OwnSpeed > 0f;

        public static ObstacleSpec Of(ObstacleKind kind) => Specs[kind];

        public static IReadOnlyList<ObstacleKind> Hazards { get; } =
            Specs.Where(p => !p.Value.IsPickup).Select(p => p.Key).ToList();
    }

    /// <summary>An obstacle in a lane; <see cref="X"/> is the distance of its rear end ahead of the rickshaw's centre.</summary>
    public sealed class Obstacle
    {
        public Obstacle(ObstacleKind kind, int lane, float x)
        {
            Kind = kind;
            Spec = ObstacleSpec.Of(kind);
            Lane = lane;
            X = x;
        }

        public ObstacleKind Kind { get; }
        public ObstacleSpec Spec { get; }
        public int Lane { get; }
        public float X { get; set; }

        /// <summary>Set once the obstacle has hit the rickshaw or been collected.</summary>
        public bool Consumed { get; set; }

        /// <summary>Set once the obstacle has gone past the rickshaw.</summary>
        public bool Passed { get; set; }

        public float Front => X + Spec.Length;

        public void Advance(float playerSpeed, float dt)
        {
            X -= (playerSpeed - Spec.OwnSpeed) * dt;
        }

        /// <summary>True when this obstacle overlaps the rickshaw along the road.</summary>
        public bool OverlapsRickshaw()
        {
            const float half = Tuning.RickshawLength / 2f;
            return X < half && Front > -half;
        }

        /// <summary>True when this obstacle would collide with <paramref name="rickshaw"/> right now.</summary>
        public bool CollidesWith(Rickshaw rickshaw)
        {
            if (Consumed || rickshaw.OccupiedLane != Lane || !OverlapsRickshaw()) return false;
            if (Spec.Jumpable && rickshaw.IsAirborne) return false;
            return true;
        }
    }
}
