using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Earthsplitter</b> (岩砕), Iwakudaki's rage art (docs/legendary-arts.md): the hammer is lifted, slowly, with everything he has, and slabs of basalt
    /// come up off the deck with it and hang. He leaps. The first slam cracks the ground in a gold web, flings the slabs away and cracks the screen, a warning;
    /// two waves run out along the deck and strike everybody who stands on it. He wrenches the hammer free, whirls it over his head, and brings the second slam
    /// down with everything. If that kills, the whole screen shatters.
    /// <para>One exposure of the clip is four frames of the art from the first to the last, so the beats below are the drawing's own.</para>
    /// </summary>
    public sealed class EarthsplitterArt : RageArt
    {
        public const int Thud = 8, LiftFrom = 16, Held = 88, Crouch = 100, Leap = 108, Top = 134, Plunge = 142, Down = 156, Slam = 159, Wrench = 188, Whirl = 216,
            Raised = 252, Second = 271, Rise = 304, Whole = 360;
        /// <summary>The slabs come up on these frames, and the waves run out on these.</summary>
        public static readonly int[] Slabs = { 28, 44, 60, 76 }, Waves = { 172, 188 };
        /// <summary>How far each wave runs, metres, and how far in a frame.</summary>
        public static readonly float[] WaveReach = { 4.6f, 6.6f };
        public const float WavePace = 0.34f;
        /// <summary>The leap's height, and how far ahead of his feet the head lands.</summary>
        public const float LeapHeight = 2.7f, HeadReach = 1.25f;
        const float SlamRadius = 2.2f, WholeStage = 99f;

        public const string WakeCue = "VFX_Earthsplitter_Wake", SlabCue = "VFX_Earthsplitter_Slab", LeapCue = "VFX_Earthsplitter_Leap",
            SlamCue = "VFX_Earthsplitter_Slam", WaveCue = "VFX_Earthsplitter_Wave", FinalCue = "VFX_Earthsplitter_Final", ClearCue = "VFX_Earthsplitter_Clear";

        public override string WeaponId => "iwakudaki";
        public override string Name => "Earthsplitter";
        public override string Kanji => "岩砕";
        public override string Word => "EARTHSPLITTER";
        public override string Clip => "Earthsplitter";
        public override int Total => Whole;

        // Where the slabs lift: metres from where he stands, and their width. They come up nearest first, clear of his feet and of each other.
        static readonly (float x, float width)[][] Lifted =
        {
            new[] { (1.35f, 0.7f), (-1.2f, 0.6f) },
            new[] { (2.5f, 0.95f), (-2.15f, 0.8f), (0.65f, 0.4f) },
            new[] { (3.6f, 0.75f), (-3.2f, 1.05f), (-0.6f, 0.45f) },
            new[] { (4.7f, 1.1f), (1.9f, 0.5f), (-4.3f, 0.85f) },
        };

        Vector2 _slam;
        float _lands, _way;
        // a wave on its way: its front and, on either side, how far it has struck
        readonly List<(int from, float reach)> _running = new();

        protected override void Begin()
        {
            // Until his clip is there: the smash, Meteor Sunder and the haymaker's turn, cut to the same beats.
            const string smash = HammerMoves.SmashId, sunder = HammerMoves.MeteorSunderId, spin = HammerMoves.HaymakerId;
            StandIn(0, LiftFrom, smash, 9f, 10.9f);
            StandIn(LiftFrom, 40, smash, 10.9f, 11.5f);
            StandIn(LiftFrom + 40, Crouch - LiftFrom - 40, smash, 6.1f, 6.6f);
            StandIn(Crouch, Leap - Crouch, sunder, 0.5f, 1.9f);
            StandIn(Leap, Plunge - Leap, sunder, 2f, 5.9f);
            StandIn(Plunge, Down - Plunge, sunder, 6f, 6.9f);
            StandIn(Down, Wrench - Down, sunder, 7f, 10.9f);
            StandIn(Wrench, Whirl - Wrench, smash, 10f, 11.9f);
            StandIn(Whirl, Raised - Whirl, spin, 1f, 6.9f);
            StandIn(Raised, Second - Raised, smash, 4f, 6.9f);
            StandIn(Second, Rise - Second, smash, 7f, 10.9f);
            StandIn(Rise, Total - Rise, smash, 11f, 12.9f);
        }

        protected override void Frame(int f)
        {
            // what the cues make is the art's own, so that a cut takes all of it along
            V?.Making(this);
            try { Beat(f); }
            finally { V?.Making(null); }
        }

        void Beat(int f)
        {
            if (f < Leap) Lift(f);
            else if (f < Slam) Fly(f);
            else if (f < Second) Between(f);
            if (f == Second) SecondSlam();
            if (f == Second + 14) Camera(2.7f, _slam.x, pace: 1.2f);
            if (f == Rise) Camera(2.15f, Kage.Pos.x + Facing * 0.3f, pace: 1f);
        }

        // ---- the slow lift: the trembling grows with it, and stops dead at the top ----
        void Lift(int f)
        {
            if (f == Thud)
            {
                Vector2 head = OnDeck(Kage.Pos.x + Facing * HeadReach);
                Kage.EarthCue(WakeCue, head, 1f);
                GameFeel.Shake(0.2f);
                Sound("art_earth_thud", SfxKind.Thud, .78f);
            }
            if (f == LiftFrom) Sound("art_earth_rise", SfxKind.Thud, .64f);
            if (f == LiftFrom) Sound("art_earth_strain", SfxKind.Whoosh, .68f);
            if (f == LiftFrom) Camera(1.6f, Kage.Pos.x + Facing * 0.3f, 1.25f, 0.6f);
            if (f > LiftFrom && f < Held && f % 6 == 0) GameFeel.Shake(Mathf.Lerp(0.03f, 0.12f, Mathf.InverseLerp(LiftFrom, Held, f)));
            for (int i = 0; i < Slabs.Length; i++)
            {
                if (f != Slabs[i]) continue;
                foreach (var (x, width) in Lifted[i])
                {
                    float at = Kage.Pos.x + Facing * x;
                    if (at < StageLeft || at > StageRight) continue;
                    Vector2 deck = OnDeck(at);
                    Kage.EarthCue(SlabCue, deck, width, (Slam - f) / 60f);
                }
                Sound("art_earth_slab", SfxKind.Thud, .45f + .1f * i, 1.18f - .08f * i);
            }
            if (f == Crouch) Camera(2.9f, Middle, 1.9f, 1.6f);
        }

        // ---- the leap: up in one push, a breath at the top, and down with all of the hammer ----
        void Fly(int f)
        {
            if (f == Leap)
            {
                _way = Side;
                Face(_way);
                float room = FoeAt.x - _way * HeadReach;
                // no room on this side of a foe at the wall: over it, and down facing back
                if (room < StageLeft || room > StageRight) { _way = -_way; room = FoeAt.x - _way * HeadReach; }
                _lands = Mathf.Clamp(room, StageLeft, StageRight);
                _slam = OnDeck(_lands + _way * HeadReach);
                Vector2 feet = OnDeck(Kage.Pos.x);
                Move(Mathf.Lerp(Kage.Pos.x, _lands, 0.7f), LeapHeight, Top - Leap, ease: Ease.OutQuad);
                Kage.EarthCue(LeapCue, feet, 1f);
                Sound("art_earth_leap", SfxKind.Thud, .78f);
                GameFeel.Shake(0.14f);
            }
            if (f == Top) Bind();                                     // a foe caught in the air is on its feet by now
            if (f == Plunge)
            {
                Sound("art_earth_plunge", SfxKind.Whoosh, .75f);
                Face(_way);
                Move(_lands, 0f, Down - Plunge, ease: Ease.InQuad);
                Camera(2.45f, _slam.x, pace: 3f);
            }
        }

        // ---- from the first slam to the second ----
        void Between(int f)
        {
            if (f == Slam) FirstSlam();
            for (int i = 0; i < Waves.Length; i++) if (f == Waves[i]) SendWave(f, WaveReach[i], i);
            for (int i = _running.Count - 1; i >= 0; i--) RunWave(f, i);
            if (f == Waves[0]) Camera(2.9f, _slam.x, pace: 1.6f);
            if (f == Wrench) Sound("art_earth_wrench", SfxKind.Grab, .69f);
            if (f == Whirl) Sound("art_earth_whirl", SfxKind.Whoosh, .75f);
            if (f == Whirl) Camera(2.3f, Middle, pace: 1.4f);
            if (f == Raised) Camera(1.95f, Middle, 1.35f, 2.2f);
        }

        void FirstSlam()
        {
            Blow(18, hitstop: 8, shake: 0.6f, at: _slam + Vector2.up * 0.5f);
            BlowAround(_slam.x, SlamRadius, 10, new Vector2(1.6f, 0f), stun: 60);
            Kage.EarthCue(SlamCue, _slam, SlamRadius);
            Crack(_slam + Vector2.up * 0.5f);
            GameFeel.Punch(0.14f);
            GameFeel.Kick(Vector2.down, 0.15f);
            GameFeel.Flash(Look.hot.WithA(0.18f), 0.1f);
            Sound("art_earth_smash", SfxKind.Thud, .75f, .8f);
            Sound("hud_screen_crack", SfxKind.HitHeavy, .65f);
        }

        // ---- a wave: its front runs along the deck both ways and strikes whoever it passes, once ----
        void SendWave(int f, float reach, int index)
        {
            _running.Add((f, reach));
            Kage.EarthCue(WaveCue, _slam, reach);
            GameFeel.Shake(0.24f);
            Sound("art_earth_wave", SfxKind.Thud, .55f + .12f * index, .95f - .1f * index);
        }

        void RunWave(int f, int index)
        {
            var (from, reach) = _running[index];
            float behind = (f - from) * WavePace, front = Mathf.Min(reach, behind + WavePace);
            // the world stands still, so everybody lies in one ring of it only
            float half = (front - behind) * 0.5f, middle = behind + half;
            if (half > 0f)
            {
                BlowAround(_slam.x + middle, half, 5, new Vector2(0f, 2f), stun: 50);
                BlowAround(_slam.x - middle, half, 5, new Vector2(0f, 2f), stun: 50);
            }
            float foe = Mathf.Abs(FoeAt.x - _slam.x);
            if (foe >= behind && foe < front) Blow(5, hitstop: 4, shake: 0.2f, at: FoeAt + Vector2.up * 0.35f);
            if (front >= reach) _running.RemoveAt(index);
        }

        // ---- everything he has ----
        void SecondSlam()
        {
            _slam = OnDeck(Mathf.Clamp(Kage.Pos.x + Facing * HeadReach, StageLeft, StageRight));
            _running.Clear();
            Kage.EarthCue(FinalCue, _slam, 1f);
            Vector2 at = Chest;
            GameFeel.ImpactFrame(Look.deep.WithA(0.72f), 2f / 60f);
            Camera(3.1f, _slam.x, pace: 6f);
            Sound("art_earth_smash", SfxKind.Thud, .85f, .66f);
            Sound("art_earth_columns", SfxKind.Shatter, .66f);
            Sound("art_earth_depth", SfxKind.Thud, .72f);
            bool killed = Finish(14, new Vector2(2.6f, 6.4f), at, hitstop: 11, slow: 0.32f, slowSeconds: 0.5f, shake: 0.85f, punch: 0.16f);
            // the world runs again: everybody else on the deck reels for as long as he stands over his work
            BlowAround(_slam.x, WholeStage, 12, new Vector2(1.2f, 0f), stun: 84);
            if (!killed) return;
            Shatter(at);
            Sound("hud_screen_shatter", SfxKind.HitHeavy, .65f);
        }

        protected override void End(bool cut)
        {
            _running.Clear();
            Kage.EarthCue(ClearCue, OnDeck(Kage.Pos.x), cut ? 1f : 0f);
            if (cut) V?.LetGo(this, 8f / 60f);
        }

        static Vector2 OnDeck(float x) => new(x, 0f);
    }
}
