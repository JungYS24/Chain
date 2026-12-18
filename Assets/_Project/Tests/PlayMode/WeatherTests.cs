using System.Collections;
using Chain.Core.Disaster;
using Chain.Runtime.Disaster;
using Chain.Runtime.Rooms;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;

namespace Chain.Tests.PlayMode
{
    public class WeatherTests
    {
        [UnityTest]
        public IEnumerator WarningsStormShelterAndWake()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return new WaitForSeconds(.15f);
            var root = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                obj => obj.GetComponent<MovementCourse>() != null);
            var weather = root.GetComponent<JeyaWeather>();
            var cycle = root.GetComponent<SurvivalLoop>().Cycle;
            var sounds = root.GetComponents<AudioSource>();
            Assert.AreEqual(3,sounds.Length);
            foreach (var s in sounds) Assert.IsTrue(s.loop && s.clip && s.clip.samples>0);
            Assert.AreEqual(0,weather.Level);
            cycle.Tick(433,0);
            Assert.AreEqual(36,weather.ReturningCount);
            cycle.Tick(144,0);
            yield return new WaitForSeconds(.1f);
            Assert.AreEqual(72,weather.ReturningCount);
            Assert.AreEqual(StormRules.Behavior.Return,weather.HunterState);
            cycle.Tick(108,0);
            Assert.AreEqual(108,weather.ReturningCount);
            cycle.Tick(36,0);
            yield return new WaitForSeconds(2);
            Assert.AreEqual(Phase.Disaster,cycle.State);
            Assert.Less(weather.Wind,0);
            Assert.Greater(weather.ActiveRocks,0);
            Assert.AreEqual(StormRules.Behavior.Hidden,weather.HunterState);
            Assert.AreEqual(Chain.Core.Rooms.ThanatosJeyaZone.Door(cycle.Checkpoint.shelter),root.GetComponent<MovementCourse>().PlayerX,.001f);
            cycle.Tick(61,0);
            Assert.AreEqual(Phase.Refuge,cycle.State);
            Assert.AreEqual(0,weather.ActiveRocks);
            cycle.Tick(.02f,-1);
            Assert.AreEqual(Phase.IdealWorld,cycle.State);
            yield return new WaitForSeconds(3);
            Assert.AreEqual(Phase.Active,cycle.State);
            Assert.AreEqual(0,weather.Level);
            Assert.AreEqual(0,weather.Wind);
            Assert.AreEqual(0,weather.ReturningCount);
            Assert.AreEqual(StormRules.Behavior.Patrol,weather.HunterState);
        }
    }
}
