using System;

namespace Chain.Core.Cycle
{
    public sealed class SurvivalCycle
    {
        public enum Phase { Active, Sign1, Sign2, Sign3, Disaster, Refuge, Sleeping, IdealWorld }
        public enum DeathCause { Unknown, Pit, FallImpact, Hunter, Debris, Disaster }
        public enum ResourceType { Food, Phenethylamine }

        [Serializable]
        public struct Rules
        {
            public float activeDuration, disasterDuration;
            public int minFood, minPhenethylamine, foodCapacity, chemicalCapacity;

            public void Validate()
            {
                if (!(activeDuration > 0 && disasterDuration > 0) || minFood < 1 ||
                    minPhenethylamine < 1 || foodCapacity < 1 || chemicalCapacity < 1)
                    throw new ArgumentOutOfRangeException(nameof(Rules));
            }
        }

        [Serializable]
        public struct Progress
        {
            public int cycle, shelter, seed;
            public bool Valid => cycle > 0 && cycle < int.MaxValue && shelter >= 0 && shelter < ShelterCount;
        }

        public const int ShelterCount = Chain.Core.Rooms.ThanatosJeyaZone.ShelterCount;
        private readonly int[] _food = new int[ShelterCount], _chemical = new int[ShelterCount];
        private readonly Rules _rules;
        private Progress _progress;
        private double _elapsed;
        public float Elapsed => (float)_elapsed;
        public Progress Checkpoint => _progress;
        public int Food { get; private set; }
        public int Chemical { get; private set; }
        public Phase State { get; private set; }
        public bool Paused => State == Phase.Sleeping || State == Phase.IdealWorld;
        public event Action<DeathCause> Dying;
        public event Action Hibernating;
        public event Action<ResourceType> Gathered;
        public event Action Deposited;
        public event Action<Phase> Changed;

        public SurvivalCycle(Rules rules, Progress saved = default)
        {
            rules.Validate();
            _rules = rules;
            _progress = saved.Valid ? saved : new Progress { cycle = 1, seed = 173 };
        }

        private void Enter(Phase phase)
        {
            if (State == phase) return;
            State = phase;
            Changed?.Invoke(phase);
        }

        public void Tick(float dt, int shelter)
        {
            if (Paused || dt < 0) return;
            _elapsed += dt;
            double duration = _rules.activeDuration;
            if (_elapsed >= duration*.6 && State == Phase.Active) Enter(Phase.Sign1);
            if (_elapsed >= duration*.8 && State == Phase.Sign1) Enter(Phase.Sign2);
            if (_elapsed >= duration*.95 && State == Phase.Sign2) Enter(Phase.Sign3);
            if (_elapsed >= duration && State == Phase.Sign3) Enter(Phase.Disaster);
            if (_elapsed < duration + _rules.disasterDuration) return;
            if (Inside(shelter)) Enter(Phase.Refuge);
            else Die(DeathCause.Disaster);
        }

        private static bool Inside(int id) => id >= 0 && id < ShelterCount;
        public int StoredFood(int id) => _food[id];
        public int StoredChemical(int id) => _chemical[id];

        public bool Gather(ResourceType type)
        {
            if (Paused || State == Phase.Refuge) return false;
            if (type == ResourceType.Food && Food < _rules.foodCapacity) Food++;
            else if (type == ResourceType.Phenethylamine && Chemical < _rules.chemicalCapacity) Chemical++;
            else return false;
            Gathered?.Invoke(type);
            return true;
        }

        public void Deposit(int id)
        {
            if (Paused || !Inside(id)) return;
            if (Food==0 && Chemical==0) return;
            Deposited?.Invoke();
            _food[id] += Food;
            _chemical[id] += Chemical;
            Food = Chemical = 0;
        }

        public bool Ready(int id) => Inside(id) && _food[id] >= _rules.minFood &&
                                     _chemical[id] >= _rules.minPhenethylamine;

        public bool Hibernate(int id)
        {
            if (Paused || !Ready(id)) return false;
            Hibernating?.Invoke();
            _progress.shelter = id;
            _progress.cycle++;
            _progress.seed = unchecked(_progress.seed * 1664525 + 1013904223);
            Food = Chemical = 0;
            Array.Clear(_food,0,ShelterCount);
            Array.Clear(_chemical,0,ShelterCount);
            Enter(Phase.Sleeping);
            return true;
        }

        public void Die(DeathCause cause = DeathCause.Unknown)
        {
            if (Paused) return;
            Dying?.Invoke(cause);
            Food = Chemical = 0;
            Enter(Phase.IdealWorld);
        }

        public void Wake()
        {
            if (!Paused) return;
            _elapsed = 0;
            Enter(Phase.Active);
        }
    }
}
