using Chain.Core.Creatures;
using Chain.Core.Player;
using UnityEngine;
using State = Chain.Core.Disaster.StormRules.Behavior;

namespace Chain.Runtime.Creatures
{
    public sealed class HunterRig : MonoBehaviour
    {
        private static readonly Color Shell = new Color(.09f,.045f,.12f);
        private static readonly Color Edge = new Color(.56f,.16f,.16f);
        private static readonly Color Ember = new Color(1,.36f,.12f);
        private readonly SpriteRenderer[] _pieces=new SpriteRenderer[48];
        private readonly Vector2[] _feet=new Vector2[6],_start=new Vector2[6];
        private readonly bool[] _moving=new bool[6];
        private readonly Vector2[] _spine=new Vector2[8];
        private Vector2 _normal,_forward,_last;
        private int _index;
        private float _open;
        private Motor.Block[] _terrain;
        private HunterMap _map;
        private SurfaceHunter _brain;
        private bool _reset;

        public void Initialize(SurfaceHunter brain,HunterMap map,Motor.Block[] terrain,Sprite disc)
        {
            _brain=brain;
            _terrain=terrain;
            _map=map;
            for (int i=0;i<_pieces.Length;i++)
            {
                var p=new GameObject("Plate").AddComponent<SpriteRenderer>();
                p.transform.SetParent(transform,false);
                p.sprite=disc;
                p.sortingOrder=42+i;
                p.enabled=false;
                _pieces[i]=p;
            }
            ResetPose();
        }

        public void ResetPose()
        {
            gameObject.SetActive(true);
            _reset=true;
            _open=0;
            Pose(.02f,0);
        }

        private void Oval(Vector2 at,Vector2 axis,float length,float width,Color tint)
        {
            var p=_pieces[_index++];
            p.enabled=true;
            p.color=tint;
            p.transform.SetPositionAndRotation(at,Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg));
            p.transform.localScale=new Vector3(length,width,1);
        }

        private void Bone(Vector2 a,Vector2 b,float width,Color c)
        {
            var d=b-a;
            Oval((a+b)*.5f,d,d.magnitude+width,width,c);
        }

        // 발끝 후보를 진행 중인 면에 투영한다. 모서리에서는 가까운 끝점을 사용한다.
        private Vector2 Contact(Vector2 root,Vector2 target)
        {
            if (_brain.Climbing || _brain.Leaping) return target;
            float best=.43f*.43f;
            Vector2 foot=target;
            foreach (var b in _terrain)
            {
                if (target.x<b.Left-.45f || target.x>b.Right+.45f ||
                    target.y<b.Bottom-.45f || target.y>b.Top+.45f) continue;
                var pt=new Vector2(Mathf.Clamp(target.x,b.Left,b.Right),Mathf.Clamp(target.y,b.Bottom,b.Top));
                if (Mathf.Abs(_normal.x)>.7f) pt.x=_normal.x>0 ? b.Right : b.Left;
                else pt.y=_normal.y>0 ? b.Top : b.Bottom;
                float score=(pt-target).sqrMagnitude;
                if (score>=best || (pt-root).sqrMagnitude>.48f) continue;
                best=score;
                foot=pt;
            }
            return foot;
        }

        public void Pose(float dt,float time)
        {
            if (_brain.Behavior==State.Hidden)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }
            _index=0;
            var center=new Vector2(_brain.X,_brain.Y);
            var delta=center-_last;
            _last=center;
            bool snap=_reset || delta.sqrMagnitude>1;
            _map.Normal(_brain.Node,out float nx,out float ny);
            Vector2 n=new Vector2(nx,ny);
            if (_brain.Leaping) n=Vector2.up;
            if (_brain.InShaft) n=Vector2.left;
            Vector2 facing=delta.sqrMagnitude>.00001f ? delta.normalized :
                Mathf.Abs(n.y)>.5f ? Vector2.right*_brain.Facing : _forward;
            if (snap || facing==Vector2.zero) facing=Vector2.right*_brain.Facing;
            _normal=snap ? n : Vector2.Lerp(_normal,n,dt*21).normalized;
            _forward=snap || Vector2.Dot(_forward,facing)<-.85f ? facing :
                Vector2.Lerp(_forward,facing,dt*19).normalized;
            bool alert=_brain.Behavior==State.Alert;
            bool chase=_brain.Behavior==State.Chase;
            _open=Mathf.MoveTowards(_open,alert || chase ? 1 : 0,dt*5);
            float cycle=_brain.Travelled/.69f;
            float pulse=Mathf.Sin(time*(alert ? 19 : 5));
            Vector2 body=center+_normal*(.025f+.014f*pulse+.036f*_open);
            _spine[0]=body;
            for (int i=1;i<_spine.Length;i++)
            {
                Vector2 prev=_spine[i-1];
                Vector2 rest=prev-_forward*.116f;
                Vector2 to=snap ? rest : Vector2.Lerp(_spine[i],rest,dt*(11-i));
                Vector2 bend=(to-prev).normalized;
                if (Vector2.Dot(bend,_forward)>-.15f) bend=-_forward;
                _spine[i]=prev+bend*.116f;
            }
            for (int i=0;i<6;i++)
            {
                float side=i<3 ? -1 : 1;
                int pair=i%3;
                Vector2 socket=_spine[pair+1]+_forward*.19f;
                float phase=Mathf.Repeat(cycle+(i%2)*.5f,1);
                float swing=Mathf.Clamp01(phase*2);
                Vector2 guess=socket+_forward*((1-pair)*.22f+side*.09f+.14f)-_normal*.29f;
                if (_brain.Climbing) guess=socket+_forward*((1-pair)*.28f+.14f)-_normal*.04f;
                if (snap) _feet[i]=_start[i]=Contact(socket,guess);
                if (phase<.5f && !_moving[i]) _start[i]=_feet[i];
                _moving[i]=phase<.5f;
                if (_brain.Leaping)
                    _feet[i]=socket-_forward*.19f-_normal*(.12f+.035f*pair);
                else if (_moving[i])
                    _feet[i]=Vector2.Lerp(_start[i],Contact(socket,guess),swing)+_normal*(.11f*Mathf.Sin(swing*Mathf.PI));
                else if ((_feet[i]-socket).sqrMagnitude>.42f || phase<.67f)
                    _feet[i]=Contact(socket,guess-_forward*.12f);
                Vector2 offset=Vector2.ClampMagnitude(_feet[i]-socket,.66f);
                Vector2 end=socket+offset;
                Vector2 knee=socket+offset*.5f+Vector2.Perpendicular(offset.normalized)*
                    (side*Mathf.Sqrt(Mathf.Max(0,.1156f-offset.sqrMagnitude*.25f)));
                Bone(socket,knee,.081f,i<3 ? Edge : Shell);
                Bone(knee,end,.054f,i<3 ? Shell : Ember);
                Oval(end,_forward,.092f,.058f,Edge);
            }
            for (int i=7;i>=1;i--)
            {
                float w=.4f-.039f*i;
                Vector2 axis=(_spine[i-1]-_spine[i]).normalized;
                Oval(_spine[i],axis,.31f,w+.06f,Edge);
                Oval(_spine[i]+axis*.03f,axis,.29f,w,Shell);
                if (i<=4)
                {
                    Vector2 tip=_spine[i]+_normal*(w*.55f+.115f+_open*.13f)-axis*(.15f-.09f*_open);
                    Bone(_spine[i],tip,.078f,Edge);
                    Oval(tip,axis,.086f,.058f,Ember);
                }
            }
            Oval(body,_forward,.46f,.38f,Shell);
            for (int d=-1;d<=1;d+=2)
            {
                var jaw=body+_forward*.12f+_normal*(d*.07f);
                Bone(jaw,jaw+_forward*.22f+_normal*(d*(.016f+_open*.089f)),.07f,Ember);
            }
            Oval(body+_forward*.084f+_normal*.063f,_forward,.17f,.067f+.024f*_open,
                alert ? Color.white : chase ? Color.yellow : Ember);
            _reset=false;
        }
    }
}
