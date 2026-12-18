using NUnit.Framework;
using Chain.Core.Cycle;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;
using Item = Chain.Core.Cycle.SurvivalCycle.ResourceType;

namespace Chain.Tests.EditMode
{
    public sealed class CycleTests
    {
        private static readonly SurvivalCycle.Rules Rules = new SurvivalCycle.Rules {
            activeDuration=720, disasterDuration=60, minFood=3, minPhenethylamine=1,
            foodCapacity=3, chemicalCapacity=1
        };

        [Test]
        public void AllWarningsFireInOrderEvenWhenSkipping()
        {
            var c = new SurvivalCycle(Rules);
            var events = new System.Collections.Generic.List<Phase>();
            c.Changed += events.Add;
            c.Tick(720,-1);
            CollectionAssert.AreEqual(new[]{Phase.Sign1,Phase.Sign2,Phase.Sign3,Phase.Disaster},events);
            c.Tick(59,-1);
            Assert.AreEqual(Phase.Disaster,c.State);
            c.Tick(1,-1);
            Assert.AreEqual(Phase.IdealWorld,c.State);
            c.Tick(900,0);
            Assert.IsFalse(c.Gather(Item.Food));
            c.Wake();
            c.Tick(431,-1);
            Assert.AreEqual(Phase.Active,c.State);
            Assert.AreEqual(1,c.Checkpoint.cycle);
        }

        [Test]
        public void ShelterProtectsOnlyWhileInside()
        {
            var c = new SurvivalCycle(Rules);
            c.Tick(780,0);
            Assert.AreEqual(Phase.Refuge,c.State);
            Assert.IsFalse(c.Hibernate(0));
            c.Tick(.02f,-1);
            Assert.AreEqual(Phase.IdealWorld,c.State);
        }

        [Test]
        public void BothResourcesMustBeInSameShelter()
        {
            var c = new SurvivalCycle(Rules);
            for (int i=0;i<3;i++) Assert.IsTrue(c.Gather(Item.Food));
            Assert.IsFalse(c.Gather(Item.Food));
            c.Deposit(-1);
            Assert.AreEqual(3,c.Food);
            c.Deposit(1);
            Assert.IsFalse(c.Hibernate(1));
            Assert.IsTrue(c.Gather(Item.Phenethylamine));
            Assert.IsFalse(c.Gather(Item.Phenethylamine));
            c.Deposit(0);
            Assert.IsFalse(c.Hibernate(1));
            Assert.IsFalse(c.Hibernate(0));
            c.Gather(Item.Phenethylamine);
            c.Deposit(1);
            c.Tick(780,1);
            Assert.IsTrue(c.Hibernate(1));
            Assert.IsFalse(c.Hibernate(1));
            Assert.AreEqual(2,c.Checkpoint.cycle);
            Assert.AreEqual(1,c.Checkpoint.shelter);
            Assert.AreEqual(0,c.StoredFood(1));
            Assert.AreEqual(0,c.StoredChemical(0));
            c.Wake();
            Assert.AreEqual(Phase.Active,c.State);
            var loaded = new SurvivalCycle(Rules,c.Checkpoint);
            loaded.Gather(Item.Food);
            loaded.Deposit(1);
            loaded.Gather(Item.Phenethylamine);
            loaded.Die();
            loaded.Wake();
            Assert.AreEqual(0,loaded.Chemical);
            Assert.AreEqual(1,loaded.StoredFood(1));
            Assert.AreEqual(1,loaded.Checkpoint.shelter);
            Assert.AreEqual(2,loaded.Checkpoint.cycle);
            Assert.AreEqual(c.Checkpoint.seed,loaded.Checkpoint.seed);
        }
    }
}
