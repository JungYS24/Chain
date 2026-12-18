using Chain.Core.Creatures;
using Chain.Core.Disaster;
using Chain.Core.Rooms;
using NUnit.Framework;
using State = Chain.Core.Disaster.StormRules.Behavior;

namespace Chain.Tests.EditMode
{
    public class HunterTests
    {
        [Test]
        public void AllSitesConnectedAfterTerrainChanges()
        {
            var zone=new ThanatosJeyaZone(173);
            var map=new HunterMap(zone);
            var path=new int[1024];
            for (int seed=0;seed<16;seed++)
            {
                zone.Apply(seed);
                map.Rebuild();
                int start=map.Nearest(19.5f,1.25f);
                foreach (var site in zone.Sites)
                {
                    int goal=map.Nearest(site.X,site.Y);
                    Assert.IsTrue(map.Walkable(goal));
                    int count=map.Plan(start,goal,path);
                    Assert.AreEqual(goal,count==0 ? start : path[count-1]);
                }
            }
        }

        private static SurfaceHunter Start(HunterMap map)
        {
            var h=new SurfaceHunter(map,15.5f,23.45f,new StormRules.Tuning {
                sight=3.8f,alertTime=.85f,patrolSpeed=1.2f,chaseSpeed=4.6f,trailSeconds=8 });
            h.Step(1,0,19.5f,1,1.2f,false);
            return h;
        }

        [TestCase(122.5f,true)]
        [TestCase(28.5f,false)]
        public void PursueAndReturn(float target,bool vertical)
        {
            var zone=new ThanatosJeyaZone(173);
            var h=Start(new HunterMap(zone));
            bool reached=false,shaft=false,leap=false,high=false;
            for (int i=0;i<500 && !reached;i++)
            {
                reached=h.Step(.02f,0,target,1,1.2f,false);
                shaft|=h.InShaft;
                leap|=h.Leaping;
                if (h.InShaft) continue;
                high|=h.Y>2;
                foreach (var b in zone.Blocks)
                    if (h.X>b.Left && h.X<b.Right && h.Y>b.Bottom && h.Y<b.Top)
                        Assert.Fail($"Inside terrain at {h.X},{h.Y}");
            }
            Assert.IsTrue(reached,$"Stopped at {h.X},{h.Y}");
            Assert.AreEqual(vertical,shaft);
            Assert.IsTrue(vertical ? high : leap);
            for (int i=0;i<550;i++)
                Assert.IsFalse(h.Step(.02f,2,target,1,1.2f,false));
            Assert.AreEqual(State.Hidden,h.Behavior);
            Assert.AreEqual(23.5f,h.X,.01f);
        }

        [Test]
        public void LoseTrailAndRespectCover()
        {
            var map=new HunterMap(new ThanatosJeyaZone(173));
            Assert.IsFalse(map.Visible(19,1.3f,19,.1f));
            var h=Start(map);
            for (int i=0;i<405;i++) h.Step(.02f,0,355,1,1.2f,false);
            Assert.AreEqual(State.Patrol,h.Behavior);
        }
    }
}
