using System;
using System.Collections.Generic;

namespace RikshaRace.Logic
{
    /// <summary>The whole simulation: rickshaw, traffic, speed and score. Rendering-free.</summary>
    public sealed class GameWorld
    {
        private readonly ObstacleSpawner spawner;
        private readonly List<Obstacle> obstacles = new List<Obstacle>();
        private readonly List<GameEvent> pending = new List<GameEvent>();
        private float slowdownFor;

        public GameWorld(Random random = null, int laneCount = Tuning.LaneCount)
        {
            LaneCount = laneCount;
            Rickshaw = new Rickshaw(laneCount);
            spawner = new ObstacleSpawner(random ?? new Random(), laneCount);
        }

        public int LaneCount { get; }
        public Rickshaw Rickshaw { get; }
        public IReadOnlyList<Obstacle> Obstacles => obstacles;

        public float Elapsed { get; private set; }
        public float Distance { get; private set; }

        public bool IsOver => Rickshaw.IsWrecked;

        /// <summary>Difficulty ramps from 0 to 1 over <see cref="Tuning.TimeToMaxDifficulty"/>.</summary>
        public float Difficulty => Math.Min(1f, Elapsed / Tuning.TimeToMaxDifficulty);

        /// <summary>Cruising speed before any hit slowdown.</summary>
        public float CruiseSpeed => Math.Min(Tuning.MaxSpeed, Tuning.StartSpeed + Tuning.Acceleration * Elapsed);

        public float Speed => slowdownFor > 0f ? CruiseSpeed * Tuning.HitSlowdownFactor : CruiseSpeed;

        /// <summary>One point per metre travelled.</summary>
        public int Score => (int)Distance;

        /// <summary>Applies a player action immediately; its event is reported by the next <see cref="Update"/>.</summary>
        public void Perform(PlayerAction action)
        {
            if (IsOver) return;
            switch (action)
            {
                case PlayerAction.SteerLeft:
                    if (Rickshaw.Steer(-1)) pending.Add(GameEvent.Steered(Rickshaw.Lane));
                    break;
                case PlayerAction.SteerRight:
                    if (Rickshaw.Steer(1)) pending.Add(GameEvent.Steered(Rickshaw.Lane));
                    break;
                case PlayerAction.Jump:
                    if (Rickshaw.Jump()) pending.Add(GameEvent.Jumped);
                    break;
            }
        }

        public IReadOnlyList<GameEvent> Update(float dt)
        {
            var events = new List<GameEvent>(pending);
            pending.Clear();
            if (IsOver) return events;

            var currentSpeed = Speed;
            Elapsed += dt;
            Distance += currentSpeed * dt;
            if (slowdownFor > 0f) slowdownFor = Math.Max(0f, slowdownFor - dt);

            Rickshaw.Update(dt);
            foreach (var o in obstacles) o.Advance(currentSpeed, dt);
            obstacles.RemoveAll(o => o.Front < Tuning.DespawnBehind || o.X > Tuning.SpawnAhead * 2f);
            obstacles.AddRange(spawner.Update(Distance, Difficulty, obstacles));

            foreach (var o in obstacles)
            {
                if (!o.CollidesWith(Rickshaw)) continue;
                if (o.Spec.IsPickup)
                {
                    o.Consumed = true;
                    Rickshaw.Repair(Tuning.RepairAmount);
                    events.Add(GameEvent.Repaired);
                }
                else if (Rickshaw.TakeDamage(o.Spec.Damage))
                {
                    o.Consumed = true;
                    slowdownFor = Tuning.HitSlowdownTime;
                    events.Add(GameEvent.Hit(o.Kind, Rickshaw.Damage));
                    if (Rickshaw.IsWrecked)
                    {
                        events.Add(GameEvent.Wrecked);
                        break;
                    }
                }
            }

            return events;
        }

        /// <summary>Puts an obstacle on the road. Used by tests.</summary>
        public void Place(Obstacle obstacle) => obstacles.Add(obstacle);
    }
}
