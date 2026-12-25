using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What each cue of the Hollow Ward's draws (<see cref="HollowWardCues"/>, docs/act2-sprite-moves/hollow_ward.md), and what its guard, its parry and its two
    /// stances draw when a blow is stopped by them. Those have no cue: they are read from the fight's own events.
    /// </summary>
    internal static class HollowWardFx
    {
        static readonly WardBlow[] Blows =
        {
            new() { name = "Knock", art = WardArt.Thrust, size = 0.75f, rings = 1 },
            new() { name = "Bolt", art = WardArt.Thrust, rings = 2 },
            new() { name = "Reach", art = WardArt.Thrust, size = 1.25f, rings = 2, line = 1.9f },
            new() { name = "Sill", art = WardArt.Swing, level = true, paling = 5, line = 1.5f },
            new() { name = "HingeOpen", art = WardArt.Swing, push = WardPush.Down, size = 0.85f, rings = 1 },
            new() { name = "HingeShut", art = WardArt.Swing, level = true, paling = 4, line = 1.5f },
            new() { name = "LatchLift", art = WardArt.Lift, push = WardPush.Ahead, size = 0.7f, rings = 1 },
            new() { name = "LatchDrop", art = WardArt.Swing, push = WardPush.Down, rings = 1 },
            new() { name = "Crossbar", art = WardArt.Shove, push = WardPush.Ahead, size = 1.1f, rings = 2 },
            new() { name = "Lintel", art = WardArt.Swing, push = WardPush.Up, size = 1.15f, rings = 2 },
            new() { name = "Refuse", art = WardArt.Swing, level = true, push = WardPush.Ahead, size = 1.2f, rings = 2 },
            new() { name = "Gate", art = WardArt.Swing, size = 1.4f, paling = 6, back = 4, line = 1f, deck = true },
            new() { name = "WheelSwing", art = WardArt.Swing, level = true, push = WardPush.Ahead, rings = 1 },
            new() { name = "WheelBolt", art = WardArt.Thrust, size = 1.35f, rings = 3 },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            foreach (var blow in Blows)
            {
                var b = blow;
                EffectCues.Register(HollowWardCues.Tell(b.name), (Vector2 pos, in CueArgs a) => Vfx.I?.WardTell(a.owner, b));
                EffectCues.Register(HollowWardCues.Release(b.name), (Vector2 pos, in CueArgs a) => Vfx.I?.WardRelease(a.owner, b));
                EffectCues.Register(HollowWardCues.Contact(b.name), (Vector2 pos, in CueArgs a) => Vfx.I?.WardContact(a.owner, b));
                if (b.deck) EffectCues.Register(HollowWardCues.GateDeck, (Vector2 pos, in CueArgs a) => Vfx.I?.WardDeck(a.owner, b));
            }
            EffectCues.Register(HollowWardCues.ShutTell, (Vector2 pos, in CueArgs a) => Vfx.I?.WardSet(a.owner, HollowWardCues.ShutTell, HollowWardCues.ShutUp, false));
            EffectCues.Register(HollowWardCues.ShutUp, (Vector2 pos, in CueArgs a) => Vfx.I?.WardDoor(a.owner));
            EffectCues.Register(HollowWardCues.ShutDown, (Vector2 pos, in CueArgs a) => Vfx.I?.WardOpen(a.owner));
            EffectCues.Register(HollowWardCues.WheelTell, (Vector2 pos, in CueArgs a) => Vfx.I?.WardSet(a.owner, HollowWardCues.WheelTell, HollowWardCues.WheelUp, true));
            EffectCues.Register(HollowWardCues.WheelUp, (Vector2 pos, in CueArgs a) => Vfx.I?.WardWheel(a.owner));
            EffectCues.Register(HollowWardCues.WheelDown, (Vector2 pos, in CueArgs a) => Vfx.I?.WardOpen(a.owner));

            EffectCues.Played -= Watch;
            EffectCues.Played += Watch;
        }

        // ------------------------------------------------------------------------------------------- what it stops

        static FightContext _fight;

        // A Ward may guard before it has played a cue of its own, but Kage has always played one of his by then: his stroke. The first cue of a fight says which fight is on.
        static void Watch(string id, Vector2 pos, in CueArgs a)
        {
            var fight = a.owner != null ? a.owner.ctx : null;
            if (fight == null || fight == _fight || Vfx.I == null || !a.owner.PresentsCombat) return;
            if (_fight != null) _fight.Events.Published -= OnEvent;
            _fight = fight;
            fight.Events.Published += OnEvent;
        }

        static void OnEvent(CombatEvent e)
        {
            int grade = e.Type switch { CombatEventType.Blocked => 0, CombatEventType.Parried => 1, CombatEventType.Countered => 2, _ => -1 };
            var ward = e.Target;
            if (grade < 0 || ward == null || ward.CharacterId != HollowWard.Id || Vfx.I == null || !ward.PresentsCombat) return;
            float face = e.Source != null && Mathf.Abs(e.Source.Pos.x - ward.Pos.x) > 0.01f ? Mathf.Sign(e.Source.Pos.x - ward.Pos.x) : ward.facing;
            Vfx.I.WardStop(ward, e.Contact, face, grade);
        }
    }

    /// <summary>
    /// The Hollow Ward's combat look: its landed and its guarded blows in the shapes of its own effects (<see cref="Vfx.WardStamp"/>, <see cref="Vfx.WardTick"/>). It has no trail, because the
    /// release cue of each blow draws the staff's way itself, and no glint, because its two stances have a tell of their own.
    /// It counts once <see cref="CombatLook"/> names it for <see cref="HollowWard.Id"/>.
    /// </summary>
    public sealed class HollowWardLook : CombatLook
    {
        sealed class NoTrail : WeaponTrail
        {
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) { }
            public override void Dispose() { }
        }

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => new NoTrail();

        public override bool Glint(Fighter f) => true;

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            if (Vfx.I == null) return false;
            p = Vfx.WardLands(a, w, p, 0.1f, ref dir);
            Vfx.I.WardStamp(a, p, dir, w.heavy || w.launch || w.knockdown || crit);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            if (Vfx.I == null) return false;
            p = Vfx.WardLands(a, w, p, 0.3f, ref dir);
            Vfx.I.WardTick(a, p, dir);
            return true;
        }
    }
}
