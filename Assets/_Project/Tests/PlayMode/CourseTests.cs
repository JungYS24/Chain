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
        [Test]
        public void TailKeepsNineFixedLinksAtLedgeAndAfterReset()
        {
            var root = new GameObject("Tail regression");
            var settings = ScriptableObject.CreateInstance<Chain.Runtime.Player.MovementSettings>();
            try
            {
                var rig = root.AddComponent<Chain.Runtime.Player.CreatureRig>();
                var blocks = new[] { new Chain.Core.Player.Motor.Block(0,-1,24,2),
                                     new Chain.Core.Player.Motor.Block(6,1,3,1.6f) };
                rig.Initialize(settings,blocks);
                var motor = new Chain.Core.Player.Motor(4,1);
                rig.ResetPose(motor);
                bool climbed = false;
                for (int frame=0;frame<240;frame++)
                {
                    int axis = frame<75 ? 1 : frame<150 ? -1 : 0;
                    if (frame==160)
                    {
                        motor = new Chain.Core.Player.Motor(8,2.6f);
                        rig.ResetPose(motor);
                    }
                    motor.Step(.02f,axis,1,false,settings.Movement,blocks);
                    rig.Pose(motor,axis,.02f);
                    if (frame<150 && motor.Y>=2.6f) climbed = true;
                    for (int j=0;j<9;j++)
                    {
                        var link = root.transform.GetChild(j);
                        float length = link.localScale.x-link.localScale.y;
                        Assert.AreEqual(.107f,length,.0001f);
                        Vector2 center = link.position;
                        Assert.GreaterOrEqual(center.y,1f);
                        Assert.IsFalse(center.x>6 && center.x<9 && center.y<2.5999f, $"frame={frame}, link={j}, center={center}, motor={motor.X},{motor.Y}");
                    }
                }
                Assert.IsTrue(climbed);
                // 비정상적인 지형 내부 시작에서도 긴 선이 생기지 않아야 한다.
                rig.ResetPose(new Chain.Core.Player.Motor(7,1.9f));
                for (int j=0;j<9;j++)
                {
                    var scale = root.transform.GetChild(j).localScale;
                    Assert.AreEqual(.107f,scale.x-scale.y,.0001f);
                }
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(settings);
            }
        }

        [UnityTest]
        public IEnumerator JumpAndLandWithoutGrowingRig()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Movement.unity");
            yield return new WaitForSeconds(.2f);
            var root = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
                obj => obj.GetComponent<Chain.Runtime.Rooms.MovementCourse>() != null);
            var course = root.GetComponent<Chain.Runtime.Rooms.MovementCourse>();
            var rig = root.GetComponentInChildren<Chain.Runtime.Player.CreatureRig>().transform;
            int count = rig.childCount;
            Assert.Greater(count,20);
            var eye = rig.GetChild(count-1);
            float initial = eye.position.y;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var keys = new KeyboardState(Key.Space);
            void HoldKeys() => InputState.Change(keyboard,keys);
            InputSystem.onAfterUpdate += HoldKeys;
            try
            {
                course.InputDevice = keyboard;
                yield return new WaitForSeconds(.18f);
                keys = new KeyboardState();
                Assert.Greater(eye.position.y,initial+.5f);
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(initial,eye.position.y,.08f);
                Assert.AreEqual(count,rig.childCount);
            }
            finally
            {
                InputSystem.onAfterUpdate -= HoldKeys;
                course.InputDevice = null;
                InputSystem.RemoveDevice(keyboard);
            }
        }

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
