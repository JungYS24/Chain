using Chain.Core.Cycle;
using Chain.Core.Disaster;
using UnityEngine;

namespace Chain.Runtime.Signs
{
    public sealed class StormAudio : MonoBehaviour
    {
        private SurvivalCycle _cycle;
        private readonly AudioSource[] _layers = new AudioSource[3];
        private readonly float[] _target = new float[3];

        public void Initialize(SurvivalCycle cycle)
        {
            _cycle = cycle;
            const int rate = 22050;
            const int seconds = 8;
            var rng = new System.Random(511);
            var samples = new float[rate*seconds];
            for (int layer=0;layer<3;layer++)
            {
                float slow = 0, fast = 0;
                for (int i=0;i<samples.Length;i++)
                {
                    float time = i/(float)rate;
                    float a = time*2*Mathf.PI;
                    float noise = (float)rng.NextDouble()*2-1;
                    slow += .024f*(noise-slow);
                    fast += .2f*(noise-fast);
                    float chirp = time%2;
                    float fade = Mathf.Clamp01(Mathf.Min(time,seconds-time)*12);
                    samples[i] = fade*(layer switch {
                        0 => (fast-slow)*(.59f+.22f*Mathf.Sin(a*.375f)+.14f*Mathf.Sin(a*.875f)),
                        1 => .28f*Mathf.Sin(a*55)+.21f*Mathf.Sin(a*56.25f)+slow,
                        _ => chirp<.28f ? .32f*Mathf.Sin(2*Mathf.PI*chirp*(950+chirp*600))*
                            Mathf.Sin(Mathf.PI*chirp/.28f) : 0
                    });
                }
                var source = _layers[layer] = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 0;
                source.loop = true;
                source.clip = AudioClip.Create("Jeya layer",samples.Length,1,rate,false);
                source.clip.SetData(samples,0);
                source.Play();
            }
            cycle.Changed += Change;
            Change(cycle.State);
        }

        private void Change(SurvivalCycle.Phase phase)
        {
            int level = StormRules.Level(phase);
            _target[0] = _cycle.Paused ? 0 : .07f+.15f*level;
            _target[1] = .024f*level*level;
            _target[2] = level>=2 || _cycle.Paused ? 0 : .14f-.07f*level;
            _layers[0].pitch = .72f+.19f*level;
        }

        private void Update()
        {
            for (int i=0;i<3;i++)
                _layers[i].volume = Mathf.MoveTowards(_layers[i].volume,_target[i],Time.deltaTime*.45f);
        }

        private void OnDestroy()
        {
            if (_cycle!=null) _cycle.Changed -= Change;
            foreach (var layer in _layers)
                if (layer) { layer.Stop(); Destroy(layer.clip); }
        }
    }
}
