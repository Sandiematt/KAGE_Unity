using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What is left of Corrupted Rem where he has just been: he tips over and sticks fast, torn into slices; he is gone, and a few of them hang there yet; they come together behind Kage; and on a way he takes too
    /// fast, three of him stay behind and twitch. Orchid, amethyst and indigo: none of this strikes, so none of it is pale or magenta.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemGlitch()
        {
            RmOn(C.PhantomQuiet, "blink_freeze", (_, f, _, _) => { RemTime.Of(f).Sticks(); RemTime.Of(f).Trails(22); });
            RmOn(C.BlinkOut, "blink_out", (_, f, _, _) => RemTime.Of(f).Goes());
            RmOn(C.BlinkIn, "blink_in", (_, f, _, _) => RemTime.Of(f).Comes());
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
                    Twitches();
                }
                _behind.End(); _front.End();
                for (int i = _used; i < Most; i++) _plates[i]?.Off();
                Hide(hides && _used > 0);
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
                _stuck = _left = _came = _trails = Never;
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

            // ============================================================ what stays on the way
            const int TrailEvery = 4, TwitchFor = 22;
            readonly Shot[] _trail = new Shot[3];
            int _trailed, _trails, _trailTo;

            /// <summary>For so many frames he leaves himself behind, three times at the most.</summary>
            internal void Trails(int frames) { Begins(); (_trailed, _trails, _trailTo) = (0, Beat, Beat + frames); }

            /// <summary>Each stands where he was for a third of a second. It jerks every other frame, and comes apart.</summary>
            void Twitches()
            {
                if (_trails == Never) return;
                if (_trailed < _trail.Length && Beat < _trailTo && Beat >= _trails + TrailEvery * (_trailed + 1) && Take(out var here)) _trail[_trailed++] = here;
                for (int i = 0; i < _trailed; i++)
                {
                    float u = (Beat - _trail[i].beat) / (float)TwitchFor;
                    if (u < 0f || u >= 1f) continue;
                    int deal = _trail[i].beat * 13 + Beat / 2 * 7;
                    bool jerks = TkDie(deal) < .4f;
                    Show(_trail[i], new Torn { shift = (jerks ? .22f : .05f) + .30f * u, share = jerks ? .7f : .3f, gone = .10f + .8f * u * u, flat = .5f * u, alpha = .9f * (1f - u * u), violet = 1f, fill = .70f, with = i == 0 ? RmInk : i == 1 ? RmMid : RmLight, seed = deal,
                        off = new Vector2(jerks ? .05f * (TkDie(deal + 3) * 2f - 1f) : 0f, 0f) }, Back + 3 + i);
                }
            }
        }
    }
}
