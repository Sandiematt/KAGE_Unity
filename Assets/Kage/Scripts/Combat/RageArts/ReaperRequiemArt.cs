using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Reaper's Requiem</b> (闇鎌), Yamigama's rage art: 4.8 seconds, beat by beat in docs/weapon-styles.md. An Epic one since 2026-12-29: the arena
    /// goes dark round it (<see cref="RequiemTint"/>) and stays the arena.
    /// <list type="number">
    /// <item><b>The dark</b> opens at his feet and carries him to <see cref="Gap"/> metres from the foe, the chain drawn slowly round him.</item>
    /// <item><b>Three shadows</b> of his rise out of pools of ink round the foe, as his arms open.</item>
    /// <item><b>The binding</b>: his chain lands, and with it the dark opens round them; the shadows' chains follow, and all four are hauled taut.</item>
    /// <item><b>Three commands</b> of his hand, and on each a shadow goes through the foe, leaves its crescent standing in the air and falls to ash.</item>
    /// <item><b>The guillotine</b>: he leaps, two giant scythes stand open over the foe, and shut as he comes down. REQUIEM.</item>
    /// </list>
    /// The frames are constants, so the clip, the effects and the sheet keep to one set of numbers. The clip has 84 exposures of 24/7 frames each.
    /// </summary>
    public sealed class ReaperRequiemArt : RageArt
    {
        // ---- the beats ----
        public const int Dark = 3, CarryFrom = 10, CarryTo = 34, ArmsOpen = 34, CastBack = 62, Binding = 75, HaulTaut = 96,
            LetGo = 165, Gather = 168, Leap = 182, ScythesOpen = 192, Guillotine = 209, Deck = 213, WindIn = 254, Last = 288;
        /// <summary>The pools of the three shadows, their chains, and the blows of their passes: A from behind the foe, B from in front of it, C from above.</summary>
        public static readonly int[] Pools = { 31, 38, 45 }, Chains = { 81, 86, 91 }, Passes = { 110, 130, 151 };
        /// <summary>A shadow is this many frames in rising, sets off this long before its blow, and is ash this long after it.</summary>
        public const int Rise = 17, Lead = 5, Ash = 10;

        // ---- the places ----
        /// <summary>Metres from the foe's feet to his while he binds it, and where he comes down.</summary>
        public const float Gap = 2f, LandGap = 0.8f;
        /// <summary>The height of the leap where the clip that draws it is missing, metres.</summary>
        const float StandInLeap = 1.6f;
        /// <summary>Where the shadows stand, metres beyond the foe as Kage sees it.</summary>
        static readonly float[] Beyond = { 1.3f, -1f, 2.3f };

        // ---- the blows: 4 + 3 x 5 + 16, as the old art's ----
        public const int BindDamage = 4, PassDamage = 5, GuillotineDamage = 16;

        public override string WeaponId => "yamigama";
        public override string Name => "Reaper's Requiem";
        public override string Kanji => "闇鎌";
        public override string Word => "REQUIEM";
        public override int Total => Last;
        public override string Clip => "ReaperRequiem";
        /// <summary>The strip stays on its spot: only <see cref="RageArt.Move"/> carries him.</summary>
        protected override bool Strides => false;

        readonly Vfx.InkClone[] _shadows = new Vfx.InkClone[3];
        readonly Vfx.InkChain[] _chains = new Vfx.InkChain[4];
        readonly Vector2[] _places = new Vector2[3];
        readonly float[] _ways = new float[3];      // the way each shadow goes through the foe: 1 right, -1 left
        float _side = 1f;           // from Kage to the foe
        bool _cross;                // no room on his own side: the dark takes him to the foe's other side
        bool _drawn;                // the set has the clip, which holds the height of the leap

        protected override void Begin()
        {
            _side = Side;
            _drawn = Kage.Sprites is { } view && view.Set != null && view.Set.Clips.ContainsKey(Clip);
            float mine = Room(-_side), theirs = Room(_side);
            _cross = mine < 1.3f && theirs > mine;
            StandIns();
            Camera(1.75f, Kage.Pos.x + _side * .5f, pace: 1.4f);
            Sound("art_requiem_dark", SfxKind.Whoosh, .67f, 1.19f);
            V?.RequiemGather(() => At(SpritePoint.Chest, Kage.Pos + Vector2.up * 1.1f), 1.5f, 31f / 60f);
        }

        /// <summary>Metres of deck from the foe to the end of the stage, that way.</summary>
        float Room(float way) => way > 0f ? StageRight - FoeAt.x : FoeAt.x - StageLeft;

        protected override void Frame(int f)
        {
            if (f <= CarryTo) TheDark(f);
            if (f >= Pools[0] && f < Binding) TheShadows(f);
            if (f >= Binding && f < LetGo) TheBinding(f);
            for (int i = 0; i < 3; i++)
            {
                if (f == Passes[i] - Lead) SendThrough(i);
                if (f == Passes[i]) PassBlow(i);
                if (f == Passes[i] + Ash) _shadows[i]?.Ash();
                if (f == Passes[i] + Ash) Sound("art_requiem_ash", SfxKind.Whoosh, .6f, 1f + .06f * i);
            }
            if (f >= LetGo) TheGuillotine(f);
        }

        // =====================================================================================
        //  THE DARK
        // =====================================================================================
        void TheDark(int f)
        {
            if (f == Dark) V?.InkPool(Under, 1.15f, ((_cross ? CarryFrom + 10 : CarryTo + 20) - Dark) / 60f);      // it lies under him wherever it carries him
            if (_cross) Cross(f);
            else if (f == CarryFrom)
            {
                float to = FoeAt.x - _side * Mathf.Min(Gap, Room(-_side));
                if (Mathf.Abs(to - Kage.Pos.x) > .04f) Move(to, 0f, CarryTo - CarryFrom, ease: Ease.InOutQuad);
            }
        }

        /// <summary>With a wall behind him there is no room for the chain: he goes down into the dark and comes up on the other side of the foe.</summary>
        void Cross(int f)
        {
            if (f == CarryFrom + 4) Hide(true);
            if (f == CarryFrom + 6)
            {
                _side = -_side;
                Place(FoeAt.x - _side * Mathf.Min(Gap, Room(-_side)), 0f, _side);
                V?.InkPool(OnDeck(Kage.Pos.x), 1.15f, 40f / 60f);
            }
            if (f == CarryFrom + 12) Hide(false);
        }

        static Vector2 OnDeck(float x) => new(x, .02f);
        Vector2 Under() => OnDeck(Kage.Pos.x);

        // =====================================================================================
        //  THREE SHADOWS
        // =====================================================================================
        void TheShadows(int f)
        {
            if (f == Pools[0])
            {
                for (int i = 0; i < 3; i++) _places[i] = PlaceOf(i);
                Camera(2.35f, FoeAt.x + _side * .1f, pace: 1.6f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (f != Pools[i]) continue;
                float face = Mathf.Sign(FoeAt.x - _places[i].x);
                V?.InkPool(_places[i], .75f, (Passes[i] - Pools[i]) / 60f);
                _shadows[i] = V?.RequiemClone(Kage, _places[i], face, Rise / 60f);
                Sound("art_requiem_rise", SfxKind.Whoosh, .56f + .06f * i, 1.06f - i * .04f);
            }
            if (f == CastBack - 4 && Live && FoeAt.y > .05f) Bind();                 // a foe caught in the air is drawn down first
            if (f == CastBack || f == CastBack + 8) Repose();
            if (f == CastBack + 8) Camera(2.05f, Middle, pace: 2.6f);
        }

        /// <summary>
        /// Shadow <paramref name="i"/>'s place on the deck. One the wall leaves no room for behind the foe stands on Kage's side of it instead.
        /// </summary>
        Vector2 PlaceOf(int i)
        {
            const float Wall = .3f;
            float beyond = Beyond[i], room = Room(_side) - Wall;
            if (beyond > room) beyond = room > .8f && i == 0 ? room : -1.45f - i * .5f;
            return OnDeck(Mathf.Clamp(FoeAt.x + _side * beyond, StageLeft + Wall, StageRight - Wall));
        }

        void Repose() { foreach (var s in _shadows) s?.Repose(); }

        // =====================================================================================
        //  THE BINDING
        // =====================================================================================
        void TheBinding(int f)
        {
            if (f == Binding)
            {
                Repose();
                _chains[3] = V?.RequiemChain(() => At(SpritePoint.HandL, Kage.Pos + new Vector2(_side * .45f, 1.15f)), () => Chest, (LetGo - Binding) / 60f, drawn: true);
                Blow(BindDamage, hitstop: 5, shake: .22f);
                GameFeel.Kick(new Vector2(_side, .1f), .1f);
                Camera(2.3f, FoeAt.x - _side * .25f, pace: 3f);
                Sound("art_requiem_chains", SfxKind.Grab, .72f, 1.25f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (f != Chains[i] || _shadows[i] == null) continue;
                var shadow = _shadows[i];
                var onto = new Vector2(0f, new[] { .22f, -.18f, .02f }[i]);
                _chains[i] = V?.RequiemChain(() => shadow.Hand, () => Chest + onto, (Passes[i] - Lead - Chains[i]) / 60f);
                GameFeel.Shake(.1f);
                Sound("art_requiem_bind", SfxKind.Grab, .63f + .07f * i, 1.08f + i * .06f);
            }
            if (f == HaulTaut)
            {
                foreach (var c in _chains) c?.Haul();
                GameFeel.Shake(.2f);
                Sound("art_requiem_taut", SfxKind.Grab, .85f);
                Camera(2.1f, FoeAt.x - _side * .3f, pace: 2f);
            }
        }

        // =====================================================================================
        //  THREE COMMANDS
        // =====================================================================================
        void SendThrough(int i)
        {
            _chains[i]?.Release();
            _ways[i] = _places[i].x < FoeAt.x ? 1f : -1f;
            // it goes on past the foe: A and C toward Kage, B away from him
            _shadows[i]?.Pass(Chest, Mathf.Clamp(FoeAt.x + _ways[i] * .95f, StageLeft + .2f, StageRight - .2f), Lead * 2);
        }

        void PassBlow(int i)
        {
            float way = _ways[i];
            // level from behind, rising from in front, and down from above
            float degrees = i switch { 0 => 4f, 1 => 52f, _ => -64f };
            V?.RequiemCrescent(Chest + Vector2.up * (i == 1 ? .08f : i == 2 ? .16f : 0f), degrees * way, 1.05f + i * .12f, way);
            Blow(PassDamage, hitstop: 5 + i, shake: .2f + .05f * i);
            GameFeel.Kick(new Vector2(way, i == 1 ? .8f : i == 2 ? -.9f : 0f).normalized, .08f + .02f * i);
            Camera(2.1f - .07f * i, FoeAt.x - _side * .3f, pace: 2.4f);
            Sound("art_requiem_clone_cut", SfxKind.Slash, .71f + .07f * i, 1.12f + .06f * i);
        }

        // =====================================================================================
        //  THE GUILLOTINE
        // =====================================================================================
        void TheGuillotine(int f)
        {
            switch (f)
            {
                case LetGo:
                    _chains[3]?.Release();
                    Camera(1.95f, Middle, pace: 1.6f);
                    break;
                case Gather:
                    V?.RequiemGather(() => At(SpritePoint.Chest, Kage.Pos + Vector2.up * .8f), 1.9f, (Leap - Gather) / 60f);
                    Sound("art_requiem_gather", SfxKind.Whoosh, .6f);
                    break;
                case Leap:
                    Sound("art_requiem_leap", SfxKind.Whoosh, .72f);
                    V?.Dust(Kage.Pos, 1.1f, 0f);
                    Move(FoeAt.x - _side * Mathf.Min(LandGap, Room(-_side)), 0f, Guillotine - Leap, arch: _drawn ? 0f : StandInLeap, ease: Ease.InOutQuad);
                    Camera(2.65f, FoeAt.x - _side * .3f, pace: 2.6f);
                    break;
                case ScythesOpen:
                    Sound("art_requiem_scythes", SfxKind.SwordWhoosh, .78f);
                    V?.RequiemGuillotine(Chest, _side, (Guillotine - ScythesOpen) / 60f);
                    Camera(2.9f, FoeAt.x, pace: 2f);
                    break;
                case Guillotine:
                    TheBlow();
                    break;
                case Deck:
                    V?.Dust(Kage.Pos, 1.3f, 0f);
                    GameFeel.Shake(.2f);
                    break;
                case Deck + 28:
                    Camera(2.2f, Killed ? Middle : Kage.Pos.x + _side * .7f, pace: .8f);
                    break;
            }
        }

        void TheBlow()
        {
            Vector2 at = Chest;
            GameFeel.ImpactFrame(Look.deep.WithA(.76f), 2f / 60f);
            // no knock-out: the foe is thrown over the deck, away from him; a knock-out falls where it stands
            Finish(GuillotineDamage, new Vector2(3.6f, 3.2f), at, hitstop: 10, slow: .24f, slowSeconds: .42f, shake: .75f);
            V?.RequiemClose(at, _side);
            Camera(2.75f, FoeAt.x - _side * .2f, pace: 4f);
            Sound("art_requiem_finisher", SfxKind.Slash);
            Sound("art_requiem_eclipse", SfxKind.Whoosh, .53f);
        }

        protected override void End(bool cut)
        {
            foreach (var c in _chains) c?.Release();
            foreach (var s in _shadows) if (s is { Alive: true }) s.Ash();
            V?.RequiemEnd(cut);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The art in the clips he has: the whirl, the snare, the lash held taut, a cut for each command, the jump, and the hook into the deck.</summary>
        void StandIns()
        {
            StandIn(0, CarryTo, "chain.cyclone", 0f, 7f);
            StandIn(ArmsOpen, CastBack - ArmsOpen, "IronGuard", 0f, 4f);
            StandIn(CastBack, Binding - CastBack, "chain.lash", 0f, 4.99f);
            StandIn(Binding, 8, "chain.lash", 5f, 6.9f);
            StandIn(Binding + 8, 20, "chain.pull", 5f, 5.99f);
            string[] cuts = { "chain.reap", "chain.reapUp", "chain.crescentLift" };
            for (int i = 0; i < 3; i++)
            {
                StandIn(Passes[i] - 8, 8, cuts[i], 0f, 3.99f);
                StandIn(Passes[i], 12, cuts[i], 4f, 6.9f);
            }
            StandIn(LetGo, Leap - LetGo, "Crouch", 0f, 3f);
            StandIn(Leap, 20, "Jump", 1f, 4.5f);
            StandIn(Leap + 20, Guillotine - Leap - 20, "chain.groundHook", 1f, 3.99f);
            StandIn(Guillotine, 12, "chain.groundHook", 4f, 6.5f);
            StandIn(Guillotine + 12, WindIn - Guillotine - 12, "Crouch", 0f, 5.9f);
            StandIn(WindIn, Last - WindIn, "Idle", 0f, 3f);
        }
    }
}
