using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Shizune remembers of Kage (docs/act3-sprite-moves/shizune.md, "How she reads him"). It stands on the Act II reader (<see cref="ActTwoReader"/>) and adds what a teacher notices: not the
    /// blow, but what he does after it (<see cref="ShizuneStrings"/>).
    /// <list type="bullet">
    /// <item>A string he has shown her often enough is <b>known</b> from the knock of the haft on the deck (<see cref="ShizuneAbilities.Noted"/>), and never without it.</item>
    /// <item>When its first blow starts again she may <b>meet</b> it (<see cref="ShizuneAbilities.Correction"/>): 55 to 85 %, never two running. Then she forgets it down to one showing, so it can be
    /// used again, and learned again.</item>
    /// </list>
    /// She answers the opener, so she can be fooled: whoever starts a known string and does not follow it up, or starts it out of reach, has her behind a shut door with nobody at it. One for each
    /// fighter, made when it is first asked for. It also keeps the heights that have struck him (<see cref="Weakness"/>) and the paper of <see cref="ShizuneExamination"/>.
    /// </summary>
    sealed class ShizuneMemory : ILateTick
    {
        /// <summary>Frames after his blow began in which she can still get the door shut.</summary>
        const int InTime = 6;
        /// <summary>The frame of <see cref="ShizuneAbilities.Noted"/> on which the haft meets the deck.</summary>
        const int Knock = 12;

        readonly Fighter _f;
        readonly ShizuneStrings _strings = new();
        readonly int[] _struck = new int[ShizuneExamination.Questions];
        readonly ShizuneExamination.Paper _paper = new();
        int _attacks, _meetsUntil = -1, _phase;
        MoveDef _counted;
        int _countedFrame;

        ShizuneMemory(Fighter f)
        {
            _f = f;
            f.ctx.LateTicks.Add(this);
        }

        /// <summary>Hers, or null outside a fight.</summary>
        internal static ShizuneMemory Of(Fighter f)
        {
            if (f?.ctx == null) return null;
            foreach (var t in f.ctx.LateTicks) if (t is ShizuneMemory m && m._f == f) return m;
            return new ShizuneMemory(f);
        }

        int Now => _f.ctx.Clock.Frame;

        /// <summary>A string of his has been shown often enough. She says so with the foot of the haft before she uses it.</summary>
        internal bool HasSomethingToNote => _strings.HasSomethingToNote;
        /// <summary>He has begun one she knows, and she has made up her mind to meet it.</summary>
        internal bool Meets => _meetsUntil >= Now;

        /// <summary>The kind of blow that has struck him most: 0 at the head, 1 at the feet, 2 from above. Nothing has: from above.</summary>
        internal int Weakness()
        {
            int most = 2;
            for (int i = 0; i < _struck.Length; i++) if (_struck[i] > _struck[most]) most = i;
            return most;
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            CountHits();
            _paper.Tick(_f, this);
            int phase = _f.Phases != null ? _f.Phases.Index : 0;
            if (phase != _phase)
            {
                // The Bow: she starts again with an empty page, and in The Examination she waits for nobody's string.
                _phase = phase;
                _strings.Forget();
                _meetsUntil = -1;
            }
            if (phase > 0) return;
            if (_f.IsAttacking && _f.move != null)
            {
                if (_f.move.id == ShizuneAbilities.Noted && _f.moveFrame >= Knock) _strings.Note();
                else if (_f.move.id == ShizuneAbilities.Correction && _meetsUntil >= 0) { _strings.Met(); _meetsUntil = -1; }
            }
            var reader = AIInputSource.Of(_f)?.Reader;
            if (reader == null || reader.AttacksSeen == _attacks) return;
            _attacks = reader.AttacksSeen;
            if (reader.LastAttack is not { } blow) return;
            float chance = _strings.Watch(blow.id, Now);
            if (chance > 0f && _f.ctx.Random.Stream("shizune/correction/" + _f.FighterId).Value() < chance) _meetsUntil = Now + InTime;
        }

        /// <summary>Each move of hers that lands, by the height of the blow, once.</summary>
        void CountHits()
        {
            if (!_f.IsAttacking || _f.move == null || !_f.moveHit) { _counted = null; return; }
            if (_counted == _f.move && _f.moveFrame >= _countedFrame) { _countedFrame = _f.moveFrame; return; }
            _counted = _f.move;
            _countedFrame = _f.moveFrame;
            HitWindow landed = null;
            foreach (var w in _f.move.hits) if (w.from <= _f.moveFrame) landed = w;
            int kind = landed?.level switch { HitLevel.High => 0, HitLevel.Low => 1, HitLevel.Overhead => 2, _ => -1 };
            if (kind >= 0) _struck[kind]++;
        }
    }
}
