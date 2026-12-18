using Chain.Core.Cycle;
using NUnit.Framework;

namespace Chain.Tests.EditMode
{
    public class EventTests
    {
        [TestCase(SurvivalCycle.DeathCause.Pit)]
        [TestCase(SurvivalCycle.DeathCause.FallImpact)]
        [TestCase(SurvivalCycle.DeathCause.Hunter)]
        [TestCase(SurvivalCycle.DeathCause.Debris)]
        [TestCase(SurvivalCycle.DeathCause.Disaster)]
        public void DeathNotifiesOnceBeforeClearingInventory(SurvivalCycle.DeathCause reason)
        {
            var c = new SurvivalCycle(new SurvivalCycle.Rules {
                activeDuration=720,disasterDuration=60,minFood=1,minPhenethylamine=1,
                foodCapacity=1,chemicalCapacity=1 });
            int deaths=0, pickups=0;
            c.Gathered += item=>pickups++;
            c.Dying += cause=>{
                Assert.AreEqual(reason,cause);
                Assert.AreEqual(1,c.Food);
                deaths++;
            };
            c.Gather(SurvivalCycle.ResourceType.Food);
            c.Gather(SurvivalCycle.ResourceType.Food);
            if (reason==SurvivalCycle.DeathCause.Disaster) c.Tick(780,-1);
            else c.Die(reason);
            c.Die();
            Assert.AreEqual(1,pickups);
            Assert.AreEqual(1,deaths);
            Assert.AreEqual(0,c.Food);
        }
    }
}
