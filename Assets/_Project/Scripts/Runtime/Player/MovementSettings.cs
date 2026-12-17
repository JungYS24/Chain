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
        public Motor.Tuning Movement => _movement;
    }
}
