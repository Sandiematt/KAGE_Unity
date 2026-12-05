using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A shape of Akari that is not Akari (spec §6.10, §6.14, §6.17): False Opening's open-guard husk, Kawarimi's hollow petal husk, and the Mirror of
    /// Petals' copies. It is a frozen snapshot of her painted rig, mirrored to face its way, standing on its own hurt circles: one hit from Kage (a cut,
    /// a thrown weapon, a hazard of his) breaks it into petals; her own things pass through it. A copy has a small fight of its own: it closes in, a
    /// 14-frame glint, a lunging cut (60% of a light fan cut), a step back, again, for 7 s. Every tick comes from her <see cref="AkariDirector"/> (fight
    /// frames, so it is deterministic and stops in hit-stop); the fade-out is drawing only.
    /// </summary>
    public sealed class AkariShade : MonoBehaviour, IHittable
    {
        public enum Kind { Decoy, Husk, Clone }

        public Kind ShadeKind { get; private set; }
        public Fighter Owner { get; private set; }
        /// <summary>Struck by Kage (not simply run out).</summary>
        public bool Broken { get; private set; }
        /// <summary>Dismissed or broken: it no longer counts (the drawing may still be fading).</summary>
        public bool Gone { get; private set; }
        /// <summary>A copy's frames before its first approach (the two copies go one after the other).</summary>
        public int Delay;
        public int Age { get; private set; }
        public Vector2 Pos => transform.position;

        int _life;
        float _alpha, _flash, _fade = -1f;
        float _face = 1f;
        float _scale = 1.4f;
        Transform _pivot, _hurt;
        MeshRenderer[] _rs;
        MeshRenderer[] _cuttingEdge;
        // the far fan as it was frozen (from the shade's feet, as she faced): a copy's wind-up lights its edge
        Vector2 _fanIn, _fanOut;
        bool _hasFan;
        MaterialPropertyBlock _mpb;      // made on first paint: Unity forbids one in a MonoBehaviour's field initializer
        Color _tint;

        // a copy's little fight
        enum Step { Wait, Approach, Glint, Cut, Back, Rest }
        Step _step;
        int _stepAge;
        float _backTo;
        bool _requiemCut;

        internal void PrepareRequiemCut()
        {
            _requiemCut = true;
            Go(Step.Glint);
        }

        const float HurtHead = 1.35f, HurtBody = 0.92f, HurtLegs = 0.42f;

        /// <summary>A shade of <paramref name="f"/> standing at <paramref name="at"/> facing <paramref name="face"/>, for <paramref name="life"/> fight frames.</summary>
        public static AkariShade Make(Fighter f, Kind kind, Vector2 at, float face, int life, float alpha)
        {
            if (f == null) return null;
            var go = new GameObject("AkariShade_" + kind);
            go.transform.SetParent(f.transform.parent, false);       // the fight root (its physics scene)
            go.transform.position = at;
            var s = go.AddComponent<AkariShade>();
            s.Init(f, kind, at, face, life, alpha);
            AkariDirector.Of(f)?.Shades.Add(s);
            return s;
        }

        void Init(Fighter f, Kind kind, Vector2 at, float face, int life, float alpha)
        {
            Owner = f;
            ShadeKind = kind;
            _life = Mathf.Max(1, life);
            _alpha = alpha;
            _face = face >= 0f ? 1f : -1f;
            _scale = f.Character != null ? Mathf.Max(0.6f, f.Character.bodyScale) : 1.4f;
            int p = Mathf.Clamp(AkariFight.PhaseOf(f), 0, 3);
            // a copy stays dark (a wine-black silhouette, her painting faint under it): only the real Akari carries the aura and the pale petals
            _tint = kind switch
            {
                Kind.Husk => AkariFight.PhaseHigh[p],
                Kind.Clone => Color.Lerp(AkariFight.PhaseDark[p], AkariInk.Ink, 0.35f),
                _ => AkariFight.PhaseBase[p],
            };
            _flash = kind switch { Kind.Husk => 0.75f, Kind.Decoy => 0.28f, _ => 0.62f };
            if (f.rig != null && f.rig.Painting is IAkariFanPainting fans && fans.FanLine(false, out var fi, out var fo))
            {
                _fanIn = fi - f.Pos;
                _fanOut = fo - f.Pos;
                _hasFan = true;
            }

            // the drawing: her pose now, frozen, mirrored about her own x when it faces the other way, then carried to its place
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);
            _pivot.position = f.Pos;
            if (f.rig != null)
            {
                var snap = f.rig.Snapshot(_tint, f.rig.baseOrder + (kind == Kind.Clone ? -2 : -24));
                snap.transform.SetParent(_pivot, true);
            }
            if (_face != f.facing) _pivot.localScale = new Vector3(-1f, 1f, 1f);
            _pivot.position = at;
            _rs = GetComponentsInChildren<MeshRenderer>();
            if (kind == Kind.Clone)
                _cuttingEdge = System.Array.FindAll(_rs, r => r.name.StartsWith(AkariFans.Far + "_", System.StringComparison.Ordinal)
                    && r.name.EndsWith("_glow", System.StringComparison.Ordinal));

            // the hurt circles (a husk has none: the blow that made it already missed)
            if (kind != Kind.Husk)
            {
                var hurt = new GameObject("Hurtboxes") { layer = PhysicsLayers.Hurtbox };
                hurt.transform.SetParent(transform, false);
                Hurtbox.AddCarrier(hurt);
                Hurtbox.Add(hurt.transform, new Vector2(0f, HurtHead * _scale), 0.2f * _scale, HitZone.Head, 0, this);
                Hurtbox.Add(hurt.transform, new Vector2(0f, HurtBody * _scale), 0.27f * _scale, HitZone.Body, 1, this);
                Hurtbox.Add(hurt.transform, new Vector2(0f, HurtLegs * _scale), 0.23f * _scale, HitZone.Legs, 2, this);
                _hurt = hurt.transform;
            }
            _step = Step.Wait;
            Paint(0f);
        }

        // ---------------------------------------------------------------------------------------------- IHittable
        public bool HittableBy(HitWindow w) => !Gone && ShadeKind != Kind.Husk;

        public bool Overlap(Vector2 p, float r, HitWindow w, out HitZone zone, out Vector2 contact)
        {
            zone = HitZone.Body;
            contact = p;
            if (!HittableBy(w)) return false;
            float[] ys = { HurtHead, HurtBody, HurtLegs };
            float[] rs = { 0.2f, 0.27f, 0.23f };
            for (int i = 0; i < 3; i++)
            {
                Vector2 c = Pos + Vector2.up * (ys[i] * _scale);
                float rr = r + rs[i] * _scale;
                if ((c - p).sqrMagnitude > rr * rr) continue;
                contact = Vector2.Lerp(p, c, r / rr);
                zone = i == 0 ? HitZone.Head : i == 1 ? HitZone.Body : HitZone.Legs;
                return true;
            }
            return false;
        }

        public HitResult ReceiveHit(HitInfo info)
        {
            if (Gone) return HitResult.Whiff;
            if (info.attacker != null && Owner != null && info.attacker.team == Owner.team) return HitResult.Whiff;     // her own petals pass through
            Break(info.contact);
            return HitResult.Hit;
        }

        /// <summary>Struck: it bursts into petal fragments and is gone.</summary>
        public void Break(Vector2 at)
        {
            if (Gone) return;
            Broken = true;
            EffectCues.Play(ShadeKind == Kind.Clone ? AkariFight.CopyBreakCue : AkariFight.ShadeBreakCue,
                at == default ? Pos + Vector2.up * (HurtBody * _scale) : at, new CueArgs { owner = Owner, scale = _scale / 1.4f, tint = _tint });
            Dismiss(false);
        }

        /// <summary>
        /// Takes it out of the fight: its circles go at once; <paramref name="fade"/> lets the drawing fade out (in play), else it is hidden now. The
        /// object itself is released by the director's late tick (<see cref="Release"/>), never in the middle of a hit being resolved.
        /// </summary>
        public void Dismiss(bool fade)
        {
            if (!Gone)
            {
                Gone = true;
                if (_hurt != null) _hurt.gameObject.SetActive(false);
            }
            if (fade && Application.isPlaying && isActiveAndEnabled) { if (_fade < 0f) _fade = 0f; return; }
            if (_fade < 0f) gameObject.SetActive(false);
        }

        /// <summary>Fading out on its own (it destroys itself when the fade ends).</summary>
        public bool Fading => _fade >= 0f;

        /// <summary>Destroys the object (a gone shade that is not fading).</summary>
        public void Release()
        {
            if (this == null || Fading) return;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        // ---------------------------------------------------------------------------------------------- the fight-frame tick (from the director)
        /// <summary>One fight frame: its life runs down; a copy plays its little fight.</summary>
        public void Tick()
        {
            if (Gone) return;
            Age++;
            if (Owner == null || Owner.state == FState.KO) { Dismiss(true); return; }
            if (Age >= _life)
            {
                EffectCues.Play(AkariFight.ShadeFadeCue, Pos, new CueArgs { owner = Owner, scale = _scale / 1.4f, tint = _tint });
                Dismiss(true);
                return;
            }
            if (ShadeKind == Kind.Clone) TickClone();
        }

        void TickClone()
        {
            var foe = Owner.opponent;
            if (foe == null || foe.state == FState.KO) return;
            _stepAge++;
            float dx = foe.Pos.x - Pos.x;
            float dir = dx >= 0f ? 1f : -1f;
            switch (_step)
            {
                case Step.Wait:
                    if (Age >= Delay) Go(Step.Approach);
                    break;
                case Step.Approach:
                    Face(dir);
                    if (Mathf.Abs(dx) <= AkariFight.M(120) * _scale / 1.4f || _stepAge > 50) { Go(Step.Glint); break; }
                    Slide(dir * AkariFight.M(330) / 60f);
                    break;
                case Step.Glint:
                    if (_stepAge == 1)
                    {
                        LightCuttingEdge(0.6f);
                        // the attacking copy's wind-up: only its fan's edge lights (the other copy stays dark)
                        if (_hasFan)
                        {
                            float mirror = _pivot.localScale.x < 0f ? -1f : 1f;
                            Vector2 fi = Pos + new Vector2(_fanIn.x * mirror, _fanIn.y), fo = Pos + new Vector2(_fanOut.x * mirror, _fanOut.y);
                            EffectCues.Play(AkariFight.CopyEdgeCue, fo, new CueArgs { owner = Owner, scale = 1f, dir = fo - fi, seconds = 14 / 60f });
                        }
                        else
                            EffectCues.Play(AkariFight.CopyEdgeCue, Pos + new Vector2(_face * 0.6f, 1.1f) * (_scale / 1.4f),
                                new CueArgs { owner = Owner, scale = 1f, dir = new Vector2(_face * 0.45f, 0.15f), seconds = 14 / 60f });
                    }
                    if (_stepAge >= 14) Go(Step.Cut);
                    break;
                case Step.Cut:
                    if (_stepAge == 1)
                    {
                        LightCuttingEdge(1f);
                        Slide(_face * 0.45f);
                        Vector2 strike = Pos + Vector2.right * (_face * 0.55f);
                        if (Owner.ctx != null)
                        {
                            var h = Hazard.Spawn(Owner.ctx, Owner, AkariFight.CloneCut, strike, 0, _face);
                            if (_requiemCut) AkariDirector.Of(Owner).RequiemSpawns.Add(h);
                        }
                        EffectCues.Play(AkariFight.CloneCutCue, strike + Vector2.up * 0.9f,
                            new CueArgs { owner = Owner, scale = 0.85f, dir = new Vector2(_face, -0.2f) });
                    }
                    _pivot.localRotation = Quaternion.Euler(0f, 0f, -_face * 12f * Mathf.Sin(Mathf.PI * _stepAge / 10f));
                    if (_stepAge >= 10) { Paint(0f); _backTo = Pos.x - _face * AkariFight.M(180); Go(Step.Back); }
                    break;
                case Step.Back:
                    Slide(Mathf.Clamp(_backTo - Pos.x, -0.16f, 0.16f));
                    if (_stepAge >= 22) Go(Step.Rest);
                    break;
                case Step.Rest:
                    Face(dir);
                    if (!_requiemCut && _stepAge >= 36) Go(Step.Approach);
                    break;
            }
        }

        void Go(Step s) { _step = s; _stepAge = 0; }

        void Face(float dir)
        {
            if (dir == 0f || dir == _face) return;
            _face = dir;
            var s = _pivot.localScale;
            _pivot.localScale = new Vector3(-s.x, s.y, s.z);
            // the mirror turns about the pivot's own origin, which stands at the shade's feet
        }

        void Slide(float dx)
        {
            if (dx == 0f || Owner == null) return;
            float x = Mathf.Clamp(Pos.x + dx, Owner.StageLeft + 0.3f, Owner.StageRight - 0.3f);
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            if (Mathf.Abs(dx) > 0.02f && Age % 3 == 0)
                Vfx.I?.Petal(Pos + new Vector2(-Mathf.Sign(dx) * 0.2f, Random.Range(0.3f, 1.4f) * _scale / 1.4f),
                    new Vector2(-Mathf.Sign(dx) * 0.5f, 0.1f), 0.03f, 0.6f);
        }

        // ---------------------------------------------------------------------------------------------- drawing
        void LightCuttingEdge(float amount)
        {
            int phase = Mathf.Clamp(AkariFight.PhaseOf(Owner), 0, 3);
            _mpb.SetColor("_FlashColor", Color.Lerp(AkariFight.PhaseBase[phase], AkariFight.PhaseHigh[phase], amount));
            _mpb.SetFloat("_Flash", amount);
            foreach (var r in _cuttingEdge) r.SetPropertyBlock(_mpb);
        }

        void Update()
        {
            if (_fade < 0f) return;
            _fade += Time.deltaTime / 0.22f;
            Paint(Mathf.Clamp01(_fade));
            if (_fade >= 1f) Destroy(gameObject);
        }

        void Paint(float fadeU)
        {
            if (_rs == null) return;
            _mpb ??= new MaterialPropertyBlock();
            float a = _alpha * (1f - KMath.Apply(Ease.OutQuad, fadeU));
            _mpb.SetVector("_Color", new Vector4(1f, 1f, 1f, a));
            _mpb.SetColor("_FlashColor", _tint);
            _mpb.SetFloat("_Flash", Mathf.Lerp(_flash, 1f, fadeU));
            foreach (var r in _rs) if (r != null) r.SetPropertyBlock(_mpb);
        }
    }
}
