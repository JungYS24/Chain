using Chain.Core.Rooms;
using Chain.Core.Player;
using NUnit.Framework;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Tests.EditMode
{
    public class StructureTests
    {
        private readonly Motor.Tuning _t=new Motor.Tuning { speed=7,jump=12,gravity=28,climb=4,
            grace=.1f,buffer=.12f,impactLimit=18 };

        [Test]
        public void TunnelLocksLowPoseUntilClear()
        {
            var z=new Zone(173);
            var m=new Motor(5,1);
            m.Step(.02f,0,0,false,_t,z.Blocks);
            for (int i=0;i<36;i++) m.Step(.02f,1,-1,false,_t,z.Blocks);
            Assert.IsTrue(m.Crawling);
            Assert.Greater(m.X,7);
            for (int i=0;i<10;i++) m.Step(.02f,1,0,true,_t,z.Blocks);
            Assert.IsTrue(m.Crawling);
            Assert.AreEqual(1,m.Y);
            for (int i=0;i<28;i++) m.Step(.02f,1,0,false,_t,z.Blocks);
            Assert.IsFalse(m.Crawling);
            Assert.Greater(m.X,9.32f);
        }

        [Test]
        public void CableToBarAndDeckAcrossSeeds()
        {
            for (int seed=0;seed<16;seed++)
            {
                var zone=new Zone(seed);
                for (int i=0;i<Zone.Count;i++)
                foreach (int d in new[]{-1,1})
                {
                    var f=zone.Frames[i];
                    var m=new Motor(f.Cable,f.Foot);
                    m.Step(.02f,0,0,false,_t,zone.Blocks);
                    Assert.IsTrue(m.Grounded,$"base {i}/{seed}");
                    for (int k=0;k<120;k++) m.Step(.02f,0,1,false,_t,zone.Blocks,0,f,true);
                    Assert.AreEqual(Motor.Grip.Cable,m.Hold,$"shaft {i}/{seed}");
                    Assert.AreEqual(f.Crown-Motor.Height,m.Y,.001f);
                    for (int k=0;k<50;k++) m.Step(.02f,d,0,false,_t,zone.Blocks,0,f,true);
                    Assert.AreEqual(Motor.Grip.Bar,m.Hold,$"bar {i}/{seed}");
                    Assert.AreEqual(d<0 ? f.Left : f.Right,m.X,.001f);
                    for (int k=0;k<20;k++) m.Step(.02f,0,0,false,_t,zone.Blocks,0,f,false);
                    Assert.IsTrue(m.Grounded && m.Y>4,$"deck {i}/{seed}");
                }
            }
        }

        [Test]
        public void JumpGrabAndLaunch()
        {
            var z=new Zone(173);
            var m=new Motor(4,1);
            m.Step(.02f,0,0,false,_t,z.Blocks);
            for (int i=0;i<25;i++) m.Step(.02f,0,0,i==0,_t,z.Blocks,0,z.Frames[0],true);
            Assert.AreEqual(Motor.Grip.Bar,m.Hold);
            float start=m.Y;
            m.Step(.02f,1,0,true,_t,z.Blocks,0,z.Frames[0],true);
            Assert.AreEqual(Motor.Grip.Free,m.Hold);
            Assert.Greater(m.Y,start);
        }
    }
}
