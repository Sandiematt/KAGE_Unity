using Kage.CombatLab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kage
{
    /// <summary>What Iwakudaki's own three moves (HammerMoves.Arts.cs) do on their frames, and the shaking deck and named effects its rage art shares.</summary>
    public partial class Fighter
    {
        /// <summary>The player keeps the Weapon button down. A foe only presses it, and so does a script that doesn't ask for more.</summary>
        bool HoldsWeapon => controlEnabled && (input is ScriptedInput script ? script.holdWeapon
            : input is PlayerInputSource && KeyBindings.Held(GameAction.Weapon, Keyboard.current, Gamepad.current));

        /// <summary>
        /// He can play this one of the hammer's three. They are Kage's alone: a foe with a hammer keeps the string it had, and so does a match against the
        /// legacy AI. A move his sheets have no drawing of stays out, and the press does what it always did.
        /// </summary>
        bool Knows(string move) => isPlayer && input is not AIInputSource && !OldRules && (Sprites == null || Sprites.Set.ForMove(move) != null);

        /// <summary>Forward + Weapon is the vault now: out of a run or a dash forward.</summary>
        internal bool RunsIntoVault => (state == FState.Run || IsForwardDash) && Knows(HammerMoves.MeteorVaultId);

        // =====================================================================================
        //  THE TREMOR DRAG
        // =====================================================================================
        /// <summary>The smash is hauled up and the button is still down: the hammer falls behind him instead, and he drags it.</summary>
        internal void DragInstead(MoveDef drag) { if (HoldsWeapon && Knows(drag.id)) StartMove(drag); }

        /// <summary>
        /// The end of a haul with the button up: straight to the coil, with the blow this many hauls have earned. The three share a timeline, so the cast
        /// goes on in place, and his drawing with it.
        /// </summary>
        internal void LetGoOfDrag(MoveDef swing)
        {
            if (HoldsWeapon) return;
            move = swing;
            _moveTime = moveFrame = HammerMoves.DragCoil;
        }

        internal void Furrow()
        {
            int hauls = 0;
            foreach (int step in HammerMoves.DragSteps) if (moveFrame >= step) hauls++;
            Vector2 at = HeadOnDeck;
            if (Passed(HammerMoves.DragBite)) GameFeel.Shake(0.14f);           // the head bites
            EarthCue(HammerMoves.FurrowCue, at, hauls);
        }

        /// <summary>A footfall of the drag: the deck shakes further out with each, and the last one takes the legs from under whoever stands near.</summary>
        internal void DragTremor(int step)
        {
            float radius = HammerMoves.DragTremors[step - 1];
            Vector2 at = OnDeck(LeadFoot);
            EarthCue(HammerMoves.TremorCue, at, radius);
            GameFeel.Shake(0.08f * step);
            if (PresentsCombat) CombatAudio?.Play("wpn_iwakudaki_ground_slam", SfxKind.Thud, 0.3f + 0.15f * step, 1.25f - 0.1f * step);
            if (step == 3) DeckStaggers(at.x, radius, HammerMoves.DragStagger);
        }

        internal void DragRips(int hauls)
        {
            Vector2 at = HeadOnDeck;
            EarthCue(HammerMoves.DragSwingCue, at, hauls);
        }

        // =====================================================================================
        //  THE METEOR VAULT
        // =====================================================================================
        Vector2 _tookOff;
        float _flies;

        internal void PlantHead()
        {
            Vector2 at = HeadOnDeck;
            EarthCue(HammerMoves.TremorCue, at, HammerMoves.VaultPlantRadius);
            GameFeel.Shake(0.16f);
            DeckStaggers(at.x, HammerMoves.VaultPlantRadius, 10);
        }

        /// <summary>
        /// His feet leave the deck. The vault is as long as the way to the foe, so that the head comes down on it and not behind it.
        /// </summary>
        internal void TakeOff()
        {
            _tookOff = Pos;
            _flies = HammerMoves.VaultMetres;
            float ahead = opponent != null && opponent.state != FState.KO ? (opponent.Pos.x - Pos.x) * facing : 0f;
            if (ahead > 0f) _flies = Mathf.Clamp(ahead - HammerMoves.VaultReach, 0.3f, HammerMoves.VaultMetres);
        }

        internal void VaultFlight()
        {
            Vector2 at = HammerMoves.VaultAt(_moveTime, _flies);
            FlyTo(new Vector2(Mathf.Clamp(_tookOff.x + facing * at.x, StandMin, StandMax), _tookOff.y + at.y));
        }

        /// <summary>The head is in the deck: he stops dead behind it, and whoever stands near staggers.</summary>
        internal void SlamHead(string cue, float radius)
        {
            rb.linearVelocity = Vector2.zero;
            Vector2 at = HeadOnDeck;
            EarthCue(cue, at, radius);
            GameFeel.Shake(0.42f);
            if (PresentsCombat) CombatAudio?.Play("wpn_iwakudaki_ground_slam", SfxKind.Thud);
            DeckStaggers(at.x, radius, HammerMoves.SlamStagger);
        }

        // =====================================================================================
        //  THE PILEDRIVER
        // =====================================================================================
        Fighter _piled;
        Vector2 _piledFrom;

        /// <summary>The second press after a Rising Anvil: only while the foe it struck is on its way up.</summary>
        internal void PiledriverLink(MoveDef pile)
        {
            if (_buffer != Btn.S || !Grounded || !Knows(pile.id) || Thrown() == null) return;
            ConsumeBuffer();
            StartMove(pile);
        }

        /// <summary>A foe this move has struck and thrown up, or null.</summary>
        Fighter Thrown()
        {
            if (!moveHit) return null;
            foreach (var (_, struck) in _hitLog)
                if (struck is Fighter f && f.state == FState.Launched && f.health > 0f) return f;
            return null;
        }

        internal void PileRises()
        {
            Vector2 at = OnDeck(opponent != null && Mathf.Abs(opponent.Pos.x - Pos.x) < 1.6f ? opponent.Pos.x : HeadOnDeck.x);
            EarthCue(HammerMoves.ColumnCue, at, HammerMoves.PileHeight);
        }

        /// <summary>What the uppercut threw hangs on the head from here on.</summary>
        internal void PileCatches()
        {
            _piled = Thrown();
            if (_piled != null) _piledFrom = _piled.Pos;
        }

        /// <summary>
        /// It rides up to him and down under the hammer. Its body lies at the height of its hips, which sink towards the deck as it falls
        /// (<see cref="DriveFall"/>), so its feet are lower than the head by that much.
        /// </summary>
        internal void PileCarries()
        {
            if (_piled == null || _piled.state != FState.Launched || _piled.Pinned) { _piled = null; return; }
            const float under = 0.25f, upright = 0.95f, lying = 0.2f, sinks = 0.7f;
            float hips = HammerMoves.PileUp(_moveTime) - under;
            float feet = hips > upright + sinks ? hips - upright : (hips - lying) / (1f + (upright - lying) / sinks);
            var want = new Vector2(Pos.x + facing * HammerMoves.PileReach, Floor + Mathf.Max(0.08f, feet));
            float u = Mathf.InverseLerp(HammerMoves.PileCatch, HammerMoves.PileTop - 4, _moveTime);
            var at = Vector2.Lerp(_piledFrom, want, KMath.Smooth01(u));
            at.y += 0.5f * 4f * u * (1f - u);
            if (ctx?.Floors != null) _piled.CarriedOver(Floor);
            _piled.FlyTo(new Vector2(Mathf.Clamp(at.x, StandMin, StandMax), at.y));
        }

        internal void PileFlight()
        {
            float u = KMath.Smooth01(Mathf.InverseLerp(HammerMoves.PileOff, HammerMoves.PileTop, _moveTime));
            FlyTo(new Vector2(Mathf.Clamp(_tookOff.x + facing * 0.25f * u, StandMin, StandMax), _tookOff.y + HammerMoves.PileUp(_moveTime)));
        }

        // =====================================================================================
        //  THE DECK
        // =====================================================================================
        Vector2 OnDeck(float x) => new(x, Floor);

        /// <summary>The deck under the hammer's head in the drawing of the frame the move has reached (<see cref="AheadOf"/>).</summary>
        Vector2 HeadOnDeck => OnDeck(Pos.x + facing * AheadOf(move, 1f));

        /// <summary>World x of the foot he leads with.</summary>
        float LeadFoot
        {
            get
            {
                float ahead = 0.4f;
                if (Sprites != null && Sprites.Point(SpritePoint.FootR, out var r, out _) && Sprites.Point(SpritePoint.FootL, out var l, out _))
                    ahead = Mathf.Max((r.x - Pos.x) * facing, (l.x - Pos.x) * facing);
                return Pos.x + facing * ahead;
            }
        }

        /// <summary>
        /// The deck shakes: every foe standing within <paramref name="radius"/> metres of <paramref name="x"/> staggers, guarding or not. The same rule as the
        /// Rock Smash's (<see cref="QuakeStep"/>): a jump clears it, and so do a dodge's own frames.
        /// </summary>
        void DeckStaggers(float x, float radius, int stun)
        {
            if (ctx == null) return;
            var all = ctx.Fighters;
            for (int i = 0; i < all.Count; i++)
            {
                var f = all[i];
                if (f == null || f == this || f.team == team || !f.isActiveAndEnabled || f.health <= 0f || !f.Grounded || f.Pinned) continue;
                if (f.state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Ultimate || Mathf.Abs(f.Pos.x - x) > radius || !SameFloor(f)) continue;
                if (f.state == FState.Attack && f.move != null && f.MoveInvulnerable()) continue;
                f.Stagger(f.ScaleStun(stun, HardStunResist));
                f.rig?.Flash(new Color(1f, 0.85f, 0.4f), 0.4f, 12f);
                if (stun > 12) KageGame.I?.Hud?.Float(f.Pos + Vector2.up * 2.1f, "QUAKE", new Color(1f, 0.78f, 0.3f), 0.8f);
            }
        }

        /// <summary>One of the hammer's named effects at <paramref name="at"/> (docs/legendary-arts.md, "Cues for the effects").</summary>
        internal void EarthCue(string cue, Vector2 at, float scale, float seconds = 0f) =>
            EffectCues.Play(cue, at, new CueArgs { owner = this, dir = new Vector2(facing, 0f), scale = scale, seconds = seconds });
    }
}
