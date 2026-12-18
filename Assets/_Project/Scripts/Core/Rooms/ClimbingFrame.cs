using System;
using Block = Chain.Core.Player.Motor.Block;

namespace Chain.Core.Rooms
{
    // 갱도 중앙 케이블과 상단 가로봉, 일부 방의 저층 횡단봉.
    public readonly struct ClimbingFrame
    {
        public readonly float Cable, Foot, Crown, Left, Right, LowLeft, LowRight;
        public const float LowHeight = 3.65f;
        public const float Clearance = .8f;
        public const float Deck = .32f;

        // 중심, 좌우 작업대 바깥 끝, 상단 높이, 개방할 기둥, 저층 철봉 구간.
        private static readonly (float x,float a,float b,float y,int vent,float l,float r)[] Plans = {
            (10.5f,4,16,7,0,3.4f,5.1f), (10.5f,5,16,8.4f,0,2.5f,8),
            (6,3,14,8.7f,1,0,0), (11.5f,6,18,8.3f,3,0,0),
            (5,2.4f,14,8.3f,0,0,0), (13,4,17,7.6f,1,5,15),
            (10,4,17,6,0,12.6f,18.4f), (15.5f,5,17.8f,8.4f,0,0,0),
            (8,3,15.5f,7.2f,1,0,0), (6.5f,2,17,5.6f,0,7,13),
            (12,3,16,8,0,5,14), (11,4,17,8.3f,1,0,0),
            (9,4,15,7.5f,0,2.4f,7), (10,3,17,8.8f,2,0,0),
            (10,4,16,8.3f,0,0,0), (7,3,14,6.8f,0,5,15),
            (13,4,17,8.5f,1,7,13), (6,3,15,7.4f,0,0,0)
        };

        public static bool Tunnel(int room,int pillar) => Plans[room].vent==pillar;

        public ClimbingFrame(int room,int variant,Block[] terrain,int start,int end)
        {
            var p=Plans[room];
            float origin=room*ThanatosJeyaZone.Width;
            Cable=origin+p.x;
            Foot=1;
            for (int i=start;i<end;i++)
                if (terrain[i].Left<Cable && terrain[i].Right>Cable) Foot=Math.Max(Foot,terrain[i].Top);
            float gap=.88f+variant*.35f;
            float high=p.y;
            float lower=high-.38f;
            float leftHeight=(room+variant)%2==0 ? high : lower;
            float rightHeight=leftHeight==high ? lower : high;
            terrain[end]=new Block(origin+p.a,leftHeight-Deck,Cable-gap-origin-p.a,Deck);
            terrain[end+1]=new Block(Cable+gap,rightHeight-Deck,origin+p.b-Cable-gap,Deck);
            Crown=high+1.65f;
            Left=Math.Max(origin+p.a+.25f,Cable-gap-2.2f);
            Right=Math.Min(origin+p.b-.25f,Cable+gap+2.2f);
            LowLeft=origin+p.l;
            LowRight=origin+p.r;
        }

        public bool LowBar => LowRight>LowLeft;
    }
}
