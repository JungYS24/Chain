using NUnit.Framework;
using Chain.Runtime.Rooms;
using Chain.Runtime.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.IO;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;

namespace Chain.Tests.PlayMode
{
    public class LoopTests
    {
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator GatherSleepReloadAndReturnAfterDisaster()
        {
            var path = Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid()+".json");
            var settings = ScriptableObject.CreateInstance<MovementSettings>();
            var root = new GameObject("Cycle test");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var state = new KeyboardState();
            void Hold() => InputState.Change(keyboard,state);
            InputSystem.onAfterUpdate += Hold;
            try
            {
                var loop = root.AddComponent<SurvivalLoop>();
                loop.Initialize(null,settings.Cycle,path);
                System.Collections.IEnumerator Press(Key key,float x,float y)
                {
                    state = new KeyboardState();
                    yield return null;
                    state = new KeyboardState(key);
                    yield return null;
                    Assert.IsTrue(keyboard[key].wasPressedThisFrame);
                    loop.Advance(.01f,new Vector2(x,y),keyboard);
                }
                yield return Press(Key.E,39,1);
                yield return Press(Key.E,39,1);
                Assert.AreEqual(1,loop.Cycle.Food);
                yield return Press(Key.E,43.5f,4);
                yield return Press(Key.E,48.5f,6);
                yield return Press(Key.E,56,1);
                Assert.AreEqual(3,loop.Cycle.Food);
                Assert.AreEqual(1,loop.Cycle.Chemical);
                yield return Press(Key.E,178,1);
                Assert.IsTrue(loop.Cycle.Ready(1));
                yield return Press(Key.H,178,1);
                Assert.AreEqual(Phase.Sleeping,loop.Cycle.State);
                Assert.IsTrue(loop.Advance(2,Vector2.zero,null));
                Assert.AreEqual(178,loop.SpawnX);
                Assert.AreEqual(loop.Cycle.Checkpoint.seed,loop.Layout.Seed);
                Assert.AreEqual(4.9f,loop.Layout.Sites[1].Y,.001f);
                yield return Press(Key.E,39,1);
                Assert.AreEqual(1,loop.Cycle.Food);
                var restored = root.AddComponent<SurvivalLoop>();
                restored.Initialize(null,settings.Cycle,path);
                Assert.AreEqual(2,restored.Cycle.Checkpoint.cycle);
                Assert.AreEqual(178,restored.SpawnX);
                Assert.AreEqual(loop.Layout.Seed,restored.Layout.Seed);
                Assert.AreEqual(0,restored.Cycle.Food);
                loop.Advance(781,new Vector2(39,1),null);
                Assert.AreEqual(Phase.IdealWorld,loop.Cycle.State);
                Assert.AreEqual(0,loop.Cycle.Food);
                Assert.IsTrue(loop.Advance(3,Vector2.zero,null));
                Assert.AreEqual(178,loop.SpawnX);
                Assert.AreEqual(loop.Cycle.Checkpoint.seed,loop.Layout.Seed);
                Assert.AreEqual(4.9f,loop.Layout.Sites[1].Y,.001f);
                Assert.AreEqual(2,loop.Cycle.Checkpoint.cycle);
            }
            finally
            {
                InputSystem.onAfterUpdate -= Hold;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(root);
                Object.Destroy(settings);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
