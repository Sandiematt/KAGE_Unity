using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai, the split heaven (docs/weapon-vfx/tenkai.md): the black sword leaves a cut of ink with a hot gold edge, the white one a cut of light with a dark rim, each along its own drawn edge. Where the
    /// breach and the Special land, and where a horizon held back has gone, the air itself stays torn: the rifts, two of them at once. While it stands the cracks of the black sword glow and a light runs up
    /// the white one: an answer is ready.
    /// </summary>
    public sealed partial class TenkaiFx : LegendaryWeaponFx
    {
        public override string WeaponId => "tenkai";

        // the two answers and the retreat have no window of their own, but their cuts are drawn here as well
        public override bool OwnStroke(MoveDef move) => base.OwnStroke(move) || move != null && (move == TenkaiMoves.Close || move.id == "tenkai.retreat");

        // The rift, as the fighter has it (Fighter.RiftSeen). It has a picture of its own: it goes on through his moves, his falls and the drawings that show no sword.
        readonly Vfx.RiftFx[] _rifts = new Vfx.RiftFx[Fighter.RiftsSeen];
        readonly (int id, Vector2 at, float left)[] _seen = new (int, Vector2, float)[Fighter.RiftsSeen];
        int _answered;              // the rift an answer is on its way to, so that the right one closes
        /// <summary>How much of the sign is on the swords, 0 to 1, and how much of the rift's time is left.</summary>
        float _sign, _time;

        public override void Tick(float dt, float real)
        {
            int open = 0;
            for (int i = 0; i < _seen.Length; i++)
            {
                _seen[i] = Kage.RiftSeen(i, out int id, out var at, out float left) ? (id, at, left) : default;
                if (_seen[i].id == 0) continue;
                _time = open == 0 ? left : Mathf.Max(_time, left);
                open++;
                if (Kage.move == TenkaiMoves.Close || Kage.move == TenkaiMoves.Step) _answered = id;
            }
            _sign = Mathf.MoveTowards(_sign, open == 0 ? 0f : open == 1 ? .8f : 1f, real / .08f);
            base.Tick(dt, real);
            // each drawing stays with the rift it began with; a new one takes a free drawing
            for (int i = 0; i < _rifts.Length; i++) _rifts[i] ??= new Vfx.RiftFx();
            foreach (var rift in _rifts)
            {
                int mine = 0;
                while (mine < _seen.Length && (rift.Id == 0 || _seen[mine].id != rift.Id)) mine++;
                if (mine < _seen.Length) { rift.Tick(Kage, _seen[mine].id, _seen[mine].at, _seen[mine].left, clock, real); _seen[mine].id = 0; }
                else if (rift.Busy) rift.Tick(Kage, 0, default, 0f, clock, real);
            }
            foreach (var (id, at, left) in _seen)
                if (id != 0)
                    foreach (var rift in _rifts)
                        if (!rift.Busy) { rift.Tick(Kage, id, at, left, clock, real); break; }
        }

        public override void Unequip()
        {
            foreach (var rift in _rifts) rift?.Drop();
            _sign = 0f;
            base.Unequip();
        }

        /// <summary>How a blow is drawn: how deep its cut is at its widest and how long a way of it is seen, metres. A thrust has no way: it is drawn along the sword.</summary>
        static (float depth, float longest, bool thrust) Breadth(string id) => id switch
        {
            TenkaiMoves.BreachId => (.36f, 2.7f, false),
            TenkaiMoves.SkyId => (.42f, 3f, false),
            TenkaiMoves.RiseId => (.3f, 2.4f, false),
            "tenkai.cleave" => (.32f, 2.4f, false),
            "tenkai.split" => (.27f, 2.2f, false),
            "tenkai.night" => (.34f, 2.6f, false),
            TenkaiMoves.HorizonId => (.34f, 2.8f, false),
            "tenkai.white" => (.24f, 2.6f, false),
            "tenkai.pearl" or "tenkai.fade" => (.2f, 2.2f, false),
            "tenkai.reach" => (.12f, 1.9f, true),
            TenkaiMoves.SeverId => (.44f, 3f, false),
            "tenkai.close" or TenkaiMoves.CrossId => (.36f, 2.5f, false),
            "tenkai.retreat" => (.16f, 1.5f, false),
            TenkaiMoves.LungeId => (.13f, 1.7f, true),
            "tenkai.step" => (.17f, 2.6f, true),
            "tachi.groundStab" => (.1f, 1.1f, true),
            _ => (.24f, 2f, false),
        };

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (_sign > 0f) Ready(r, _sign);
            if (Kage.HoldsBack || move != null && move.id == TenkaiMoves.SeverId && frame < TenkaiMoves.SeverCuts) Gathered(r, move.id == TenkaiMoves.SeverId ? frame / (float)TenkaiMoves.SeverCuts : Kage.HoldPower);
            if (move == null)
            {
                if (Kage.InGuardStance) Braced(r);
                return;
            }
            var (depth, longest, thrust) = Breadth(move.id);
            if (move == TenkaiMoves.Close) { Cuts(r, true, true, TenkaiMoves.CloseCuts - 3, TenkaiMoves.CloseCuts, TenkaiMoves.CloseCuts + 7, depth, longest); return; }
            if (move.id == "tenkai.retreat")
            {
                Cuts(r, true, true, 3, 5, 11, depth, longest);
                if (frame < TenkaiMoves.LeftCuts) Left(r, frame / (float)TenkaiMoves.LeftCuts);
                return;
            }
            if (move.hits.Count == 0 || !move.hits[0].sword) return;
            // The cut begins as the arm comes through, is widest on contact and gone six frames after the blow
            var w = move.hits[0];
            bool black = false, white = false;
            foreach (var p in w.points) { black |= p == HitPoint.Blade; white |= p == HitPoint.BladeN; }
            if (!black && !white) return;           // the guards: Swing has them
            int from = Mathf.Max(1, w.from - 2), to = move.airborne ? Kage.Grounded ? 0 : w.to + 3 : w.to + 6;
            if (thrust) Thrusts(r, black, white, from, to, depth, longest);
            else Cuts(r, black, white, from, w.from, to, depth, longest);
        }

        /// <summary>A blow of the hilts or the boots: the guards are half gold, half iron.</summary>
        static bool Edge(HitWindow w)
        {
            foreach (var p in w.points) if (p is HitPoint.Blade or HitPoint.BladeN) return true;
            return false;
        }

        public override void Swing(in SwingFx s)
        {
            if (s.window != null && !Edge(s.window)) Blunt(s.tip, s.dir, .55f, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Met(true);
            if (!Edge(info.w)) { Blunt(at, dir, strong ? 1.05f : .85f, 7); return true; }
            Prism(info, at, strong);
            if (info.moveId == TenkaiMoves.SkyId) return true;          // the sky that tears is its mark (Torn)
            bool both = info.w.points.Length > 1;
            float size = info.moveId is TenkaiMoves.BreachId or TenkaiMoves.SeverId or TenkaiMoves.CrossId or "tenkai.step" ? 1.5f : strong ? 1.25f : 1f;
            if (both) Parted(at, dir, size, true);
            else Bitten(at, dir, size, info.w.points[0] == HitPoint.BladeN);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Met(false);
            Turned(at, dir, info.w.heavy ? 1.15f : .92f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Shut(at + Axis(new Vector2(toward.x, 0f)) * .26f, toward, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "place": return true;                          // it opens by itself, where the fighter has it (RiftFx)
                case "placeCut":
                    if (Kage.move == TenkaiMoves.Close)
                    {
                        foreach (var rift in _rifts) if (rift != null && rift.Id == _answered) rift.Cut();
                        Closed(at, dir, amount);
                    }
                    else Hung(at, dir, amount);
                    return true;
                case "sever": foreach (var rift in _rifts) rift?.Cut(); Closed(at, dir, amount * 1.25f); Torn(at); return true;
                case "horizon": Horizon(at, dir); return true;
                case "hold": case "held": return true;                 // it is on the swords (Gathered)
                case "quake": if (Kage.move?.id == TenkaiMoves.SkyId) Torn(at); else Sundered(at); return true;
                default: return false;
            }
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 6) Skim(Kage.Pos + new Vector2(-dir * .12f, grounded ? .05f : .55f), -dir, frame == 0 ? 1f : .7f);
            return true;
        }
    }
}
