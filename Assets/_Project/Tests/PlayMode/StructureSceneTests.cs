using System.Collections;
using Chain.Runtime.Rooms;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chain.Tests.PlayMode
{
    public class StructureSceneTests
    {
        [UnityTest]
        public IEnumerator CrawlUnderPillarThenReachUpperDeck()
        {
            if (!Application.isBatchMode) Assert.Ignore("Use batch mode for an isolated save");
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return null;
            var root=System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                obj=>obj.GetComponent<MovementCourse>()!=null);
            var course=root.GetComponent<MovementCourse>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var keys=new KeyboardState(Key.D,Key.S);
            void Hold() => InputState.Change(keyboard,keys);
            InputSystem.onAfterUpdate+=Hold;
            try
            {
                course.InputDevice=keyboard;
                for (int i=0;i<190 && course.PlayerX<10.35f;i++) yield return new WaitForFixedUpdate();
                Assert.AreEqual(10.5f,course.PlayerX,.35f);
                Assert.AreEqual(1,course.PlayerY,.01f);
                keys=new KeyboardState(Key.W,Key.LeftShift);
                yield return new WaitForSeconds(2);
                Assert.AreEqual(7.45f,course.PlayerY,.02f);
                keys=new KeyboardState(Key.D,Key.LeftShift);
                yield return new WaitForSeconds(1);
                Assert.Greater(course.PlayerX,12);
                keys=new KeyboardState();
                yield return new WaitForSeconds(.45f);
                Assert.AreEqual(6.62f,course.PlayerY,.02f);
            }
            finally
            {
                InputSystem.onAfterUpdate-=Hold;
                course.InputDevice=null;
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
