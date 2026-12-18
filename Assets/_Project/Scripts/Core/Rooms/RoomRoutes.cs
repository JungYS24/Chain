using System;
using Chain.Core.Player;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Core.Rooms
{
    public sealed class RoomRoutes
    {
        public const int Columns = 6;
        public const int Rows = Zone.Count / Columns;
        public const float Height = 12;
        public const float Range = .54f;

        // 윗방 번호와 두 방에서 공통으로 쓰는 통로 중심 좌표.
        private static readonly (int upper,float offset)[] Shafts = {
            (0,2.48f), (2,19.2f), (4,1.1f), (5,18.85f),
            (6,18.85f), (8,1.15f), (9,18.85f), (11,1.1f)
        };

        public static int Neighbor(int room,int horizontal,int vertical)
        {
            if (room<0 || room>=Zone.Count) return -1;
            if (horizontal!=0 && vertical==0 && Math.Abs(horizontal)==1)
            {
                int col = room%Columns + horizontal;
                return col>=0 && col<Columns ? room+horizontal : -1;
            }
            if (horizontal!=0 || Math.Abs(vertical)!=1) return -1;
            int upper = vertical>0 ? room-Columns : room;
            foreach (var shaft in Shafts)
                if (shaft.upper==upper) return room-vertical*Columns;
            return -1;
        }

        public static float Mouth(int room,int direction)
        {
            int other = Neighbor(room,0,direction);
            if (other<0) return -1;
            foreach (var shaft in Shafts)
                if (shaft.upper==Math.Min(room,other)) return room*Zone.Width+shaft.offset;
            return -1;
        }

        public static bool AtMouth(int room,float x,float y,int direction)
        {
            float center = Mouth(room,direction);
            return center>=0 && Math.Abs(x-center)<=Range && Math.Abs(y-1)<.05f;
        }

        private float _held, _distance;
        private int _source;
        public int Direction { get; private set; }
        public bool Moving => Direction!=0;

        public void Reset()
        {
            Direction=0;
            _held=_distance=0;
        }

        public bool Begin(Motor motor,int horizontal,int vertical,bool jump,float dt)
        {
            if (Moving) return true;
            int room = Zone.RoomAt(motor.X);
            if (horizontal!=0 || jump || !motor.Grounded || !AtMouth(room,motor.X,motor.Y,vertical))
            {
                _held=0;
                return false;
            }
            _held+=dt;
            if (_held<.16f) return false;
            Direction=vertical;
            _source=room;
            return true;
        }

        // 방 경계에서 한 번만 카메라를 바꾸며, 통로 이동에는 낙하 속도를 누적하지 않는다.
        public void Travel(Motor motor,float dt,float speed)
        {
            if (!Moving) return;
            _distance=Math.Min(Height,_distance+dt*Math.Max(1,speed));
            bool crossed = Direction>0 ? _distance>=Height-1 : _distance>=1;
            int room = crossed ? Neighbor(_source,0,Direction) : _source;
            float y = 1+Direction*(_distance-(crossed ? Height : 0));
            motor.MoveInShaft(Mouth(room,crossed ? -Direction : Direction),y);
            if (_distance>=Height) Reset();
        }
    }
}
