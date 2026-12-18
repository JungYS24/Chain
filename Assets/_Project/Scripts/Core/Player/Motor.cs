using System;

namespace Chain.Core.Player
{
    public sealed class Motor
    {
        [Serializable]
        public struct Tuning
        {
            public float speed, jump, gravity, climb, grace, buffer, impactLimit;
        }

        public readonly struct Block
        {
            public readonly float Left, Bottom, Right, Top;
            public readonly bool Climbable;
            public Block(float x, float y, float width, float height, bool climbable=true)
            {
                Climbable=climbable;
                Left = x;
                Bottom = y;
                Right = x + width;
                Top = y + height;
            }
        }

        public const float Radius = .32f, Height = 1.2f;
        // Mono에서 좌표 저장과 경계식 계산 사이에 발생하는 반올림 오차를 허용한다.
        private const float ContactTolerance = .00005f;
        public float X { get; private set; }
        public float Y { get; private set; }
        public bool Grounded { get; private set; }
        public bool Hanging { get; private set; }
        public bool Injured { get; private set; }
        private float _velocity, _grace, _buffer;

        public Motor(float x, float y)
        {
            X = x;
            Y = y;
        }

        internal void MoveInShaft(float x,float y)
        {
            X=x;
            Y=y;
            _velocity=_buffer=_grace=0;
            Injured=Grounded=false;
            Hanging=true;
        }

        // 발 중심 기준. 작은 고정 간격으로 축별로 이동한다.
        public void Step(float dt, int axis, int vertical, bool jump, Tuning t, Block[] blocks, float wind = 0)
        {
            _buffer = jump ? t.buffer : _buffer - dt;
            _grace = Grounded ? t.grace : _grace - dt;
            float dx = (axis * t.speed + wind) * dt;
            float next = X + dx;
            bool wall = false;
            foreach (var b in blocks)
            {
                if (Y >= b.Top || Y + Height <= b.Bottom) continue;
                if (dx > 0 && X <= b.Left - Radius + ContactTolerance && next >= b.Left - Radius)
                {
                    next = b.Left - Radius;
                    wall = b.Climbable && axis != 0 && axis*dx > 0;
                }
                if (dx < 0 && X >= b.Right + Radius - ContactTolerance && next <= b.Right + Radius)
                {
                    next = b.Right + Radius;
                    wall = b.Climbable && axis != 0 && axis*dx > 0;
                }
            }
            X = next;
            if (Hanging && !wall) _velocity = 0;
            Hanging = wall && vertical >= 0 && (!Grounded || vertical > 0);
            if (_buffer > 0 && (_grace > 0 || wall))
            {
                _velocity = t.jump;
                _grace = _buffer = 0;
                Hanging = false;
            }
            else if (Hanging) _velocity = vertical * t.climb;
            else _velocity -= t.gravity * dt;

            Grounded = false;
            Injured = false;
            next = Y + _velocity * dt;
            foreach (var b in blocks)
            {
                if (X <= b.Left - Radius + ContactTolerance || X >= b.Right + Radius - ContactTolerance) continue;
                if (_velocity <= 0 && Y >= b.Top && next <= b.Top)
                {
                    next = b.Top;
                    Grounded = true;
                }
                if (_velocity > 0 && Y <= b.Bottom - Height && next >= b.Bottom - Height)
                {
                    next = b.Bottom - Height;
                    _velocity = 0;
                }
            }
            if (Grounded)
            {
                Injured = _velocity < -t.impactLimit;
                _velocity = 0;
            }
            Y = next;
        }
    }
}
