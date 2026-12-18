using Zone = Chain.Core.Rooms.ThanatosJeyaZone;
using Chain.Core.Cycle;
using Chain.Core.Player;
using Chain.Core.Disaster;
using UnityEngine;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;
using Behavior = Chain.Core.Disaster.StormRules.Behavior;

namespace Chain.Runtime.Disaster
{
    public sealed class JeyaWeather : MonoBehaviour
    {
        private readonly Transform[] _wind = new Transform[64];
        private readonly Transform[] _flock = new Transform[Zone.Count*6];
        private readonly Transform[] _wings = new Transform[Zone.Count*6];
        private readonly StormRules.Debris[] _stones = new StormRules.Debris[5];
        private readonly Transform[] _rocks = new Transform[5], _warnings = new Transform[5];
        private static readonly Color Rust = new Color(1,.32f,.16f);
        private static readonly Color Ink = new Color(.045f,.025f,.075f);
        private static readonly Color Mist = new Color(.63f,.92f,.91f,.4f);
        private Sprite _pixel;
        private SurvivalCycle _cycle;
        private StormRules.Tuning _t;
        private Motor.Block[] _terrain;
        private sealed class Predator
        {
            public Transform Body, Jaw;
            public SpriteRenderer Eye;
            public StormRules.Hunter Brain;
        }
        private readonly Predator[] _predators = new Predator[4];
        private Texture2D _shade;
        private float _time, _countdown;
        private System.Random _random;
        private int _level;
        public SurvivalCycle.DeathCause HitCause { get; private set; }
        public Behavior HunterState => _predators[0].Brain.State;
        public int Level => _level;
        public int ReturningCount { get; private set; }
        public int ActiveRocks { get; private set; }
        public float Wind { get; private set; }

        private Transform Part(string label,Vector2 pos,float w,float h,Color color,int order,Transform parent=null)
        {
            var r = new GameObject(label).AddComponent<SpriteRenderer>();
            r.sprite = _pixel;
            r.color = color;
            r.sortingOrder = order;
            r.transform.SetParent(parent ? parent : transform,false);
            r.transform.localPosition = pos;
            r.transform.localScale = new Vector3(w,h,1);
            return r.transform;
        }

        private static Vector2 Nest(int i) => new Vector2(i/6*Zone.Width+18.5f,9.3f);
        private static Vector2 Roost(int i) => new Vector2(i/6*Zone.Width+2.5f+2.6f*(i%6),7.4f+i%3);

        public void Initialize(SurvivalCycle cycle,Sprite pixel,StormRules.Tuning tuning,Motor.Block[] terrain)
        {
            _pixel = pixel;
            _cycle = cycle;
            _terrain = terrain;
            _t = tuning;
            _predators[0] = CreateHunter(15.5f,23.45f);
            for (int i=1;i<_predators.Length;i++)
                _predators[i] = CreateHunter(i*100+4.5f,i*100+15.5f);
            for (int i=0;i<_wind.Length;i++)
                _wind[i] = Part("Spore",Vector2.zero,.2f,.025f,Mist,i%4==0 ? 48 : -1);
            for (int i=0;i<_flock.Length;i++)
            {
                if (i%6==0) Part("Vent",Nest(i),.78f,.48f,Ink,-2);
                var bird = _flock[i] = Part("Glider",Roost(i),.22f,.095f,new Color(.95f,.87f,.48f),2);
                _wings[i] = Part("Fin",Vector2.up*.7f,1.3f,.55f,Color.white,3,bird);
            }
            for (int i=0;i<_stones.Length;i++)
            {
                _rocks[i] = Part("Shard",Vector2.zero,.3f,.3f,Rust,50);
                Part("Core",Vector2.zero,.67f,.67f,Ink,51,_rocks[i]);
                _warnings[i] = Part("Dust",Vector2.zero,.8f,.07f,Rust,49);
            }
            _shade = new Texture2D(96,96,TextureFormat.RGBA32,false);
            _shade.wrapMode = TextureWrapMode.Clamp;
            for (int y=0;y<96;y++)
            for (int x=0;x<96;x++)
            {
                float r = new Vector2(x-47.5f,y-47.5f).magnitude;
                _shade.SetPixel(x,y,new Color(.025f,.015f,.05f,Mathf.SmoothStep(0,.81f,(r-14)/42)));
            }
            _shade.Apply(false,true);
            cycle.Changed += Change;
            Change(cycle.State);
        }

        private Predator CreateHunter(float left,float right)
        {
            var p = new Predator { Brain = new StormRules.Hunter(left,right,_t) };
            Part("Den",new Vector2(right,1.33f),.9f,.66f,Ink,-1);
            p.Body = new GameObject("Hunter").transform;
            p.Body.SetParent(transform,false);
            Part("Shell",Vector2.zero,.84f,.38f,Ink,42,p.Body);
            for (int i=0;i<4;i++)
            {
                float x = i*.19f-.3f;
                Part("Claw",new Vector2(x,-.19f),.075f,.28f,Rust,41,p.Body).localRotation =
                    Quaternion.Euler(0,0,i<2 ? -30 : 30);
                Part("Spine",new Vector2(x,.2f),.11f,.27f,Ink,41,p.Body).localRotation =
                    Quaternion.Euler(0,0,32);
            }
            p.Eye = Part("Eye",new Vector2(.21f,.045f),.23f,.077f,Rust,43,p.Body).GetComponent<SpriteRenderer>();
            p.Jaw = Part("Mandible",new Vector2(.4f,-.11f),.24f,.08f,Rust,43,p.Body);
            return p;
        }

        private void Change(Phase phase)
        {
            _level = StormRules.Level(phase);
            if (phase==Phase.Active)
            {
                _random = new System.Random(_cycle.Checkpoint.seed);
                foreach (var p in _predators) p.Brain.Reset();
                _time = 0;
                for (int i=0;i<_flock.Length;i++)
                {
                    _flock[i].position = Roost(i);
                    _flock[i].gameObject.SetActive(true);
                }
            }
            ReturningCount = Mathf.Min(3,_level)*Zone.Count*2;
            if (phase!=Phase.Disaster)
            {
                _countdown = 0;
                ActiveRocks = 0;
                Wind = 0;
                for (int i=0;i<_stones.Length;i++)
                {
                    _stones[i].Active = false;
                    _rocks[i].gameObject.SetActive(false);
                    _warnings[i].gameObject.SetActive(false);
                }
            }
        }

        private void Atmosphere(float dt,int room)
        {
            float direction = _level<2 ? 1 : -1;
            float gust = .78f+.22f*Mathf.Sin(_time*3.4f);
            Wind = _level==4 ? direction*_t.wind*gust : 0;
            for (int i=0;i<_wind.Length;i++)
            {
                var line = _wind[i];
                bool visible = i<4+_level*_level*4;
                if (line.gameObject.activeSelf!=visible) line.gameObject.SetActive(visible);
                if (!visible) continue;
                float speed = (.6f+_level*_level*.9f)*(1+i%5*.08f);
                line.position = new Vector3(room*Zone.Width+Mathf.Repeat(i*7.39f+direction*_time*speed,20),
                    .35f+Mathf.Repeat(i*4.71f+.22f*Mathf.Sin(i+_time*2),11.4f),0);
                line.localScale = new Vector3(.075f+_level*_level*.067f*gust,.024f,1);
            }
            for (int i=0;i<_flock.Length;i++)
            {
                var bird = _flock[i];
                if (!bird.gameObject.activeSelf) continue;
                _wings[i].localRotation = Quaternion.Euler(0,0,43*Mathf.Sin(_time*21+i));
                if (i%3<_level)
                {
                    bird.position = Vector2.MoveTowards(bird.position,Nest(i),dt*(2.5f+_level+i%2));
                    if (((Vector2)bird.position-Nest(i)).sqrMagnitude<.01f) bird.gameObject.SetActive(false);
                }
                else bird.position = Roost(i)+new Vector2(Mathf.Sin(_time+i)*1.25f,Mathf.Cos(_time*2+i)*.42f);
            }
        }

        public bool Step(float dt,Motor player,int room,bool safe)
        {
            _time += dt;
            Atmosphere(dt,room);
            bool hit = false;
            foreach (var p in _predators)
            {
                hit |= p.Brain.Step(dt,_level,player.X,player.Y,safe);
                bool hunting = p.Brain.State==Behavior.Chase;
                p.Body.gameObject.SetActive(p.Brain.State!=Behavior.Hidden);
                p.Body.localScale = new Vector3(p.Brain.Facing,1,1);
                p.Body.position = new Vector3(p.Brain.X,1.35f+.035f*Mathf.Sin(_time*(hunting ? 28 : 12)),0);
                p.Eye.color = p.Brain.State==Behavior.Alert ? Color.white : Rust;
                p.Jaw.localRotation = Quaternion.Euler(0,0,hunting ? -35 : 0);
            }
            HitCause = hit ? SurvivalCycle.DeathCause.Hunter : SurvivalCycle.DeathCause.Unknown;
            if (_cycle.State!=Phase.Disaster) return hit;
            _countdown -= dt;
            ActiveRocks = 0;
            for (int i=0;i<_stones.Length;i++)
            {
                ref var stone = ref _stones[i];
                if (!stone.Active && _countdown<=0)
                {
                    float x = Mathf.Clamp(player.X+(float)_random.NextDouble()*3-1.5f,room*Zone.Width+.55f,room*Zone.Width+19.45f);
                    stone.Start(x,_t.warning,_terrain);
                    _countdown = Mathf.Max(.2f,_t.interval);
                }
                if (stone.Step(dt,_t.gravity,player.X,player.Y,player.BodyHeight) && !safe)
                {
                    hit = true;
                    HitCause = SurvivalCycle.DeathCause.Debris;
                }
                if (stone.Active) ActiveRocks++;
                _warnings[i].gameObject.SetActive(stone.Active && stone.Delay>0);
                _warnings[i].position = new Vector3(stone.X,Mathf.Max(.2f,stone.Floor+.08f),0);
                _warnings[i].localScale = new Vector3(.85f+.28f*Mathf.Sin(_time*24),.08f,1);
                _rocks[i].gameObject.SetActive(stone.Active && stone.Delay<=0);
                _rocks[i].position = new Vector3(stone.X,stone.Y,0);
                _rocks[i].rotation = Quaternion.Euler(0,0,_time*390);
            }
            return hit;
        }

        private void OnGUI()
        {
            if (_level!=4 || Event.current.type!=EventType.Repaint) return;
            int depth = GUI.depth;
            GUI.depth = 10;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),_shade);
            GUI.depth = depth;
        }

        private void OnDestroy()
        {
            if (_cycle!=null) _cycle.Changed -= Change;
            if (_shade) Destroy(_shade);
        }
    }
}
