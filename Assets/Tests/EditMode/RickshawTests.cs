using System;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class RickshawTests
    {
        private Rickshaw rickshaw;

        [SetUp]
        public void SetUp() => rickshaw = new Rickshaw(3);

        [Test]
        public void StartsInTheMiddleLaneOnTheGroundUndamaged()
        {
            Assert.AreEqual(1, rickshaw.Lane);
            Assert.AreEqual(1, rickshaw.OccupiedLane);
            Assert.IsFalse(rickshaw.IsAirborne);
            Assert.AreEqual(0f, rickshaw.Damage);
            Assert.IsFalse(rickshaw.IsWrecked);
        }

        [Test]
        public void SteeringChangesLaneUntilTheEdgeOfTheRoad()
        {
            Assert.IsTrue(rickshaw.Steer(1));
            Assert.AreEqual(2, rickshaw.Lane);
            Assert.IsFalse(rickshaw.Steer(1));
            Assert.AreEqual(2, rickshaw.Lane);
            Assert.IsTrue(rickshaw.Steer(-1));
            Assert.IsTrue(rickshaw.Steer(-1));
            Assert.IsFalse(rickshaw.Steer(-1));
            Assert.AreEqual(0, rickshaw.Lane);
        }

        [Test]
        public void SteeringRejectsInvalidDirections()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => rickshaw.Steer(2));
        }

        [Test]
        public void MovesSmoothlyToTheTargetLane()
        {
            rickshaw.Steer(1);
            rickshaw.Update(0.05f);
            Assert.AreEqual(1.3f, rickshaw.LanePosition, 1e-4f);
            Assert.AreEqual(1, rickshaw.OccupiedLane);
            rickshaw.Update(0.05f);
            Assert.AreEqual(2, rickshaw.OccupiedLane);
            rickshaw.Update(1f);
            Assert.AreEqual(2f, rickshaw.LanePosition);
        }

        [Test]
        public void JumpFollowsAnArcAndLands()
        {
            Assert.IsTrue(rickshaw.Jump());
            Assert.IsTrue(rickshaw.IsAirborne);
            Assert.IsFalse(rickshaw.Jump(), "cannot jump twice");
            rickshaw.Update(Tuning.JumpDuration / 2);
            Assert.AreEqual(Tuning.JumpHeight, rickshaw.Height, 1e-4f);
            rickshaw.Update(Tuning.JumpDuration / 2 + 0.01f);
            Assert.IsFalse(rickshaw.IsAirborne);
            Assert.AreEqual(0f, rickshaw.Height);
            Assert.IsTrue(rickshaw.Jump(), "can jump again after landing");
        }

        [Test]
        public void DamageIsFollowedByAShortInvulnerabilityWindow()
        {
            Assert.IsTrue(rickshaw.TakeDamage(30f));
            Assert.AreEqual(30f, rickshaw.Damage);
            Assert.IsFalse(rickshaw.TakeDamage(30f));
            Assert.AreEqual(30f, rickshaw.Damage);
            rickshaw.Update(Tuning.InvulnerableAfterHit);
            Assert.IsTrue(rickshaw.TakeDamage(30f));
            Assert.AreEqual(60f, rickshaw.Damage);
        }

        [Test]
        public void DamageIsCappedAndWrecksTheRickshaw()
        {
            rickshaw.TakeDamage(250f);
            Assert.AreEqual(Tuning.MaxDamage, rickshaw.Damage);
            Assert.AreEqual(1f, rickshaw.DamageFraction);
            Assert.IsTrue(rickshaw.IsWrecked);
            rickshaw.Update(5f);
            Assert.IsFalse(rickshaw.TakeDamage(1f), "a wrecked rickshaw takes no more damage");
        }

        [Test]
        public void RepairReducesDamageButNotBelowZero()
        {
            rickshaw.TakeDamage(30f);
            rickshaw.Repair(20f);
            Assert.AreEqual(10f, rickshaw.Damage);
            rickshaw.Repair(50f);
            Assert.AreEqual(0f, rickshaw.Damage);
        }
    }
}
