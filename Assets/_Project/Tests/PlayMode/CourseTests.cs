using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chain.Tests.PlayMode
{
    public class CourseTests
    {
        [UnityTest]
        public IEnumerator ClimbIntoSecondRoomAndReset()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return null;
            var camera = Camera.main;
            Assert.AreEqual(10,camera.transform.position.x);
            var course = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                root => root.GetComponent<Chain.Runtime.Rooms.MovementCourse>() != null)
                .GetComponent<Chain.Runtime.Rooms.MovementCourse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var keys = new KeyboardState(Key.D,Key.W);
            void HoldKeys() => InputState.Change(keyboard,keys);
            InputSystem.onAfterUpdate += HoldKeys;
            try
            {
                course.InputDevice = keyboard;

                for (int i=0; i<300 && camera.transform.position.x < 20; i++) yield return new WaitForFixedUpdate();
                Assert.AreEqual(30,camera.transform.position.x, $"x={course.PlayerX}, D={keyboard.dKey.isPressed}");
                keys = new KeyboardState(Key.R);
                yield return new WaitForSeconds(.15f);
                Assert.AreEqual(21f,course.PlayerX,.001f);
                Assert.AreEqual(30,camera.transform.position.x, $"x={course.PlayerX}, D={keyboard.dKey.isPressed}");
            }
            finally
            {
                InputSystem.onAfterUpdate -= HoldKeys;
                course.InputDevice = null;
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
