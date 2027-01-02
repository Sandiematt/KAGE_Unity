using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's time, where it stutters (docs/act4-spec.md, 6.3). He sticks fast, torn into slices; he is gone, and a few of them hang there yet; they come together behind Kage. Ghosts of him stand where
    /// he will be, with the line he goes along between them. And the static off his palm. Time that runs back is in Vfx.RemRewind.cs. Lavender and violet: magenta is for what nothing stops, and none of this strikes.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemGlitch()
        {
            RmOn(C.BlinkFreeze, "blink_freeze", (_, f, _, _) => RemTime.Of(f).Sticks());
            RmOn(C.BlinkOut, "blink_out", (_, f, _, _) => RemTime.Of(f).Goes());
            RmOn(C.BlinkIn, "blink_in", (_, f, _, _) => RemTime.Of(f).Comes());
            RmOn(C.GhostPin, "ghost_pin", (_, f, at, a) => RemTime.Of(f).Pins(at, a.dir.x, Mathf.RoundToInt(a.seconds * 60f)));
            RmOn(C.GhostSnap, "ghost_snap", (_, f, _, _) => RemTime.Of(f).Snaps());
            RmOn(C.StaticTorn, null, (_, f, _, _) => RemTime.Of(f).Bursts());
        }

        /// <summary>
        /// All of his broken time that is on the screen, on him. It counts the frames of his move, so it stands still when the fight does. Each part belongs to the move that began it: struck out of it, in a new
        /// phase, a new round or dead, he leaves nothing of it behind. Its pictures are his own, on eight plates at the most that are made once.
        /// </summary>
        sealed partial class RemTime : MonoBehaviour
        {
            const int Most = 8, Never = -1000;

            Fighter _f;
            SpriteFighterView _view;
            Transform _root;
            Ribbon _behind, _front;
            readonly Plate[] _plates = new Plate[Most];
            int _used, _phase, _entry;
            MoveDef _of;
            bool _hides;

            internal static RemTime Of(Fighter f)
            {
                if (!f.TryGetComponent(out RemTime t))
                {
                    t = f.gameObject.AddComponent<RemTime>();
                    t._f = f;
                    t._phase = RemLook.Phase(f);
                    t.Forget();
                }
                return t;
            }

            int Clock => _f.ctx != null ? _f.ctx.Clock.Frame : 0;
            /// <summary>The frame of his move. Everything here goes by it: the clock of the fight runs on through a hit-stop.</summary>
            int Beat => _f.moveFrame;
            /// <summary>Frames of his move since <paramref name="at"/>; -1 for what has not begun.</summary>
            int Age(int at) => at == Never ? -1 : Beat - at;
            static int Back => FightBuilder.FoeSortOrder - 12;

            // ============================================================ a picture of him
            /// <summary>He as he is drawn on one frame.</summary>
            struct Shot
            {
                internal Sprite sprite;
                internal Vector3 at;
                internal Vector2 scale, tip, chest;
                internal int stamp, beat, order;
            }

            bool Take(out Shot shot)
            {
                shot = default;
                var body = _f.Sprites?.Body;
                if (body == null || body.sprite == null) return false;
                shot = new Shot { sprite = body.sprite, at = body.transform.position, scale = body.transform.lossyScale, tip = Weapon(_f, .97f), chest = Chest(_f), stamp = Clock, beat = Beat, order = body.sortingOrder };
                return true;
            }

            /// <summary>He as he will be on a frame of this move, somewhere else.</summary>
            bool TakeAhead(float frame, float x, float face, out Shot shot)
            {
                if (!Take(out shot)) return false;
                var (clip, _) = _f.Sprites.Shows(_f.move);
                if (clip?.sprites is { Length: > 0 }) shot.sprite = clip.sprites[clip.At(clip.Exposure(_f.move, frame))];
                Vector2 off = (Vector2)shot.at - _f.Sprites.Stands;
                shot.at = new Vector3(x + off.x, _f.Pos.y + off.y, shot.at.z);
                shot.scale.x = Mathf.Abs(shot.scale.x) * face;
                return shot.sprite != null;
            }

            /// <summary>How a picture is torn and what it looks like.</summary>
            struct Torn
            {
                /// <summary>Metres a slice is thrown to the side at the most, the share of them that is, and of them that is not there at all; how flat each has become.</summary>
                internal float shift, share, gone, flat;
                internal float alpha, violet, fill;
                internal Color with;
                internal int seed;
                internal Vector2 off;
            }

            /// <summary>One picture of him in level slices, each where it likes.</summary>
            sealed class Plate
            {
                const int Slices = 26;
                static readonly int Tiles = Slices * 4;
                static int[] _corners;
                readonly Vector3[] _v = new Vector3[Tiles];
                readonly Vector2[] _uv = new Vector2[Tiles];
                readonly Color[] _c = new Color[Tiles];
                readonly GameObject _go;
                readonly Mesh _mesh;
                readonly MeshRenderer _r;
                readonly MaterialPropertyBlock _block = new();

                internal Plate(Transform root, int number)
                {
                    _go = new GameObject("RemPlate" + number);
                    _go.transform.SetParent(root, false);
                    _mesh = new Mesh { name = "RemPlate", hideFlags = HideFlags.HideAndDontSave };
                    _mesh.MarkDynamic();
                    if (_corners == null)
                    {
                        _corners = new int[Slices * 6];
                        for (int i = 0; i < Slices; i++)
                            (_corners[i * 6], _corners[i * 6 + 1], _corners[i * 6 + 2], _corners[i * 6 + 3], _corners[i * 6 + 4], _corners[i * 6 + 5]) = (i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3);
                    }
                    _mesh.vertices = _v;
                    _mesh.triangles = _corners;
                    _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                    _r = _go.AddComponent<MeshRenderer>();
                    _r.sharedMaterial = SpriteFighterView.HollowMaterial;
                    _r.enabled = false;
                }

                internal void Off() { if (_r != null) _r.enabled = false; }
                internal void Dispose() => MeshKit.DestroySafe(_mesh);

                internal void Show(in Shot s, in Torn t, int order)
                {
                    var tex = s.sprite.texture;
                    Rect rect = s.sprite.rect;
                    Vector2 pivot = s.sprite.pivot;
                    float unit = 1f / s.sprite.pixelsPerUnit, left = -pivot.x * unit * s.scale.x, right = (rect.width - pivot.x) * unit * s.scale.x, u0 = rect.x / tex.width, u1 = rect.xMax / tex.width;
                    float whole = 0f, from = 0f;
                    for (int i = 0; i < Slices; i++) whole += .35f + TkDie(t.seed + i * 17);
                    var tint = new Color(1f, 1f, 1f, t.alpha);
                    for (int i = 0; i < Slices; i++)
                    {
                        float to = from + (.35f + TkDie(t.seed + i * 17)) / whole, mid = (from + to) * .5f, half = (to - from) * .5f * (1f - t.flat);
                        if (TkDie(t.seed + i * 29 + 5) < t.gone) half = 0f;
                        float y0 = (mid - half) * rect.height, y1 = (mid + half) * rect.height;
                        float dx = TkDie(t.seed + i * 11 + 3) < t.share ? (TkDie(t.seed + i * 7 + 1) * 2f - 1f) * t.shift : 0f;
                        float x = s.at.x + t.off.x + dx, yb = s.at.y + t.off.y + (y0 - pivot.y) * unit * s.scale.y, yt = s.at.y + t.off.y + (y1 - pivot.y) * unit * s.scale.y;
                        float v0 = (rect.y + y0) / tex.height, v1 = (rect.y + y1) / tex.height;
                        int k = i * 4;
                        (_v[k], _v[k + 1], _v[k + 2], _v[k + 3]) = (new Vector3(x + left, yb, s.at.z), new Vector3(x + left, yt, s.at.z), new Vector3(x + right, yt, s.at.z), new Vector3(x + right, yb, s.at.z));
                        (_uv[k], _uv[k + 1], _uv[k + 2], _uv[k + 3]) = (new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                        _c[k] = _c[k + 1] = _c[k + 2] = _c[k + 3] = tint;
                        from = to;
                    }
                    _mesh.SetVertices(_v);
                    _mesh.SetUVs(0, _uv);
                    _mesh.SetColors(_c);
                    _mesh.bounds = new Bounds(s.at, new Vector3(12f, 12f, 1f));
                    _go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    _block.SetTexture(MeshKit.PropMainTex, tex);
                    _block.SetFloat(SpriteFighterView.HollowAmountId, t.violet);
                    _block.SetColor(MeshKit.PropFlashColor, t.with);
                    _block.SetFloat(MeshKit.PropFlash, t.fill);
                    SpriteFighterView.Tear(_block, t.share > 0f ? 2f : 0f, t.seed);
                    _r.SetPropertyBlock(_block);
                    _r.sortingOrder = order;
                    _r.enabled = true;
                }
            }

            void Show(in Shot s, in Torn t, int order)
            {
                if (_used >= Most || s.sprite == null || t.alpha <= .02f || SpriteFighterView.HollowMaterial == null) return;
                if (_plates[_used] == null) _plates[_used] = new Plate(Root, _used);
                _plates[_used++].Show(s, t, order);
            }

            /// <summary>Beside him and not on him: he goes about, and what hangs in the air does not.</summary>
            Transform Root
            {
                get
                {
                    if (_root != null) return _root;
                    _root = new GameObject("RemTime").transform;
                    _root.SetParent(transform.parent, false);
                    return _root;
                }
            }

            // ============================================================ every frame
            void LateUpdate() => Draw(Time.deltaTime);

            void Draw(float dt)
            {
                if (_f == null) return;
                _behind ??= new Ribbon("RemTimeBehind", Root, MeshKit.Alpha, Back - 1);
                _front ??= new Ribbon("RemTimeFront", Root, MeshKit.Alpha, Order + 46);
                int phase = RemLook.Phase(_f);
                if (_of != null && (phase != _phase || Reels(_f) || _f.Kneeling || !Playing(_f, _of) || _entry != _f.StateEntries)) Forget();
                _phase = phase;

                _used = 0;
                _behind.Begin(); _front.Begin();
                bool hides = false;
                if (_of != null)
                {
                    Freeze(ref hides);
                    Gone(ref hides);
                    Lines();
                    Static();
                    Rewinds();
                }
                _behind.End(); _front.End();
                for (int i = _used; i < Most; i++) _plates[i]?.Off();
                Hide(hides && _used > 0);
                Keep();
            }

            /// <summary>His drawing off the screen while his slices are on it.</summary>
            void Hide(bool on)
            {
                if (_hides == on) return;
                _hides = on;
                var body = _f != null ? _f.Sprites?.Body : null;
                if (body == null) return;
                if (_view == null || _view.body != body) _view = body.GetComponentInParent<SpriteFighterView>(true);
                if (_view != null) _view.Blinked = on;
            }

            /// <summary>Everything ends here.</summary>
            void Forget()
            {
                _of = null;
                _stuck = _left = _came = _burst = _ran = _there = Never;
                _pins[0].at = _pins[1].at = Never;
                _trailed = 0;
            }

            /// <summary>Something begins in the move he is in. What another move has left is over.</summary>
            void Begins()
            {
                if (_of != null && (_of != _f.move || _entry != _f.StateEntries)) Forget();
                (_of, _entry) = (_f.move, _f.StateEntries);
                Now(_f);
            }

            void OnDisable()
            {
                Forget();
                Hide(false);
                foreach (var p in _plates) p?.Off();
                if (_behind == null) return;
                _behind.Begin(); _behind.End();
                _front.Begin(); _front.End();
            }

            void OnDestroy()
            {
                foreach (var p in _plates) p?.Dispose();
                if (_behind != null) { MeshKit.DestroySafe(_behind.mesh); MeshKit.DestroySafe(_front.mesh); }
                if (_root != null) MeshKit.DestroySafe(_root.gameObject);
            }

            // ============================================================ the blink
            const int StuckFor = 6, HangsFor = 13, JoinsFor = 5;
            int _stuck, _left, _came;
            Shot _last;

            /// <summary>Stuck fast, with the chime.</summary>
            internal void Sticks() { Begins(); _stuck = Beat; }
            /// <summary>Gone: what he was hangs there a little longer.</summary>
            internal void Goes()
            {
                Begins();
                if (Take(out var now)) _last = now;
                (_stuck, _left, _came) = (Never, Beat, Never);
            }
            /// <summary>There again, and the slices run together into him.</summary>
            internal void Comes() { Begins(); _came = Beat; }

            void Freeze(ref bool hides)
            {
                int age = Age(_stuck);
                if (age < 0 || age > StuckFor || !Take(out var s)) return;
                hides = true;
                float u = age / (float)StuckFor;
                int deal = _stuck + age / 2 * 131;                      // it jumps every other frame, and holds in between
                float wild = Mathf.Lerp(.10f, .24f, u);
                Show(s, new Torn { shift = wild * 1.8f, share = .6f, gone = .50f, alpha = .85f, violet = 1f, fill = .62f, with = RmMid, seed = deal + 7, off = new Vector2(-.07f, 0f) }, s.order - 2);
                Show(s, new Torn { shift = wild * 1.8f, share = .6f, gone = .55f, alpha = .85f, violet = 1f, fill = .72f, with = RmLight, seed = deal + 19, off = new Vector2(.07f, 0f) }, s.order - 1);
                Show(s, new Torn { shift = wild, share = .45f, flat = .03f, alpha = 1f, violet = .55f, fill = age < 2 ? .45f : 0f, with = RmPale, seed = deal }, s.order);
                Noise(_front, Floor(_f), s.chest + Vector2.down * .25f, .62f, .95f, 12, deal, 1f);
                // the chime: a thin ring that stands still, and closes on the last frame
                float round = age < StuckFor - 1 ? .98f : .70f;
                RmHoop(_front, s.chest, round, .016f, RmPale, 1f, 12f, 168f);
                RmHoop(_front, s.chest, round, .016f, RmPale, 1f, 192f, 348f);
            }

            void Gone(ref bool hides)
            {
                int age = Age(_left);
                if (age >= 0 && age < HangsFor)
                {
                    float u = age / (float)HangsFor;
                    int deal = _left + 41;                                       // these are the same slices to the end: they thin out where they hang
                    Show(_last, new Torn { shift = .20f + .55f * u, share = 1f, gone = .42f + .50f * u, flat = .25f + .60f * u, alpha = 1f - .5f * u, violet = 1f, fill = .58f, with = RmLight, seed = deal }, _last.order - 1);
                    Show(_last, new Torn { shift = .10f + .30f * u, share = .8f, gone = .55f + .40f * u, flat = .15f + .70f * u, alpha = 1f - .6f * u, violet = 1f, fill = .30f, with = RmMid, seed = deal + 77 }, _last.order - 2);
                    Noise(_front, Floor(_f), _last.chest + Vector2.down * .25f, .55f + .35f * u, 1f, 9, deal + age / 2 * 53, 1f - u);
                }
                age = Age(_came);
                if (age < 0 || age > JoinsFor + 4 || !Take(out var s)) return;
                float v = Mathf.Clamp01(age / (float)JoinsFor), open = 1f - TkQuick(v);
                if (age < JoinsFor)
                {
                    hides = true;
                    Show(s, new Torn { shift = 1.15f * open + .05f, share = 1f, gone = .25f * open, flat = .45f * open, alpha = 1f, violet = 1f, fill = .15f + .55f * open, with = RmLight, seed = _came + 3 }, s.order);
                }
                Show(s, new Torn { shift = .8f * open + .10f, share = 1f, gone = .5f, flat = .6f, alpha = .8f * (1f - age / (JoinsFor + 4f)), violet = 1f, fill = .6f, with = RmMid, seed = _came + 91 }, s.order - 1);
                Noise(_front, Floor(_f), s.chest + Vector2.down * .25f, .40f + .7f * open, 1f, 8, _came + age / 2 * 53, 1f - age / (JoinsFor + 5f));
            }

            /// <summary>Static: short level bars of ink, violet and lavender-white, dealt anew with each <paramref name="seed"/>.</summary>
            static void Noise(Ribbon r, float floor, Vector2 c, float wide, float high, int count, int seed, float left)
            {
                if (left <= 0f) return;
                for (int i = 0; i < count; i++)
                {
                    float y = c.y + (TkDie(seed + i * 5) * 2f - 1f) * high, x = c.x + (TkDie(seed + i * 9 + 2) * 2f - 1f) * wide, len = (.05f + .24f * TkDie(seed + i * 13)) * (.4f + .6f * left), half = (.008f + .016f * TkDie(seed + i * 3)) * left;
                    y = Mathf.Max(y, floor + .04f);
                    TkBar(r, new Vector2(x - len - .012f, y), new Vector2(x + len + .012f, y), half + .010f, RmInk);
                    TkBar(r, new Vector2(x - len, y), new Vector2(x + len, y), half, i % 3 == 0 ? RmPale : i % 3 == 1 ? RmLight : RmMid);
                }
            }

            // ============================================================ the pinned ghosts
            const int SnapsFor = 6, FadesFor = 11;
            /// <summary>A ghost that stands at the end of a line: the line, since when, and when he goes along it.</summary>
            struct Pinned { internal Shot shot; internal float from, to; internal int at, due; }
            readonly Pinned[] _pins = { new() { at = Never }, new() { at = Never } };
            readonly Shot[] _trail = new Shot[3];
            int _trailed;

            internal void Pins(Vector2 end, float way, int frames)
            {
                Begins();
                int n = _pins[0].at == Never ? 0 : 1;
                float face = Mathf.Abs(way) > .05f ? Mathf.Sign(way) : _f.facing;
                int due = Beat + frames;
                // he stands there in the cut that he will bring
                float cut = _f.move.hits.Count > n ? _f.move.hits[n].from + 1 : _f.moveFrame;
                TakeAhead(cut, end.x, face, out var shot);
                _pins[n] = new Pinned { shot = shot, from = end.x - way, to = end.x, at = Beat, due = due };
            }

            /// <summary>He goes: what he leaves on the way is kept from his drawings (<see cref="Lines"/>).</summary>
            internal void Snaps() { Begins(); _trailed = 0; }

            void Lines()
            {
                for (int n = 0; n < 2; n++)
                {
                    ref var p = ref _pins[n];
                    int age = Age(p.at), since = age < 0 ? 0 : Beat - p.due;
                    if (age < 0 || since > SnapsFor + FadesFor) continue;
                    bool next = n == 0 || Age(_pins[0].at) < 0 || Beat - _pins[0].due >= 0;            // the second waits for the first, and lower
                    float y = Floor(_f) + (next ? 1.20f : .86f), floor = Floor(_f) + .02f, way = Mathf.Sign(p.to - p.from);
                    Vector2 a = new(p.from, y), b = new(p.to, y);
                    if (since < 0)
                    {
                        float u = 1f - (-since) / (float)Mathf.Max(1, p.due - p.at), grown = TkQuick(age / 6f), w = (next ? Mathf.Lerp(.034f, .070f, u * u) : .020f);
                        Vector2 tip = Vector2.Lerp(a, b, grown);
                        Color body = next ? RmLight : RemLook.Late;
                        TkBar(_front, a, tip, w + .016f, RmInk);
                        TkBar(_front, a, tip, w, body);
                        if (next) TkBar(_front, a, tip, w * .36f, RmPale);
                        // the same on the deck, for who looks at his feet
                        TkBar(_behind, new Vector2(p.from, floor), new Vector2(tip.x, floor), .042f, RmInk);
                        TkBar(_behind, new Vector2(p.from, floor), new Vector2(tip.x, floor), .026f, body);
                        // which way: marks that run along it, faster as the time comes
                        float far = Mathf.Abs(p.to - p.from), run = age * (.045f + .10f * u);
                        for (int i = 0; i < 5; i++)
                        {
                            float at = Mathf.Repeat(run + i * far / 5f, Mathf.Max(.5f, far));
                            if (at > far * grown - .1f) continue;
                            float x = p.from + way * at, s = next ? .17f : .10f;
                            for (int side = -1; side <= 1; side += 2)
                            {
                                Vector2 point = new(x + way * s, y), tail = new(x - way * s * .35f, y + side * s);
                                Brush.Splinter(_front, tail, point, 0f, s * .30f + .012f, .5f, RmInk);
                                Brush.Splinter(_front, tail, point, 0f, s * .30f, .5f, next ? RmPale : RmLight);
                            }
                        }
                    }
                    else
                    {
                        // gone along: it flares, and draws after him
                        float u = Mathf.Clamp01(since / (float)(SnapsFor + FadesFor)), w = .075f * (1f - u) * (1f - u);
                        Vector2 tail = Vector2.Lerp(a, b, Brush.Smooth(.15f, 1f, u));
                        Brush.Splinter(_front, tail, b, 0f, w + .016f * (1f - u), .5f, RmInk);
                        Brush.Splinter(_front, tail, b, 0f, w, .5f, RmLight);
                        Brush.Splinter(_front, tail, b, 0f, w * .42f, .5f, RmPale);
                        if (since <= SnapsFor && since % 2 == 0 && _trailed < _trail.Length && (_trailed == 0 || _trail[_trailed - 1].beat != Beat) && Take(out var here)) _trail[_trailed++] = here;
                    }
                    int beat = p.at + age / 4 * 61, over = since - SnapsFor + 1;
                    float come = Mathf.Clamp01(age / 5f), go = Mathf.Clamp01(over / (float)FadesFor);
                    bool slips = TkDie(beat) < .45f;
                    Show(p.shot, new Torn
                    {
                        shift = .5f * (1f - come) + (slips ? .16f : .03f) + .7f * go, share = come < 1f || go > 0f ? 1f : slips ? .35f : .12f, gone = .4f * (1f - come) + go, flat = .5f * (1f - come) + .5f * go,
                        alpha = (next ? 1f : .72f) * (1f - .5f * go), violet = 1f, fill = next ? .58f : .62f, with = next ? RmMid : RemLook.Late, seed = beat,
                    }, Back + n);
                }
                for (int i = 0; i < _trailed; i++)
                {
                    float u = (Beat - _trail[i].beat) / 12f;
                    if (u < 0f || u >= 1f) continue;
                    Show(_trail[i], new Torn { shift = .10f + .35f * u, share = .7f, gone = .15f + .8f * u, flat = .5f * u, alpha = .8f * (1f - u), violet = 1f, fill = .55f, with = i == 0 ? RmMid : RmLight, seed = _trail[i].beat * 13 }, Back + 3 + i);
                }
            }

            // ============================================================ the static off his palm
            const int BurstFor = 15;
            int _burst;
            Shot _pushed;

            internal void Bursts()
            {
                Begins();
                Take(out _pushed);
                _burst = Beat;
            }

            /// <summary>His own picture is thrown off him, in slices, and a wall of static with it. The bent lines are Vfx.RemHollow.cs's (RemPushes).</summary>
            void Static()
            {
                int age = Age(_burst);
                if (age < 0 || age >= BurstFor) return;
                float u = age / (float)BurstFor, go = TkQuick(u * 1.3f), face = _f.facing;
                for (int i = 0; i < 2; i++)
                    Show(_pushed, new Torn { shift = .10f + .40f * go, share = .9f, gone = .10f + .75f * u * u, flat = .10f + .6f * u, alpha = 1f - .5f * u, violet = 1f, fill = .65f, with = i == 0 ? RmLight : RmMid, seed = _burst + i * 37,
                        off = new Vector2(face * (i == 0 ? 1.15f : .60f) * go, 0f) }, _pushed.order + (i == 0 ? 1 : -1));
                Vector2 at = new(_f.Pos.x + face * (.55f + .75f * go), _f.Pos.y + 1.15f);
                Noise(_front, Floor(_f), at, .45f + .30f * go, .85f, 20, _burst + age / 2 * 71, 1f - u * u);
            }
        }
    }
}
