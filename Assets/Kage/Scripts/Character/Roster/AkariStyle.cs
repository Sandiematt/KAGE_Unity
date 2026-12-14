using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's fight (ADR-0012 foe style; spec §4 strings, §7 rhythm and reads): only her fans, her petals and her ninjutsu. Every move she plays is one
    /// of her abilities pressed by a rule here (the shared AI never picks one: their <c>when</c> is false); the shared AI keeps her guard and parry.
    /// <list type="bullet">
    /// <item><b>Press and rest</b> (by phase): she presses for 3.0–4.2 s (signatures and strings), then rests .6–1.5 s, opening the gap to 280 px and
    /// trying a ranged ability on a .9 roll. Two hits on her within 1.2 s while pressing cut the press short (.8–1.3 s rest).</item>
    /// <item><b>Reads</b> (every frame): a guard held .5 s within 560 px → .7 roll: Lotus Prison (phase II on, past 90 px), Ashibari, Utsusemi; Kage in
    /// the air within 460 px → Rising Bloom close, Sky Petals further (.7); the same blow of his three times → Kawarimi (.85); after her evade, the
    /// Utsusemi cross behind him on the phase's roll.</item>
    /// <item><b>Evade</b> (<see cref="ReadBlow"/>): a blow of his within 230 px → the back step on the phase's evade roll and cooldown; else a .18 parry.</item>
    /// <item><b>Strings</b> (§4's table, weighted, by phase): a gem tell, two to four fan cuts with their authored waits, then a back dash.</item>
    /// <item><b>Signatures</b>: tried first on most decisions (.8 rising to .95 by phase). A signature not yet shown this phase weighs ten times
    /// a shown one, and when one is ready but out of its band she walks into the band, so every phase plays every signature it enables (her
    /// effects carry the fight; 2026-12-06, owner: her designed effects were rarely seen). Mirror of Petals weighs extra in the Requiem. Range and
    /// cooldown still apply.</item>
    /// <item>A catch-all spacing rule keeps her at about 200 px, so a decision always ends in a rule of hers.</item>
    /// </list>
    /// </summary>
    public sealed class AkariStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        static float M(double px) => AkariFight.M(px);
        static int F(double s) => AkariFight.F(s);

        // ---- the phase table (spec §7, retuned 2026-12-06 so her kit carries the fight and she outclasses Raikon): press, rest, string roll,
        // signature roll, evade roll and cooldown, the cross after an evade
        static readonly float[] PressMin = { 3.0f, 3.2f, 3.4f }, PressMax = { 3.8f, 4.0f, 4.2f };
        static readonly float[] RestMin = { 1.0f, 0.8f, 0.6f }, RestMax = { 1.5f, 1.2f, 0.9f };
        static readonly float[] StringRoll = { 0.5f, 0.55f, 0.6f };
        static readonly float[] SignatureRoll = { 0.8f, 0.85f, 0.9f, 0.95f };
        static readonly float[] EvadeRoll = { 0.5f, 0.58f, 0.66f }, EvadeCd = { 1.4f, 1.15f, 0.95f }, CrossAfterEvade = { 0.6f, 0.7f, 0.8f };
        /// <summary>A signature not yet shown this phase weighs this many times a shown one, and she walks into its band to play it.</summary>
        const float UnshownWeight = 10f;
        /// <summary>The rest's one ranged try from distance.</summary>
        const float RestRangedChance = 0.9f;

        public const string BoundRule = "Kage bound in her lotus: she waits for it to close";
        public const string GuardLotusRule = "a held guard: Lotus Prison";
        public const string GuardSweepRule = "a held guard: Ashibari under it";
        public const string GuardCrossRule = "a held guard: Utsusemi behind it";
        public const string KawarimiRule = "the same blow again: Kawarimi";
        public const string RiseRule = "Kage in the air, close: Rising Bloom";
        public const string SkyRule = "Kage in the air: Sky Petals";
        public const string CrossAfterEvadeRule = "after her evade: the Utsusemi cross";
        public const string RestOpenRule = "rest: opens the gap";
        public const string RestRangedRule = "rest: a ranged ability from distance";
        public const string RestHoldRule = "rest: holds, fans spread";
        public const string PunishRule = "his blow spent: fan3 into fan4";
        public const string WaltzRule = "fan range: the Petal Waltz";
        public const string ApproachRule = "press: closes to fan range";
        public const string SpacingRule = "spacing: about 200 px";
        public const string UnshownInRule = "press: closes into an unshown signature's band";
        public const string UnshownOutRule = "press: opens out to an unshown signature's band";

        /// <summary>
        /// The moves she may play: every move of her fight (normals, signatures, style moves, shifts, the Requiem and their parts) and the shared
        /// footwork and reactions every fighter has (the back step her evade and string endings use, the slide, the get-ups). No family button:
        /// the shared punish is off for her (<see cref="SharedPunish"/>) and her strings are abilities.
        /// </summary>
        public static string[] Moves
        {
            get
            {
                AkariFight.Register();
                var all = new List<string>(AkariFight.AllMoveIds);
                foreach (var id in Shared) if (!all.Contains(id)) all.Add(id);
                return all.ToArray();
            }
        }

        /// <summary>The shared footwork and reactions (KatanaMoves' ids, every family's): the back step, the slide and the two get-ups.</summary>
        static readonly string[] Shared = { "backflip", "roll", "getUp", "getUpFront" };

        // ---- the strings (spec §4): steps, band (JS px), weight, the first phase that has it
        sealed class Str
        {
            public string name; public StyleResponse response; public float near, far, weight; public int from;
        }

        static readonly Str[] Strings = BuildStrings();

        static Str[] BuildStrings()
        {
            StyleStep A(string id) => StyleStep.Ability(id);
            StyleStep W(double s) => StyleStep.Wait(F(s));
            var back = StyleStep.Dash(-1);
            return new[]
            {
                new Str { name = "Probe and withdraw", near = 0, far = 175, weight = 2f, from = 0,
                    response = StyleResponse.String(A(AkariFight.TellId), A(AkariFight.Fan1Id), A(AkariFight.Fan2Id), back) },
                new Str { name = "Rise, hesitate, descend", near = 0, far = 175, weight = 1.6f, from = 0,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan3Id), W(0.3), A(AkariFight.Fan2DiagDownId), back) },
                new Str { name = "Advancing crosscut", near = 150, far = 300, weight = 1.4f, from = 0,
                    response = StyleResponse.String(A(AkariFight.TellId), StyleStep.Walk(1, 8), A(AkariFight.Fan1FwdId), A(AkariFight.Fan2Id), back) },
                new Str { name = "Utsusemi", near = 110, far = 360, weight = 1.2f, from = 0,
                    response = StyleResponse.Ability(AkariFight.UtsusemiId) },
                new Str { name = "Low cut into rising diagonal", near = 0, far = 175, weight = 2.2f, from = 1,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan1Id), A(AkariFight.Fan2DiagDownId), W(0.24), A(AkariFight.Fan4DiagUpId), back) },
                new Str { name = "High feint and falling cut", near = 0, far = 175, weight = 1.4f, from = 1,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan4Id), W(0.28), A(AkariFight.Fan1Id), A(AkariFight.Fan2DiagDownId), back) },
                new Str { name = "Sweep, reverse, rise and evade", near = 0, far = 175, weight = 2.4f, from = 2,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.AshibariId), A(AkariFight.Fan2Id), W(0.22),
                        A(AkariFight.Fan3UpId), A(AkariFight.UtsusemiId)) },
            };
        }

        /// <summary>Her signatures in pick order (phase I, II, III); the ranged ones are what a rest may try from distance.</summary>
        static readonly string[] Signatures = Concat(AkariFight.PhaseISignatures, AkariFight.PhaseIISignatures, AkariFight.PhaseIIISignatures);
        static readonly HashSet<string> Ranged = new()
        {
            AkariFight.PoisonKunaiId, AkariFight.ReturningBloomId, AkariFight.KunaiFanId, AkariFight.PetalStormId, AkariFight.PoisonTrapId,
            AkariFight.PetalTornadoId, AkariFight.LotusBindId,
        };

        static string[] Concat(params string[][] parts)
        {
            var l = new List<string>();
            foreach (var p in parts) l.AddRange(p);
            return l.ToArray();
        }

        // ---- per fighter state (a style is made once per fighter)
        bool _pressing = true;
        int _switchAt = -1;
        int _evadeReadyAt, _evadedAt = -9999;
        int _guardSince = -1, _guardReadAt = -9999;
        bool _guardRead;
        float _lastHealth = -1f;
        int _lastHitAt = -9999;
        bool _rangedTried;
        int _frame = -1;
        string _sigPick, _restPick;
        int _strPick = -1, _unshown = 2;

        public AkariStyle()
        {
            // ---- every frame: the bind, the guard read, Kawarimi, anti-air, the cross after an evade
            Rule(BoundRule, StyleResponse.String(StyleStep.Wait(10)))
                .When(v => Update(v) && v.Kage.IsBound && v.Kage.BoundBy == v.Self).EveryFrame();

            Rule(GuardLotusRule, StyleResponse.Ability(AkariFight.LotusBindId))
                .When(v => GuardRead(v) && v.Phase >= 1 && v.Distance > M(90) && v.Distance <= M(880)).EveryFrame();
            Rule(GuardSweepRule, StyleResponse.Ability(AkariFight.AshibariId))
                .When(v => GuardRead(v) && v.Distance <= M(190)).EveryFrame();
            Rule(GuardCrossRule, StyleResponse.Ability(AkariFight.UtsusemiId))
                .When(v => GuardRead(v) && v.Distance <= M(360)).EveryFrame();

            Rule(KawarimiRule, StyleResponse.Ability(AkariFight.KawarimiId))
                .When(v => Update(v) && v.Kage.IsAttacking && v.Kage.move != null && v.Kage.moveFrame <= 3 && v.Distance <= M(400)
                           && v.Reader.Repeats(v.Kage.move.id, 3) >= 2)
                .Chance(0.85f).EveryFrame();

            Rule(RiseRule, StyleResponse.Ability(AkariFight.RisingBloomId))
                .KageAirborne().Within(0f, M(215)).When(v => Update(v) && !Juggled(v.Kage)).EveryFrame();
            Rule(SkyRule, StyleResponse.Ability(AkariFight.SkyPetalsId))
                .KageAirborne().Within(M(140), M(460)).When(v => Update(v) && !Juggled(v.Kage)).Chance(0.7f).Cooldown(30).EveryFrame();

            Rule(CrossAfterEvadeRule, StyleResponse.Ability(AkariFight.UtsusemiEvadeId))
                .Within(0f, M(230)).When(v => Update(v) && Now(v) - _evadedAt < 30 && v.Chance(CrossAfterEvade[Tier(v)])).EveryFrame();
            Rule(CrossAfterEvadeRule + " (from further)", StyleResponse.Ability(AkariFight.UtsusemiId))
                .Within(M(230), M(380)).When(v => Update(v) && Now(v) - _evadedAt < 30 && v.Chance(CrossAfterEvade[Tier(v)])).EveryFrame();

            // ---- rest: open the gap, maybe a ranged try, else hold
            Rule(RestOpenRule, StyleResponse.DashOut())
                .Within(0f, M(200)).When(v => Update(v) && !_pressing).Cooldown(20);
            Rule(RestOpenRule + " (walk)", StyleResponse.StepOut(14))
                .Within(0f, M(280)).When(v => Update(v) && !_pressing);
            foreach (var id in Signatures)
            {
                if (!Ranged.Contains(id)) continue;
                string sid = id;
                Rule(RestRangedRule + ": " + sid, StyleResponse.Ability(sid))
                    .When(v => Update(v) && !_pressing && RestRanged(v) == sid);
            }
            Rule(RestHoldRule, StyleResponse.String(StyleStep.Wait(14)))
                .When(v => Update(v) && !_pressing);

            // ---- press: punish a spent blow, the signatures, the strings, the waltz
            Rule(PunishRule, StyleResponse.String(StyleStep.Ability(AkariFight.Fan3Id), StyleStep.Ability(AkariFight.Fan4Id), StyleStep.Dash(-1)))
                .Within(0f, M(175)).When(v => Update(v) && Spent(v.Kage)).Chance(0.6f).Cooldown(90);

            foreach (var id in Signatures)
            {
                string sid = id;
                Rule("press: " + sid, StyleResponse.Ability(sid)).When(v => Update(v) && _pressing && SigPick(v) == sid);
            }
            // a signature not shown this phase is ready but out of its band: she walks into the band to play it
            Rule(UnshownInRule, StyleResponse.StepIn(14)).When(v => Update(v) && _pressing && Unshown(v) > 0).Chance(0.75f);
            // a Kage who chases her down never lets a walk open the gap for her long throws: she dashes out
            Rule(UnshownOutRule, StyleResponse.DashOut()).When(v => Update(v) && _pressing && Unshown(v) < 0).Chance(0.75f).Cooldown(30);
            Rule(UnshownOutRule + " (walk)", StyleResponse.StepOut(14)).When(v => Update(v) && _pressing && Unshown(v) < 0).Chance(0.75f);
            for (int i = 0; i < Strings.Length; i++)
            {
                int si = i;
                Rule("press: " + Strings[si].name, Strings[si].response).When(v => Update(v) && _pressing && StrPick(v) == si);
            }
            Rule(WaltzRule, StyleResponse.Ability(AkariFight.Fan5Id))
                .Within(M(40), M(170)).When(v => Update(v) && _pressing).Chance(0.25f).Cooldown(300);
            Rule(ApproachRule, StyleResponse.StepIn(12))
                .Within(M(175), 99f).When(v => Update(v) && _pressing);

            // ---- the catch-all: about 200 px
            Rule(SpacingRule, StyleResponse.StepOut(8)).Within(0f, M(120));
            Rule(SpacingRule + " (in)", StyleResponse.StepIn(8)).Within(M(240), 99f);
            Rule(SpacingRule + " (hold)", StyleResponse.String(StyleStep.Wait(8)));
        }

        // ---------------------------------------------------------------------------------------------- the defensive read
        /// <summary>A blow of his within 230 px: the back step on the phase's evade roll (its cooldown), else a .12 parry, else the shared guard.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            Update(v);
            int now = Now(v), t = Tier(v);
            if (v.Distance <= M(230) && now >= _evadeReadyAt && v.Chance(EvadeRoll[t]))
            {
                _evadeReadyAt = now + F(EvadeCd[t]);
                _evadedAt = now;
                return BlowRead.Dodge;
            }
            return v.Chance(0.18f) ? BlowRead.Parry : BlowRead.Pass;
        }

        /// <summary>A parried blow is answered at once: the counter cut.</summary>
        public override StyleResponse AfterParry(StyleView v) => StyleResponse.Ability(AkariFight.FanCounterId);

        /// <summary>Her strings are exactly the presses above: no shared jump-follow or chain link.</summary>
        public override bool SharedFollowUps => false;
        public override bool SharedPunish => false;      // her punish is her own rule: fan3 into fan4, never the family's jab

        /// <summary>The bind, the guard read and the anti-air may cut into a standalone walk or wait.</summary>
        public override bool ReactDuringFootwork => true;

        // ---------------------------------------------------------------------------------------------- bookkeeping (once a frame)
        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;
        static int Tier(StyleView v) => Mathf.Clamp(v.Phase, 0, 2);
        static bool Juggled(Fighter k) => k.state is FState.Hitstun or FState.Launched or FState.Down;
        /// <summary>His attack is past its last active frame (in recovery): the punish window.</summary>
        static bool Spent(Fighter k)
        {
            if (!k.IsAttacking || k.move == null || k.move.hits.Count == 0) return false;
            int last = 0;
            foreach (var w in k.move.hits) last = Mathf.Max(last, w.to);
            return k.moveFrame > last + 2;
        }

        /// <summary>Advances press/rest, the hit count and the guard timer; always true (so it can lead a rule's test).</summary>
        bool Update(StyleView v)
        {
            int now = Now(v);
            if (now == _frame) return true;
            _frame = now;
            _sigPick = null;
            _restPick = null;
            _strPick = -1;
            _unshown = 2;
            _guardRead = false;
            var self = v.Self;
            int t = Tier(v);

            // two hits within 1.2 s while pressing: a short rest
            if (_lastHealth >= 0f && self.health < _lastHealth - 0.01f)
            {
                if (_pressing && now - _lastHitAt <= F(1.2)) StartRest(v, Range(v, 0.8f, 1.3f));
                _lastHitAt = now;
            }
            _lastHealth = self.health;

            // press ↔ rest
            if (_switchAt < 0) _switchAt = now + F(Range(v, PressMin[t], PressMax[t]));
            if (now >= _switchAt)
            {
                if (_pressing) StartRest(v, Range(v, RestMin[t], RestMax[t]));
                else { _pressing = true; _switchAt = now + F(Range(v, PressMin[t], PressMax[t])); }
            }

            // a held guard
            if (v.KageGuarding) { if (_guardSince < 0) _guardSince = now; }
            else _guardSince = -1;
            return true;
        }

        void StartRest(StyleView v, float seconds)
        {
            _pressing = false;
            _rangedTried = false;
            _switchAt = Now(v) + F(seconds);
        }

        /// <summary>A float in [a, b] from the style's rolls (a few halvings of <see cref="StyleView.Chance"/>).</summary>
        static float Range(StyleView v, float a, float b)
        {
            float u = 0f, step = 0.5f;
            for (int i = 0; i < 6; i++, step *= 0.5f) if (v.Chance(0.5f)) u += step;
            return Mathf.Lerp(a, b, u);
        }

        /// <summary>The guard read fires this frame: his guard held .5 s within 560 px, one .7 roll per .75 s of guarding.</summary>
        bool GuardRead(StyleView v)
        {
            Update(v);
            int now = Now(v);
            if (_guardSince < 0 || now - _guardSince < F(0.5) || v.Distance > M(560)) return false;
            if (now - _guardReadAt >= F(0.75))
            {
                _guardReadAt = now;
                _guardRead = v.Chance(0.7f);
            }
            return _guardRead && now == _guardReadAt;
        }

        // ---------------------------------------------------------------------------------------------- the picks
        bool Ready(StyleView v, string id, out AbilityDef def)
        {
            def = AkariFight.Ability(id);
            if (def == null) return false;
            int slot = AIInputSource.SlotOf(v.Self, id);
            if (slot <= 0 || !v.Self.AbilityReady(slot)) return false;
            return v.Distance >= def.range.x && v.Distance <= def.range.y;
        }

        /// <summary>A signature's weight in a pick: its roll, ten times over while it is unshown this phase, and the phase's favourites.</summary>
        static float SignatureWeight(StyleView v, string id, AbilityDef def)
        {
            int phase = v.Phase;
            float weight = Mathf.Max(0.05f, def.chance) * (v.Self.AbilitySeen(id) ? 1f : UnshownWeight);
            if (phase == 1 && id is AkariFight.PetalTornadoId or AkariFight.PetalBurstId or AkariFight.PetalStormId)
                return weight * 4f;
            if (phase >= 2 && id == AkariFight.PetalStormId) return weight * (phase == 3 ? 9f : 3f);
            if (phase == 3 && id == AkariFight.MirrorClonesId) return weight * 3f;
            return weight;
        }

        /// <summary>A signature of the phase's pool (Lotus Prison too, from phase II).</summary>
        static bool InPool(StyleView v, string id) => v.Self.AbilityEnabled(id) && (id != AkariFight.LotusBindId || v.Phase >= 1);

        /// <summary>The phase's signature roll, then a weighted pick among the ready moves in range.</summary>
        string SigPick(StyleView v)
        {
            if (_sigPick != null) return _sigPick.Length == 0 ? null : _sigPick;
            _sigPick = "";
            if (!v.Chance(SignatureRoll[Mathf.Clamp(v.Phase, 0, 3)])) return null;
            var ids = new List<string>();
            var weights = new List<float>();
            foreach (var id in Signatures)
            {
                if (!InPool(v, id) || !Ready(v, id, out var def)) continue;
                ids.Add(id);
                weights.Add(SignatureWeight(v, id, def));
            }
            int k = Weighted(v, weights);
            if (k >= 0) _sigPick = ids[k];
            return _sigPick.Length == 0 ? null : _sigPick;
        }

        /// <summary>The string of this decision (or -1): the phase's string roll, then a weighted pick among the strings in band.</summary>
        int StrPick(StyleView v)
        {
            if (_strPick != -1) return _strPick;
            _strPick = -2;
            if (!v.Chance(StringRoll[Tier(v)])) return _strPick;
            var idx = new List<int>();
            var weights = new List<float>();
            for (int i = 0; i < Strings.Length; i++)
            {
                var s = Strings[i];
                if (v.Phase < s.from || v.Distance < M(s.near) || v.Distance > M(s.far)) continue;
                if (!s.response.CanStart(v.Self, v.Kage)) continue;
                idx.Add(i);
                weights.Add(s.weight);
            }
            int k = Weighted(v, weights);
            if (k >= 0) _strPick = idx[k];
            return _strPick;
        }

        /// <summary>A rest's one ranged try (.5) once she stands 280 px off.</summary>
        string RestRanged(StyleView v)
        {
            if (_restPick != null) return _restPick.Length == 0 ? null : _restPick;
            _restPick = "";
            if (_rangedTried || v.Distance < M(280)) return null;
            _rangedTried = true;
            if (!v.Chance(RestRangedChance)) return null;
            var ids = new List<string>();
            var weights = new List<float>();
            foreach (var id in Signatures)
            {
                if (!Ranged.Contains(id) || !InPool(v, id)) continue;
                if (!Ready(v, id, out var def)) continue;
                ids.Add(id);
                weights.Add(SignatureWeight(v, id, def));
            }
            int k = Weighted(v, weights);
            if (k >= 0) _restPick = ids[k];
            return k >= 0 ? ids[k] : null;
        }

        /// <summary>
        /// A signature of the phase's pool not yet shown this phase is off cooldown but out of its band: +1 when she must close in, -1 when she
        /// must open out, 0 when there is none (or one is already in its band: the signature pick plays it).
        /// </summary>
        int Unshown(StyleView v)
        {
            if (_unshown != 2) return _unshown;
            _unshown = 0;
            float best = float.MaxValue;
            foreach (var id in Signatures)
            {
                if (!InPool(v, id) || v.Self.AbilitySeen(id)) continue;
                var def = AkariFight.Ability(id);
                int slot = AIInputSource.SlotOf(v.Self, id);
                if (def == null || slot <= 0 || !v.Self.AbilityReady(slot)) continue;
                if (v.Distance >= def.range.x && v.Distance <= def.range.y) { _unshown = 0; return 0; }
                float gap = v.Distance < def.range.x ? def.range.x - v.Distance : v.Distance - def.range.y;
                if (gap >= best) continue;
                best = gap;
                _unshown = v.Distance < def.range.x ? -1 : 1;
            }
            return _unshown;
        }

        /// <summary>A weighted pick by successive rolls (item i with w_i / the weight left): -1 when there is nothing to pick.</summary>
        static int Weighted(StyleView v, List<float> weights)
        {
            float left = 0f;
            foreach (var w in weights) left += w;
            for (int i = 0; i < weights.Count; i++)
            {
                if (left <= 0f) break;
                if (i == weights.Count - 1 || v.Chance(weights[i] / left)) return i;
                left -= weights[i];
            }
            return -1;
        }
    }
}
