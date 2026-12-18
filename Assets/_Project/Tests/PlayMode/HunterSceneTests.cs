using System.Collections;
using Chain.Core.Player;
using Chain.Runtime.Creatures;
using Chain.Runtime.Disaster;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chain.Tests.PlayMode
{
    public class HunterSceneTests
    {
        [UnityTest]
        public IEnumerator ArticulatedHunterCrossesRoom()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return null;
            var weather=Object.FindFirstObjectByType<JeyaWeather>();
            var rigs=weather.GetComponentsInChildren<HunterRig>();
            Assert.AreEqual(4,rigs.Length);
            var pieces=rigs[0].GetComponentsInChildren<SpriteRenderer>();
            var foot=pieces[2].transform;
            var head=pieces[40].transform;
            Assert.IsTrue(pieces[2].sprite && pieces[40].sprite);
            Vector3 offset=foot.position-head.position;
            var player=new Motor(19.5f,1);
            for (int i=0;i<48;i++) weather.Step(.02f,player,0,false);
            player=new Motor(22,1);
            for (int i=0;i<20;i++) weather.Step(.02f,player,1,false);
            Assert.Greater(head.position.x,20);
            Assert.Greater(Vector3.Distance(offset,foot.position-head.position),.01f);
            bool hit=false;
            for (int i=0;i<30 && !hit;i++) hit=weather.Step(.02f,player,1,false);
            Assert.IsTrue(hit,$"Head at {head.position}, state {weather.HunterState}");
            Assert.AreEqual(Chain.Core.Cycle.SurvivalCycle.DeathCause.Hunter,weather.HitCause);
        }
    }
}
