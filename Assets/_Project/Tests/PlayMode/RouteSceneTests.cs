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
    public class RouteSceneTests
    {
        [UnityTest]
        public IEnumerator UseShaftAndReturnWithKeyboard()
        {
            if (!Application.isBatchMode) Assert.Ignore("Run with a clean test save in batch mode.");
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return null;
            var root=System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                obj=>obj.GetComponent<MovementCourse>()!=null);
            var course=root.GetComponent<MovementCourse>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var keys=new KeyboardState(Key.D);
            void Hold() => InputState.Change(keyboard,keys);
            InputSystem.onAfterUpdate+=Hold;
            try
            {
                course.InputDevice=keyboard;
                for (int i=0;i<60 && course.PlayerX<2.24f;i++) yield return new WaitForFixedUpdate();
                keys=new KeyboardState(Key.S,Key.Tab);
                yield return new WaitForSeconds(2);
                Assert.AreEqual(6,course.CurrentRoom);
                Assert.IsFalse(course.InShaft);
                Assert.AreEqual(130,Camera.main.transform.position.x);
                keys=new KeyboardState(Key.W);
                yield return new WaitForSeconds(2);
                Assert.AreEqual(0,course.CurrentRoom);
                Assert.AreEqual(10,Camera.main.transform.position.x);
                Assert.AreEqual(2.48f,course.PlayerX,.001f);
                Assert.IsFalse(course.InShaft);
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
