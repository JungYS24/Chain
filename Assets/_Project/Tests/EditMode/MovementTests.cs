using Chain.Core.Player;
using NUnit.Framework;
using Block = Chain.Core.Player.Motor.Block;

namespace Chain.Tests.EditMode
{
    public class MovementTests
    {
        private readonly Motor.Tuning _t = new Motor.Tuning
        {
            speed=7, jump=12, gravity=28, climb=4, grace=.1f, buffer=.12f, impactLimit=18
        };
        private readonly Block[] _blocks = { new Block(0,0,10,1), new Block(5,1,2,4) };

        [Test]
        public void JumpReturnsToFloor()
        {
            var m = new Motor(2,1);
            m.Step(.02f,0,0,false,_t,_blocks);
            m.Step(.02f,0,0,true,_t,_blocks);
            Assert.Greater(m.Y,1);
            for (int i=0;i<50;i++) m.Step(.02f,0,0,false,_t,_blocks);
            Assert.AreEqual(1,m.Y);
            Assert.IsTrue(m.Grounded);
        }

        [Test]
        public void ClimbHangAndMantle()
        {
            var m = new Motor(3,1);
            for (int i=0;i<25;i++) m.Step(.02f,1,1,false,_t,_blocks);
            Assert.AreEqual(5-Motor.Radius,m.X);
            float y = m.Y;
            m.Step(.02f,1,0,false,_t,_blocks);
            Assert.IsTrue(m.Hanging);
            Assert.AreEqual(y,m.Y);
            for (int i=0;i<45;i++) m.Step(.02f,1,1,false,_t,_blocks);
            Assert.Greater(m.X,5);
            Assert.AreEqual(5,m.Y);
        }

        [Test]
        public void JumpStopsAtCeiling()
        {
            var m = new Motor(2,1);
            var tunnel = new[] { _blocks[0], new Block(1,3,3,1) };
            m.Step(.02f,0,0,false,_t,tunnel);
            for (int i=0;i<12;i++)
            {
                m.Step(.02f,0,0,i==0,_t,tunnel);
                Assert.LessOrEqual(m.Y,3-Motor.Height);
            }
            Assert.Less(m.Y,3-Motor.Height);
        }

        [Test]
        public void JumpJustAfterLeavingEdge()
        {
            var m = new Motor(10.3f,1);
            m.Step(.02f,0,0,false,_t,_blocks);
            m.Step(.02f,1,0,false,_t,_blocks);
            Assert.IsFalse(m.Grounded);
            m.Step(.02f,1,0,true,_t,_blocks);
            Assert.Greater(m.Y,1);
        }

        [Test]
        public void RightFaceBlocksRepeatedLeftInput()
        {
            var blocks = new[] { new Block(0,-1,24,2), new Block(6,1,3,1.6f) };
            var m = new Motor(10,1);
            for (int i=0;i<20;i++)
            {
                m.Step(.02f,-1,1,false,_t,blocks);
                Assert.GreaterOrEqual(m.X,9+Motor.Radius-.00001f);
            }
            Assert.IsTrue(m.Hanging);
            Assert.Greater(m.Y,1);
        }

        [TestCase(9,true)]
        [TestCase(4,false)]
        public void ImpactDependsOnHeight(float height,bool expected)
        {
            var m = new Motor(2,height);
            for (int i=0;i<100 && !m.Grounded;i++) m.Step(.02f,0,0,false,_t,_blocks);
            Assert.IsTrue(m.Grounded);
            Assert.AreEqual(expected,m.Injured);
        }
    }
}
