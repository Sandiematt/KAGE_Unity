// Run once from a fresh Prototype Play Mode session with unity command script eval --file.
// Drives the real keyboard. The report ends in DONE. It runs the game in exact 1/60 s frames,
// because the Editor slows Play mode down while nobody uses the PC.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Kage;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena || arena.Hits != 0)
    throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
var type = typeof(CombatArena);
object Get(string n) => type.GetField(n, Any).GetValue(arena);
var warp = type.GetMethod("Warp", Any);
var clips = (Dictionary<string, SpriteClip>)Get("clips");
float post = ((Vector3)Get("rest")).x;
const string report = "Temp/kage-play-checks.txt";
File.WriteAllText(report, "");
bool all = true;
const float Size = CombatArena.Size; // Distances below are for Size 1.
void Check(bool ok, string label)
{
    all &= ok;
    File.AppendAllText(report, (ok ? "PASS " : "FAIL ") + label + "\n");
}

Keyboard device = null;
float now = 0;
bool rendered = false;
var block = new MaterialPropertyBlock();
MeshRenderer core = null;
// What the last Watch saw.
var seen = new List<string>();
int white = 0, frozenFrames = 0;
float longestStop = 0;
bool animated = true;

// Sent at the start of the next game frame.
KeyboardState? pending = null;
void Keys(params Key[] keys) => pending = new KeyboardState(keys);
string Shown() => arena.player.sprite.name.Split('_')[0];
float X() => arena.player.transform.position.x;
float Y() => arena.player.transform.position.y;
float Train() => (float)Get("train");

// Game time, not wall time.
IEnumerator Pause(float seconds)
{
    float until = now + seconds;
    while (now < until) yield return null;
}

IEnumerator Place(float gap)
{
    Keys();
    yield return null;
    warp.Invoke(arena, new object[] { post - gap * Size });
    seen.Clear();
    white = frozenFrames = 0;
    longestStop = 0;
    animated = true;
    yield return null;
}

// Follow the arena until done, noting each move, white frame and frozen frame.
IEnumerator Watch(Func<bool> done, float seconds = 3)
{
    float deadline = now + seconds, lastAge = -1;
    int held = 0;
    while (!done() && now < deadline)
    {
        if (arena.Move != null && (seen.Count == 0 || seen[^1] != arena.Move)) seen.Add(arena.Move);
        arena.effects.target.GetPropertyBlock(block);
        if (block.GetFloat("_Flash") == 1) white++;
        if (arena.effects.FreezeRemaining > 0)
        {
            frozenFrames++;
            longestStop = Mathf.Max(longestStop, arena.effects.FreezeRemaining);
            core.GetPropertyBlock(block);
            float age = block.GetFloat("_Age");
            // The first frozen frame sets what the next ones are compared with.
            if (lastAge >= 0) animated &= core.enabled && age > lastAge && arena.Frame == held;
            lastAge = age;
            held = arena.Frame;
        }
        else lastAge = -1;
        yield return null;
    }
}

IEnumerator Tap(params Key[] keys)
{
    Keys(keys);
    yield return null;
}

void Struck(string label, int before, int hits)
{
    Check(arena.Hits == before + hits && white == 3 * hits,
        $"{label}: {arena.Hits - before} of {hits} hits, {white} white frames");
    Check(animated && frozenFrames > hits && longestStop > .05f && longestStop < .0601f,
        $"{label}: FX advancing across {frozenFrames} frozen frames, {longestStop * 1000:F0} ms stop");
}

// One move from a key press to its end.
IEnumerator Attack(string move, float gap, params Key[] keys)
{
    yield return Place(gap);
    int before = arena.Hits;
    Keys(keys);
    yield return null;
    Keys();
    yield return Watch(() => seen.Count > 0 && arena.Move == null);
    string label = $"{string.Join("+", keys)} -> {move}";
    Check(seen.Count > 0 && seen[0] == move, $"{label} (played {string.Join(" ", seen)})");
    Struck(label, before, clips[move].strikes.Length);
}

// Tap again just before each cancel frame.
IEnumerator Chain(string label, Key[] keys, params string[] moves)
{
    yield return Place(1.3f);
    int before = arena.Hits;
    yield return Tap(keys);
    foreach (string move in moves)
    {
        int cancel = clips[move].cancelFrame;
        Keys(Array.IndexOf(keys, Key.S) >= 0 ? new[] { Key.S } : new Key[0]);
        yield return Watch(() => arena.Move == move && arena.Frame >= cancel - 1);
        if (move != moves[^1]) yield return Tap(keys);
    }
    Keys();
    yield return Watch(() => arena.Move == null);
    Check(string.Join(" ", seen) == string.Join(" ", moves), $"{label} chain played {string.Join(" ", seen)}");
    Struck(label + " chain", before, moves.Length);
}

// A modifier that needs a jump or a run first.
IEnumerator After(string label, string move, float gap, Key lead, float wait, params Key[] keys)
{
    yield return Place(gap);
    int before = arena.Hits;
    yield return Tap(lead);
    if (lead == Key.W) Keys();
    yield return Pause(wait);
    yield return Tap(keys);
    Keys();
    yield return Watch(() => seen.Count > 0 && arena.Move == null);
    Check(seen.Count > 0 && seen[0] == move && Y() == 0, $"{label} -> {string.Join(" ", seen)}, ends at height {Y():F2}");
    Struck(label, before, 1);
}

IEnumerator Telegraph(float pressAt, Key key)
{
    yield return Place(1.5f);
    yield return Tap(Key.T);
    Keys();
    yield return Watch(() => Train() > 0);
    yield return Watch(() => Train() <= pressAt);
    Keys(key);
}

IEnumerator Run()
{
    device = InputSystem.AddDevice<Keyboard>();
    try
    {
        core = arena.effects.transform.Find("Bloom core").GetComponent<MeshRenderer>();

        // Locomotion.
        foreach (var (key, way) in new[] { (Key.A, -1), (Key.D, 1) })
        {
            yield return Place(3);
            float from = X();
            Keys(key);
            yield return Pause(.2f);
            Check(Shown() == "Run" && (X() - from) * way > .4f, $"{key} runs ({Shown()}, {X() - from:F2})");
        }
        yield return Place(3);
        float still = X();
        Keys(Key.S, Key.D);
        yield return Pause(.15f);
        Check(Shown() == "Crouch" && Mathf.Abs(X() - still) < .01f, $"S crouches in place ({Shown()})");
        yield return Place(3);
        yield return Tap(Key.W);
        Keys();
        float peak = 0;
        yield return Watch(() => { peak = Mathf.Max(peak, Y()); return peak > .5f && Y() == 0; });
        Check(peak > 1.4f * Size && peak < 1.7f * Size && Y() == 0, $"W jumps {peak:F2} and lands");
        foreach (var key in new[] { Key.Space, Key.LeftShift, Key.RightShift })
        {
            yield return Place(1.3f);
            int before = arena.Hits;
            float from = X();
            yield return Tap(key);
            Keys();
            yield return Watch(() => seen.Count > 0 && arena.Move == null);
            Check(seen.Count == 1 && seen[0] == "Roll" && arena.Hits == before && X() - from > 2.2f * Size,
                $"{key} rolls {X() - from:F2} units through the post");
        }

        // Guard and the F1 list.
        yield return Place(3);
        Keys(Key.F);
        yield return Pause(.6f);
        Check(arena.Move == SpriteClips.Block, $"F held guards ({arena.Move})");
        Keys();
        yield return Watch(() => arena.Move == null, .5f);
        Check(arena.Move == null, "Releasing F leaves the guard");
        rendered = true; // The HUD reads F1 in its own Update.
        bool open = arena.hud.MovesOpen;
        yield return Tap(Key.F1);
        Keys();
        yield return null;
        bool flipped = arena.hud.MovesOpen != open;
        yield return Tap(Key.F1);
        Keys();
        yield return null;
        Check(flipped && arena.hud.MovesOpen == open, "F1 opens and closes the move list");
        rendered = false;

        // Single presses.
        yield return Attack("HeavyOverhead", 1.3f, Key.U);
        yield return Attack("Thrust", 1.8f, Key.K);
        yield return Attack("SpinSlashHigh", 1.3f, Key.I);
        yield return Attack("LowSweepSpin", 1.3f, Key.S, Key.I);
        yield return Attack("SlideSlash", 1.5f, Key.S, Key.J);
        yield return Attack("ShadowPalmBurst", 1.3f, Key.O);

        // The hits don't hang on the effects. Disabled, not hidden: this run is a coroutine on their object.
        yield return Place(1.3f);
        int bare = arena.Hits;
        arena.effects.enabled = false;
        yield return Tap(Key.J);
        Keys();
        yield return Watch(() => seen.Count > 0 && arena.Move == null);
        arena.effects.enabled = true;
        Check(arena.Hits == bare + 1 && arena.effects.FreezeRemaining == 0, $"J with the effects off lands {arena.Hits - bare} of 1 hit");

        // Chains.
        yield return Chain("J", new[] { Key.J }, "LightCut1", "LightCut2", "LightCut3");
        yield return Chain("L", new[] { Key.L }, "PalmStrike1", "PalmStrike2", "HighKick");
        yield return Chain("S+L", new[] { Key.S, Key.L }, "FrontKick", "SpinKick");

        // Air and running modifiers.
        yield return After("Air J", "AirDiveSlash", 1.5f, Key.W, .2f, Key.J);
        yield return After("Air L", "DropKick", 2, Key.W, .15f, Key.L);
        yield return After("Run + L", "DropKick", 3.8f, Key.D, .3f, Key.D, Key.L);
        yield return After("Run + S + J", "SlideSlash", 3, Key.D, .3f, Key.D, Key.S, Key.J);

        // Holding J.
        yield return Place(1.3f);
        int held = arena.Hits;
        Keys(Key.J);
        yield return Watch(() => arena.Move == "HeavyOverhead", 1.5f);
        Keys();
        yield return Watch(() => arena.Move == null);
        Check(seen.Count == 2 && seen[0] == "LightCut1" && seen[1] == "HeavyOverhead",
            $"Holding J played {string.Join(" ", seen)}");
        Check(arena.Hits > held, $"Holding J lands {arena.Hits - held} hits");

        // Special.
        yield return Place(1.3f);
        int special = arena.Hits;
        yield return Tap(Key.P);
        Keys();
        yield return Watch(() => seen.Count > 1 && arena.Move == null, 5);
        Check(string.Join(" ", seen) == "PowerUp SwordFlurry", $"P played {string.Join(" ", seen)}");
        Struck("Sword flurry", special, 3);

        // The training strike.
        yield return Telegraph(.06f, Key.F);
        yield return Watch(() => Train() <= 0);
        yield return null;
        Keys();
        Check(arena.Move == "Parry", $"T then a late F parries ({arena.Move})");
        yield return Telegraph(.4f, Key.F);
        float stood = X();
        yield return Watch(() => Train() <= 0);
        yield return Pause(.25f);
        Check(arena.Move == SpriteClips.Block && X() < stood - .1f, $"T with F held blocks ({arena.Move}, {stood - X():F2} back)");
        Keys();
        var blows = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            yield return Watch(() => arena.Move == null);
            // Stay inside the dummy's reach without clearing the count.
            type.GetField("x", Any).SetValue(arena, post - 1.5f * Size);
            yield return Tap(Key.T);
            Keys();
            yield return Watch(() => Train() > 0);
            yield return Watch(() => Train() <= 0);
            yield return null;
            blows.Add(arena.Move);
        }
        Check(string.Join(" ", blows) == $"{SpriteClips.HitRecoil} {SpriteClips.HitRecoil} {SpriteClips.Death}", $"Three unblocked strikes: {string.Join(" ", blows)}");
        float fell = now;
        yield return Watch(() => arena.Move == null, 5);
        Check(arena.Move == null && now - fell > 1.2f,
            $"Kage stands up after {now - fell:F1} s");

        warp.Invoke(arena, new object[] { post - 1.6f * Size });
        File.AppendAllText(report, all ? "ALL PASS\n" : "FAILURES\n");
        File.AppendAllText(report, "DONE\n");
    }
    finally
    {
        InputSystem.RemoveDevice(device);
        arena.enabled = true;
    }
}
// Runs Run and what it nests. Each yield return null is one game frame. Unity renders one too
// while a flash or hitstop is on, or while a case asks for it.
IEnumerator Drive()
{
    var stack = new Stack<IEnumerator>();
    stack.Push(Run());
    var frame = type.GetMethod("Step", Any);
    while (stack.Count > 0)
    {
        if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
        if (stack.Peek().Current is IEnumerator nested) { stack.Push(nested); continue; }
        if (pending is KeyboardState state) InputSystem.QueueStateEvent(device, state);
        pending = null;
        if (rendered) { yield return null; continue; }
        InputSystem.Update();
        now += 1 / 60f;
        frame.Invoke(arena, new object[] { 1 / 60f });
        arena.effects.target.GetPropertyBlock(block);
        if (block.GetFloat("_Flash") == 1 || arena.effects.FreezeRemaining > 0) yield return null;
    }
}
arena.enabled = false;
arena.effects.StartCoroutine(Drive());
