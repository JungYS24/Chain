using Chain.Core.Rooms;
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

        public enum Grip { Free, Cable, Bar }
        public Grip Hold { get; private set; }
        public bool Crawling { get; private set; }
        public const float CrawlHeight=.66f;
        public float BodyHeight => Crawling ? CrawlHeight : Height;
        private float _release;

        private bool Fits(float x,float y,Block[] blocks)
        {
            foreach (var b in blocks)
                if (x>b.Left-Radius+ContactTolerance && x<b.Right+Radius-ContactTolerance &&
                    y<b.Top-ContactTolerance && y+Height>b.Bottom+ContactTolerance) return false;
            return true;
        }

        private bool GripStep(float dt,int axis,int vertical,bool grab,Tuning t,Block[] blocks,ClimbingFrame f)
        {
            if (!grab || _release>0 || Crawling || f.Crown==0) return false;
            bool cable = Math.Abs(X-f.Cable)<=.36f && Y>=f.Foot-.03f && Y<=f.Crown-Height+.28f;
            bool lower = f.LowBar && Math.Abs(Y+Height-ClimbingFrame.LowHeight)<.28f;
            float left=lower ? f.LowLeft : f.Left, right=lower ? f.LowRight : f.Right;
            float line=lower ? ClimbingFrame.LowHeight : f.Crown;
            bool bar = X>=left-.06f && X<=right+.06f && Math.Abs(Y+Height-line)<.28f;
            if (cable && (!bar || vertical!=0 && axis==0))
            {
                float next=Math.Max(f.Foot,Math.Min(f.Crown-Height,Y+vertical*t.climb*dt));
                if (!Fits(f.Cable,next,blocks)) return false;
                X=f.Cable;
                Y=next;
                Hold=Grip.Cable;
            }
            else if (bar)
            {
                float next=Math.Max(left,Math.Min(right,X+axis*t.climb*dt));
                if (!Fits(next,line-Height,blocks)) return false;
                X=next;
                Y=line-Height;
                Hold=Grip.Bar;
            }
            else return false;
            _velocity=_buffer=_grace=0;
            Grounded=Injured=false;
            Hanging=true;
            return true;
        }

        internal void MoveInShaft(float x,float y)
        {
            Hold=Grip.Free;
            Crawling=false;
            X=x;
            Y=y;
            _velocity=_buffer=_grace=0;
            Injured=Grounded=false;
            Hanging=true;
        }

        // 발 중심 기준. 작은 고정 간격으로 축별로 이동한다.
        public void Step(float dt, int axis, int vertical, bool jump, Tuning t, Block[] blocks, float wind = 0, ClimbingFrame frame=default, bool grab=false)
        {
            _release=Math.Max(0,_release-dt);
            bool launch=Hold!=Grip.Free && jump;
            if (launch) _release=.24f;
            if (!launch && GripStep(dt,axis,vertical,grab,t,blocks,frame)) return;
            Hold=Grip.Free;
            Crawling=(Grounded && vertical<0) || (Crawling && !Fits(X,Y,blocks));
            _buffer = Crawling ? 0 : jump ? t.buffer : _buffer - dt;
            _grace = Grounded ? t.grace : _grace - dt;
            float dx = (axis * t.speed * (Crawling ? .48f : 1) + wind) * dt;
            float next = X + dx;
            bool wall = false;
            foreach (var b in blocks)
            {
                if (Y >= b.Top || Y + BodyHeight <= b.Bottom) continue;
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
            Hanging = !Crawling && wall && vertical >= 0 && (!Grounded || vertical > 0);
            if (launch || (_buffer > 0 && (_grace > 0 || wall)))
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
                if (_velocity > 0 && Y <= b.Bottom - BodyHeight && next >= b.Bottom - BodyHeight)
                {
                    next = b.Bottom - BodyHeight;
                    _velocity = 0;
                }
            }
            if (Grounded)
            {
                Injured = _velocity < -t.impactLimit;
                _velocity = 0;
            }
            if (frame.Crown>0 && next>RoomRoutes.Height-BodyHeight)
            {
                next=RoomRoutes.Height-BodyHeight;
                _velocity=0;
            }
            Y = next;
        }
    }
}
