using Chain.Core.Creatures;
using Chain.Core.Disaster;
using Chain.Core.Player;
using NUnit.Framework;
using State = Chain.Core.Disaster.StormRules.Behavior;

namespace Chain.Tests.EditMode
{
    public class StormTests
    {
        private static SurfaceHunter Hunter() => new SurfaceHunter(new HunterMap(new Chain.Core.Rooms.ThanatosJeyaZone(173)),15.5f,23.45f,
            new StormRules.Tuning { sight=4, alertTime=.8f, patrolSpeed=1, chaseSpeed=4.6f, trailSeconds=8 });

        [Test]
        public void AlertBeforeAttackAndRetreatAtSecondSign()
        {
            var h = Hunter();
            Assert.IsFalse(h.Step(.4f,0,19.5f,1,1.2f,false));
            Assert.AreEqual(State.Alert,h.Behavior);
            Assert.IsTrue(h.Step(.5f,1,19.5f,1,1.2f,false));
            Assert.AreEqual(State.Chase,h.Behavior);
            Assert.IsFalse(h.Step(.02f,2,19.5f,1,1.2f,false));
            Assert.AreEqual(State.Return,h.Behavior);
            Assert.IsFalse(h.Step(2,3,22,1,1.2f,false));
            Assert.AreEqual(State.Hidden,h.Behavior);
            h.Reset();
            Assert.AreEqual(State.Patrol,h.Behavior);
        }

        [Test]
        public void JumpAndCoverBreakContact()
        {
            var h = Hunter();
            Assert.IsFalse(h.Step(1,0,19.5f,2,1.2f,false));
            Assert.IsFalse(h.Step(.1f,0,19.5f,1,1.2f,true));
            Assert.AreEqual(State.Patrol,h.Behavior);
            Assert.IsFalse(h.Step(.1f,0,19.5f,1,1.2f,false));
            Assert.AreEqual(State.Alert,h.Behavior);
        }

        [Test]
        public void FallingShardWarnsAndStopsOnHighestSurface()
        {
            var s = new StormRules.Debris();
            var terrain = new[] {new Motor.Block(0,0,10,1),new Motor.Block(3,1,3,3)};
            s.Start(4,.8f,terrain);
            Assert.IsFalse(s.Step(.5f,32,4,4));
            Assert.AreEqual(12,s.Y);
            Assert.IsFalse(s.Step(.4f,32,4,4));
            Assert.IsTrue(s.Step(1,32,4,4));
            Assert.IsFalse(s.Active);
            Assert.AreEqual(4,s.Floor);
            s.Start(4,0,terrain);
            Assert.IsFalse(s.Step(1,32,4,1));
        }

        [Test]
        public void WindCannotPushThroughWallOrStartClimb()
        {
            var m = new Motor(4,1);
            var terrain = new[] {new Motor.Block(0,0,10,1),new Motor.Block(1,1,2,2)};
            for (int i=0;i<60;i++) m.Step(.02f,0,1,false,new Motor.Tuning{gravity=28},terrain,-3);
            Assert.AreEqual(3+Motor.Radius,m.X,.001f);
            Assert.IsFalse(m.Hanging);
        }
    }
}
