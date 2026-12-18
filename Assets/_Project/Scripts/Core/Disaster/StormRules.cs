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
            public float patrolSpeed, chaseSpeed, sight, alertTime;
        }

        public static int Level(Phase p) => p switch {
            Phase.Sign1 => 1, Phase.Sign2 => 2, Phase.Sign3 => 3,
            Phase.Disaster => 4, Phase.Refuge => 4, _ => 0
        };

        public enum Behavior { Patrol, Alert, Chase, Return, Hidden }

        // 한 개체의 활동 범위는 단차가 없는 지면으로 제한한다.
        public sealed class Hunter
        {
            private readonly float _left, _right;
            private readonly Tuning _t;
            private float _alert;
            public float X { get; private set; }
            public int Facing { get; private set; }
            public Behavior State { get; private set; }

            public Hunter(float left,float right,Tuning tuning)
            {
                _left = left;
                _right = right;
                _t = tuning;
                Reset();
            }

            public void Reset()
            {
                State = Behavior.Patrol;
                X = (_left+_right)*.5f;
                Facing = -1;
                _alert = 0;
            }

            public bool Step(float dt,int level,float x,float y,bool safe)
            {
                if (State == Behavior.Hidden) return false;
                float distance = Math.Abs(x-X);
                bool seen = !safe && x>=_left-.35f && x<=_right+.35f &&
                    y>=.8f && y<3.3f && distance<=_t.sight;
                if (level>=2) State = Behavior.Return;
                if (State == Behavior.Return)
                {
                    Facing = 1;
                    X = Math.Min(_right,X+dt*_t.chaseSpeed);
                    if (X>=_right) State = Behavior.Hidden;
                    return false;
                }
                if (!seen)
                {
                    State = Behavior.Patrol;
                    _alert = 0;
                    X += Facing*dt*_t.patrolSpeed;
                    if (X<=_left || X>=_right) Facing *= -1;
                    X = Math.Max(_left,Math.Min(_right,X));
                    return false;
                }
                Facing = x<X ? -1 : 1;
                _alert += dt;
                State = _alert<_t.alertTime ? Behavior.Alert : Behavior.Chase;
                if (State != Behavior.Chase) return false;
                X += Facing*Math.Min(distance,_t.chaseSpeed*dt);
                X = Math.Max(_left,Math.Min(_right,X));
                return Math.Abs(x-X)<Motor.Radius+.37f && y<1.64f;
            }
        }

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
