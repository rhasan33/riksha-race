using NUnit.Framework;
using RikshaRace.Game;
using UnityEngine;

namespace RikshaRace.Tests
{
    public class ModelFittingTests
    {
        private GameObject prefab;
        private GameObject parent;

        [SetUp]
        public void SetUp()
        {
            // A stand-in "downloaded model": a 2 x 1 x 4 box, off-centre and below ground.
            prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prefab.transform.localScale = new Vector3(2f, 1f, 4f);
            prefab.transform.position = new Vector3(3f, -2f, 5f);
            parent = new GameObject("Parent");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(parent);
        }

        [Test]
        public void ScalesToLengthAndPlacesRearOnTheGroundAtTheCentre()
        {
            var fitted = ModelFitting.Instantiate(new ModelEntry { prefab = prefab }, parent.transform, 8f, "Fitted");
            var b = ModelFitting.LocalBounds(fitted.transform);
            Assert.AreEqual(8f, b.size.z, 1e-3f);
            Assert.AreEqual(4f, b.size.x, 1e-3f, "scaled uniformly");
            Assert.AreEqual(0f, b.min.z, 1e-3f);
            Assert.AreEqual(0f, b.min.y, 1e-3f);
            Assert.AreEqual(0f, b.center.x, 1e-3f);
            Assert.IsEmpty(fitted.GetComponentsInChildren<Collider>(), "colliders are stripped");
        }

        [Test]
        public void YawTurnsTheModelBeforeMeasuring()
        {
            var fitted = ModelFitting.Instantiate(new ModelEntry { prefab = prefab, yaw = 90f }, parent.transform, 4f, "Turned");
            var b = ModelFitting.LocalBounds(fitted.transform);
            // after a quarter turn the 2 m side runs along the road, so it is scaled up to 4 m
            Assert.AreEqual(4f, b.size.z, 1e-3f);
            Assert.AreEqual(8f, b.size.x, 1e-3f);
        }

        [Test]
        public void CanFitByHeight()
        {
            var fitted = ModelFitting.Instantiate(new ModelEntry { prefab = prefab }, parent.transform, 1.7f, "Person", fitHeight: true);
            Assert.AreEqual(1.7f, ModelFitting.LocalBounds(fitted.transform).size.y, 1e-3f);
        }

        [Test]
        public void UnsetEntriesAreReportedAsMissing()
        {
            Assert.IsFalse(new ModelEntry().IsSet);
            Assert.IsTrue(new ModelEntry { prefab = prefab }.IsSet);
        }
    }
}
