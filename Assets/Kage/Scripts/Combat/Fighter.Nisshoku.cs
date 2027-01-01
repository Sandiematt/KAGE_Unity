using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Total Eclipse (Nisshoku, docs/weapon-moves/nisshoku.md): a blow of both crescents (<see cref="NisshokuMoves.Together"/>) with two charges in hand uses both up, and a wave goes out from
    /// where the two met, a moment after them. On the ground it goes whether the blow meets anybody or not; the dive lets it go where it lands on somebody.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Frames from the blow to the wave: the blow is one hit, and the wave the answer to it.</summary>
        const int WaveAfter = 5;

        static readonly HitWindow EclipseWave = new()
        {
            dmg = 14, level = HitLevel.Mid, kb = new Vector2(2.2f, 5.8f), stun = 30, launch = true, bounce = true, heavy = true, sword = true, hitstop = 10, shake = 0.34f, radius = 1.9f, postureMul = 1.8f,
        };

        int _waveIn;
        Vector2 _waveAt;

        /// <summary>The blow he is in is a Total Eclipse, and its wave is still to come.</summary>
        public bool EclipseIsTotal => _waveIn > 0;

        /// <summary>All the charges at once, for a check or a picture.</summary>
        public void FillCharge() => _charge = Style?.chargeMax ?? 0;

        /// <summary>He strikes with both crescents. True when there were two charges and the wave is on its way.</summary>
        internal bool TotalEclipse()
        {
            if (Style == null || Style.chargeMax < 2 || _charge < Style.chargeMax || _waveIn > 0) return false;
            _charge = 0;
            _waveIn = WaveAfter;
            _waveAt = Pos + new Vector2(facing * 0.75f, 0.95f);
            OwnsTrait("total", _waveAt, new Vector2(facing, 0f), 1f);
            return true;
        }

        /// <summary>The dive has struck or been guarded: the wave goes out from there.</summary>
        void DiveMeets(in HitInfo info)
        {
            if (info.moveId == NisshokuMoves.DiveId && moves is NisshokuMoves && TotalEclipse()) _waveAt = info.contact;
        }

        /// <summary>One frame of the wait. Struck out of the blow, he loses it.</summary>
        void EclipseTick()
        {
            if (_waveIn <= 0) return;
            if (state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) { _waveIn = 0; return; }
            if (--_waveIn == 0) CutPlace(_waveAt, EclipseWave, "nisshoku.total");
        }
    }
}
