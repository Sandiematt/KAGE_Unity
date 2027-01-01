using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// The clip IDs of every sprite fighter rendered by Tools/kage_combat (contract.py there holds the same lists).
    /// Any other clip is an attack. Its ID is the ID of the game move it was made for, and its
    /// <see cref="SpriteClip.moves"/> name more moves that could show the same picture.
    /// </summary>
    public static class SpriteClips
    {
        public const string Idle = "Idle", Walk = "Walk", Run = "Run", Block = "Block", HitRecoil = "HitRecoil", Death = "Death";
        public static readonly string[] Required = { Idle, Walk, Run, Block, HitRecoil, Death };
        /// <summary>Knocked into the air, up again from the last picture of Death, and a beaten sub-boss on one knee.</summary>
        public const string Launched = "Launched", GetUp = "GetUp", Kneel = "Kneel";
        /// <summary>Clips every fighter needs too. A set without them is incomplete, not broken (<see cref="Missing"/>).</summary>
        public static readonly string[] Later = { Launched, GetUp };
        /// <summary>A fighter knocked out by one of Kage's finishers, falling onto his back. A set without it falls with Death.</summary>
        public const string KnockOutLoser = "KnockOutLoser";
        /// <summary>A sub-boss with Kage's spear or yari through its head: down on both knees, hanging on the shaft. A set without it takes Kneel.</summary>
        public const string Impaled = "Impaled";
        /// <summary>The brothers' practice swords knocked out of their hands (<see cref="SparHands.Drop"/>, the move of this name).</summary>
        public const string DropWeapon = "DropWeapon";
        /// <summary>A loop: stepping away from the other. A set without it shows Walk.</summary>
        public const string WalkBack = "WalkBack";
        /// <summary>Akari turns her back on a downed Kage, walks away on her heels and opens her fan.</summary>
        public const string Intro = "Intro";
        /// <summary>Clips a fighter may have that are not attacks.</summary>
        public static readonly string[] Optional = { "Crouch", "Jump", "Roll", WalkBack, Intro, "BackStep", "Parry", "PowerUp", "IronGuard", KnockOutLoser, Impaled, DropWeapon,
            "Climb", "ClimbTop", "DropThrough", "PickUp", "CarryIdle", "CarryWalk", "CarryJump", "ThrowObject", "ThrowUp", "ThrowDown", "Hang", "Perch" };
        /// <summary>
        /// Kage's knockout finishers (<see cref="Kage.Finishers"/>): attacks, so no set needs them. Mini-bosses get the first three, sub-bosses the
        /// others, by the weapon in his hand: the blade cut with a katana, and the punches with empty hands or where his set has no drawing.
        /// </summary>
        public const string FinisherLegCombo = "FinisherLegCombo", FinisherSpinKick = "FinisherSpinKick", FinisherKnockoutBlow = "FinisherKnockoutBlow",
            FinisherPunchBarrage = "FinisherPunchBarrage", FinisherBladeCut = "FinisherBladeCut";
        /// <summary>
        /// A sub-boss's knockout with a spear (the spear family: Mizuchi, the yari), with Iwakudaki or any hammer, and with the chain sickle
        /// (<see cref="Kage.Finishers"/>): the spear driven through it into the deck, the meteor slam, the execution drop.
        /// </summary>
        public const string FinisherSpearImpale = "FinisherSpearImpale", FinisherHammerShatter = "FinisherHammerShatter",
            FinisherChainExecution = "FinisherChainExecution";
        /// <summary>The Vanguard Yari's own: the Pillar Stance, fought from the yari standing in the deck, and the slam that ends it.</summary>
        public const string FinisherYariPillar = "FinisherYariPillar";
        /// <summary>
        /// "Idle@storm" is Idle in the stance "storm" (<see cref="SpriteFighterSet.InStance"/>): Garan with the cleaver in his hands. This is the
        /// clip it stands in for. A plain clip is its own.
        /// </summary>
        public static string Base(string id) => id.IndexOf('@') is >= 0 and var at ? id[..at] : id;
        /// <summary>The stance of a clip, or null.</summary>
        public static string Stance(string id) => id.IndexOf('@') is >= 0 and var at ? id[(at + 1)..] : null;
        /// <summary>
        /// The stance another one is drawn over, or null: Akari's last phase stands in "demon", and what has no drawing of its own there is the one of "crimson", not the plain one
        /// with a fan folded. Takashi's "domain" lies over "drawn" in the same way, his sword out.
        /// </summary>
        public static string Under(string stance) => stance switch { "demon" => "crimson", "domain" => "drawn", _ => null };

        public static bool IsAttack(string id) => !IsState(Base(id));
        static bool IsState(string id) => !(Array.IndexOf(Required, id) < 0 && Array.IndexOf(Later, id) < 0 && id != Kneel &&
            Array.IndexOf(Optional, id) < 0);

        /// <summary>Kage's drawn size (characters/kage.py). Every manifest gives its fighter's size on the same scale.</summary>
        public const float KageSize = 1.07f;

        /// <summary>
        /// The clips an incomplete set still has to get: launched, get-up and a sub-boss's kneel. It plays without them, and
        /// whoever shows it uses Death instead.
        /// </summary>
        public static List<string> Missing(SpriteManifest library)
        {
            var found = new List<string>(Later);
            if (library.subBoss) found.Add(Kneel);
            foreach (var clip in library.clips) found.Remove(clip.id);
            return found;
        }

        /// <summary>
        /// The clips <paramref name="library"/> borrows from <paramref name="lender"/>, each naming the moves it shows in the borrowing set.
        /// Their timing and slice names are the lender's own, so nothing is drawn or packed twice.
        /// </summary>
        public static SpriteClip[] Borrowed(SpriteManifest library, SpriteManifest lender)
        {
            var found = new SpriteClip[library.borrowed?.Length ?? 0];
            for (int i = 0; i < found.Length; i++)
            {
                var loan = library.borrowed[i];
                found[i] = Array.Find(lender.clips, c => c.id == loan.id) ??
                    throw new ArgumentException($"{library.id} borrows {loan.id}, which {lender.id} has not");
                found[i].moves = loan.moves;
            }
            return found;
        }

        /// <summary>
        /// What breaks the contract, so the set can't be shown: missing clips the game always needs, attacks with no strike, a
        /// move shown by two clips. <see cref="Missing"/> has the clips a set may still lack.
        /// </summary>
        /// <param name="whole">False for the clips that lie beside a fighter's own set (<see cref="SpriteRoster.KageClimb"/>), which need none of the basic ones.</param>
        public static List<string> Problems(SpriteManifest library, bool whole = true)
        {
            var found = new List<string>();
            var ids = new Dictionary<string, SpriteClip>();
            foreach (var clip in library.clips) ids[clip.id] = clip;
            if (whole) foreach (string id in Required) if (!ids.ContainsKey(id)) found.Add(id + " is missing");
            foreach (var c in library.clips)
            {
                string plain = Base(c.id);
                if (plain is Idle or Walk or Run or WalkBack && !c.loop) found.Add(c.id + " must loop");
                if (plain is Launched or GetUp or Kneel or KnockOutLoser && c.loop) found.Add(c.id + " must not loop");
                if (Stance(c.id) != null && !ids.ContainsKey(plain)) found.Add(c.id + " is a stance of no clip");
            }
            var shown = new Dictionary<string, string>();
            foreach (var clip in library.clips)
            {
                bool attack = IsAttack(clip.id);
                if (attack && (clip.strikes == null || clip.strikes.Length == 0)) found.Add(clip.id + " is an attack without a strike");
                if (clip.travel == null || clip.travel.Length != clip.drawings.Length) found.Add(clip.id + " needs its travel by drawing");
                var moves = new List<string>(clip.moves ?? Array.Empty<string>());
                if (attack) moves.Add(clip.id);
                foreach (string move in moves)
                    if (!shown.TryAdd(move, clip.id)) found.Add($"{move} is on both {shown[move]} and {clip.id}");
            }
            if (library.size <= 0) found.Add("size is missing");
            return found;
        }
    }

    [Serializable] public class SpriteExposure
    {
        /// <summary>Cell coordinates from the bottom left, 0 to 1.</summary>
        public float[] Blade_Hilt, Blade_Tip, contact, pivot;
        /// <summary>The weapon in the left hand. Empty for a fighter who has none there.</summary>
        public float[] Off_Hilt, Off_Tip;
        /// <summary>
        /// Where effects take hold of him, for a character file with <c>anchors</c> (contract.py, ANCHORS): x and y in cell coordinates and 1 when his
        /// body hides the point, else 0. The pairs hold his right one, then his left. Empty in every other set. Read them with <see cref="Point"/>.
        /// </summary>
        public float[] eyes, hands, feet, knees, elbows, guard, scabbard, chest, hips;
        /// <summary>
        /// Where the frame of the drawn head is in cell coordinates, its lean in the picture (degrees, 0 upright, positive counter-clockwise), 1 when
        /// something of his is drawn over it, and 1 when he faces the other way. A drawing that has it is bald and wears a head piece
        /// (<see cref="SpriteBridge.HeadPiece"/>). Kage's alone.
        /// </summary>
        public float[] headAnchor;

        /// <summary>
        /// Two points on the base of the thing he carries, as far to either side of its middle: the back one, nearer him, then the one ahead, each as x, y and 1 when
        /// hidden. Only in the clips where he carries one, and only while it is in his hands. Read them with <see cref="SpriteBridge.Carried"/>.
        /// </summary>
        public float[] load;

        /// <summary>A place on the drawing in cell coordinates, and whether his body hides it. False when the manifest has no such point.</summary>
        public bool Point(SpritePoint point, out Vector2 at, out bool hidden)
        {
            if (point == SpritePoint.Head)
            {
                bool bald = headAnchor is { Length: >= 4 };
                at = bald ? new Vector2(headAnchor[0], headAnchor[1]) : default;
                hidden = bald && headAnchor[3] > .5f;
                return bald;
            }
            var (found, left) = point switch
            {
                SpritePoint.Eyes => (eyes, false),
                SpritePoint.HandR => (hands, false), SpritePoint.HandL => (hands, true),
                SpritePoint.FootR => (feet, false), SpritePoint.FootL => (feet, true),
                SpritePoint.KneeR => (knees, false), SpritePoint.KneeL => (knees, true),
                SpritePoint.ElbowR => (elbows, false), SpritePoint.ElbowL => (elbows, true),
                SpritePoint.Guard => (guard, false),
                SpritePoint.Scabbard => (scabbard, false),
                SpritePoint.Chest => (chest, false),
                SpritePoint.Hips => (hips, false),
                _ => (null, false),
            };
            int i = left ? 3 : 0;
            bool has = found != null && found.Length >= i + 3;
            at = has ? new Vector2(found[i], found[i + 1]) : default;
            hidden = has && found[i + 2] > .5f;
            return has;
        }
    }

    /// <summary>
    /// The points of a drawing effects are fixed to. Right and left are his own: facing right on the screen, his right side is the one nearer the camera.
    /// Guard is the sword's, and Scabbard the mouth of the scabbard at his hip. Head is where the drawn head's frame is, on Kage's bald drawings.
    /// </summary>
    public enum SpritePoint { Eyes, HandR, HandL, FootR, FootL, KneeR, KneeL, ElbowR, ElbowL, Guard, Scabbard, Chest, Hips, Head }

    /// <summary>One picture on the clip's sheet, with its own anchors.</summary>
    [Serializable] public class SpriteDrawing : SpriteExposure
    {
        /// <summary>x, y, width and height in pixels from the sheet's bottom left.</summary>
        public int[] rect;
        /// <summary>The feet inside rect, 0 to 1. They may lie outside it.</summary>
        public float[] anchor;
        /// <summary>His neck, in cell coordinates, in the clips of a fall: from the hips to it is the lean of his body. Empty in the others.</summary>
        public float[] neck;
        /// <summary>The foot of his skull and the crown of his head (x, y, x, y), in cell coordinates, in the clip Impaled. Empty in the others.</summary>
        public float[] head;
        /// <summary>The lowest point of his right boot, then of his left, in cell coordinates, in the clips of a fall. Empty in the others.</summary>
        public float[] heels;
    }

    [Serializable] public class SpriteClip
    {
        /// <summary>attackType: slash, thrust, low, spin, kick, palm, burst or none. weapon: drawn or sheathed.</summary>
        public string id, fileName, attackType, weapon;
        /// <summary>cancelFrame is the first exposure the next move may interrupt.</summary>
        public int cellWidth, cellHeight, frameCount, fps, activeStartFrame, activeEndFrame, cancelFrame;
        /// <summary>Exposures that start a new stroke. Each is live for that exposure and the next.</summary>
        public int[] strikes;
        public bool loop;
        public float[] pivotNormalized;
        /// <summary>Exposures time the fight at fps.</summary>
        public SpriteExposure[] frames;
        /// <summary>Forward travel of the source's hips by each drawing, and over one loop, in sprite units.</summary>
        public float[] travel;
        public float stride;
        /// <summary>Game move IDs that could show this clip besides its own.</summary>
        public string[] moves;
        /// <summary>
        /// The pictures shown over the clip as indices into images: 45 a second for Kage, for a sub-boss and for a foe's idle, steps, falls
        /// and get-up, one per exposure where a clip is stepped.
        /// </summary>
        public int[] drawings;
        /// <summary>
        /// The place in drawings where each exposure begins, and the end. A sub-boss's moves stretch some exposures far beyond a fifteenth of a
        /// second, and those have more drawings. Empty where they are spread evenly.
        /// </summary>
        public int[] starts;
        public SpriteDrawing[] images;
        [NonSerialized] public Sprite[] sprites;
        /// <summary>Of a clip cut together from others (<see cref="SpriteSplice"/>), the clip and the picture each of its images is; null for every other.</summary>
        [NonSerialized] public (SpriteClip clip, int image)[] sources;
        [NonSerialized] internal bool typedBySource;
        [NonSerialized] SpriteClip _kick;

        /// <summary><see cref="attackType"/>, or that of the source of an exposure in a splice whose strikes are of different kinds (<see cref="SpriteSplice.EachAsDrawn"/>).</summary>
        public string TypeAt(int exposure) => typedBySource && sources != null ? sources[At(exposure)].clip.attackType : attackType;

        /// <summary>
        /// The strike at <paramref name="exposure"/> lands with a hand or a foot in a clip of the weapon: the kicks off the yari standing in the deck.
        /// Its contact lies apart from both weapons' points.
        /// </summary>
        public bool ByLimb(int exposure)
        {
            if (Unarmed) return false;
            var image = images[At(exposure)];
            static bool Same(float[] a, float[] b) => b is { Length: 2 } && Mathf.Abs(a[0] - b[0]) + Mathf.Abs(a[1] - b[1]) < 1e-4f;
            return !Same(image.contact, image.Blade_Tip) && !Same(image.contact, image.Off_Tip);
        }

        /// <summary>This clip as a kick, for the stroke of such a strike: from his hip to the boot instead of along the weapon.</summary>
        public SpriteClip AsKick
        {
            get
            {
                if (_kick != null) return _kick;
                _kick = (SpriteClip)MemberwiseClone();
                _kick.attackType = "kick";
                _kick.typedBySource = false;
                return _kick;
            }
        }

        /// <summary>A blow of the body, from pivot to contact: a hand or foot strikes, whatever the other hand holds.</summary>
        public bool Unarmed => attackType is "kick" or "palm" or "burst" or "unarmed";

        /// <summary>The place in drawings at a time counted in exposures.</summary>
        public int Slot(float exposure)
        {
            if (starts == null || starts.Length <= frameCount)
                return Mathf.Clamp((int)(exposure * drawings.Length / frameCount + .001f), 0, drawings.Length - 1);
            int k = Mathf.Clamp((int)exposure, 0, frameCount - 1), from = starts[k], to = starts[k + 1];
            return Mathf.Clamp(from + (int)((exposure - k) * (to - from) + .001f), from, to - 1);
        }
        /// <summary>The picture at a time counted in exposures.</summary>
        public int At(float exposure) => drawings[Slot(exposure)];
        public bool Live(int frame)
        {
            foreach (int strike in strikes)
                if (frame == strike || frame == strike + 1) return true;
            return false;
        }

        /// <summary>
        /// The time in exposures that matches a frame of a game move, so the drawn blow and the move's hit windows
        /// cannot drift apart. The windup fills the exposures before the first strike, each window (from and to
        /// included, as <see cref="Fighter"/> counts it) shows a strike's live exposures and the recovery fills the rest.
        /// Windows that overlap are one. With more windows than strikes, the closest ones are joined. With more strikes
        /// than windows, the last window plays all that are left.
        /// </summary>
        public float Exposure(MoveDef move, float frame)
        {
            // Just under the end, and just under a strike: far enough that Slot never rounds up into it.
            const float Short = .01f;
            float last = frameCount - Short;
            frame = Mathf.Max(0, frame);
            if (move.hits.Count == 0 || strikes == null || strikes.Length == 0)
                return Mathf.Min(last, move.Drawn(frame) * frameCount / Mathf.Max(1, move.total - move.leadExtra));

            // The windows in order, x to y.
            Span<Vector2Int> spans = stackalloc Vector2Int[move.hits.Count];
            int count = 0;
            foreach (var hit in move.hits)
            {
                int i = count++;
                for (; i > 0 && spans[i - 1].x > hit.from; i--) spans[i] = spans[i - 1];
                spans[i] = new Vector2Int(hit.from, Mathf.Max(hit.from, hit.to));
            }
            int kept = 1;
            for (int i = 1; i < count; i++)
                if (spans[i].x > spans[kept - 1].y) spans[kept++] = spans[i];
                else spans[kept - 1].y = Mathf.Max(spans[kept - 1].y, spans[i].y);
            for (count = kept; count > strikes.Length; count--)
            {
                int near = 0;
                for (int i = 1; i < count - 1; i++)
                    if (spans[i + 1].x - spans[i].y < spans[near + 1].x - spans[near].y) near = i;
                spans[near].y = spans[near + 1].y;
                for (int i = near + 1; i < count - 1; i++) spans[i] = spans[i + 1];
            }

            float start = 0, at = 0; // The frame and exposure the last window left off at.
            for (int i = 0; i < count; i++)
            {
                int from = spans[i].x, to = spans[i].y, first = strikes[i], end = i == count - 1 ? strikes.Length - 1 : i;
                // The counter has only a few frames from guard to contact. Start at waki, after the
                // turn of the shared spinning cut, and let the lunge take the blade the rest of the way.
                if (i == 0 && move.id == WeaponStyles.KagetsuCounterId && id == "SpinSlashHigh")
                    at = first - 1;
                if (frame < from)
                    return Mathf.Max(0, Mathf.Min(Mathf.Lerp(at, first, (frame - start) / (from - start)), first - Short));
                int live = 0;
                for (int s = i; s <= end; s++) live += LiveExposures(s);
                if (frame < to + 1)
                {
                    float into = (frame - from) / (to + 1 - from) * live;
                    for (int s = i; s <= end; s++)
                    {
                        if (into < LiveExposures(s)) return Mathf.Min(last, strikes[s] + into);
                        into -= LiveExposures(s);
                    }
                }
                start = to + 1;
                at = strikes[end] + LiveExposures(end);
            }
            // Both Shizuka draws use Noto. The sword disappears at exposure 7 and comes back at 11
            // (carry in moves_sword.py). Time that hold to the move's actual scabbard and silent cut.
            if (id == "Noto" && move.sheathFrom >= start)
            {
                const float home = 7, outAgain = 11;
                if (frame < move.sheathFrom)
                    return Mathf.Min(home - Short, Mathf.Lerp(at, home, Mathf.InverseLerp(start, move.sheathFrom, frame)));
                if (frame < move.sheathTo + 1)
                    return Mathf.Min(outAgain - Short, Mathf.Lerp(home, outAgain, Mathf.InverseLerp(move.sheathFrom, move.sheathTo + 1, frame)));
                start = move.sheathTo + 1;
                at = outAgain;
            }
            float done = move.total > start ? (frame - start) / (move.total - start) : 1;
            return Mathf.Min(last, Mathf.Lerp(at, frameCount, done));
        }

        // Two, or fewer where the next strike or the end of the clip comes first.
        int LiveExposures(int s) =>
            Mathf.Clamp((s + 1 < strikes.Length ? strikes[s + 1] : frameCount) - strikes[s], 0, 2);
    }

    /// <summary>The manifest. character is the game character he is drawn after, whose fights are drawn from this set.</summary>
    [Serializable] public class SpriteManifest
    {
        public string id, character;
        /// <summary>One of the four sub-bosses, whose set needs a kneel.</summary>
        public bool subBoss;
        public float size;
        public SpriteClip[] clips;
        /// <summary>The folder under Art/Sprites of the set that <see cref="borrowed"/> clips come from.</summary>
        public string lender;
        public SpriteLoan[] borrowed;
    }

    /// <summary>A clip taken from another set, and the game moves it shows in this one.</summary>
    [Serializable] public class SpriteLoan
    {
        public string id;
        public string[] moves;
    }
}
