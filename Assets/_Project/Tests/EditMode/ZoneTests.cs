using Chain.Core.Cycle;
using Chain.Core.Player;
using Chain.Core.Rooms;
using NUnit.Framework;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Tests.EditMode
{
    public class ZoneTests
    {
        private static bool Floor(Motor.Block[] terrain,float x)
        {
            foreach (var b in terrain)
                if (b.Bottom<0 && x>b.Left && x<b.Right) return true;
            return false;
        }

        private static void Traverse(Zone zone,int direction,int row)
        {
            var t = new Motor.Tuning { speed=7,jump=12,gravity=28,climb=4,
                grace=.1f,buffer=.12f,impactLimit=18 };
            float left = row*RoomRoutes.Columns*Zone.Width+1;
            float right = (row+1)*RoomRoutes.Columns*Zone.Width-1;
            var m = new Motor(direction>0 ? left : right,1);
            float target = direction>0 ? right : left;
            bool crossing = false;
            for (int i=0;i<8000;i++)
            {
                if (direction*(target-m.X)<=0) return;
                bool jump = m.Grounded && m.Y<=1.01f && !Floor(zone.Blocks,m.X+direction*.51f);
                if (jump) crossing = true;
                if (crossing && !jump && Floor(zone.Blocks,m.X) && Floor(zone.Blocks,m.X-direction*.3f))
                    crossing = false;
                int axis = m.Grounded || m.Hanging || crossing || i==0 ? direction : 0;
                m.Step(.02f,axis,1,jump,t,zone.Blocks,0,zone.Frames[Zone.RoomAt(m.X)]);
                if (m.Y<0 || m.Injured) Assert.Fail($"Fall at {m.X}, seed {zone.Seed}, dir {direction}");
            }
            Assert.Fail($"Stuck at {m.X}, y={m.Y}, seed {zone.Seed}, dir {direction}");
        }

        [Test]
        public void AllLayoutsSupportTravelBothWays()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed=0;seed<16;seed++)
            {
                var zone = new Zone(seed);
                for (int row=0;row<RoomRoutes.Rows;row++)
                {
                    Traverse(zone,1,row);
                    Traverse(zone,-1,row);
                }
                for (int room=0;room<Zone.Count;room++) seen.Add(room*10+Zone.Variant(room,seed));
                foreach (var site in zone.Sites)
                {
                    bool supported=false;
                    foreach (var b in zone.Blocks)
                    {
                        if (b.Left>site.X || site.X>b.Right) continue;
                        if (System.Math.Abs(b.Top+.5f-site.Y)<.001f) supported=true;
                        Assert.IsFalse(b.Bottom<site.Y && site.Y<b.Top);
                    }
                    Assert.IsTrue(supported);
                }
            }
            Assert.AreEqual(27,seen.Count);
        }

        [Test]
        public void DeathKeepsLayoutSleepChangesItAndSaveRestoresIt()
        {
            var c = new SurvivalCycle(new SurvivalCycle.Rules {
                activeDuration=720,disasterDuration=60,minFood=1,minPhenethylamine=1,
                foodCapacity=1,chemicalCapacity=1 });
            var zone = new Zone(c.Checkpoint.seed);
            var blocks = zone.Blocks;
            for (int n=0;n<50;n++)
            {
                int before = c.Checkpoint.seed;
                c.Die();
                c.Wake();
                Assert.AreEqual(before,c.Checkpoint.seed);
                c.Gather(SurvivalCycle.ResourceType.Food);
                c.Gather(SurvivalCycle.ResourceType.Phenethylamine);
                c.Deposit(2);
                Assert.IsTrue(c.Hibernate(2));
                c.Wake();
                Assert.AreNotEqual(Zone.Variant(0,before),Zone.Variant(0,c.Checkpoint.seed));
                zone.Apply(c.Checkpoint.seed);
                Assert.AreSame(blocks,zone.Blocks);
                var loaded = new Zone(c.Checkpoint.seed);
                CollectionAssert.AreEqual(loaded.Blocks,zone.Blocks);
                Assert.AreEqual(2,c.Checkpoint.shelter);
            }
        }
    }
}
