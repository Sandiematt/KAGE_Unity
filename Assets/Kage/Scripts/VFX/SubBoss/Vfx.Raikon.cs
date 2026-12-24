using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Raikon's signature combat look (2026-11-29, owner: "I need to see those VFX effects more"; drawn flat to match his sprites since SAN-210). Every
    /// blade path and every contact carries his colours, grown by phase (docs/raikon-ascendant-vfx.md, "Combat look"):
    /// <list type="bullet">
    /// <item><b>Pure Samurai</b>: steel and warm metal only, no lightning: a burst of hard shards along the blow and a fan of metal sparks.</item>
    /// <item><b>Storm Blade</b>: crimson lightning forks off each contact along the blow and jumps along the guard, and a jagged line runs beside the blade's cut.</item>
    /// <item><b>Lightning Ascendant</b>: a fork into the floor, scorch under heavy blows, a wider cut.</item>
    /// </list>
    /// Three flat values throughout: white-hot core, crimson body, blood-black outline (<see cref="Vfx.CutFlare"/>).
    /// The steel colour stays the blockable tell's alone: none of this uses it.
    /// </summary>
    public sealed class RaikonLook : CombatLook
    {
        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new RaikonBladeTrail(parent, order, f) : null;

        /// <summary>Every blow he throws with Kage in close: its close-quarters effect, in every phase (<see cref="RaikonAscendant.CloseStrike"/>).</summary>
        public override void Strike(Fighter a, HitWindow w) => RaikonAscendant.CloseStrike(a, w);

        public override bool Quake(Fighter f, Vector2 ground)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.DeckSplit(ground, f.facing, 0.8f);
            v.BrokenRing(ground, 1.1f, RaikonAscendant.PhaseOf(f) == 0 ? Vfx.Ash : Vfx.Crimson);
            v.CelDust(ground, f.facing, 0.9f, 4);
            v.CelDust(ground, -f.facing, 0.7f, 3);
            return true;
        }

        /// <summary>His ordinary cuts can all be blocked: the white glint of that warning, riding the blade.</summary>
        public override bool Glint(Fighter f)
        {
            Vfx.I?.SteelGlint(f.SeenWeapon(1f), on: RaikonAscendant.OnBlade(f));
            return true;
        }

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            int phase = RaikonAscendant.PhaseOf(a);
            bool heavy = w.heavy || crit;
            float s = heavy ? 1.3f : 1f;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 n = new(-d.y, d.x);

            v.CutFlare(p, d, (0.78f + 0.08f * Mathf.Min(phase, 2)) * s, blunt: !w.sword);
            // sparks thrown along the blow: warm metal in the first form, crimson after
            for (int i = 0; i < 9 + 3 * phase; i++)
                v.Spark(p, (d * Random.Range(2.5f, 6.5f) + n * Random.Range(-2.2f, 2.2f)) * s, i % 3 == 0 ? Color.white : phase == 0 ? Vfx.Metal : Vfx.Crimson, 0.024f, Random.Range(0.16f, 0.34f));
            if (phase >= 1)
            {
                // the storm: it forks on out of the contact, never back over him
                float reach = (0.75f + 0.25f * phase) * s;
                v.Bolt(p, p + d * reach + n * (Random.Range(0.12f, 0.3f) * s), 0.026f * s, 0.18f, Vfx.Crimson, 7, -1f, Mathf.Min(phase, 2));
                v.Bolt(p, p + (d * 0.62f - n * Random.Range(0.3f, 0.5f)) * reach, 0.018f * s, 0.14f, Vfx.Crimson, 6, -1f, 0);
            }
            if (phase >= 2)
            {
                float floor = a != null && a.opponent != null ? a.opponent.Pos.y : p.y - 1f;
                v.Arc(p, new Vector2(p.x + d.x * Random.Range(0.3f, 0.7f), floor + 0.02f), 0.16f, 0.02f);
                if (heavy)
                {
                    v.Scorch(new Vector2(p.x + d.x * 0.3f, floor), 0.5f, 0.8f);
                    GameFeel.Shake(0.12f);
                }
            }
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            v.GuardClash(p, new Vector2(-d.y, d.x), -d, RaikonAscendant.PhaseOf(a));
            return true;
        }
    }

    /// <summary>
    /// The cut of Raikon's drawn blade (<see cref="CutPath"/>): a crescent through every drawing of the swing, with the swing that led into its first frame already
    /// in it, so it stands whole on the frame that hits. White-hot along the edge, crimson inside, blood-black round it. Steel first: in the first form most of
    /// it is white edge. From Storm Blade a line of lightning jumps beside it. It is gone within 9 frames of the blade passing. It runs on fight
    /// time, so it holds still with the fighters in a hit-stop.
    /// </summary>
    public sealed class RaikonBladeTrail : WeaponTrail
    {
        const int Lead = 5;                                 // drawings of the swing before the window that belong to the cut
        const float LeadStep = 1f / 80f;

        static readonly CutPath.Style[] Styles =
        {
            new() { width = 0.15f, thrust = 0.5f, length = 3.6f, life = 0.15f, core = 0.62f, body = Vfx.Crimson, echo = Vfx.Shear },
            new() { width = 0.2f, thrust = 0.46f, length = 3.8f, life = 0.15f, core = 0.36f, body = Vfx.Crimson, echo = Vfx.Crimson, jag = 0.09f },
            new() { width = 0.25f, thrust = 0.42f, length = 4f, life = 0.16f, core = 0.34f, body = Vfx.Crimson, echo = Vfx.Crimson, jag = 0.12f },
        };

        internal static CutPath.Style StyleOf(int phase) => Styles[Mathf.Clamp(phase, 0, 2)];

        readonly GameObject _go;
        readonly Ribbon _ink, _hot;
        readonly Fighter _f;
        readonly CutPath[] _cuts = { new(), new(), new(), new() };
        readonly float[] _seeds = new float[4], _grown = new float[4];
        int _live;
        bool _was, _landed, _idle;                          // idle: the blow is over, and what the blade still does in the window is no cut
        float _last = -1f, _flareUntil;
        CombatLab.SpriteClip _clip;
        int _slot, _entry;
        float _facing;
        Vector2 _stands;

        public RaikonBladeTrail(Transform parent, int order, Fighter f)
        {
            _f = f;
            _go = new GameObject("RaikonBladeTrail");
            _go.transform.SetParent(parent, false);
            _ink = new Ribbon("RaikonBladeTrail_0", _go.transform, MeshKit.Alpha, order);
            _hot = new Ribbon("RaikonBladeTrail_1", _go.transform, Vfx.I != null ? Vfx.I.AddHDR(2.6f) : MeshKit.Additive, order + 1);
            if (Application.isPlaying) _go.AddComponent<MeshOwner>().meshes.AddRange(new[] { _ink.mesh, _hot.mesh });
        }

        public override void Flare() => _flareUntil = Time.unscaledTime + 0.065f;

        CutPath Cut => _cuts[_live];

        void Next(float now)
        {
            Cut.End(now);
            _live = (_live + 1) % _cuts.Length;
            Cut.Clear();
            _seeds[_live] = Random.value;
            _grown[_live] = 0.6f;
        }

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            float now = SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;
            float dt = SampledTrail.TestClock != null ? (_last < 0f ? 1f / 60f : now - _last) : Time.deltaTime;
            _last = now;
            var s = _f != null ? _f.Sprites : null;
            if (s != null)
            {
                bool gone = !s.Body.enabled || !s.Body.gameObject.activeInHierarchy || s.Body.forceRenderingOff;
                // Once he has turned round, what is left of an old cut stands behind his back.
                if (gone || _facing * s.Facing < 0f) foreach (var cut in _cuts) cut.Clear();
                emit &= !gone && !RaikonAscendant.BladeHidden(_f);
                // A new clip, a turn or a blink has no swing joining the two drawings. The old cut fades where it is.
                if (_clip != s.Clip || _facing != s.Facing || _entry != _f.StateEntries || (s.Stands - _stands).sqrMagnitude > 1f) _was = false;
            }
            if (emit && dt > 0f)
            {
                bool start = !_was;
                if (start) { Next(now); _idle = _landed = false; }
                if (s != null) Follow(s, now, start);
                else Put(a, b, now);
                Shed(dt);
            }
            else if (!emit) Cut.End(now);
            if (!emit || dt > 0f) _was = emit;
            if (s != null) (_clip, _facing, _entry, _stands) = (s.Clip, s.Facing, _f.StateEntries, s.Stands);

            var style = StyleOf(RaikonAscendant.PhaseOf(_f));
            float floor = (_f != null && _f.Grounded ? _f.Pos.y : 0f) + 0.03f, flare = Mathf.Clamp01((_flareUntil - Time.unscaledTime) / 0.065f);
            // Ahead of the blow only a swing that is well under way shows. From the blow on, any cut that belongs to it does.
            if (emit && !_landed && Hitting(0))
            {
                _landed = true;
                _grown[_live] = 0.25f;
            }
            float ahead = emit && Winding() ? 1.3f : 0f;
            _ink.Begin(); _hot.Begin();
            for (int i = 0; i < _cuts.Length; i++) _cuts[i].Draw(_ink, _hot, now, style, floor, flare, _seeds[i], i == _live && ahead > 0f ? ahead : _grown[i]);
            _ink.End(); _hot.End();
        }

        /// <summary>A blade window of his move is still to come on this swing.</summary>
        bool Winding()
        {
            if (_f == null || !_f.IsAttacking) return false;
            bool ahead = false;
            foreach (var w in _f.move.hits)
            {
                if (_f.moveFrame >= w.from && _f.moveFrame <= w.to + 2) return false;
                ahead |= w.from > _f.moveFrame && w.from - _f.moveFrame <= 8;
            }
            return ahead;
        }

        /// <summary>A hit window of his move is open, with at least <paramref name="left"/> frames of it to go.</summary>
        bool Hitting(int left)
        {
            if (_f == null || !_f.IsAttacking) return false;
            foreach (var w in _f.move.hits) if (_f.moveFrame >= w.from && _f.moveFrame <= w.to - left) return true;
            return false;
        }

        void Put(Vector2 grip, Vector2 tip, float time)
        {
            if (_idle) return;
            // The blow has landed and the blade has all but stopped: what it does next in the window is getting ready again.
            bool struck = _f != null && _f.IsAttacking && _landed && !Hitting(5);
            if (struck && Cut.Count > 1 && (tip - Cut.Tip).sqrMagnitude < 25f * (time - Cut.LastTime) * (time - Cut.LastTime))
            {
                Cut.End(time);
                _idle = true;
                return;
            }
            if (Cut.Add(grip, tip, time)) return;
            // The blade turned back. The rest of a long sweep is a cut of its own and starts where this one ended. Raising the sword again after a blow is none.
            if (_f != null && _f.IsAttacking && _f.move.hits.Count > 0 && !Hitting(5) && !Winding())
            {
                Cut.End(time);
                _idle = true;
                return;
            }
            var corner = Cut.Tip;
            Next(time);
            Cut.Add(grip, corner, time - 1f / 60f);
            Cut.Add(grip, tip, time);
        }

        /// <summary>Takes in every drawing since the last frame, and on the first one the swing that led to it.</summary>
        void Follow(SpriteBridge s, float now, bool start)
        {
            var clip = s.Clip;
            int slot = clip.Slot(s.Exposure);
            Vector2 stands = s.Stands;
            void Place(int at, Vector2 feet, float time)
            {
                var image = clip.images[clip.drawings[at]];
                Put(SpriteAnchor(image.Blade_Hilt, feet), SpriteAnchor(image.Blade_Tip, feet), time);
            }
            Vector2 SpriteAnchor(float[] uv, Vector2 feet) => CombatLab.SpriteFighterView.Anchor(clip, uv, feet, s.Facing, s.Scale);
            if (start)
            {
                int first = slot;
                Vector2 next = SpriteAnchor(clip.images[clip.drawings[slot]].Blade_Tip, stands), hold = SpriteAnchor(clip.images[clip.drawings[slot]].Blade_Hilt, stands);
                Vector2 after = next, afterHold = hold;
                while (first > 0 && slot - first < Lead)
                {
                    var image = clip.images[clip.drawings[first - 1]];
                    if (s.Point(image, CombatLab.SpritePoint.Guard, out var guard, out _) && s.Point(image, CombatLab.SpritePoint.Scabbard, out var mouth, out _) &&
                        (guard - mouth).sqrMagnitude < .012f * .012f) break;
                    Vector2 tip = SpriteAnchor(image.Blade_Tip, stands), grip = SpriteAnchor(image.Blade_Hilt, stands);
                    // it stands still, or was still drawing back
                    if ((next - tip).sqrMagnitude < .12f * .12f || first < slot && !CutPath.SameSwing(grip, tip, hold, next, afterHold, after)) break;
                    (after, afterHold, next, hold) = (next, hold, tip, grip);
                    first--;
                }
                for (int at = first; at <= slot; at++) Place(at, stands, now - (slot - at) * LeadStep);
            }
            else
            {
                float from = Cut.Count > 0 ? Mathf.Max(Cut.LastTime, now - 1f / 30f) : now;
                for (int at = _slot + 1; at <= slot; at++)
                {
                    float t = (at - _slot) / (float)(slot - _slot);
                    Place(at, Vector2.Lerp(_stands, stands, t), Mathf.Lerp(from, now, t));
                }
                if (slot <= _slot) Put(s.Weapon(0f), s.Weapon(1f), now);           // one drawing held while he runs on
            }
            _slot = slot;
        }

        /// <summary>What a fast blade sheds: warm metal in the first form, crimson sparks and short arcs after.</summary>
        void Shed(float dt)
        {
            var v = Vfx.I;
            var cut = Cut;
            if (v == null || cut.Count < 2) return;
            Vector2 way = cut.Way;
            if (way.sqrMagnitude < 0.12f * 0.12f || Random.value > dt * 45f) return;
            way.Normalize();
            int phase = RaikonAscendant.PhaseOf(_f);
            v.Spark(cut.Tip, way * Random.Range(2f, 5f) + Random.insideUnitCircle * 0.8f, Random.value < 0.35f ? Color.white : phase == 0 ? Vfx.Metal : Vfx.Crimson, 0.022f, 0.2f);
            if (phase >= 1 && Random.value < 0.3f + 0.1f * phase)
                v.Arc(cut.Tip, cut.Tip + way * Random.Range(0.2f, 0.4f) + Random.insideUnitCircle * 0.08f, 0.08f, 0.014f);
        }

        public override void Dispose()
        {
            if (_go == null) return;
            if (Application.isPlaying) Object.Destroy(_go); else Object.DestroyImmediate(_go);
        }
    }
}
