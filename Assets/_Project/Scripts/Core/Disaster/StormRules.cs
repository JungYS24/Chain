using System;
using Chain.Core.Player;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;

namespace Chain.Core.Disaster
{
    public static class StormRules
    {
        [Serializable]
        public struct Tuning
        {
            public float wind, interval, warning, gravity;
            public float patrolSpeed, chaseSpeed, sight, alertTime, trailSeconds;
        }

        public static int Level(Phase p) => p switch {
            Phase.Sign1 => 1, Phase.Sign2 => 2, Phase.Sign3 => 3,
            Phase.Disaster => 4, Phase.Refuge => 4, _ => 0
        };

        public enum Behavior { Patrol, Alert, Chase, Return, Hidden }

        public struct Debris
        {
            public const float Radius = .19f;
            public float X, Y, Floor, Delay;
            public bool Active;
            private float _speed;

            public void Start(float x,float warning,Motor.Block[] terrain)
            {
                X = x;
                Y = 12;
                Floor = -2;
                foreach (var b in terrain)
                    if (x+Radius>b.Left && x-Radius<b.Right) Floor = Math.Max(Floor,b.Top);
                Delay = warning;
                _speed = 0;
                Active = true;
            }

            public bool Step(float dt,float gravity,float x,float y,float height=Motor.Height)
            {
                if (!Active) return false;
                if (Delay>0)
                {
                    Delay -= dt;
                    return false;
                }
                float top = Y+Radius;
                _speed += gravity*dt;
                Y -= _speed*dt;
                if (Y<=Floor+Radius)
                {
                    Y = Floor+Radius;
                    Active = false;
                }
                return Math.Abs(X-x)<Radius+Motor.Radius && top>y && Y-Radius<y+height;
            }
        }
    }
}
