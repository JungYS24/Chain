using Zone = Chain.Core.Rooms.ThanatosJeyaZone;
using System.IO;
using Chain.Core.Cycle;
using UnityEngine;
using UnityEngine.InputSystem;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;
using Item = Chain.Core.Cycle.SurvivalCycle.ResourceType;

namespace Chain.Runtime.Rooms
{
    public sealed class SurvivalLoop : MonoBehaviour
    {
        private static readonly float[] Thresholds = { .6f,.8f,.95f,1f };
        private static readonly Color Food = new Color(.68f,.95f,.39f);
        private static readonly Color Chemical = new Color(.95f,.47f,.92f);
        private static readonly Color Ice = new Color(.36f,.94f,.9f);
        private static readonly Color Dark = new Color(.035f,.067f,.10f);
        public Zone Layout { get; private set; }
        private readonly SpriteRenderer[] _lights = new SpriteRenderer[Zone.ShelterCount];
        private GameObject[] _items;
        private SurvivalCycle.Rules _rules;
        private Sprite _pixel;
        private string _path;
        private float _delay, _notice;
        private int _door = -1, _near = -1;
        private bool _saveError;
        private GUIStyle _label;
        private Font _font;
        internal Font LabelFont => _font;
        private Color _veil;
        public SurvivalCycle Cycle { get; private set; }
        public static int ShelterAt(float x,float y)
        {
            for (int i=0;i<Zone.ShelterCount;i++)
                if (Mathf.Abs(x-Zone.Door(i))<=.84f && Mathf.Abs(y-1)<.25f) return i;
            return -1;
        }
        public float SpawnX => Zone.Door(Cycle.Checkpoint.shelter);

        public void Initialize(Sprite pixel, SurvivalCycle.Rules rules, string path)
        {
            _pixel = pixel;
            _rules = rules;
            _path = path;
            Cycle = new SurvivalCycle(rules,ReadSave());
            Layout = new Zone(Cycle.Checkpoint.seed);
            Cycle.Changed += Change;
            _font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},24);
            for (int i=0;i<Zone.ShelterCount;i++)
            {
                var pos = new Vector2(Zone.Door(i),2.1f);
                Tile(transform,pos,1.8f,2.2f,Dark,-1);
                for (int side=-1;side<=1;side+=2)
                    Tile(transform,pos+Vector2.right*side*.85f,.065f,2.2f,Ice,0);
                Tile(transform,pos+Vector2.up*1.1f,1.8f,.09f,Ice,0);
                _lights[i] = Tile(transform,pos+Vector2.up*.74f,.29f,.29f,Ice,1);
                _lights[i].transform.rotation = Quaternion.Euler(0,0,45);
            }
            _items = new GameObject[Layout.Sites.Length];
            for (int i=0;i<Layout.Sites.Length;i++)
            {
                bool food = TypeAt(i)==Item.Food;
                var body = Tile(transform,PositionAt(i),.32f,.32f,food ? Food : Chemical,2);
                _items[i] = body.gameObject;
                Tile(body.transform,PositionAt(i)+Vector2.up*.25f,food ? .075f : .19f,.12f,food ? Food : Chemical,2);
                Tile(body.transform,PositionAt(i),.16f,.065f,Dark,3);
                if (!food) body.transform.rotation = Quaternion.Euler(0,0,45);
            }
        }

        private SpriteRenderer Tile(Transform parent,Vector2 pos,float w,float h,Color color,int layer)
        {
            var r = new GameObject("Marker").AddComponent<SpriteRenderer>();
            r.sprite = _pixel;
            r.color = color;
            r.sortingOrder = layer;
            r.transform.position = pos;
            r.transform.localScale = new Vector3(w,h,1);
            r.transform.SetParent(parent,true);
            return r;
        }

        private Item TypeAt(int i) => Layout.Sites[i].Type;
        private Vector2 PositionAt(int i) => new Vector2(Layout.Sites[i].X,Layout.Sites[i].Y);

        private SurvivalCycle.Progress ReadSave()
        {
            if (_path == null || !File.Exists(_path)) return default;
            try { return JsonUtility.FromJson<SurvivalCycle.Progress>(File.ReadAllText(_path)); }
            catch (System.Exception e) { Debug.LogWarning(e.Message); return default; }
        }

        private void Save()
        {
            if (_path == null) return;
            try
            {
                string tmp = _path+".tmp";
                File.WriteAllText(tmp,JsonUtility.ToJson(Cycle.Checkpoint));
                if (File.Exists(_path)) File.Replace(tmp,_path,null);
                else File.Move(tmp,_path);
                _saveError = false;
            }
            catch (System.Exception e) { _saveError = true; Debug.LogWarning(e.Message); }
        }

        private void Change(Phase phase)
        {
            if (phase==Phase.Active && Layout.Seed!=Cycle.Checkpoint.seed)
            {
                Layout.Apply(Cycle.Checkpoint.seed);
                for (int i=0;i<_items.Length;i++) _items[i].transform.position = PositionAt(i);
            }
            if (Cycle.Paused)
            {
                _delay = phase==Phase.Sleeping ? 1.5f : 2.8f;
                if (phase==Phase.Sleeping) Save();
            }
            _veil = phase switch {
                Phase.Sign1 => new Color(.36f,.17f,.25f,.12f),
                Phase.Sign2 => new Color(.6f,.21f,.18f,.18f),
                Phase.Sign3 => new Color(.73f,.16f,.09f,.25f),
                Phase.Disaster => new Color(.61f,.08f,.05f,.38f),
                Phase.Refuge => new Color(.2f,.03f,.04f,.5f),
                _ => Color.clear
            };
        }

        // true일 때만 호출자가 피난처에서 모터와 캐릭터 자세를 초기화한다.
        public bool Advance(float dt, Vector2 feet, Keyboard keys)
        {
            if (Cycle.Paused)
            {
                _delay -= dt;
                if (_delay>0) return false;
                Cycle.Wake();
                foreach (var item in _items) item.SetActive(true);
                _near = _door = -1;
                _notice = 0;
                return true;
            }
            _door = ShelterAt(feet.x,feet.y);
            _near = -1;
            for (int i=0;i<Zone.ShelterCount;i++)
            {

                _lights[i].color = Cycle.Ready(i) ? Food : Ice;
            }
            for (int i=0;i<Layout.Sites.Length;i++)
                if (_items[i].activeSelf && (PositionAt(i)-feet-Vector2.up*.5f).sqrMagnitude<1f) _near=i;
            _notice -= dt;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (keys!=null)
            {
                if (keys.f6Key.isPressed) dt *= 60;
                if (keys.f7Key.wasPressedThisFrame)
                {

                    int stage = (int)Cycle.State;
                    if (stage<4) dt = Mathf.Max(dt,Thresholds[stage]*_rules.activeDuration-Cycle.Elapsed+.001f);
                    else if (stage==4) dt += _rules.disasterDuration;
                }
                if (keys.f8Key.wasPressedThisFrame) Invincible = !Invincible;
            }
#endif
            Cycle.Tick(dt,Invincible && _door<0 ? 0 : _door);
            if (Cycle.Paused || keys==null) return false;
            if (keys.eKey.wasPressedThisFrame)
            {
                if (_door>=0) Cycle.Deposit(_door);
                else if (_near>=0)
                {
                    if (Cycle.Gather(TypeAt(_near))) { _items[_near].SetActive(false); _near=-1; }
                    else _notice = 1;
                }
            }
            if (_door>=0 && keys.hKey.wasPressedThisFrame) Cycle.Hibernate(_door);
            return false;
        }

        public bool Invincible { get; private set; }

        private static void Box(Rect box, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void Pips(float x,float y,int have,int slots,Color color)
        {
            for (int i=0;i<slots;i++)
                Box(new Rect(x+i*17,y,12,12),i<have ? color : new Color(.29f,.36f,.4f));
        }

        private void OnGUI()
        {
            if (Cycle==null || Event.current.type!=EventType.Repaint) return;
            if (_label==null)
                _label = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, font=_font, fontSize=19 };
            float scale = Mathf.Min(Screen.width/960f, Screen.height/576f);
            if (scale<=0) return;
            var previous = GUI.matrix;
            float w = Screen.width/scale, h = Screen.height/scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (Cycle.Paused)
            {
                bool dead = Cycle.State==Phase.IdealWorld;
                Box(new Rect(0,0,w,h),dead ? new Color(.095f,.055f,.15f) : Dark);
                Box(new Rect(w/2-24,h/2-60,48,3),dead ? Chemical : Ice);
                GUI.Label(new Rect(0,h/2-40,w,40),dead ? "이 상 세 계" : "동 면 중",_label);
                GUI.Label(new Rect(0,h/2+10,w,40),dead ? "헤데라 박사   “눈을 떠요. 아직 돌아갈 곳이 있어요.”" : "타나토스 지부  ·  다음 주기를 준비합니다",_label);
            }
            else
            {
                if (_veil.a>0) Box(new Rect(0,0,w,h),_veil);
                float split = 110+17*_rules.foodCapacity;
                Box(new Rect(16,16,split+17*_rules.chemicalCapacity,38),Dark);
                GUI.Label(new Rect(16,16,76,38),"소지",_label);
                Pips(92,29,Cycle.Food,_rules.foodCapacity,Food);
                Pips(split,29,Cycle.Chemical,_rules.chemicalCapacity,Chemical);
                if (_door>=0)
                {
                    float start = (w-17*(_rules.minFood+_rules.minPhenethylamine)-16)*.5f;
                    Box(new Rect(w/2-244,76,488,92),Dark);
                    Pips(start,90,Cycle.StoredFood(_door),_rules.minFood,Food);
                    Pips(start+17*_rules.minFood+16,90,Cycle.StoredChemical(_door),_rules.minPhenethylamine,Chemical);
                    GUI.Label(new Rect(0,104,w,30),Cycle.Ready(_door) ? "지부 충전 완료   ·   H  동면" : "E  지부에 맡기기   ·   먹이와 페닐에틸아민 필요",_label);
                    GUI.Label(new Rect(0,133,w,30),Cycle.State==Phase.Refuge ? "밖으로 나가면 사망합니다" : "타나토스 무인 지부",_label);
                }
                else if (_near>=0)
                {
                    Box(new Rect(w/2-150,h-64,300,42),Dark);
                    GUI.Label(new Rect(0,h-64,w,42),_notice>0 ? "더 들 수 없습니다" :
                        TypeAt(_near)==Item.Food ? "E  먹이 채집" : "E  페닐에틸아민 채집",_label);
                }
            }
            if (_saveError) GUI.Label(new Rect(0,60,w,34),"저장 실패 · 종료 시 진행 상황이 사라집니다",_label);
            if (Invincible) GUI.Label(new Rect(w-160,16,150,38),"무적",_label);
            GUI.matrix = previous;
        }

        private void OnDestroy()
        {
            if (Cycle!=null) Cycle.Changed -= Change;
            if (_font) Destroy(_font);
        }
    }
}
