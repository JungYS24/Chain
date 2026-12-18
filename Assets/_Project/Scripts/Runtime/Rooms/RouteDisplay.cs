using Chain.Core.Rooms;
using UnityEngine;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Runtime.Rooms
{
    internal sealed class RouteDisplay
    {
        private static readonly Color Aqua = new Color(.38f,1,.88f);
        private static readonly Color Gold = new Color(1,.71f,.29f);
        private static readonly Color Steel = new Color(.23f,.39f,.47f);
        private static readonly Color Dark = new Color(.025f,.055f,.085f,.96f);
        private readonly bool[] _seen = new bool[Zone.Count];
        private readonly Sprite _sprite;
        private readonly Transform _parent;
        private GUIStyle _label;
        private readonly Font _font;
        public bool Open { get; set; }

        public RouteDisplay(Sprite sprite,Transform parent,Font font)
        {
            _font=font;
            _sprite=sprite;
            _parent=parent;
            for (int r=0;r<Zone.Count;r++)
            {
                for (int d=-1;d<=1;d+=2)
                {
                    float x=RoomRoutes.Mouth(r,d);
                    if (x>=0) Shaft(x,d);
                    if (RoomRoutes.Neighbor(r,d,0)<0) continue;
                    float edge=(r+.5f)*Zone.Width+d*(Zone.Width*.5f-.44f);
                    for (int s=-1;s<=1;s+=2)
                        Bar(edge,4+s*.13f,.41f,.075f,-s*d*42,Steel,-1);
                }
            }
        }

        private void Bar(float x,float y,float w,float h,float angle,Color tint,int layer)
        {
            var renderer=new GameObject("Route").AddComponent<SpriteRenderer>();
            renderer.sprite=_sprite;
            renderer.color=tint;
            renderer.sortingOrder=layer;
            var tr=renderer.transform;
            tr.SetParent(_parent,false);
            tr.position=new Vector3(x,y,0);
            tr.localScale=new Vector3(w,h,1);
            tr.rotation=Quaternion.Euler(0,0,angle);
        }

        private void Shaft(float x,int d)
        {
            float height=d>0 ? 11 : 2.9f;
            float bottom=d>0 ? 1 : 0;
            Color color=d>0 ? Aqua : Gold;
            Bar(x,bottom+height/2,1.06f,height,0,Dark,-1);
            for (int i=0;i<height*2;i++)
                Bar(x,bottom+.25f+i*.5f,.84f,.045f,0,Steel,0);
            for (int side=-1;side<=1;side+=2)
            {
                Bar(x+side*.51f,bottom+height/2,.08f,height,0,Steel,1);
                for (int i=0;i<2;i++)
                    Bar(x+side*.16f,2.36f+i*.32f,.46f,.1f,-side*d*38,color,2);
            }
            Bar(x,1,1.08f,.14f,0,color,2);
        }

        public void Visit(int room) => _seen[room]=true;

        private static void Box(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        public void Draw(int room,MotorState state)
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (!Open && state==MotorState.None) return;
            if (_label==null) _label=new GUIStyle(GUI.skin.label) {
                font=_font,alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold
            };
            float scale=Mathf.Min(Screen.width/960f,Screen.height/576f);
            if (scale<=0) return;
            var old=GUI.matrix;
            int depth=GUI.depth;
            GUI.depth=-10;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            if (Open)
            {
                Box(0,0,620,320,Dark);
                GUI.Label(new Rect(-240,-143,480,28),"타나토스 제야구역     /     탐험 경로",_label);
                for (int i=0;i<Zone.Count;i++)
                {
                    if (!_seen[i]) continue;
                    float x=(i%RoomRoutes.Columns-2.5f)*90, y=(i/RoomRoutes.Columns-1)*78;
                    for (int d=-1;d<=1;d+=2)
                    {
                        int h=RoomRoutes.Neighbor(i,d,0), v=RoomRoutes.Neighbor(i,0,d);
                        if (h>=0) Box(x+d*30,y,_seen[h]?30:21,3,_seen[h]?Aqua:Steel);
                        if (v>=0) Box(x,y-d*26,3,_seen[v]?26:18,_seen[v]?Aqua:Steel);
                    }
                    Box(x,y,52,32,i==room?Gold:Steel);
                    Box(x,y,46,26,Dark);
                    for (int s=0;s<Zone.ShelterCount;s++)
                        if (Zone.RoomAt(Zone.Door(s))==i) Box(x,y-12,24,4,Aqua);
                    if (i==room) Box(x,y,12,12,Gold);
                }
                GUI.Label(new Rect(-290,112,580,28),"주황색 점   현재 위치       청록색 막대   피난처       회색 선   미탐험",_label);
            }
            else
            {
                Box(0,190,206,36,Dark);
                GUI.Label(new Rect(-103,172,206,36),state==MotorState.Up ? "W 길게    위층으로" : "S 길게    아래층으로",_label);
            }
            GUI.depth=depth;
            GUI.matrix=old;
        }

        public enum MotorState { None, Up, Down }
    }
}
