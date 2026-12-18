using System;
using Chain.Core.Disaster;
using Chain.Core.Player;
using State = Chain.Core.Disaster.StormRules.Behavior;

namespace Chain.Core.Creatures
{
    public sealed class SurfaceHunter
    {
        private readonly HunterMap _map;
        private readonly StormRules.Tuning _t;
        private readonly float _left,_right;
        private readonly int[] _path=new int[1024];
        private int _node,_next,_goal,_length,_index,_home,_limit;
        private float _progress,_alert,_remaining,_refresh;
        private bool _towardHome;
        public State Behavior { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Travelled { get; private set; }
        public int Facing { get; private set; }
        public bool InShaft => HunterMap.Shaft(_node,_next);
        public bool Leaping => HunterMap.Leap(_node,_next);
        public bool Climbing => _map.Cable(_node) || InShaft;
        public int Node => _node;

        public SurfaceHunter(HunterMap map,float left,float right,StormRules.Tuning tuning)
        {
            _map=map;
            _left=left;
            _right=right;
            _t=tuning;
            Reset();
        }

        public void Reset()
        {
            Behavior=State.Patrol;
            _home=_map.Nearest(_right,1.25f);
            _limit=_map.Nearest(_left,1.25f);
            _node=_next=_map.Nearest((_left+_right)*.5f,1.25f);
            _goal=_limit;
            _towardHome=false;
            _index=_length=0;
            _progress=_alert=_remaining=_refresh=Travelled=0;
            X=HunterMap.X(_node);
            Y=HunterMap.Y(_node);
            Facing=-1;
        }

        private void Target(int goal)
        {
            if (goal<0 || goal==_goal) return;
            _goal=goal;
            _index=_length=0;
        }

        private void Patrol()
        {
            if (Behavior!=State.Patrol) _towardHome=true;
            Behavior=State.Patrol;
            _alert=0;
            if (_node==_goal && _node==_next) _towardHome=!_towardHome;
            Target(_towardHome ? _home : _limit);
        }

        public bool Step(float dt,int level,float x,float feet,float height,bool safe)
        {
            if (Behavior==State.Hidden) return false;
            float y=feet+height*.38f;
            float dx=x-X,dy=y-Y;
            bool seen=!safe && !InShaft && dx*dx+dy*dy<=_t.sight*_t.sight && _map.Visible(X,Y,x,y);
            if (level>=2 || Behavior==State.Return)
            {
                Behavior=State.Return;
                Target(_home);
            }
            else if (safe) Patrol();
            else if (Behavior==State.Chase || seen)
            {
                if (Behavior!=State.Chase)
                {
                    _alert+=dt;
                    Facing=x<X ? -1 : 1;
                    if (_alert<_t.alertTime)
                    {
                        Behavior=State.Alert;
                        return false;
                    }
                    Behavior=State.Chase;
                    _refresh=0;
                }
                _remaining=seen ? _t.trailSeconds : _remaining-dt;
                if (!seen && _remaining<=0) Patrol();
                else
                {
                    _refresh-=dt;
                    if (_refresh<=0)
                    {
                        _refresh=.18f;
                        Target(_map.Nearest(x,y));
                    }
                }
            }
            else Patrol();

            Advance(dt*(Behavior==State.Patrol ? _t.patrolSpeed : _t.chaseSpeed));
            if (Behavior==State.Return && _node==_home && _next==_home) Behavior=State.Hidden;
            return Behavior==State.Chase && !safe && !InShaft &&
                Math.Abs(x-X)<Motor.Radius+.32f && feet<Y+.37f && feet+height>Y-.25f &&
                _map.Visible(X,Y,x,y);
        }

        private void Advance(float budget)
        {
            while (budget>0)
            {
                if (_node==_next)
                {
                    if (_node==_goal) return;
                    if (_index==_length)
                    {
                        _index=0;
                        _length=_map.Plan(_node,_goal,_path);
                        if (_length==0) return;
                    }
                    _next=_path[_index++];
                    _progress=0;
                }
                float ax=HunterMap.X(_node),ay=HunterMap.Y(_node);
                float bx=HunterMap.X(_next),by=HunterMap.Y(_next);
                float length=InShaft ? 12 : Math.Abs(bx-ax)+Math.Abs(by-ay);
                float step=Math.Min(budget,length-_progress);
                _progress+=step;
                budget-=step;
                Travelled+=step;
                float t=_progress/length;
                if (InShaft)
                {
                    int direction=bx>ax ? -1 : 1;
                    float h=ay+direction*_progress;
                    bool crossed=h>=12 || h<0;
                    X=crossed ? bx : ax;
                    Y=h-(crossed ? direction*12 : 0);
                }
                else
                {
                    X=ax+(bx-ax)*t;
                    Y=ay+(by-ay)*t+(Leaping ? HunterMap.Arc(t) : 0);
                    if (bx!=ax) Facing=bx>ax ? 1 : -1;
                }
                if (_progress>=length-.00001f)
                {
                    _node=_next;
                    X=bx; Y=by;
                }
            }
        }
    }
}
