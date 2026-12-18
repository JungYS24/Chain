using System.Collections;
using Chain.Runtime.Rooms;
using Chain.Core.Cycle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chain.Tests.PlayMode
{
    public sealed class ZoneSceneTests
    {
        [UnityTest]
        public IEnumerator LastShelterLoadsNewTerrainAndDeathKeepsIt()
        {
            if (!Application.isBatchMode) Assert.Ignore("Run in batch mode to isolate the player save.");
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return null;
            var root = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                obj=>obj.GetComponent<MovementCourse>()!=null);
            var course = root.GetComponent<MovementCourse>();
            var loop = root.GetComponent<SurvivalLoop>();
            var cycle = loop.Cycle;
            Assert.AreEqual(2,SurvivalLoop.ShelterAt(358,1));
            int oldSeed = loop.Layout.Seed;
            for (int i=0;i<3;i++) cycle.Gather(SurvivalCycle.ResourceType.Food);
            cycle.Gather(SurvivalCycle.ResourceType.Phenethylamine);
            cycle.Deposit(2);
            Assert.IsTrue(cycle.Hibernate(2));
            yield return new WaitForSeconds(1.8f);
            int seed = loop.Layout.Seed;
            Assert.AreNotEqual(oldSeed,seed);
            Assert.AreEqual(358,course.PlayerX,.001f);
            Assert.AreEqual(350,Camera.main.transform.position.x,.001f);
            int index = 0;
            foreach (Transform child in root.transform)
            {
                if (child.name!="Stone") continue;
                var block = loop.Layout.Blocks[index++];
                Assert.AreEqual(block.Left,child.position.x-child.localScale.x/2,.001f);
                Assert.AreEqual(block.Top,child.position.y+child.localScale.y/2,.001f);
            }
            Assert.AreEqual(loop.Layout.Blocks.Length,index);
            cycle.Die();
            yield return new WaitForSeconds(3);
            Assert.AreEqual(seed,loop.Layout.Seed);
            Assert.AreEqual(358,course.PlayerX,.001f);
        }
    }
}
