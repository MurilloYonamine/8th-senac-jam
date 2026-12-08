using NUnit.Framework;
using SenacJam.Gameplay.Magnetic;
using UnityEngine;

namespace SenacJam.Core.Tests.EditMode
{
    public sealed class MagneticInteractionTests
    {
        private GameObject _targetObject;
        private MagneticInteractionTarget _target;

        [SetUp]
        public void SetUp()
        {
            _targetObject = new GameObject("MagneticTarget");
            _target = _targetObject.AddComponent<MagneticInteractionTarget>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_targetObject);
        }

        [Test]
        public void MatchingColorsCanInteract()
        {
            Assert.IsTrue(MagneticColorRules.CanInteract(MagneticColor.Red, MagneticColor.Red));
            Assert.IsTrue(MagneticColorRules.CanInteract(MagneticColor.Purple, MagneticColor.Purple));
            Assert.IsFalse(MagneticColorRules.CanInteract(MagneticColor.Red, MagneticColor.Blue));
            Assert.IsFalse(MagneticColorRules.CanInteract(MagneticColor.None, MagneticColor.None));
        }

        [Test]
        public void TargetRejectsDifferentColor()
        {
            Assert.IsFalse(_target.TryInteract(MagneticColor.Blue));
        }

        [Test]
        public void TargetAcceptsRequiredColor()
        {
            Assert.IsTrue(_target.TryInteract(MagneticColor.Red));
        }
    }
}
