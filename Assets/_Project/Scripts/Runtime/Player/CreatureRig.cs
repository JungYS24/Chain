using Chain.Core.Player;
using UnityEngine;

namespace Chain.Runtime.Player
{
    // 발 중심 좌표에서 자세를 계산한다. 충돌과 이동은 Motor만 변경한다.
    public sealed class CreatureRig : MonoBehaviour
    {
        private readonly Transform[] _parts = new Transform[40];
        private readonly Vector2[] _tail = new Vector2[10];
        private readonly Vector2[] _previous = new Vector2[10];
        private static readonly Color Shell = new Color(1f,.61f,.2f);
        private static readonly Color Amber = new Color(.75f,.31f,.12f);
        private static readonly Color Ink = new Color(.09f,.07f,.14f);
        private static readonly Color Glow = new Color(.39f,1f,.91f);
        private Sprite _disc;
        public Sprite Disc => _disc;
        private Texture2D _map;
        private Vector2 _last;
        private float _face, _cycle, _speed, _impact, _fall, _time, _grip;
        private int _index;
        private bool _ground;
        private MovementSettings _settings;
        private Motor.Block[] _terrain;

        public void Initialize(MovementSettings settings, Motor.Block[] terrain)
        {
            _settings = settings;
            _terrain = terrain;
            _map = new Texture2D(64,64,TextureFormat.RGBA32,false);
            _map.wrapMode = TextureWrapMode.Clamp;
            for (int y=0;y<64;y++)
            for (int x=0;x<64;x++)
            {
                float r = new Vector2(x-31.5f,y-31.5f).magnitude;
                _map.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-r)));
            }
            _map.Apply(false,true);
            _disc = Sprite.Create(_map,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
        }

        private void Oval(Vector2 center,float width,float height,Color color,float angle=0)
        {
            var part = _parts[_index];
            if (!part)
            {
                var renderer = new GameObject("Segment").AddComponent<SpriteRenderer>();
                renderer.sprite = _disc;
                renderer.color = color;
                renderer.sortingOrder = 2+_index;
                part = _parts[_index] = renderer.transform;
                part.SetParent(transform,false);
            }
            _index++;
            part.SetPositionAndRotation(center,Quaternion.Euler(0,0,angle));
            part.localScale = new Vector3(width,height,1);
        }

        private void Link(Vector2 a,Vector2 b,float width,Color tint)
        {
            var d = b-a;
            Oval((a+b)*.5f,d.magnitude+width,width,tint,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }

        // 두 마디 길이에서 팔꿈치 또는 무릎까지의 수직 거리를 구한다.
        private void Limb(Vector2 root,Vector2 end,float length,float bend,Color color)
        {
            var d = end-root;
            float offset = Mathf.Sqrt(Mathf.Max(0,length*length-d.sqrMagnitude*.25f));
            var joint = (root+end)*.5f+Vector2.Perpendicular(d.normalized)*(bend*offset);
            Link(root,joint,.12f,color);
            Link(joint,end,.085f,color);
            Oval(end,.145f,.09f,Ink);
        }

        public void ResetPose(Motor motor)
        {
            _last = new Vector2(motor.X,motor.Y);
            _face = 1;
            _ground = true;
            _speed = _cycle = _impact = _fall = _grip = _time = 0;
            for (int i=0;i<_tail.Length;i++)
                _previous[i] = _tail[i] = _last+new Vector2(-i*.09f,.43f-i*.036f);
            Pose(motor,0,0);
        }

        public void Pose(Motor motor,int axis,float dt)
        {
            _index = 0;
            var p = new Vector2(motor.X,motor.Y);
            var delta = p-_last;
            _last = p;
            _time += dt;
            bool rail=motor.Hold==Motor.Grip.Bar;
            bool cable=motor.Hold==Motor.Grip.Cable;
            bool low=motor.Crawling;
            bool ground = motor.Grounded || dt == 0;
            if (axis != 0) _face = axis;
            if (!_ground && ground) _impact = Mathf.Clamp01(_fall/14f);
            _fall = dt>0 ? Mathf.Max(0,-delta.y/dt) : 0;
            _ground = ground;
            _impact = Mathf.MoveTowards(_impact,0,dt*5);
            _grip = Mathf.MoveTowards(_grip,motor.Hanging ? 1 : 0,dt*12);
            float run = ground && Mathf.Abs(delta.x)>.001f ? 1 : 0;
            _speed = Mathf.MoveTowards(_speed,run,dt*10);
            float stride = _settings.Stride;
            _cycle = Mathf.Repeat(_cycle+(rail ? delta.x : motor.Hanging ? delta.y : ground ? delta.x : 0)/stride,1);
            float wave = Mathf.Sin(_cycle*2*Mathf.PI);
            float bob = .025f*Mathf.Sin(_time*3)+.06f*_speed*Mathf.Abs(wave)-.17f*_impact;
            var hip = p+new Vector2(-_face*(.1f*_speed+.08f*_grip),.4f+bob);
            var chest = hip+new Vector2(_face*(.04f+.19f*_speed+.11f*_grip),.34f-.1f*_speed);
            var head = chest+new Vector2(_face*(.04f+.06f*_speed),.22f);
            if (low)
            {
                hip=p+new Vector2(-_face*.12f,.255f+bob*.2f);
                chest=hip+new Vector2(_face*.25f,.055f);
                head=chest+new Vector2(_face*.12f,.09f);
            }
            if (rail || cable)
            {
                hip=p+new Vector2(-_face*.07f,.33f);
                chest=p+new Vector2(-_face*.05f,.65f);
                head=chest+new Vector2(_face*.075f,.2f);
            }
            Tail(hip);
            for (int i=0;i<2;i++)
            {
                float side = i==0 ? -1 : 1;
                float phase = Mathf.Repeat(_cycle+i*.5f,1);
                // 지지 구간에서 지면에 대한 발의 수평 속도는 0이다.
                float reach = (.25f-Mathf.Min(phase,1-phase))*stride;
                float lift = Mathf.Max(0,-Mathf.Sin(phase*2*Mathf.PI));
                var foot = p+new Vector2(Mathf.Lerp(side*.14f,reach,_speed),.05f+.19f*lift*_speed);
                if (!ground) foot = hip+new Vector2(-_face*.17f+side*.14f,delta.y>0 ? -.18f : -.33f);
                var hand = chest+new Vector2(_face*.1f+side*(.13f+wave*.23f*_speed),ground ? -.29f : .13f*side);
                float x = _face*(Motor.Radius-.016f);
                foot = Vector2.Lerp(foot,p+new Vector2(x-_face*.14f*lift,.28f+reach*.76f),_grip);
                hand = Vector2.Lerp(hand,p+new Vector2(x-_face*.14f*(1-lift),.94f-reach*.76f),_grip);
                if (rail)
                {
                    hand=p+new Vector2(side*.17f+reach*.46f,Motor.Height-.035f);
                    foot=hip+new Vector2(side*.12f+.11f*wave,-.24f+.05f*side*wave);
                }
                if (cable)
                {
                    foot=p+new Vector2(side*.08f,.22f+side*wave*.16f);
                    hand=p+new Vector2(side*.055f,.93f-side*wave*.19f);
                }
                if (low)
                {
                    hand=chest+new Vector2(_face*.04f+side*.12f*wave,-.24f);
                    foot=hip+new Vector2(-_face*.05f-side*.14f*wave,-.19f);
                }
                var tint = i==0 ? Amber : Shell;
                Limb(hip,foot,low ? .16f : .275f,_face,tint);
                Limb(chest,hand,low ? .16f : rail ? .31f : .24f,-_face,tint);
                if (i==0)
                {
                    Link(hip,chest,.4f,Shell);
                    Oval(chest,.42f,.36f,Shell);
                    Oval(chest,.17f,.2f,Ink);
                    Oval(chest,.09f,.14f,Glow);
                }
            }
            Link(head,head+new Vector2(-_face*.32f,.14f+bob),.095f,Amber);
            Oval(head,.51f,.4f,Shell,-_face*8);
            var mask = head+Vector2.right*(_face*.084f);
            Oval(mask,.33f,.24f,Ink);
            Oval(mask+Vector2.right*(_face*.045f),.073f,Mathf.Repeat(_time,3.7f)<.1f ? .02f : .15f,Glow);
        }

        private const float SegmentLength = .107f;

        // 양 끝이 장애물의 같은 면 밖에 있어야 마디 전체가 모서리를 통과하지 않는다.
        private bool Clear(Vector2 a, Vector2 b, float radius)
        {
            foreach (var block in _terrain)
            {
                if (Mathf.Max(a.x,b.x) <= block.Left-radius ||
                    Mathf.Min(a.x,b.x) >= block.Right+radius ||
                    Mathf.Max(a.y,b.y) <= block.Bottom-radius ||
                    Mathf.Min(a.y,b.y) >= block.Top+radius) continue;
                return false;
            }
            return true;
        }

        private Vector2 SolveLink(Vector2 parent, Vector2 target, float radius)
        {
            Vector2 direction = (target-parent).normalized;
            if (direction == Vector2.zero) direction = Vector2.down;
            var tip = parent + direction*SegmentLength;
            if (Clear(parent,tip,radius)) return tip;

            // 길이는 고정하고 예상 방향에서 가장 가까운 빈 각도를 양쪽으로 탐색한다.
            Vector2 tangent = Vector2.Perpendicular(direction);
            for (int step=1; step<=16; step++)
            {
                float angle = step*(Mathf.PI/16);
                var center = parent + direction*(SegmentLength*Mathf.Cos(angle));
                var offset = tangent*(SegmentLength*Mathf.Sin(angle));
                if (Clear(parent,center+offset,radius)) return center+offset;
                if (Clear(parent,center-offset,radius)) return center-offset;
            }
            // 루트가 지형 안에 놓여도 반대쪽 면으로 순간 이동하지 않는다.
            return tip;
        }

        private void Tail(Vector2 hip)
        {
            _tail[0] = hip;
            for (int i=1;i<_tail.Length;i++)
            {
                var current = _tail[i];
                var next = current+(current-_previous[i])*.84f;
                _previous[i] = current;
                next += new Vector2(-_face*.009f,-.012f);
                var parent = _tail[i-1];
                float radius = .098f-.007f*i;
                next = SolveLink(parent,next,radius);
                _tail[i] = next;
                Link(parent,next,2*radius,i==9 ? Glow : Amber);
            }
        }

        private void OnDestroy()
        {
            Destroy(_disc);
            Destroy(_map);
        }
    }
}
