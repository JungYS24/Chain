using Zone = Chain.Core.Rooms.ThanatosJeyaZone;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using Chain.Core.Cycle;
using UnityEngine;
using Phase = Chain.Core.Cycle.SurvivalCycle.Phase;

namespace Chain.Runtime.Playtest
{
    public sealed class PlaytestLog : IDisposable
    {
        private const string Header = "version,session,utc,session_s,attempt,cycle,cycle_s,phase,event,detail,room,x,y,shelter,food,chemical,stored_food,stored_chemical,seed,debug";
        private readonly SurvivalCycle _cycle;
        private readonly string _session = Guid.NewGuid().ToString("N");
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private StreamWriter _writer;
        private int _attempt, _shelter;
        private float _x, _y;
        private bool _debug;
        public bool Failed { get; private set; }

        public PlaytestLog(SurvivalCycle cycle,string directory)
        {
            _cycle = cycle;
            try
            {
                Directory.CreateDirectory(directory);
                string file = "CHAIN-M4-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+"-"+_session+".csv";
                _writer = new StreamWriter(Path.Combine(directory,file),false,new UTF8Encoding(false));
                _writer.AutoFlush = true;
                _writer.WriteLine(Header);
                cycle.Changed += PhaseChanged;
                cycle.Dying += Dying;
                cycle.Hibernating += Sleeping;
                cycle.Gathered += Gathered;
                cycle.Deposited += Deposited;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Fail(); }
        }

        public void Spawn(float x,float y,int shelter,bool reset=false)
        {
            _x=x;
            _y=y;
            _shelter=shelter;
            if (reset) { MarkDebug("reset"); return; }
            _attempt++;
            Write("spawn",_attempt==1 ? "start" : "wake");
        }

        public void Position(float x,float y,int shelter)
        {
            int previous=Zone.RoomAt(_x), room=Zone.RoomAt(x);
            _x=x;
            _y=y;
            if (room!=previous)
                Write("room",room>previous ? (room-previous==1 ? "right" : "down") : (previous-room==1 ? "left" : "up"));
            if (shelter==_shelter) return;
            if (_shelter>=0) Write("depart");
            _shelter=shelter;
            if (shelter>=0) Write("return");
        }

        public void MarkDebug(string action)
        {
            _debug=true;
            Write("debug",action);
        }

        private void PhaseChanged(Phase phase)
        {
            if (phase!=Phase.Active && !_cycle.Paused) Write("phase");
        }
        private void Dying(SurvivalCycle.DeathCause cause) => Write("death",cause.ToString());
        private void Sleeping() => Write("hibernate");
        private void Gathered(SurvivalCycle.ResourceType item) => Write("gather",item.ToString());
        private void Deposited() => Write("deposit");

        private void Write(string action,string detail="")
        {
            if (_writer==null) return;
            var p = _cycle.Checkpoint;
            int room = Zone.RoomAt(_x);
            int food = _shelter>=0 ? _cycle.StoredFood(_shelter) : 0;
            int chemical = _shelter>=0 ? _cycle.StoredChemical(_shelter) : 0;
            try
            {
                _writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "M4.5,{0},{1:O},{2:F3},{3},{4},{5:F3},{6},{7},{8},{9},{10:F3},{11:F3},{12},{13},{14},{15},{16},{17},{18}",
                    _session,DateTime.UtcNow,_clock.Elapsed.TotalSeconds,_attempt,p.cycle,_cycle.Elapsed,
                    _cycle.State,action,detail,room,_x,_y,_shelter,_cycle.Food,_cycle.Chemical,food,chemical,p.seed,_debug?1:0));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Fail(); }
        }

        private void Fail()
        {
            Failed = true;
            Debug.LogWarning("CHAIN playtest log unavailable.");
            Close();
        }

        private void Close()
        {
            var stream = _writer;
            _writer=null;
            try { stream?.Dispose(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Failed=true; }
        }

        public void Dispose()
        {
            _cycle.Changed -= PhaseChanged;
            _cycle.Dying -= Dying;
            _cycle.Hibernating -= Sleeping;
            _cycle.Gathered -= Gathered;
            _cycle.Deposited -= Deposited;
            Write("end");
            Close();
        }
    }
}
