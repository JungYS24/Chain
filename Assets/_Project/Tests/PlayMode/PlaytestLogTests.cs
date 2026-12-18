using System;
using System.IO;
using System.Linq;
using Chain.Core.Cycle;
using Chain.Runtime.Playtest;
using NUnit.Framework;

namespace Chain.Tests.PlayMode
{
    public sealed class PlaytestLogTests
    {
        [Test]
        public void CsvTracksRealReturnsAndPreLossSnapshots()
        {
            string dir = Path.Combine(UnityEngine.Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
            var c = new SurvivalCycle(new SurvivalCycle.Rules {
                activeDuration=720,disasterDuration=60,minFood=1,minPhenethylamine=1,
                foodCapacity=2,chemicalCapacity=1 });
            using (var log = new PlaytestLog(c,dir))
            {
                log.Spawn(1,1,0);
                log.Position(1,1,0);
                log.Position(2,1,-1);
                c.Tick(450,-1);
                c.Gather(SurvivalCycle.ResourceType.Food);
                log.Position(1.5f,1,0);
                log.Position(1.2f,1,0);
                c.Deposit(0);
                log.Position(24.7f,-2.1f,-1);
                c.Gather(SurvivalCycle.ResourceType.Phenethylamine);
                c.Die(SurvivalCycle.DeathCause.Pit);
                c.Die();
                c.Wake();
                log.Spawn(1,1,0);
                log.Position(4,1,-1);
                c.Gather(SurvivalCycle.ResourceType.Phenethylamine);
                log.Position(1,1,0);
                c.Deposit(0);
                Assert.IsTrue(c.Hibernate(0));
                c.Wake();
                log.Spawn(1,1,0);
                log.Position(351,1,-1);
                c.Tick(780,-1);
                Assert.IsFalse(log.Failed);
            }
            var file = Directory.GetFiles(dir,"*.csv").Single();
            var rows = File.ReadAllLines(file).Skip(1).Select(x=>x.Split(',')).ToArray();
            Assert.IsTrue(rows.All(r=>r.Length==20));
            Assert.AreEqual(2,rows.Count(r=>r[8]=="return"));
            var first = rows.First(r=>r[8]=="return");
            Assert.AreEqual("450.000",first[6]);
            Assert.AreEqual("Sign1",first[7]);
            Assert.AreEqual("0",first[13]);
            Assert.IsTrue(DateTimeOffset.TryParse(first[2],out _));
            var deaths = rows.Where(r=>r[8]=="death").ToArray();
            Assert.AreEqual(2,deaths.Length);
            Assert.AreEqual("Pit",deaths[0][9]);
            Assert.AreEqual("1",deaths[0][10]);
            Assert.AreEqual("24.700",deaths[0][11]);
            Assert.AreEqual("-2.100",deaths[0][12]);
            Assert.AreEqual("1",deaths[0][15]);
            Assert.AreEqual("Disaster",deaths[1][9]);
            Assert.AreEqual("3",deaths[1][4]);
            Assert.AreEqual("17",deaths[1][10]);
            var sleep = rows.Single(r=>r[8]=="hibernate");
            Assert.AreEqual("1",sleep[5]);
            Assert.AreEqual("1",sleep[16]);
            Assert.AreEqual("1",sleep[17]);
            Assert.AreEqual("end",rows.Last()[8]);
            File.Delete(file);
            Directory.Delete(dir);
        }
    }
}
