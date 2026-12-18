using System;
using System.Collections.Generic;
using Block = Chain.Core.Player.Motor.Block;
using Item = Chain.Core.Cycle.SurvivalCycle.ResourceType;

namespace Chain.Core.Rooms
{
    public sealed class ThanatosJeyaZone
    {
        public const int Width = 20;
        public const int Count = 18;
        public const int ShelterCount = 3;
        public static float Door(int id) => id switch {
            0 => 1, 1 => 178, 2 => 358, _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        public static int RoomAt(float x) => Math.Max(0,Math.Min(Count-1,(int)(x/Width)));

        public readonly struct Site
        {
            public readonly float X, Y;
            public readonly Item Type;
            public Site(float x,float y,Item type) { X=x; Y=y; Type=type; }
        }

        // 방 내부 좌표 (시작점, 폭, 높이). 높이 0은 바닥이 끊어지는 구간이다.
        private static Block[] Layout(params (float x,float w,float h)[] pieces)
        {
            var blocks = new List<Block>();
            float edge = 0;
            foreach (var p in pieces)
            {
                if (p.h>0) blocks.Add(new Block(p.x,1,p.w,p.h));
                else
                {
                    blocks.Add(new Block(edge,-1,p.x-edge,2));
                    edge = p.x+p.w;
                }
            }
            blocks.Add(new Block(edge,-1,Width-edge,2));
            return blocks.ToArray();
        }

        private static readonly Block[][][] Plans = {
            // 취수시설
            new[]{ Layout((6,3,1.6f),(12,3,3)), Layout((5.5f,3.5f,3.4f),(12,3,1.5f)) },
            new[]{ Layout((4,3,0),(9,3,5),(14,3,0)) },
            new[]{ Layout((2,3,3),(7,3,5),(12,3,5.5f)) },
            new[]{ Layout((3,2,1),(6,2,2),(9,2,3),(12,2,4),(15,2,5)) },
            new[]{ Layout((4,3,4),(10,3,0),(15,2,2)),
                   Layout((3,4,2),(8,3,0),(13,4,4)),
                   Layout((3,4,3),(10,2,0),(14,3,5)) },
            new[]{ Layout((2,2,2.5f),(16,2,4)) },
            // 침전조
            new[]{ Layout((3,3,0),(8,4,2),(14,3,0)) },
            new[]{ Layout((3,3,5),(8,4,1),(14,3,4)),
                   Layout((3,3,1),(8,4,5),(14,3,2)),
                   Layout((3,3,3),(8,4,0),(14,3,5)) },
            new[]{ Layout((3,4,2),(9,3,3.5f),(13,2,1)) },
            new[]{ Layout((3,2,1.5f),(8,4,0),(15,2,1.5f)) },
            new[]{ Layout((2,2,4.5f),(16,2,1.5f)) },
            new[]{ Layout((2,3,5),(7,3,3),(12,3,1.5f)),
                   Layout((3,3,2),(7,3,4),(12,4,5)),
                   Layout((2,3,1),(7,3,5),(12,4,1)) },
            // 배기탑
            new[]{ Layout((3,3,0),(8,2,4),(12,3,0),(16,2,2)) },
            new[]{ Layout((2,2,2),(6,2,4),(9,2,5.5f),(12,2,4),(16,2,2)) },
            new[]{ Layout((3,2,0),(7,6,3),(15,2,0)),
                   Layout((2,3,0),(7,6,5),(15,3,0)),
                   Layout((3,3,0),(8,4,1),(14,3,0)) },
            new[]{ Layout((2,2,3),(16,2,3)) },
            new[]{ Layout((3,3,2),(8,4,0),(14,3,5)) },
            new[]{ Layout((2,3,4),(7,3,2),(12,2,1)) }
        };

        // 양수는 먹이, 음수는 페닐에틸아민. 높이는 선택된 지형의 표면으로 맞춘다.
        private static readonly float[][] Resources = {
            new[]{4f,7.5f,10.5f,-13.5f}, new[]{2f,-10.5f,19}, new[]{3.5f,-8.5f,13.5f,16},
            new[]{4f,13}, new[]{5f,-16}, new[]{10f,17}, new[]{1.5f,-10}, new[]{4.5f,15.5f},
            new[]{5f,-10.5f,14}, new[]{4f,16}, new[]{9f,-17}, new[]{4f,8.5f,13.5f},
            new[]{-9f,17}, new[]{3f,10,17}, new[]{-10f}, new[]{3f,11}, new[]{4.5f,-15.5f},
            new[]{3.5f,8.5f,-13,16}
        };

        public ClimbingFrame[] Frames { get; } = new ClimbingFrame[Count];
        public Block[] Blocks { get; }
        public Site[] Sites { get; }
        public int Seed { get; private set; }

        public static int Variant(int room,int seed)
        {
            if (room==0) return (seed&1)^1; // 매 동면마다 시드의 홀짝이 바뀐다.
            uint hash = unchecked((uint)seed + (uint)room*0x9e3779b9u);
            hash = unchecked((hash^(hash>>16))*0x7feb352du);
            return (int)((hash^(hash>>15))%(uint)Plans[room].Length);
        }

        public ThanatosJeyaZone(int seed)
        {
            int size = RoomRoutes.Rows+1, sites = 0;
            for (int i=0;i<Count;i++)
            {
                size += Plans[i][0].Length+2;
                sites += Resources[i].Length;
            }
            Blocks = new Block[size];
            Sites = new Site[sites+Count];
            Apply(seed);
        }

        // 모터, 꼬리, 낙하물이 같은 배열을 계속 참조한다.
        public void Apply(int seed)
        {
            Seed = seed;
            int n = 0, s = 0;
            Blocks[n++] = new Block(-1,0,1,15,false);
            Blocks[n++] = new Block(Count*Width,0,1,15,false);
            for (int row=1;row<RoomRoutes.Rows;row++)
                Blocks[n++] = new Block(row*RoomRoutes.Columns*Width-.08f,0,.16f,15,false);
            for (int i=0;i<Count;i++)
            {
                int origin = i*Width;
                var plan = Plans[i][Variant(i,seed)];
                if (plan.Length!=Plans[i][0].Length) throw new InvalidOperationException("Unequal room block counts");
                int start=n;
                for (int j=0;j<plan.Length;j++)
                {
                    var b=plan[j];
                    float bottom=b.Bottom;
                    if (bottom==1 && ClimbingFrame.Tunnel(i,j)) bottom+=ClimbingFrame.Clearance;
                    Blocks[n++]=new Block(origin+b.Left,bottom,b.Right-b.Left,b.Top-bottom);
                }
                Frames[i]=new ClimbingFrame(i,Variant(i,seed),Blocks,start,n);
                var shelf=Blocks[n+i%2];
                Sites[Sites.Length-Count+i]=new Site((shelf.Left+shelf.Right)*.5f,shelf.Top+.5f,
                    i%4==2 ? Item.Phenethylamine : Item.Food);
                n+=2;
                foreach (float value in Resources[i])
                {
                    float x = Math.Abs(value), top = 0;
                    foreach (var b in plan)
                        if (x>=b.Left && x<=b.Right) top=Math.Max(top,b.Top);
                    if (top==0) throw new InvalidOperationException("Pickup above gap");
                    Sites[s++] = new Site(origin+x,top+.5f,value<0 ? Item.Phenethylamine : Item.Food);
                }
            }
        }
    }
}
