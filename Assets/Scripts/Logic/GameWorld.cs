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
        private float velocity = Tuning.StartSpeed;
        private bool gas;
        private bool brake;

        public GameWorld(Random random = null, int laneCount = Tuning.LaneCount)
        {
            LaneCount = laneCount;
            Rickshaw = new Rickshaw(laneCount);
            spawner = new ObstacleSpawner(random ?? new Random(), laneCount);
        }

        public int LaneCount { get; }
        public Rickshaw Rickshaw { get; }
        public ScoreKeeper Scoring { get; } = new ScoreKeeper();
        public IReadOnlyList<Obstacle> Obstacles => obstacles;

        public float Elapsed { get; private set; }
        public float Distance { get; private set; }

        public bool IsOver => Rickshaw.IsWrecked;

        /// <summary>Difficulty ramps from 0 to 1 over <see cref="Tuning.TimeToMaxDifficulty"/>.</summary>
        public float Difficulty => Math.Min(1f, Elapsed / Tuning.TimeToMaxDifficulty);

        /// <summary>Cruising speed before any hit slowdown.</summary>
        public float CruiseSpeed => Math.Min(Tuning.MaxSpeed, Tuning.StartSpeed + Tuning.Acceleration * Elapsed);

        /// <summary>
        /// When true the player's pedals set the speed (a race); when false the speed ramps up on its
        /// own with time, as in the endless run.
        /// </summary>
        public bool ManualThrottle { get; set; }

        /// <summary>True while slipstreaming a rival: a higher top speed and a stronger pull.</summary>
        public bool Drafting { get; set; }

        public bool Accelerating => gas && !brake;
        public bool Braking => brake;

        /// <summary>The speed before any hit slowdown: the pedals' speed in a race, else the automatic cruise.</summary>
        public float BaseSpeed => ManualThrottle ? velocity : CruiseSpeed;

        public float Speed => slowdownFor > 0f ? BaseSpeed * Tuning.HitSlowdownFactor : BaseSpeed;

        /// <summary>Holds the pedals for the coming updates. Braking wins over accelerating.</summary>
        public void SetPedals(bool accelerate, bool braking)
        {
            gas = accelerate;
            brake = braking;
        }

        /// <summary>Points for the run: distance plus bonuses, times the combo multiplier.</summary>
        public int Score => Scoring.Points;

        /// <summary>Whole metres ridden.</summary>
        public int Metres => (int)Distance;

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

            if (ManualThrottle) UpdateVelocity(dt);
            var currentSpeed = Speed;
            Elapsed += dt;
            Distance += currentSpeed * dt;
            var cleanBonus = Scoring.Travel(currentSpeed * dt, dt);
            if (cleanBonus > 0) events.Add(GameEvent.CleanRide(cleanBonus));
            if (slowdownFor > 0f) slowdownFor = Math.Max(0f, slowdownFor - dt);

            Rickshaw.Update(dt);
            foreach (var o in obstacles) o.Advance(currentSpeed, dt);
            ScorePassedObstacles(events);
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
                    Scoring.Hit();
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

        private void UpdateVelocity(float dt)
        {
            var boost = Drafting ? Tuning.DraftBoost : 1f;
            var top = Tuning.MaxSpeed * boost;
            if (brake)
                velocity = Math.Max(Math.Min(velocity, Tuning.BrakeFloorSpeed), velocity - Tuning.BrakeDeceleration * dt);
            else if (gas)
                velocity = Math.Min(top, velocity + Tuning.PedalAcceleration * boost * dt);
            else
                velocity = Math.Max(Math.Min(velocity, Tuning.CoastFloorSpeed), velocity - Tuning.CoastDeceleration * dt);
            if (velocity > top) velocity = Math.Max(top, velocity - Tuning.BrakeDeceleration * dt);
        }

        /// <summary>
        /// Rewards hazards the rickshaw just got past: a near miss for one in the next lane, a
        /// jump for a jumpable one in its own lane. Nothing counts while recovering from a hit.
        /// </summary>
        private void ScorePassedObstacles(List<GameEvent> events)
        {
            const float half = Tuning.RickshawLength / 2f;
            foreach (var o in obstacles)
            {
                if (o.Passed || o.Front >= -half) continue;
                o.Passed = true;
                if (o.Consumed || o.Spec.IsPickup || Rickshaw.IsInvulnerable || IsOver) continue;
                var gap = Math.Abs(o.Lane - Rickshaw.OccupiedLane);
                if (gap == 1)
                    events.Add(GameEvent.NearMiss(o.Kind, Scoring.Award(ScoreKeeper.NearMissPoints)));
                else if (gap == 0 && o.Spec.Jumpable)
                    events.Add(GameEvent.JumpedOver(o.Kind, Scoring.Award(ScoreKeeper.JumpPoints)));
            }
        }

        /// <summary>Puts an obstacle on the road. Used by tests.</summary>
        public void Place(Obstacle obstacle) => obstacles.Add(obstacle);
    }
}
