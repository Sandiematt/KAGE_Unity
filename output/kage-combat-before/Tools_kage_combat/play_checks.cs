// Run once from a fresh Prototype Play Mode session with unity command script eval --file.
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena || arena.Hits != 0)
    throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const string report = "Temp/kage-play-checks.txt";
File.WriteAllText(report, "");
void Check(bool ok, string label)
{
    File.AppendAllText(report, (ok ? "PASS " : "FAIL ") + label + "\n");
}
IEnumerator Run()
{
    var device = InputSystem.AddDevice<Keyboard>();
    try
    {
        var block = new MaterialPropertyBlock();
        var core = arena.effects.transform.Find("Bloom core").GetComponent<MeshRenderer>();
        var keys = new[] { Key.J, Key.J, Key.J, Key.K, Key.L, Key.L, Key.L, Key.W, Key.J,
                           Key.Space, Key.LeftShift, Key.A, Key.D };
        var moves = new[] { "Horizontal", "Shield", "SwordFight", "Thrust", "Boxing", "Martelo",
                            "Chapa", null, "Air", "Roll", "Roll", null, null };
        for (int i = 0; i < keys.Length; i++)
        {
            int hits = arena.Hits;
            var start = arena.player.transform.position;
            InputSystem.QueueStateEvent(device, new KeyboardState(keys[i]));
            yield return null;
            if (i >= 11) yield return new WaitForSecondsRealtime(.13f);
            InputSystem.QueueStateEvent(device, new KeyboardState());
            if (keys[i] == Key.W) yield return new WaitForSecondsRealtime(.12f);
            var pos = arena.player.transform.position;
            if (i >= 11)
                Check(arena.player.sprite.name.StartsWith("Stride") &&
                      (i == 11 ? pos.x < start.x : pos.x > start.x), keys[i] + " movement");
            else if (keys[i] == Key.W) Check(pos.y > 0, "Jump");
            else Check(arena.Move == moves[i], keys[i] + " -> " + moves[i]);

            int flash = 0, stopped = 0;
            float lastAge = -1, stop = 0;
            bool animated = true;
            float deadline = Time.realtimeSinceStartup + 2;
            while (arena.Move != null && Time.realtimeSinceStartup < deadline)
            {
                arena.effects.target.GetPropertyBlock(block);
                if (block.GetFloat("_Flash") == 1) flash++;
                if (arena.effects.FreezeRemaining > 0)
                {
                    stopped++;
                    stop = Mathf.Max(stop, arena.effects.FreezeRemaining);
                    core.GetPropertyBlock(block);
                    float age = block.GetFloat("_Age");
                    animated &= core.enabled && age > lastAge && arena.Frame == 4;
                    lastAge = age;
                }
                yield return null;
            }
            if (i < 7 || i == 8)
            {
                Check(arena.Hits == hits + 1 && flash == 3, moves[i] + " one hit, " + flash + " white frames");
                Check(animated && stopped > 1 && Mathf.Approximately(stop,.06f),
                      $"FX advancing across {stopped} frozen frames, {stop * 1000} ms stop");
            }
            else if (i == 9 || i == 10)
                Check(arena.Hits == hits && Mathf.Abs(arena.player.transform.position.x - start.x) > 2,
                    "Roll travels without hitting");
            yield return null;
        }
        Check(arena.Hits == 8, "Eight contacts");
        File.AppendAllText(report, "DONE\n");
    }
    finally { InputSystem.RemoveDevice(device); }
}
arena.StartCoroutine(Run());
