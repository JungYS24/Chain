using Zone = Chain.Core.Rooms.ThanatosJeyaZone;
using UnityEngine;
using Chain.Core.Rooms;
using Chain.Runtime.Playtest;
using DeathCause = Chain.Core.Cycle.SurvivalCycle.DeathCause;
using UnityEngine.InputSystem;
using Chain.Core.Player;
using Chain.Runtime.Player;
using Block = Chain.Core.Player.Motor.Block;

namespace Chain.Runtime.Rooms
{
    public sealed class MovementCourse : MonoBehaviour
    {
        [SerializeField] private MovementSettings _settings;
        [SerializeField] private Camera _view;
        private const int Width = Zone.Width;
        private Block[] _blocks;
        private Transform[] _stones, _edges;
        private int _drawnSeed;
        public Keyboard InputDevice { get; set; }
        public float PlayerY => _motor.Y;
        public float PlayerX => _motor.X;
        private PlaytestLog _log;
        private readonly RoomRoutes _routes = new RoomRoutes();
        private RouteDisplay _display;
        public int CurrentRoom => _room;
        public bool InShaft => _routes.Moving;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool _fast;
#endif
        private SurvivalLoop _loop;
        private Chain.Runtime.Disaster.JeyaWeather _weather;
        private Motor _motor;
        private CreatureRig _hero;
        private Sprite _pixel;
        private Texture2D _texture;
        private bool _jump, _grab;
        private IndustrialRig _structures;
        private int _axis, _vertical, _room;

        public void Configure(Camera view, MovementSettings settings)
        {
            _view = view;
            _settings = settings;
        }

        private Transform Draw(string label, float x, float y, float w, float h, Color color, int layer)
        {
            var sprite = new GameObject(label).AddComponent<SpriteRenderer>();
            sprite.sprite = _pixel;
            sprite.color = color;
            sprite.sortingOrder = layer;
            var tr = sprite.transform;
            tr.SetParent(transform);
            tr.position = new Vector3(x + w/2, y + h/2);
            tr.localScale = new Vector3(w,h,1);
            return tr;
        }

        private void Start()
        {
            _texture = new Texture2D(1,1);
            _texture.SetPixel(0,0,Color.white);
            _texture.Apply();
            _pixel = Sprite.Create(_texture, new Rect(0,0,1,1), Vector2.one * .5f, 1);
            _view.orthographic = true;
            _view.clearFlags = CameraClearFlags.SolidColor;
            _view.backgroundColor = new Color(.025f,.045f,.07f);
            for (int i=0; i<Zone.Count; i++)
            {
                int region = i/6;
                Color tint = region==0 ? new Color(.10f,.22f,.28f) :
                    region==1 ? new Color(.13f,.27f,.22f) : new Color(.27f,.17f,.26f);
                Color lamp = region==0 ? Color.cyan : region==1 ? new Color(.83f,1,.57f) : new Color(1,.58f,.34f);
                Draw("Shaft",i*Width,0,Width,12,Color.Lerp(tint,Color.black,.045f*(i%4)), -4);
                for (int j=0; j<5; j++)
                {
                    float x = i*Width+j*4+1;
                    float y = 8.5f+((i+j*2)%5)*.55f;
                    if (region==1) Draw("Pipe",x,y-2,4,.17f,new Color(.08f,.2f,.17f),-3);
                    if (region==2) Draw("Brace",x-1,y-2,.23f,6,new Color(.16f,.11f,.19f),-3).rotation = Quaternion.Euler(0,0,-30);
                    Draw("Pillar",x,0,1,12,new Color(.07f,.13f,.18f),-3);
                    Draw("Light",x,y,1,.09f,lamp,-2);
                }
            }
            _hero = new GameObject("Runner").AddComponent<CreatureRig>();
            _hero.transform.SetParent(transform,false);

            _loop = gameObject.AddComponent<SurvivalLoop>();
            string path = Application.isBatchMode ? null : System.IO.Path.Combine(Application.persistentDataPath,"chain-cycle.json");
            string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"..","PlaytestLogs"));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            path = Application.isBatchMode ? null : System.IO.Path.Combine(Application.dataPath,"..","chain-cycle.json");
#endif
            _loop.Initialize(_pixel,_settings.Cycle,path);
            _display = new RouteDisplay(_pixel,transform,_loop.LabelFont);
            _blocks = _loop.Layout.Blocks;
            _stones = new Transform[_blocks.Length];
            _edges = new Transform[_blocks.Length];
            for (int i=0;i<_blocks.Length;i++)
            {
                _stones[i] = Draw("Stone",0,0,1,1,new Color(.04f,.07f,.1f),0);
                _edges[i] = Draw("Edge",0,0,1,1,new Color(.53f,.81f,.76f),1);
            }
            _structures = new IndustrialRig(transform,_pixel);
            SyncTerrain();
            _hero.Initialize(_settings,_blocks);
            if (!Application.isEditor || !Application.isBatchMode)
                _log = new PlaytestLog(_loop.Cycle,directory);
            _weather = gameObject.AddComponent<Chain.Runtime.Disaster.JeyaWeather>();
            _weather.Initialize(_loop.Cycle,_pixel,_settings.Storm,_loop.Layout,_hero.Disc);
            gameObject.AddComponent<Chain.Runtime.Signs.StormAudio>().Initialize(_loop.Cycle);
            Respawn(_loop.SpawnX);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Application.isBatchMode) StartCoroutine(SmokeCheck());
#endif
        }

        private void SyncTerrain()
        {
            _structures.Sync(_loop.Layout);
            _drawnSeed = _loop.Layout.Seed;
            for (int i=0;i<_blocks.Length;i++)
            {
                var b = _blocks[i];
                float mid = (b.Left+b.Right)/2;
                _stones[i].position = new Vector3(mid,(b.Bottom+b.Top)/2,0);
                _stones[i].localScale = new Vector3(b.Right-b.Left,b.Top-b.Bottom,1);
                _edges[i].position = new Vector3(mid,b.Top-.045f,0);
                _edges[i].localScale = new Vector3(b.Right-b.Left,.09f,1);
            }
        }

        private void Respawn(float x,bool reset=false)
        {
            if (_drawnSeed!=_loop.Layout.Seed) SyncTerrain();
            _routes.Reset();
            _room = Zone.RoomAt(x);
            _motor = new Motor(x,1);
            _log?.Spawn(x,1,SurvivalLoop.ShelterAt(x,1),reset);
            _axis = _vertical = 0;
            _hero.ResetPose(_motor);
            _jump = false;
            Place();
        }

        private void Place()
        {
            _display.Visit(_room);
            _view.transform.position = new Vector3(Width*_room+10,6,-10);
        }

        private void Update()
        {
            float ratio = ((float)Screen.width / Screen.height) / (Width/12f);
            _view.rect = ratio > 1 ? new Rect((1-1/ratio)/2,0,1/ratio,1)
                                   : new Rect(0,(1-ratio)/2,1,ratio);
            _view.orthographicSize = 6;
            var k = InputDevice ?? Keyboard.current;
            if (k!=null && k.escapeKey.wasPressedThisFrame && !Application.isEditor)
            {
                Application.Quit();
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (k!=null && !_loop.Cycle.Paused)
            {
                if (!_fast && k.f6Key.isPressed) _log?.MarkDebug("fast");
                _fast=k.f6Key.isPressed;
                if (k.f7Key.wasPressedThisFrame) _log?.MarkDebug("skip");
                if (k.f8Key.wasPressedThisFrame) _log?.MarkDebug("invincible");
            }
#endif
            _display.Open = k!=null && k.tabKey.isPressed;
            if (_loop.Advance(Time.deltaTime,new Vector2(_motor.X,_motor.Y),_routes.Moving ? null : k)) Respawn(_loop.SpawnX);
            if (_loop.Cycle.Paused) return;
            _grab=k!=null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
            if (k == null) { _axis = _vertical = 0; return; }
            _axis = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            _vertical = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            _jump |= k.spaceKey.wasPressedThisFrame;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (k.rKey.wasPressedThisFrame) Respawn(Width*_room+1,true);
#endif
        }

        private void FixedUpdate()
        {
            if (_loop.Cycle.Paused) return;
            bool safe = SurvivalLoop.ShelterAt(_motor.X,_motor.Y)>=0;
            if (_weather.Step(Time.fixedDeltaTime,_motor,_room,safe) && !_loop.Invincible)
            {
                _loop.Cycle.Die(_weather.HitCause);
                return;
            }
            bool transit=_routes.Begin(_motor,_axis,_vertical,_jump,Time.fixedDeltaTime);
            if (transit)
                _routes.Travel(_motor,Time.fixedDeltaTime,_settings.ShaftSpeed);
            else
                _motor.Step(Time.fixedDeltaTime,_axis,_vertical,_jump,_settings.Movement,_blocks,
                    safe ? 0 : _weather.Wind,_loop.Layout.Frames[_room],_grab);
            _jump = false;
            _log?.Position(_motor.X,_motor.Y,SurvivalLoop.ShelterAt(_motor.X,_motor.Y));
            if (_motor.Injured || _motor.Y < -2)
            {
                if (!_loop.Invincible) _loop.Cycle.Die(_motor.Injured ? DeathCause.FallImpact : DeathCause.Pit);
                else if (_motor.Y < -2) Respawn(Width*_room+1,true);
                return;
            }
            int nextRoom=Zone.RoomAt(_motor.X);
            if (transit && nextRoom!=_room) _hero.ResetPose(_motor);
            _hero.Pose(_motor,transit ? 1 : _axis,Time.fixedDeltaTime);
            _room = nextRoom;
            Place();
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private System.Collections.IEnumerator SmokeCheck()
        {
            yield return new WaitForSecondsRealtime(2);
            Application.Quit(_log!=null && !_log.Failed ? 0 : 1);
        }
#endif

        private void OnGUI()
        {
            if (_display!=null && !_loop.Cycle.Paused)
            {
                var prompt=RouteDisplay.MotorState.None;
                if (!_routes.Moving && _motor.Grounded)
                {
                    if (RoomRoutes.AtMouth(_room,_motor.X,_motor.Y,1)) prompt=RouteDisplay.MotorState.Up;
                    if (RoomRoutes.AtMouth(_room,_motor.X,_motor.Y,-1)) prompt=RouteDisplay.MotorState.Down;
                }
                _display.Draw(_room,prompt);
            }
            if (_log!=null && _log.Failed)
                GUI.Label(new Rect(18,75,500,32),"Log unavailable - extract to a writable folder.");
        }

        private void OnDestroy()
        {
            _log?.Dispose();
            Destroy(_pixel);
            Destroy(_texture);
        }
    }
}
