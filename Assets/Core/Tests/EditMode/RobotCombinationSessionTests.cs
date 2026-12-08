using NUnit.Framework;
using SenacJam.Gameplay.Robots;

namespace SenacJam.Core.Tests.EditMode
{
    public sealed class RobotCombinationSessionTests
    {
        [Test]
        public void CombinesForConfiguredDuration()
        {
            var session = new RobotCombinationSession(15f, 2f);

            Assert.IsTrue(session.TryCombine(1.5f));
            Assert.IsTrue(session.IsCombined);
            Assert.AreEqual(15f, session.RemainingTime);
        }

        [Test]
        public void RejectsRobotsOutsideCombineDistance()
        {
            var session = new RobotCombinationSession(15f, 2f);

            Assert.IsFalse(session.TryCombine(2.1f));
            Assert.IsFalse(session.IsCombined);
        }

        [Test]
        public void SeparatesWhenDurationExpires()
        {
            var session = new RobotCombinationSession(15f, 2f);
            session.TryCombine(1f);

            Assert.IsTrue(session.Tick(15f));
            Assert.IsFalse(session.IsCombined);
            Assert.AreEqual(0f, session.RemainingTime);
        }
    }
}
