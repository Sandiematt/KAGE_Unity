using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>One blow of a move as it is swung: which of its hit windows, and where the drawing has the weapon.</summary>
    public readonly struct SwingFx
    {
        public readonly MoveDef move;
        public readonly HitWindow window;
        /// <summary>The window's place in the move's hits, and whether it is the last one.</summary>
        public readonly int index;
        public readonly bool last;
        /// <summary>
        /// The drawn grip and point of the weapon that strikes: the chain sickle's hand and weight, the left blade when that one cuts. Of a blow of the
        /// body, the fist, knee or boot that lands and the joint above it.
        /// </summary>
        public readonly Vector2 grip, tip;
        /// <summary>
        /// The way the blow goes, a unit vector in the world: the way that point came into the drawing. A blade's turns with its arc while the window is
        /// live; a thrust's and a limb's stays as it was, though the arm settles back.
        /// </summary>
        public readonly Vector2 dir;
        /// <summary>1 facing right, -1 left.</summary>
        public readonly float facing;
        /// <summary>A heavy, launching or felling blow.</summary>
        public readonly bool heavy;
        /// <summary>A fist, a knee, a boot or a pommel lands, not the blade.</summary>
        public bool Body => window != null && !window.sword;

        public SwingFx(MoveDef move, HitWindow window, int index, Vector2 grip, Vector2 tip, Vector2 dir, float facing)
        {
            this.move = move;
            this.window = window;
            this.index = index;
            this.grip = grip;
            this.tip = tip;
            this.dir = dir;
            this.facing = facing;
            last = move != null && index == move.hits.Count - 1;
            heavy = window != null && (window.heavy || window.launch || window.knockdown);
        }
    }

    /// <summary>
    /// What one of Kage's weapons looks like in a fight (docs/weapon-styles.md): its swings, contacts, parry, footwork and finisher. One subclass in
    /// a file of its own for each weapon, found by <see cref="WeaponId"/> (<see cref="For"/>). It only draws. A hook that is not overridden, or that
    /// returns false, leaves the game's shared effect in place; true leaves it out. Sounds, hit-stop, shake and numbers are the fight's either way.
    /// <para>Every hook runs only while a fight is presented and <see cref="Vfx.I"/> is there. One that throws is logged once and counts as false.
    /// The order in one move: <see cref="MoveStart"/>, then for each hit window <see cref="Swing"/>, <see cref="SwingFrame"/> on every live frame (the
    /// first too), <see cref="Hit"/> or <see cref="Guarded"/> after the frame that met somebody, <see cref="SwingEnd"/>, and <see cref="MoveEnd"/>.
    /// A move without hit windows (a roll, a throw, a finisher) has no swings.</para>
    /// <para>What <see cref="Vfx"/>.Dyn, Star, Ghost and BasaltFracture make inside the hooks of a move is let go of by itself when the move is broken
    /// off: it runs out within 8 frames. Anything else in the air is the weapon's own to end in <see cref="MoveEnd"/>.</para>
    /// </summary>
    public abstract class WeaponFx
    {
        /// <summary>The weapon it belongs to: "mumei", "tsubame"; "fists" for empty hands and a broken weapon.</summary>
        public abstract string WeaponId { get; }

        /// <summary>Kage, while he holds this weapon.</summary>
        protected Fighter Kage { get; private set; }
        protected static Vfx V => Vfx.I;
        protected WeaponLook Look => WeaponLook.For(WeaponId);
        protected float Facing => Kage.facing;

        /// <summary>A place on the drawn weapon, 0 at the grip to 1 at the point.</summary>
        protected Vector2 Weapon(float along) => Kage.SeenWeapon(along);

        /// <summary>The same on the weapon in his left hand. False when the drawing on show has none there.</summary>
        protected bool OffWeapon(float along, out Vector2 at)
        {
            at = default;
            return Kage.Sprites != null && Kage.Sprites.OffWeapon(along, out at);
        }

        /// <summary>A place on his drawing, or the fallback where the picture does not say.</summary>
        protected Vector2 At(Kage.CombatLab.SpritePoint point, Vector2 otherwise) =>
            Kage.Sprites != null && Kage.Sprites.Point(point, out var at, out _) ? at : otherwise;

        /// <summary>
        /// True keeps the shared stroke of ink (<see cref="KageInk"/>) and the Legendary weapons' shared swing off this move: the weapon draws a body of
        /// its own. Asked once a move, maybe before <see cref="MoveStart"/>. Not asked for a finisher, which has no swings
        /// (<see cref="OwnFinisherStroke"/>).
        /// </summary>
        public virtual bool OwnStroke(MoveDef move) => false;

        /// <summary>He takes the weapon up (again in each round), and puts it away or loses it: let go of whatever stays in the air.</summary>
        public virtual void Equip() { }
        public virtual void Unequip() { }

        /// <summary>The first frame of a move: a small sign on the weapon, never a set piece.</summary>
        public virtual void MoveStart(MoveDef move) { }
        /// <summary>
        /// The move is over or broken off. <paramref name="cut"/>: he was struck or turned aside out of it, or left it with blows still to come, so what
        /// it has in the air goes within 8 frames. Going on to the next blow of a string, or away in a dash, after this one's last is no cut.
        /// </summary>
        public virtual void MoveEnd(MoveDef move, bool cut) { }

        /// <summary>
        /// The first frame of a hit window, each frame while it is live, and the frame after it with whether it met anybody (a guard and a parry too).
        /// The last gets the swing as it was on its last live frame.
        /// </summary>
        public virtual void Swing(in SwingFx s) { }
        public virtual void SwingFrame(in SwingFx s) { }
        public virtual void SwingEnd(in SwingFx s, bool landed) { }

        /// <summary>
        /// One of his blows landed at <paramref name="at"/>, with the weapon or with his body (info.w.sword). True replaces the shared burst and the ink's.
        /// Not a kunai, a wave or a throw. <paramref name="strong"/>: heavy, launching, critical or a counter hit.
        /// </summary>
        public virtual bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong) => false;
        /// <summary>One of his blows met a guard. <paramref name="dir"/> is the way it went. True replaces the shared burst.</summary>
        public virtual bool Guarded(in HitInfo info, Vector2 at, Vector2 dir) => false;
        /// <summary>He parried a blow. <paramref name="toward"/> points at the attacker. True replaces the shared clash.</summary>
        public virtual bool Parry(Vector2 at, Vector2 toward, bool perfect) => false;
        /// <summary>
        /// The weapon's trait fired. True replaces the shared effect. <paramref name="amount"/> by trait:
        /// <list type="bullet">
        /// <item>"tip" (the spear's sweet spot), "reap" (the hook's mark spent; dir is the way the foe is dragged), "hook" (the mark takes hold),
        /// "crush" (through a guard), "riposte" (the answer starts): 1.</item>
        /// <item>"ready": the riposte is open, every 6 frames; how much of its time is left, 1 to 0.</item>
        /// <item>"tempo": a landed blow or a parry built momentum; how much there is, 0 to 1. It drains by itself (Kage.Momentum).</item>
        /// <item>"sheathe": the blade clicks home and a silent cut is set on the foe at the place given; "echo": it opens. Its size, .8 or 1.3.</item>
        /// <item>"quake": the weapon or a fist meets the deck, at the drawn blow; the radius in metres. Once for a landing, however many shared effects it has.</item>
        /// <item>The second phase (docs/weapon-styles.md): "opening" (a last-moment block opened its cancel), "brace" (a rush met the braced weapon), "spend" (a charge goes
        /// into the blow), "place" (a blow leaves its place), "catch" (a falling foe is caught), "pull" (the hook draws; dir is the way): 1. "charge": how full it is, up to 1.
        /// "chargeLost": 0. "placeCut": the cut opens at the place; its radius.</item>
        /// </list>
        /// </summary>
        public virtual bool Trait(string trait, Vector2 at, Vector2 dir, float amount) => false;

        /// <summary>
        /// A small effect written on a frame of the move (MoveDef.fx): Dust, AfterImage, Glint, ChargeDark, SlashLine. True leaves the shared one out.
        /// A Shockwave is the "quake" of <see cref="Trait"/>; the trails are never shown on his drawings.
        /// </summary>
        public virtual bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at) => false;

        /// <summary>
        /// One of the weapon's named effects (<see cref="WeaponCues"/>: Onikiri's dragged sparks, the hammer's landing, the fissure and its hit). True
        /// leaves the shared one out. The fissure rides <see cref="CueArgs.follow"/>.
        /// </summary>
        public virtual bool Cue(string id, Vector2 at, in CueArgs args) => false;

        /// <summary>
        /// Each frame of a dash, counted from 0 (the frame he starts on, still in the drawing before it), with its direction in the world. True replaces that
        /// frame's shared trail: the dust and after-image of the start, the after-image of every third frame and the trail of the weapon's element.
        /// </summary>
        public virtual bool Dash(int frame, float dir, bool grounded) => false;
        /// <summary>
        /// A foot comes down in a run (<paramref name="weight"/> under .5), or he lands (.5 to 1). The shared dust comes too, unless <see cref="OwnSteps"/>.
        /// </summary>
        public virtual void Step(Vector2 at, float weight) { }
        /// <summary>True keeps the shared dust of footfalls and landings away: <see cref="Step"/> draws them.</summary>
        public virtual bool OwnSteps => false;

        /// <summary>
        /// A blow of his knockout finisher lands, and the last one. True replaces the shared burst and what the blow's cues draw. A knock-out that comes
        /// after a pause (the blade cut's) has the number of the blow before it once more, with <paramref name="last"/>. Struck short, the last one comes
        /// without the ones before it.
        /// </summary>
        public virtual bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir) => false;
        /// <summary>A beat of the finisher that is no blow: a leap, a landing, a flourish. True leaves out what its cues draw.</summary>
        public virtual bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at) => false;
        /// <summary>
        /// True: a blow of a chained execution is swung with <see cref="Swing"/>, as any blow of his. For a weapon whose strokes begin there; one that reads
        /// them off the strikes of the drawing has them already. Its contacts are <see cref="Hit"/>'s in every weapon, not <see cref="Finisher"/>'s.
        /// </summary>
        public virtual bool SwingsExecutions => false;
        /// <summary>True keeps the shared strokes of ink off his finisher.</summary>
        public virtual bool OwnFinisherStroke(string finisherId) => false;

        /// <summary>
        /// Every rendered frame, in the fighter's own time and in real time. Count these: the picture tool has no other clock (Time.time stands still in it).
        /// </summary>
        public virtual void Tick(float dt, float real) { }

        // =====================================================================================
        //  CALLED BY THE FIGHT (Fighter.Weapon.cs)
        // =====================================================================================
        /// <summary>Seconds what a broken-off move has in the air may still take.</summary>
        const float LetGo = 8f / 60f;

        static readonly HashSet<(Type, string)> Failed = new();

        bool Fail(string hook, Exception e)
        {
            Vfx.I.Making(null);
            if (Failed.Add((GetType(), hook)))
                Debug.LogException(new InvalidOperationException($"{GetType().Name}.{hook} failed, and the fight goes on without it. Said once.", e), Kage);
            return false;
        }

        internal void TryEquip() { try { Equip(); } catch (Exception e) { Fail(nameof(Equip), e); } }
        internal void TryUnequip()
        {
            try { Unequip(); } catch (Exception e) { Fail(nameof(Unequip), e); }
            Vfx.I.LetGo(this, LetGo);
        }

        internal void TryMoveStart(MoveDef move)
        {
            Vfx.I.Making(this);
            try { MoveStart(move); } catch (Exception e) { Fail(nameof(MoveStart), e); }
            Vfx.I.Making(null);
        }

        internal void TryMoveEnd(MoveDef move, bool cut)
        {
            Vfx.I.Making(this);
            try { MoveEnd(move, cut); } catch (Exception e) { Fail(nameof(MoveEnd), e); }
            Vfx.I.Making(null);
            if (cut) Vfx.I.LetGo(this, LetGo);
        }

        internal void TrySwing(in SwingFx s)
        {
            Vfx.I.Making(this);
            try { Swing(s); } catch (Exception e) { Fail(nameof(Swing), e); }
            Vfx.I.Making(null);
        }

        internal void TrySwingFrame(in SwingFx s)
        {
            Vfx.I.Making(this);
            try { SwingFrame(s); } catch (Exception e) { Fail(nameof(SwingFrame), e); }
            Vfx.I.Making(null);
        }

        internal void TrySwingEnd(in SwingFx s, bool landed)
        {
            Vfx.I.Making(this);
            try { SwingEnd(s, landed); } catch (Exception e) { Fail(nameof(SwingEnd), e); }
            Vfx.I.Making(null);
        }

        internal bool TrySwingsExecutions()
        {
            try { return SwingsExecutions; } catch (Exception e) { return Fail(nameof(SwingsExecutions), e); }
        }

        internal bool TryMoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            Vfx.I.Making(this);
            bool own;
            try { own = MoveFx(kind, move, frame, at); } catch (Exception e) { own = Fail(nameof(MoveFx), e); }
            Vfx.I.Making(null);
            return own;
        }

        internal void TryTick(float dt, float real, bool moving)
        {
            Vfx.I.Making(moving ? this : null);         // a charge drawn frame by frame belongs to its move; what he wears all the time does not
            try { Tick(dt, real); } catch (Exception e) { Fail(nameof(Tick), e); }
            Vfx.I.Making(null);
        }

        internal bool TryOwnStroke(MoveDef move)
        {
            try { return Finishers.IsFinisher(move.id) ? OwnFinisherStroke(move.id) : OwnStroke(move); }
            catch (Exception e) { return Fail(nameof(OwnStroke), e); }
        }

        internal bool TryHit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            try { return Hit(info, at, dir, strong); } catch (Exception e) { return Fail(nameof(Hit), e); }
        }

        internal bool TryGuarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            try { return Guarded(info, at, dir); } catch (Exception e) { return Fail(nameof(Guarded), e); }
        }

        internal bool TryParry(Vector2 at, Vector2 toward, bool perfect)
        {
            try { return Parry(at, toward, perfect); } catch (Exception e) { return Fail(nameof(Parry), e); }
        }

        internal bool TryTrait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            try { return Trait(trait, at, dir, amount); } catch (Exception e) { return Fail(nameof(Trait), e); }
        }

        internal bool TryCue(string id, Vector2 at, in CueArgs args)
        {
            try { return Cue(id, at, args); } catch (Exception e) { return Fail(nameof(Cue), e); }
        }

        internal bool TryDash(int frame, float dir, bool grounded)
        {
            try { return Dash(frame, dir, grounded); } catch (Exception e) { return Fail(nameof(Dash), e); }
        }

        internal void TryStep(Vector2 at, float weight)
        {
            try { Step(at, weight); } catch (Exception e) { Fail(nameof(Step), e); }
        }

        internal bool TryOwnSteps()
        {
            try { return OwnSteps; } catch (Exception e) { return Fail(nameof(OwnSteps), e); }
        }

        internal bool TryFinisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            try { return Finisher(finisherId, blow, last, at, dir); } catch (Exception e) { return Fail(nameof(Finisher), e); }
        }

        internal bool TryFinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            try { return FinisherBeat(finisherId, beat, cues, at); } catch (Exception e) { return Fail(nameof(FinisherBeat), e); }
        }

        // =====================================================================================
        //  THE BANK
        // =====================================================================================
        static Dictionary<string, Type> _types;

        static void Find()
        {
            _types = new Dictionary<string, Type>();
            foreach (var type in typeof(WeaponFx).Assembly.GetTypes())
            {
                if (!type.IsSubclassOf(typeof(WeaponFx)) || type.IsAbstract) continue;
                // one weapon that can't be made leaves the others their effects
                try { _types[((WeaponFx)Activator.CreateInstance(type)).WeaponId] = type; }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>The effects of a weapon for this fighter, or null when it has none of its own.</summary>
        public static WeaponFx For(Fighter kage, string weaponId)
        {
            if (_types == null) Find();
            if (weaponId == null || !_types.TryGetValue(weaponId, out var type)) return null;
            var fx = (WeaponFx)Activator.CreateInstance(type);
            fx.Kage = kage;
            return fx;
        }
    }
}
