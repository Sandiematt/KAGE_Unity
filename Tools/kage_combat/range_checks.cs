// Run in Prototype Play Mode with unity command script eval --file. Steps the arena
// directly at fixed rates, so no keyboard and no real time is involved.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Kage;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena) throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
var type = typeof(CombatArena);
object Get(string n) => type.GetField(n, Any).GetValue(arena);
void Set(string n, object v) => type.GetField(n, Any).SetValue(arena, v);
var tick = type.GetMethod("Tick", Any);
var press = type.GetMethod("Press", Any);
var begin = type.GetMethod("Begin", Any);
var warp = type.GetMethod("Warp", Any);
var clips = (Dictionary<string, SpriteClip>)Get("clips");
float post = ((Vector3)Get("rest")).x;
float limit = Mathf.Clamp(arena.effects.view.aspect * arena.effects.view.orthographicSize - 1, 1, 5);
float X() => (float)Get("x");
float Y() => (float)Get("y");
bool Live() => (bool)Get("live");
void Step(float dt = 1 / 60f, int axis = 0) => tick.Invoke(arena, new object[] { dt, axis });
void Warp(float x) => warp.Invoke(arena, new object[] { x });
void Press(Key key, int axis = 0) => press.Invoke(arena, new object[] { key, axis });
void Begin(string id, int dir = 0) => begin.Invoke(arena, new object[] { id, dir });
void Run(float seconds, int axis = 0, float dt = 1 / 60f)
{
    for (int i = Mathf.CeilToInt(seconds / dt); i > 0; i--) Step(dt, axis);
}
bool Until(Func<bool> done, float dt = 1 / 60f, int axis = 0)
{
    for (int i = 0; i < 600 && !done(); i++) Step(dt, axis);
    return done();
}
// The dive needs height to start from.
void Start(string move, float x, int dir = 0)
{
    Warp(x);
    if (move == "AirDiveSlash") Set("y", 1.3f * CombatArena.Size);
    Begin(move, dir);
}
const float Size = CombatArena.Size; // Distances below are for Size 1.
var log = new StringBuilder();
bool all = true;
void Check(bool ok, string label) { all &= ok; log.AppendLine((ok ? "PASS " : "FAIL ") + label); }

string[] ids = ("Idle Walk Run Crouch Jump Roll Block Parry HitRecoil Death LightCut1 LightCut2 LightCut3 HeavyOverhead Thrust " +
    "SlideSlash AirDiveSlash SpinSlashHigh LowSweepSpin SwordFlurry PowerUp HighKick FrontKick SpinKick DropKick " +
    "PalmStrike1 PalmStrike2 ShadowPalmBurst").Split(' ');
var missing = Array.FindAll(ids, id => !clips.ContainsKey(id));
Check(missing.Length == 0, $"{ids.Length - missing.Length} of {ids.Length} clips loaded {string.Join(" ", missing)}");

int stuck = 0;
foreach (string move in ids)
{
    if (!clips.TryGetValue(move, out var clip) || clip.strikes.Length == 0) continue;
    // Open space: nothing moves before the strike, and the lunge matches at 30 and 144 fps.
    float from0 = Mathf.Max(-4.8f, .1f - limit);
    float[] travel = new float[2];
    float windup = 0;
    for (int r = 0; r < 2; r++)
    {
        float dt = r == 0 ? 1 / 30f : 1 / 144f;
        Start(move, from0, 1);
        for (int i = 0; i < 600 && arena.Move == move; i++)
        {
            Step(dt);
            if (arena.Move == move && !Live()) windup = Mathf.Max(windup, Mathf.Abs(X() - from0));
        }
        travel[r] = X() - from0;
    }
    Check((windup < .001f || move == "DropKick") && travel[1] > .15f && Mathf.Abs(travel[0] - travel[1]) < .03f,
        $"{move} travels {travel[0]:F2} at 30 fps and {travel[1]:F2} at 144, windup {windup:F2}");

    // Sweep the start distance. A visible overlap must count, and a hit needs visible or limb reach.
    float limb = 0, farthest = 0;
    foreach (int s in clip.strikes)
        for (int f = s; f <= s + 1 && f < clip.frameCount; f++)
            limb = Mathf.Max(limb, (clip.frames[f].contact[0] - .5f) * 5.12f + travel[1] + (.22f + arena.dummy.size.x / 2) * Size);
    int misses = 0, multiple = 0, phantom = 0, tested = 0;
    foreach (int from in new[] { -1, 1 })
    for (float gap = 1.1f; gap < 5.6f; gap += .2f)
    {
        float x = post + from * gap * Size;
        if (Mathf.Abs(x) > limit) continue;
        Start(move, x);
        var seen = new bool[clip.strikes.Length];
        var landed = new int[clip.strikes.Length];
        int before = arena.Hits, counted = before;
        for (int i = 0; i < 600 && arena.Move == move; i++)
        {
            Step();
            int s = Array.IndexOf(clip.strikes, (int)Get("strikeAt"));
            if (s < 0) continue;
            if (arena.Hits > counted) { landed[s] += arena.Hits - counted; counted = arena.Hits; }
            if (arena.Move == move && Live() && arena.effects.Touches(arena.dummy, Vector2.zero, false, out _)) seen[s] = true;
        }
        tested++;
        for (int s = 0; s < landed.Length; s++)
        {
            if (seen[s] && landed[s] == 0) misses++;
            if (landed[s] > 1) multiple++;
        }
        if (arena.Hits > before) farthest = Mathf.Max(farthest, gap);
        if (arena.Hits > before && Array.IndexOf(seen, true) < 0 && gap * Size > limb) phantom++;
        Run(.4f, 0, .05f);
        if (Mathf.Abs(X() - post) < 1.05f * Size) stuck++;
    }
    Check(misses == 0 && multiple == 0 && phantom == 0,
        $"{move} hits from up to {farthest:F1} units, {misses} visible misses, {multiple} doubles, {phantom} unseen hits in {tested} starts");

    Start(move, post - 1.3f * Size);
    int near = arena.Hits;
    Until(() => arena.Move != move);
    Check(arena.Hits - near == clip.strikes.Length, $"{move} in range lands {arena.Hits - near} of {clip.strikes.Length}");
    // A slow machine may cross a whole strike in one frame.
    Start(move, post - 1.3f * Size);
    int slow = arena.Hits;
    for (int i = 0; i < 30 && arena.Move == move; i++) Step(.25f);
    Check(arena.Hits - slow == clip.strikes.Length && arena.Move != move,
        $"{move} at 4 fps lands {arena.Hits - slow} of {clip.strikes.Length}");

    if (move == "SlideSlash") continue;
    int tunnelled = 0;
    foreach (float gap in new[] { 1.1f, 1.8f, 2.6f })
    {
        Start(move, post - gap * Size);
        for (int i = 0; i < 30 && arena.Move == move; i++) { Step(.25f); if (X() > post) tunnelled++; }
    }
    Check(tunnelled == 0, $"{move} never tunnels through the post ({tunnelled})");
}
Check(stuck == 0, $"{stuck} swept moves leave Kage inside the post");

// Without the effects (none, disabled or hidden) the limb and blade sweeps land by themselves, and nothing throws.
var fx = arena.effects;
foreach (var (label, off, on) in new (string, Action, Action)[] {
    ("no", () => arena.effects = null, () => arena.effects = fx),
    ("disabled", () => fx.enabled = false, () => fx.enabled = true),
    ("hidden", () => fx.gameObject.SetActive(false), () => fx.gameObject.SetActive(true)) })
{
    var dry = new List<string>();
    string threw = null;
    off();
    try
    {
        foreach (string move in ids)
        {
            if (!clips.TryGetValue(move, out var clip) || clip.strikes.Length == 0) continue;
            Start(move, post - 1.3f * Size);
            int before = arena.Hits;
            Until(() => arena.Move != move);
            if (arena.Hits - before != clip.strikes.Length) dry.Add($"{move} {arena.Hits - before}/{clip.strikes.Length}");
        }
        // The rest of the fight carries on too: a jump, a landing, a guarded and an unguarded blow.
        Warp(post - 1.5f * Size);
        Press(Key.W);
        Run(1);
        Press(Key.T);
        Set("guardHeld", true);
        Press(Key.F);
        Until(() => (float)Get("train") <= 0);
        Warp(post - 1.5f * Size);
        Press(Key.T);
        Until(() => (float)Get("train") <= 0);
        if (arena.Move != SpriteClips.HitRecoil) dry.Add($"the training blow played {arena.Move}");
    }
    catch (Exception e) { threw = e.ToString(); }
    finally { on(); }
    Check(threw == null && dry.Count == 0, $"With {label} effects every strike lands {string.Join(", ", dry)} {threw}");
}

// Body separation: walk into the post from both sides, then try to stand in it.
foreach (int from in new[] { -1, 1 })
foreach (float dt in new[] { 1 / 60f, .25f })
{
    Warp(post + from * 2.5f * Size);
    float closest = 9;
    for (float t = 0; t < 3; t += dt) { Step(dt, -from); closest = Mathf.Min(closest, (X() - post) * from); }
    Run(.7f);
    float settled = (X() - post) * from;
    Check(closest > .8f * Size && settled > 1.05f * Size, $"Walking in from {from} at dt {dt:F3} stops at {closest:F2}, settles at {settled:F2}");
}
Warp(post);
float jumpiest = 0, last = X();
for (int i = 0; i < 60; i++) { Step(); jumpiest = Mathf.Max(jumpiest, Mathf.Abs(X() - last)); last = X(); }
Check(Mathf.Abs(X() - post) > 1.05f * Size && jumpiest < .4f * Size, $"Overlap eases apart, largest step {jumpiest:F2}");

// Rolls and slides pass through from contact and never strand Kage inside.
foreach (string move in new[] { "Roll", "SlideSlash" })
foreach (int from in new[] { -1, 1 })
foreach (float dt in new[] { 1 / 60f, .25f })
{
    Warp(post + from * 1.1f * Size);
    Begin(move, -from);
    Until(() => arena.Move != move, dt);
    float over = (X() - post) * -from;
    Run(.7f);
    Check(over > .3f && (X() - post) * -from > 1.05f * Size, $"{move} from {from} at dt {dt:F3} passes by {over:F2}");
}
int inside = 0, rolls = 0;
for (float gap = 1.1f; gap < 4.2f; gap += .1f, rolls++)
{
    Warp(post - gap * Size);
    Begin("Roll", 1);
    Until(() => arena.Move != "Roll");
    Run(.5f);
    if (Mathf.Abs(X() - post) < 1.05f * Size) inside++;
}
Check(inside == 0, $"{inside} of {rolls} roll distances end inside the post");

// Jump height, the jump buffer and frame rate.
float[] peaks = new float[2];
for (int r = 0; r < 2; r++)
{
    float dt = r == 0 ? 1 / 30f : 1 / 144f;
    Warp(-limit + .5f);
    Press(Key.W);
    for (int i = 0; i < 600 && (i < 2 || Y() > 0); i++) { Step(dt); peaks[r] = Mathf.Max(peaks[r], Y()); }
}
Check(peaks[1] > 1.55f * Size && peaks[1] < 1.65f * Size && Mathf.Abs(peaks[0] - peaks[1]) < .05f, $"Jump peaks {peaks[0]:F2} and {peaks[1]:F2}");
Warp(-limit + .5f);
Press(Key.W);
Run(.6f);
Press(Key.W);
Run(.15f);
Check(Y() > .2f, $"A jump pressed just before landing is kept, height {Y():F2}");

// Bindings, chains and modifiers.
string Next(Key key, int axis = 0, bool low = false)
{
    Set("down", low);
    Press(key, axis);
    Step(1 / 60f, axis);
    return arena.Move;
}
void Ripe()
{
    var clip = clips[arena.Move];
    Until(() => arena.Move != clip.id || arena.Frame >= clip.cancelFrame - 1);
}
void Chain(Key key, bool low, params string[] moves)
{
    Warp(post - 2 * Size);
    var got = new List<string> { Next(key, 0, low) };
    while (got.Count < moves.Length)
    {
        Ripe();
        Set("down", low);
        Press(key);
        string from = got[^1];
        Until(() => arena.Move != from);
        got.Add(arena.Move);
    }
    Check(string.Join(" ", got) == string.Join(" ", moves), $"{(low ? "S+" : "")}{key} chain: {string.Join(" ", got)}");
}
Chain(Key.J, false, "LightCut1", "LightCut2", "LightCut3", "LightCut1");
Chain(Key.L, false, "PalmStrike1", "PalmStrike2", "HighKick");
Chain(Key.L, true, "FrontKick", "SpinKick");
Warp(post - 2 * Size);
Next(Key.J);
Until(() => arena.Move == null);
Run(.3f);
string soon = Next(Key.J);
Until(() => arena.Move == null);
Run(.8f);
Check(soon == "LightCut2" && Next(Key.J) == "LightCut1", $"Chain survives a short pause ({soon}) and resets after a long one");
foreach (var (key, low, move) in new[] {
    (Key.J, true, "SlideSlash"), (Key.U, false, "HeavyOverhead"), (Key.K, false, "Thrust"), (Key.I, false, "SpinSlashHigh"),
    (Key.I, true, "LowSweepSpin"), (Key.O, false, "ShadowPalmBurst"), (Key.P, false, "PowerUp"), (Key.Space, false, "Roll") })
{
    Warp(post - 2 * Size);
    string got = Next(key, 0, low);
    Check(got == move, $"{(low ? "S+" : "")}{key} -> {got}");
}
Warp(post - 1.3f * Size);
int flurry = arena.Hits;
Next(Key.P);
bool flowed = Until(() => arena.Move == "SwordFlurry");
Until(() => arena.Move == null);
Check(flowed && arena.Hits - flurry == 3, $"PowerUp flows into SwordFlurry, {arena.Hits - flurry} hits");
foreach (var (key, move) in new[] { (Key.J, "AirDiveSlash"), (Key.L, "DropKick") })
{
    Warp(post - 2 * Size);
    Press(Key.W);
    Run(.2f);
    string got = Next(key);
    bool ended = Until(() => arena.Move == null);
    Check(got == move && ended && Y() == 0, $"Air {key} -> {got}, ends at height {Y():F2}");
}
foreach (var (key, low, move) in new[] { (Key.L, false, "DropKick"), (Key.J, true, "SlideSlash") })
{
    Warp(-limit + .5f);
    Run(.3f, 1);
    string got = Next(key, 1, low);
    Check(got == move, $"Running {(low ? "S+" : "")}{key} -> {got}");
}

// Cancel windows and the buffer.
Warp(post - 2 * Size);
Next(Key.J);
string rolled = Next(Key.Space);
Check(rolled == "Roll", $"Roll leaves a cut in its anticipation ({rolled})");
if (clips["LightCut1"].cancelFrame > 3.6f)
{
    Warp(post - 2 * Size);
    Next(Key.J);
    Press(Key.J);
    bool early = Until(() => arena.Move == "LightCut2" || arena.Move == null) && arena.Move == null;
    Check(early, "A press older than the buffer is dropped");
}
Warp(-limit + .5f);
Next(Key.J);
Until(() => arena.Move != "LightCut1", 1 / 60f, 1);
Check(arena.Move == null && X() > -limit + .5f, "Holding a direction breaks recovery");

// The training strike.
void Telegraphed(float gap) { Warp(post - gap * Size); Press(Key.T); }
void Contact(float dt = 1 / 60f) => Until(() => (float)Get("train") <= 0, dt);
foreach (float dt in new[] { 1 / 30f, 1 / 144f })
{
    Telegraphed(1.5f);
    Until(() => (float)Get("train") <= .055f, dt);
    Press(Key.F);
    Contact(dt);
    Check(arena.Move == "Parry", $"F just before contact parries at dt {dt:F3} ({arena.Move})");
    Telegraphed(1.5f);
    Set("guardHeld", true);
    Press(Key.F);
    float stood = X();
    Contact(dt);
    Run(.3f, 0, dt);
    Check(arena.Move == SpriteClips.Block && X() < stood - .1f, $"F held early blocks and slides back {stood - X():F2} ({arena.Move})");
}
Telegraphed(1.5f);
var blows = new List<string>();
for (int i = 0; i < 3; i++)
{
    if (i > 0) { Until(() => arena.Move == null); Set("x", post - 1.5f * Size); Press(Key.T); }
    Contact();
    blows.Add(arena.Move);
}
Run(1);
bool lying = arena.Move == SpriteClips.Death;
bool stoodUp = Until(() => arena.Move == null);
Set("x", post - 1.5f * Size);
Press(Key.T);
Contact();
bool spared = arena.Move == null; // Just up: the blow passes.
Run(1);
Press(Key.T);
Contact();
Check(string.Join(" ", blows) == $"{SpriteClips.HitRecoil} {SpriteClips.HitRecoil} {SpriteClips.Death}" && lying && stoodUp && spared &&
    arena.Move == SpriteClips.HitRecoil,
    $"Three blows: {string.Join(" ", blows)}, lying {lying}, up {stoodUp}, spared {spared}, then {arena.Move}");
Telegraphed(1.5f);
Until(() => (float)Get("train") <= .2f);
Press(Key.Space);
Contact();
Check(arena.Move == "Roll", $"Rolling avoids the strike ({arena.Move})");
Telegraphed(2.6f);
Contact();
Check(arena.Move == null, "Out of reach, the strike misses");

Warp(post - 1.6f * Size);
File.WriteAllText("Temp/kage-range-checks.txt", log + (all ? "ALL PASS\n" : "FAILURES\n"));
return log.ToString();
