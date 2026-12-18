using Chain.Core.Player;
using UnityEngine;

namespace Chain.Runtime.Player
{
    public sealed class MovementSettings : ScriptableObject
    {
        [SerializeField] private Motor.Tuning _movement = new Motor.Tuning
        {
            speed = 7, jump = 12, gravity = 28, climb = 4,
            grace = .1f, buffer = .12f, impactLimit = 18
        };
        [SerializeField, Range(.7f,1.4f)] private float _stride = 1.12f;
        public float Stride => Mathf.Max(.7f,_stride);
        [SerializeField] private Chain.Core.Cycle.SurvivalCycle.Rules _cycle = new Chain.Core.Cycle.SurvivalCycle.Rules
        {
            activeDuration=720, disasterDuration=60, minFood=3, minPhenethylamine=1,
            foodCapacity=4, chemicalCapacity=2
        };
        public Chain.Core.Cycle.SurvivalCycle.Rules Cycle => _cycle;
        public Motor.Tuning Movement => _movement;
    }
}
