using Chain.Core.Player;
using Chain.Core.Rooms;
using NUnit.Framework;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Tests.EditMode
{
    public sealed class RouteTests
    {
        [Test]
        public void EveryRoomHasAlternativeAccess()
        {
            int links=0;
            for (int i=0;i<Zone.Count;i++)
            {
                foreach (int d in new[]{-1,1})
                {
                    int h=RoomRoutes.Neighbor(i,d,0), v=RoomRoutes.Neighbor(i,0,d);
                    if (h>=0) { links++; Assert.AreEqual(i,RoomRoutes.Neighbor(h,-d,0)); }
                    if (v>=0) { links++; Assert.AreEqual(i,RoomRoutes.Neighbor(v,0,-d)); }
                }
            }
            Assert.AreEqual(46,links);
            // 어느 방 하나를 제외해도 나머지 방을 모두 방문할 수 있어야 한다.
            for (int skip=0;skip<Zone.Count;skip++)
            {
                var seen=new bool[Zone.Count];
                seen[skip==0?1:0]=true;
                for (int k=0;k<Zone.Count;k++)
                for (int i=0;i<Zone.Count;i++)
                {
                    if (!seen[i]) continue;
                    foreach (int d in new[]{-1,1})
                    {
                        int h=RoomRoutes.Neighbor(i,d,0), v=RoomRoutes.Neighbor(i,0,d);
                        if (h>=0 && h!=skip) seen[h]=true;
                        if (v>=0 && v!=skip) seen[v]=true;
                    }
                }
                for (int i=0;i<Zone.Count;i++) if (i!=skip) Assert.IsTrue(seen[i]);
            }
        }

        [Test]
        public void AllShaftsLandOnSolidGroundInBothDirections()
        {
            var t=new Motor.Tuning { gravity=28, speed=7, climb=4, impactLimit=18 };
            for (int seed=0;seed<16;seed++)
            {
                var zone=new Zone(seed);
                for (int r=0;r<Zone.Count;r++)
                foreach (int d in new[]{-1,1})
                {
                    int destination=RoomRoutes.Neighbor(r,0,d);
                    if (destination<0) continue;
                    var routes=new RoomRoutes();
                    var m=new Motor(RoomRoutes.Mouth(r,d),1);
                    m.Step(.02f,0,0,false,t,zone.Blocks);
                    Assert.IsTrue(m.Grounded);
                    Assert.IsFalse(routes.Begin(m,1,d,false,.5f));
                    Assert.IsFalse(routes.Begin(m,0,d,false,.04f));
                    Assert.IsTrue(routes.Begin(m,0,d,false,.2f));
                    for (int i=0;i<80;i++) routes.Travel(m,.02f,8);
                    Assert.IsFalse(routes.Moving,"moving");
                    Assert.AreEqual(destination,Zone.RoomAt(m.X));
                    Assert.AreEqual(1,m.Y,.001f);
                    foreach (var b in zone.Blocks)
                        Assert.IsFalse(b.Top>1 && m.X+Motor.Radius>b.Left && m.X-Motor.Radius<b.Right,$"room {r}, seed {seed}, x {m.X}, block {b.Left}..{b.Right}");
                    m.Step(.02f,0,0,false,t,zone.Blocks);
                    Assert.IsTrue(m.Grounded);
                    Assert.IsFalse(m.Injured);
                }
                for (int row=1;row<RoomRoutes.Rows;row++)
                foreach (int d in new[]{-1,1})
                {
                    float edge=row*RoomRoutes.Columns*Zone.Width;
                    var m=new Motor(edge-d,1);
                    for (int i=0;i<120;i++) m.Step(.02f,d,1,false,t,zone.Blocks);
                    Assert.Less((m.X-edge)*d,0);
                    Assert.AreEqual(1,m.Y,.001f);
                }
            }
        }
    }
}
