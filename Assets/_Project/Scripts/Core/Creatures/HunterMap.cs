using System;
using Chain.Core.Player;
using Chain.Core.Rooms;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Core.Creatures
{
    // 1/4 단위 표면 격자. 연결과 탐색 버퍼는 네 개체가 공유한다.
    public sealed class HunterMap
    {
        public const int Stride = Zone.Count*Zone.Width*4+1;
        private const int Size = Stride*48;
        private const byte Solid=1, Floor=2, West=3, East=4, Ceiling=5, Rope=6;
        private readonly byte[] _cells=new byte[Size];
        private readonly int[] _extra=new int[Size], _second=new int[Size];
        private readonly int[] _queue=new int[Size], _parent=new int[Size], _visited=new int[Size];
        private int _stamp;
        private readonly Zone _zone;
        public int Seed { get; private set; }
        public static float X(int node) => node%Stride*.25f;
        public static float Y(int node) => node/Stride*.25f;
        private static int Cell(float x,float y) => (int)Math.Round(x*4)+Stride*(int)Math.Round(y*4);
        public bool Walkable(int node) => node>=0 && node<Size && _cells[node]>=Floor;
        public bool Cable(int node) => _cells[node]==Rope;

        public HunterMap(Zone zone)
        {
            _zone=zone;
            Rebuild();
        }

        private void Link(int a,int b)
        {
            if (!Walkable(a) || !Walkable(b) || a==b) return;
            if (_extra[a]==0) _extra[a]=b; else _second[a]=b;
            if (_extra[b]==0) _extra[b]=a; else _second[b]=a;
        }

        public void Rebuild()
        {
            Seed=_zone.Seed;
            Array.Clear(_cells,0,Size);
            Array.Clear(_extra,0,Size);
            Array.Clear(_second,0,Size);
            foreach (var b in _zone.Blocks)
            {
                int l=Math.Max(0,(int)Math.Ceiling((b.Left-.19f)*4));
                int r=Math.Min(Stride-1,(int)Math.Floor((b.Right+.19f)*4));
                int top=Math.Min(47,(int)Math.Floor((b.Top+.19f)*4));
                for (int y=Math.Max(0,(int)Math.Ceiling((b.Bottom-.19f)*4));y<=top;y++)
                for (int x=l;x<=r;x++) _cells[y*Stride+x]=Solid;
            }
            for (int row=5;row<46;row++)
            for (int x=1;x<Stride-1;x++)
            {
                int n=row*Stride+x;
                if (_cells[n]==Solid) continue;
                if (_cells[n-Stride]==Solid) _cells[n]=Floor;
                else if (_cells[n-1]==Solid) _cells[n]=West;
                else if (_cells[n+1]==Solid) _cells[n]=East;
                else if (_cells[n+Stride]==Solid) _cells[n]=Ceiling;
                else if (_cells[n-Stride-1]==Solid || _cells[n-Stride+1]==Solid) _cells[n]=Floor;
                else if (_cells[n+Stride-1]==Solid || _cells[n+Stride+1]==Solid) _cells[n]=Ceiling;
            }
            // 끊긴 바닥에만 도약을 연결한다. 실제로 이동할 포물선 전체의 여유를 검사한다.
            for (int n=5*Stride+1;n<6*Stride-2;n++)
            {
                if (_cells[n]!=Floor || _cells[n+1]!=0) continue;
                int end=n+1;
                while (end<n+20 && _cells[end]==0) end++;
                if (_cells[end]!=Floor || end-n>18) continue;
                bool clear=true;
                for (int k=0;k<=40;k++)
                {
                    float t=k/40f;
                    if (_cells[Cell(X(n)+(X(end)-X(n))*t,Y(n)+Arc(t))]==Solid) clear=false;
                }
                if (clear) Link(n,end);
            }
            for (int room=0;room<Zone.Count;room++)
            {
                var f=_zone.Frames[room];
                int start=Cell(f.Cable,f.Foot+.25f), top=Cell(f.Cable,f.Crown);
                for (int n=start;n<=top;n+=Stride)
                    if (_cells[n]!=Solid) _cells[n]=Rope;
                for (int n=Cell(f.Left,f.Crown);n<=Cell(f.Right,f.Crown);n++)
                    if (_cells[n]!=Solid) _cells[n]=Ceiling;
                // 작업대 안쪽 모서리와 케이블 사이를 건넌다.
                for (int d=-1;d<=1;d+=2)
                for (int n=top;n>start;n-=Stride)
                {
                    int edge=n+d;
                    while (Math.Abs(edge-n)<10 && _cells[edge]==0) edge+=d;
                    if (_cells[edge]!=Floor || Math.Abs(edge-n)>=10) continue;
                    Link(n,edge);
                    break;
                }
                int lower=RoomRoutes.Neighbor(room,0,-1);
                if (lower>=0)
                    Link(Cell(RoomRoutes.Mouth(room,-1),1.25f),Cell(RoomRoutes.Mouth(lower,1),1.25f));
            }
        }

        public static float Arc(float t) => 5.6f*t*(1-t);
        public static bool Shaft(int a,int b) => Math.Abs(X(a)-X(b))>Zone.Width;
        public static bool Leap(int a,int b) => Math.Abs(X(a)-X(b))>.3f && !Shaft(a,b);

        public void Normal(int node,out float x,out float y)
        {
            byte cell=_cells[node];
            x=cell==West ? 1 : cell==East || cell==Rope ? -1 : 0;
            y=cell==Floor ? 1 : cell==Ceiling ? -1 : 0;
        }

        public int Nearest(float x,float y)
        {
            int best=-1;
            float score=float.MaxValue;
            int col=(int)Math.Round(x*4), row=(int)Math.Round(y*4);
            for (int j=Math.Max(5,row-12);j<=Math.Min(45,row+12);j++)
            for (int i=Math.Max(1,col-12);i<=Math.Min(Stride-2,col+12);i++)
            {
                int n=j*Stride+i;
                if (!Walkable(n)) continue;
                float dx=x-X(n), dy=y-Y(n), dist=dx*dx+dy*dy;
                if (dist<score && Visible(x,y,X(n),Y(n))) { score=dist; best=n; }
            }
            return best;
        }

        public bool Visible(float x,float y,float tx,float ty)
        {
            float dx=tx-x, dy=ty-y;
            foreach (var b in _zone.Blocks)
            {
                if (Math.Max(x,tx)<=b.Left || Math.Min(x,tx)>=b.Right ||
                    Math.Max(y,ty)<=b.Bottom || Math.Min(y,ty)>=b.Top) continue;
                float near=0,far=1;
                if (dx!=0)
                {
                    float a=(b.Left-x)/dx, c=(b.Right-x)/dx;
                    near=Math.Max(near,Math.Min(a,c)); far=Math.Min(far,Math.Max(a,c));
                }
                if (dy!=0)
                {
                    float a=(b.Bottom-y)/dy,c=(b.Top-y)/dy;
                    near=Math.Max(near,Math.Min(a,c)); far=Math.Min(far,Math.Max(a,c));
                }
                if (near<far) return false;
            }
            return true;
        }

        private void Visit(int n,int from,ref int count)
        {
            if (!Walkable(n) || _visited[n]==_stamp) return;
            _visited[n]=_stamp;
            _parent[n]=from;
            _queue[count++]=n;
        }

        // 역방향으로 탐색하고 다음 지점부터 순서대로 복사한다.
        public int Plan(int start,int goal,int[] path)
        {
            if (!Walkable(start) || !Walkable(goal) || start==goal) return 0;
            _stamp++;
            int count=0;
            Visit(goal,goal,ref count);
            for (int i=0;i<count;i++)
            {
                int n=_queue[i];
                if (n==start) break;
                Visit(n-1,n,ref count); Visit(n+1,n,ref count);
                Visit(n-Stride,n,ref count); Visit(n+Stride,n,ref count);
                Visit(_extra[n],n,ref count); Visit(_second[n],n,ref count);
            }
            if (_visited[start]!=_stamp) return 0;
            int length=0;
            while (start!=goal && length<path.Length)
            {
                start=_parent[start];
                path[length++]=start;
            }
            return length;
        }
    }
}
