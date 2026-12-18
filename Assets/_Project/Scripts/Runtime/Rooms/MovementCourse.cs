using UnityEngine;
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
        private const int Width = 20;
        private readonly Block[] _blocks =
        {
            new Block(-1,0,1,15), new Block(60,0,1,15),
            new Block(0,-1,24,2), new Block(27,-1,7,2), new Block(37,-1,23,2),
            new Block(6,1,3,1.6f), new Block(12,1,3,3),
            new Block(29,1,3,5), new Block(42,1,3,3),
            new Block(47,1,3,5), new Block(52,1,3,7)
        };
        public Keyboard InputDevice { get; set; }
        public float PlayerX => _motor.X;
        private PlaytestLog _log;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool _fast;
#endif
        private SurvivalLoop _loop;
        private Chain.Runtime.Disaster.JeyaWeather _weather;
        private Motor _motor;
        private CreatureRig _hero;
        private Sprite _pixel;
        private Texture2D _texture;
        private bool _jump;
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
            for (int i=0; i<3; i++)
            {
                Draw("Shaft", i*Width,0,Width,12,new Color(.09f,.18f+i*.035f,.24f),-4);
                for (int j=0; j<5; j++)
                {
                    float x = i*Width+j*4+1;
                    Draw("Pillar",x,0,1,12,new Color(.07f,.13f,.18f),-3);
                    Draw("Light",x,10,1,.09f,Color.cyan,-2);
                }
            }
            foreach (var b in _blocks)
            {
                Draw("Stone", b.Left,b.Bottom,b.Right-b.Left,b.Top-b.Bottom,new Color(.04f,.07f,.1f),0);
                Draw("Edge", b.Left,b.Top-.09f,b.Right-b.Left,.09f,new Color(.53f,.81f,.76f),1);
            }
            _hero = new GameObject("Runner").AddComponent<CreatureRig>();
            _hero.transform.SetParent(transform,false);
            _hero.Initialize(_settings,_blocks);
            _loop = gameObject.AddComponent<SurvivalLoop>();
            string path = Application.isBatchMode ? null : System.IO.Path.Combine(Application.persistentDataPath,"chain-cycle.json");
            string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"..","PlaytestLogs"));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            path = Application.isBatchMode ? null : System.IO.Path.Combine(Application.dataPath,"..","chain-cycle.json");
#endif
            _loop.Initialize(_pixel,_settings.Cycle,path);
            if (!Application.isEditor || !Application.isBatchMode)
                _log = new PlaytestLog(_loop.Cycle,directory);
            _weather = gameObject.AddComponent<Chain.Runtime.Disaster.JeyaWeather>();
            _weather.Initialize(_loop.Cycle,_pixel,_settings.Storm,_blocks);
            gameObject.AddComponent<Chain.Runtime.Signs.StormAudio>().Initialize(_loop.Cycle);
            Respawn(_loop.SpawnX);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Application.isBatchMode) StartCoroutine(SmokeCheck());
#endif
        }

        private void Respawn(float x,bool reset=false)
        {
            _room = Mathf.Clamp((int)(x/Width),0,2);
            _motor = new Motor(x,1);
            _log?.Spawn(x,1,SurvivalLoop.ShelterAt(x,1),reset);
            _axis = _vertical = 0;
            _hero.ResetPose(_motor);
            _jump = false;
            Place();
        }

        private void Place()
        {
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
            if (_loop.Advance(Time.deltaTime,new Vector2(_motor.X,_motor.Y),k)) Respawn(_loop.SpawnX);
            if (_loop.Cycle.Paused) return;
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
            _motor.Step(Time.fixedDeltaTime,_axis,_vertical,_jump,_settings.Movement,_blocks,
                safe ? 0 : _weather.Wind);
            _jump = false;
            _log?.Position(_motor.X,_motor.Y,SurvivalLoop.ShelterAt(_motor.X,_motor.Y));
            if (_motor.Injured || _motor.Y < -2)
            {
                if (!_loop.Invincible) _loop.Cycle.Die(_motor.Injured ? DeathCause.FallImpact : DeathCause.Pit);
                else if (_motor.Y < -2) Respawn(Width*_room+1,true);
                return;
            }
            _hero.Pose(_motor,_axis,Time.fixedDeltaTime);
            _room = Mathf.Clamp((int)(_motor.X/Width),0,2);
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
