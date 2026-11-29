using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Kage.Rules
{
    // The story script (SAN-133, SAN-135, ADR-0011): every story scene and fight line as plain data, apart from the code that plays them.
    // The text lives in Resources/Story/story_script.json, which the owner edits; this file only says what the data means and checks it.
    // Pure: it parses text and never reads a file (the runtime loads the asset, StoryScripts.Main).

    /// <summary>When a story scene plays in its stage (GLOSSARY: story scene).</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum StoryHook
    {
        /// <summary>After the title card, before play begins.</summary>
        Before,
        /// <summary>After play is won, before the results.</summary>
        After,
        /// <summary>On a road, when Kage reaches <see cref="StoryScene.at"/> metres outside an encounter (the Survivor at a road start, a clue, the Hollow meeting).</summary>
        Road,
        /// <summary>On a road, when the first wave of <see cref="StoryScene.encounter"/> has appeared and before it fights (the Hollow meeting).</summary>
        EncounterStart,
        /// <summary>On a road, when the last foe of <see cref="StoryScene.encounter"/> has fallen and its gate has opened (the Prologue's closing line).</summary>
        EncounterEnd,
        /// <summary>In a boss fight, when the boss enters <see cref="StoryScene.phase"/> (1 = phase 2, 2 = phase 3, 3 = final overload).</summary>
        Phase,
        /// <summary>On a road, an optional checkpoint NPC at <see cref="StoryScene.at"/> metres that Kage may choose to talk to outside an encounter.</summary>
        Optional,
    }

    /// <summary>What one step of a scene is.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum StoryStepKind
    {
        /// <summary>A speaker says <see cref="StoryStep.text"/>, with an optional stage direction shown in italics.</summary>
        Line,
        /// <summary>A staging cue (<see cref="StoryStep.cue"/>): a speaker moves or poses, the camera frames speakers, a prop changes.</summary>
        Cue,
        /// <summary>
        /// A clue's document opens (<see cref="StoryStep.clue"/>), drawn by the HUD as the object itself (SAN-143): <see cref="StoryStep.text"/>
        /// is what the object says (the recording's line, the letter), <see cref="StoryStep.speaker"/> the recording speaker whose waveform
        /// colour it takes, <see cref="StoryStep.direction"/> the caption under it. A scene with a document ends with Kage's lines.
        /// </summary>
        Document,
        /// <summary>A video placeholder: a black card with a one-line caption, held <see cref="StoryStep.seconds"/>.</summary>
        Video,
    }

    /// <summary>A staging cue (SAN-133: a speaker walks in, sits, kneels, turns or leaves; the camera frames speakers; a prop changes).</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum StagingCueKind
    {
        /// <summary><see cref="StoryStep.who"/> walks in to <see cref="StoryStep.x"/> (metres), facing <see cref="StoryStep.face"/> when given.</summary>
        Enter,
        /// <summary><see cref="StoryStep.who"/> walks out of the stage.</summary>
        Leave,
        Sit,
        Kneel,
        Stand,
        /// <summary><see cref="StoryStep.who"/> faces <see cref="StoryStep.face"/> (1 right, -1 left).</summary>
        Turn,
        /// <summary>The camera frames <see cref="StoryStep.speakers"/>; an empty list gives the camera back to play.</summary>
        Frame,
        /// <summary>The prop <see cref="StoryStep.prop"/> takes the state <see cref="StoryStep.state"/> (the gates open, the fire is put out).</summary>
        Prop,
    }

    /// <summary>How a speaker's text is drawn.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum SpeakerTextStyle
    {
        Plain,
        /// <summary>The tutorial Hollow: a broken whisper.</summary>
        Whisper,
        /// <summary>A recording: the voice of a machine.</summary>
        Recording,
        /// <summary>
        /// A voice over the radio (SAN-136 rework): the Survivor speaking through the old army set he gives Kage at the end of his first scene,
        /// from wherever he is. The speaker needn't stand in the stage; his portrait shows tinted, as heard over a wire.
        /// </summary>
        Radio,
    }

    /// <summary>Where a speaker's portrait comes from.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum PortraitKind
    {
        /// <summary>A head-and-shoulders render of the speaker's in-game rig (<see cref="StoryPortrait.character"/>) in a fixed pose.</summary>
        Rig,
        /// <summary>A painted card (<see cref="StoryPortrait.card"/>, a UI image): Raikon's.</summary>
        Card,
        /// <summary>A recording's machine and waveform, in <see cref="StoryPortrait.colour"/> (violet for the broken recording, gold for Takashi).</summary>
        Machine,
    }

    public sealed class StoryPortrait
    {
        public PortraitKind kind = PortraitKind.Rig;
        /// <summary>The character catalog id of a <see cref="PortraitKind.Rig"/> portrait.</summary>
        public string character;
        /// <summary>The UI image of a <see cref="PortraitKind.Card"/> portrait.</summary>
        public string card;
        /// <summary>The waveform colour of a <see cref="PortraitKind.Machine"/> portrait ("#rrggbb").</summary>
        public string colour;
    }

    /// <summary>Whoever says a line (GLOSSARY: speaker). A closed set, listed in the script.</summary>
    public sealed class StorySpeaker
    {
        public string id;
        /// <summary>The name on the dialogue box's name tab.</summary>
        public string name;
        public StoryPortrait portrait = new StoryPortrait();
        public SpeakerTextStyle style = SpeakerTextStyle.Plain;

        /// <summary>Kage's portrait is on the left of the dialogue box; every other speaker's is on the right.</summary>
        public bool Left => id == StoryScript.Kage;
    }

    /// <summary>One step of a scene. Which fields count depends on <see cref="kind"/>.</summary>
    public sealed class StoryStep
    {
        public StoryStepKind kind;

        // ---- a line ----
        public string speaker;
        public string text;
        /// <summary>The stage direction shown in italics with the line, or null.</summary>
        public string direction;

        // ---- a staging cue ----
        public StagingCueKind cue;
        /// <summary>The speaker the cue moves.</summary>
        public string who;
        /// <summary>Where an <see cref="StagingCueKind.Enter"/> ends, in metres from the stage's origin (a road's left end).</summary>
        public double? x;
        /// <summary>1 faces right, -1 left; 0 keeps the facing.</summary>
        public int face;
        /// <summary>The speakers a <see cref="StagingCueKind.Frame"/> cue frames.</summary>
        public string[] speakers;
        public string prop;
        public string state;

        // ---- a document (text, speaker and direction as above: what it says, whose waveform it takes, its caption) ----
        /// <summary>The clue whose document opens: an id on the scene's stage road (<see cref="StageRoad.Clues"/>).</summary>
        public string clue;

        // ---- a video placeholder ----
        public string caption;
        /// <summary>How long the card holds before the scene moves on.</summary>
        public double seconds = 4.0;

        public override string ToString()
        {
            switch (kind)
            {
                case StoryStepKind.Line: return speaker + ": " + text;
                case StoryStepKind.Cue: return "cue " + cue + " " + (who ?? "");
                case StoryStepKind.Document: return "document " + clue;
                default: return "video " + caption;
            }
        }
    }

    /// <summary>A story scene: an ordered list of steps, keyed by stage id and hook (GLOSSARY: story scene).</summary>
    public sealed class StoryScene
    {
        public string id;
        public string stage;
        public StoryHook hook;
        /// <summary>A <see cref="StoryHook.Road"/> scene's road position, in metres from the road's left end.</summary>
        public double at;
        /// <summary>The road's encounter (1-based, in road order) that an <see cref="StoryHook.EncounterStart"/> or <see cref="StoryHook.EncounterEnd"/> scene belongs to.</summary>
        public int encounter;
        /// <summary>The boss phase index (1 = phase 2, 2 = phase 3, 3 = phase 4) that a <see cref="StoryHook.Phase"/> scene plays on.</summary>
        public int phase;
        /// <summary>For an <see cref="StoryHook.Optional"/> checkpoint scene: the speaker id of the resting NPC standing/lying at <see cref="at"/> metres.</summary>
        public string npc;
        /// <summary>For an <see cref="StoryHook.Optional"/> checkpoint scene: initial pose ("lie", "rest", "sit", "crouch").</summary>
        public string pose;
        /// <summary>For an <see cref="StoryHook.Optional"/> checkpoint scene: short prompt label shown over the NPC.</summary>
        public string prompt;
        public StoryStep[] steps = new StoryStep[0];

        /// <summary>The scene's staging cues from step <paramref name="from"/> on, in order: what skipping the scene there still applies.</summary>
        public IEnumerable<StoryStep> CuesFrom(int from)
        {
            for (int i = Math.Max(0, from); i < steps.Length; i++)
                if (steps[i] != null && steps[i].kind == StoryStepKind.Cue) yield return steps[i];
        }
    }

    /// <summary>What starts a fight line.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum FightLineTrigger
    {
        /// <summary>The fight begins.</summary>
        Start,
        /// <summary>The foe starts the move <see cref="FightLine.move"/>.</summary>
        Move,
        /// <summary>The foe starts the ability <see cref="FightLine.ability"/>: one of its ability slots, named by the slot's ability id.</summary>
        Ability,
        /// <summary>The boss enters phase <see cref="FightLine.phase"/> (0 = the first).</summary>
        Phase,
    }

    /// <summary>
    /// A short line a sub-boss or the boss says during the fight (GLOSSARY: fight line). Held here with the scenes; the boss fight session says
    /// them (<c>FightLines</c>, SAN-140) and the HUD shows each as a popup over the speaker. <see cref="voice"/> is the place kept for its voice clip.
    /// </summary>
    public sealed class FightLine
    {
        /// <summary>The speaker who says it: a foe, whose character id is the speaker id ("raikon", "kuroe").</summary>
        public string speaker;
        public FightLineTrigger trigger;
        /// <summary>A <see cref="FightLineTrigger.Move"/> line's move id: any move the foe can start (an ability's, a follow-up, a counter's answer).</summary>
        public string move;
        /// <summary>An <see cref="FightLineTrigger.Ability"/> line's ability id (one of the foe's slots); the ability's move in every phase's version counts.</summary>
        public string ability;
        /// <summary>A <see cref="FightLineTrigger.Phase"/> line's phase (0 = the first; the screenplay's "phase 2" is 1).</summary>
        public int phase;
        public string text;
        /// <summary>Reserved voice clip id; null until voice exists.</summary>
        public string voice;
        /// <summary>The shortest time, in seconds, before the same line can play again.</summary>
        public double minGap = 8.0;
    }

    /// <summary>The whole story script: the speakers, every scene and every fight line.</summary>
    public sealed class StoryScript
    {
        /// <summary>Kage's speaker id.</summary>
        public const string Kage = "kage";

        public StorySpeaker[] speakers = new StorySpeaker[0];
        public StoryScene[] scenes = new StoryScene[0];
        public FightLine[] fightLines = new FightLine[0];

        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Error,     // a misspelt field is a mistake in the script, not something to ignore
        };

        /// <summary>Reads a script from its JSON text. Throws <see cref="FormatException"/> when the text isn't a script.</summary>
        public static StoryScript Parse(string json)
        {
            StoryScript s;
            try { s = JsonConvert.DeserializeObject<StoryScript>(json, Settings); }
            catch (JsonException e) { throw new FormatException("story script: " + e.Message, e); }
            if (s == null) throw new FormatException("story script: empty text");
            s.speakers = s.speakers ?? new StorySpeaker[0];
            s.scenes = s.scenes ?? new StoryScene[0];
            s.fightLines = s.fightLines ?? new FightLine[0];
            foreach (var sc in s.scenes) if (sc != null && sc.steps == null) sc.steps = new StoryStep[0];
            return s;
        }

        public StorySpeaker Speaker(string id)
        {
            foreach (var sp in speakers) if (sp != null && sp.id == id) return sp;
            return null;
        }

        public StoryScene Scene(string id)
        {
            foreach (var sc in scenes) if (sc != null && sc.id == id) return sc;
            return null;
        }

        /// <summary>The stage's scene for <paramref name="hook"/> (<see cref="StoryHook.Before"/> or <see cref="StoryHook.After"/>), or null.</summary>
        public StoryScene SceneFor(string stageId, StoryHook hook)
        {
            foreach (var sc in scenes) if (sc != null && sc.stage == stageId && sc.hook == hook) return sc;
            return null;
        }

        /// <summary>The scene that plays at <paramref name="hook"/> (<see cref="StoryHook.EncounterStart"/> or <see cref="StoryHook.EncounterEnd"/>) of the stage's <paramref name="encounter"/> (1-based), or null.</summary>
        public StoryScene EncounterScene(string stageId, StoryHook hook, int encounter)
        {
            foreach (var sc in scenes) if (sc != null && sc.stage == stageId && sc.hook == hook && sc.encounter == encounter) return sc;
            return null;
        }

        /// <summary>The road scene whose document opens the clue <paramref name="clueId"/> of the stage's road (SAN-143), or null: a clue's scene.</summary>
        public StoryScene ClueScene(string stageId, string clueId)
        {
            foreach (var sc in scenes)
            {
                if (sc == null || sc.stage != stageId || sc.hook != StoryHook.Road || sc.steps == null) continue;
                foreach (var st in sc.steps) if (st != null && st.kind == StoryStepKind.Document && st.clue == clueId) return sc;
            }
            return null;
        }

        /// <summary>The stage's road-position scenes, nearest the road's start first.</summary>
        public List<StoryScene> RoadScenes(string stageId)
        {
            var list = new List<StoryScene>();
            foreach (var sc in scenes) if (sc != null && sc.stage == stageId && sc.hook == StoryHook.Road) list.Add(sc);
            list.Sort((a, b) => a.at.CompareTo(b.at));
            return list;
        }

        /// <summary>The scene that plays when the stage's boss enters <paramref name="phase"/> (1 = phase 2, etc.), or null.</summary>
        public StoryScene PhaseScene(string stageId, int phase)
        {
            foreach (var sc in scenes) if (sc != null && sc.stage == stageId && sc.hook == StoryHook.Phase && sc.phase == phase) return sc;
            return null;
        }

        /// <summary>The stage's optional checkpoint NPC scenes, nearest the road's start first.</summary>
        public List<StoryScene> OptionalScenes(string stageId)
        {
            var list = new List<StoryScene>();
            foreach (var sc in scenes) if (sc != null && sc.stage == stageId && sc.hook == StoryHook.Optional) list.Add(sc);
            list.Sort((a, b) => a.at.CompareTo(b.at));
            return list;
        }

        /// <summary>
        /// The script's mistakes, one line each (empty when it is sound): every scene has a unique id, names a stage the campaign has and
        /// at most one scene per before/after hook; every step has what its kind needs; every speaker a line or a cue names exists; every
        /// speaker has a name and a portrait source; every fight line names a speaker, a trigger target and text.
        /// </summary>
        public List<string> Problems(Func<string, bool> stageExists = null, Func<string, int> encounterCount = null, Func<string, string, ClueKind?> clueKind = null)
        {
            stageExists = stageExists ?? (id => GameRules.Stage(id) != null);
            encounterCount = encounterCount ?? (id => StretchData.FromId(id)?.Encounters.Length ?? 0);
            clueKind = clueKind ?? ((stage, clue) =>
            {
                var clues = StretchData.FromId(stage)?.Clues;
                if (clues != null) foreach (var k in clues) if (k.Id == clue) return k.Kind;
                return (ClueKind?)null;
            });
            var p = new List<string>();
            var speakerIds = new HashSet<string>();
            foreach (var sp in speakers)
            {
                if (sp == null || string.IsNullOrEmpty(sp.id)) { p.Add("a speaker has no id"); continue; }
                if (!speakerIds.Add(sp.id)) p.Add($"speaker {sp.id}: listed twice");
                if (string.IsNullOrEmpty(sp.name)) p.Add($"speaker {sp.id}: no name");
                var pt = sp.portrait;
                if (pt == null) p.Add($"speaker {sp.id}: no portrait source");
                else if (pt.kind == PortraitKind.Rig && string.IsNullOrEmpty(pt.character)) p.Add($"speaker {sp.id}: a rig portrait names no character");
                else if (pt.kind == PortraitKind.Card && string.IsNullOrEmpty(pt.card)) p.Add($"speaker {sp.id}: a card portrait names no card");
                else if (pt.kind == PortraitKind.Machine && string.IsNullOrEmpty(pt.colour)) p.Add($"speaker {sp.id}: a machine portrait has no colour");
            }
            if (!speakerIds.Contains(Kage)) p.Add("the script has no Kage speaker");

            var sceneIds = new HashSet<string>();
            var hooks = new HashSet<string>();
            foreach (var sc in scenes)
            {
                if (sc == null || string.IsNullOrEmpty(sc.id)) { p.Add("a scene has no id"); continue; }
                string who = "scene " + sc.id;
                if (!sceneIds.Add(sc.id)) p.Add(who + ": the id is used twice");
                if (string.IsNullOrEmpty(sc.stage) || !stageExists(sc.stage)) p.Add($"{who}: no stage '{sc.stage}'");
                bool atEncounter = sc.hook == StoryHook.EncounterStart || sc.hook == StoryHook.EncounterEnd;
                bool atPhase = sc.hook == StoryHook.Phase;
                if (sc.hook != StoryHook.Road && sc.hook != StoryHook.Optional && !hooks.Add(sc.stage + "/" + sc.hook + (atEncounter ? "/" + sc.encounter : atPhase ? "/" + sc.phase : "")))
                    p.Add($"{who}: stage {sc.stage} already has a {sc.hook} scene" + (atEncounter ? $" for encounter {sc.encounter}" : atPhase ? $" for phase {sc.phase}" : ""));
                if (atEncounter)
                {
                    if (sc.encounter < 1) p.Add($"{who}: a {sc.hook} scene needs an encounter (1 or more)");
                    else if (!string.IsNullOrEmpty(sc.stage) && stageExists(sc.stage) && sc.encounter > encounterCount(sc.stage)) p.Add($"{who}: stage {sc.stage} has no encounter {sc.encounter}");
                }
                if (atPhase && sc.phase < 1) p.Add($"{who}: a phase scene needs a phase (1 or more)");
                if ((sc.hook == StoryHook.Road || sc.hook == StoryHook.Optional) && sc.at < 0) p.Add(who + ": a road position before the road's start");
                if (sc.hook == StoryHook.Optional && !speakerIds.Contains(sc.npc ?? "")) p.Add($"{who}: optional scene names no speaker '{sc.npc}'");
                if (sc.steps.Length == 0) p.Add(who + ": no steps");
                for (int i = 0; i < sc.steps.Length; i++)
                {
                    var st = sc.steps[i];
                    string at = $"{who} step {i + 1}";
                    if (st == null) { p.Add(at + ": empty"); continue; }
                    switch (st.kind)
                    {
                        case StoryStepKind.Line:
                            if (!speakerIds.Contains(st.speaker ?? "")) p.Add($"{at}: no speaker '{st.speaker}'");
                            if (string.IsNullOrWhiteSpace(st.text)) p.Add(at + ": a line with no text");
                            break;
                        case StoryStepKind.Cue:
                            if (st.cue == StagingCueKind.Frame)
                            {
                                foreach (var s in st.speakers ?? new string[0])
                                    if (!speakerIds.Contains(s ?? "")) p.Add($"{at}: frames no speaker '{s}'");
                            }
                            else if (st.cue == StagingCueKind.Prop)
                            {
                                if (string.IsNullOrEmpty(st.prop) || string.IsNullOrEmpty(st.state)) p.Add(at + ": a prop cue needs a prop and a state");
                            }
                            else if (!speakerIds.Contains(st.who ?? "")) p.Add($"{at}: moves no speaker '{st.who}'");
                            if (st.cue == StagingCueKind.Enter && !st.x.HasValue) p.Add(at + ": an enter cue needs x");
                            if (st.cue == StagingCueKind.Turn && st.face == 0) p.Add(at + ": a turn cue needs face 1 or -1");
                            break;
                        case StoryStepKind.Document:
                            if (string.IsNullOrEmpty(st.clue)) { p.Add(at + ": a document names no clue"); break; }
                            if (!string.IsNullOrEmpty(st.speaker) && !speakerIds.Contains(st.speaker)) p.Add($"{at}: the document's speaker '{st.speaker}' does not exist");
                            if (sc.hook != StoryHook.Road) p.Add($"{at}: a clue's document belongs to a road scene, not a {sc.hook} scene");
                            if (string.IsNullOrEmpty(sc.stage) || !stageExists(sc.stage)) break;
                            var kind = clueKind(sc.stage, st.clue);
                            if (!kind.HasValue) p.Add($"{at}: stage {sc.stage} has no clue '{st.clue}' on its road");
                            else if ((kind == ClueKind.Recording || kind == ClueKind.Letter) && string.IsNullOrWhiteSpace(st.text)) p.Add($"{at}: the {kind} document '{st.clue}' says nothing (no text)");
                            break;
                        case StoryStepKind.Video:
                            if (string.IsNullOrWhiteSpace(st.caption)) p.Add(at + ": a video placeholder with no caption");
                            if (st.seconds <= 0) p.Add(at + ": a video placeholder held for no time");
                            break;
                    }
                }
            }

            // a clue's scene ends with Kage's own lines: what he makes of it (SAN-133)
            foreach (var sc in scenes)
            {
                if (sc == null || string.IsNullOrEmpty(sc.id) || sc.steps == null) continue;
                bool hasDocument = false;
                StoryStep last = null;
                foreach (var st in sc.steps)
                {
                    if (st == null) continue;
                    if (st.kind == StoryStepKind.Document) hasDocument = true;
                    if (st.kind != StoryStepKind.Cue) last = st;
                }
                if (hasDocument && (last == null || last.kind != StoryStepKind.Line || last.speaker != Kage)) p.Add($"scene {sc.id}: a scene with a document must end with Kage's lines");
            }

            for (int i = 0; i < fightLines.Length; i++)
            {
                var fl = fightLines[i];
                string at = "fight line " + (i + 1);
                if (fl == null) { p.Add(at + ": empty"); continue; }
                if (!speakerIds.Contains(fl.speaker ?? "")) p.Add($"{at}: no speaker '{fl.speaker}'");
                if (string.IsNullOrWhiteSpace(fl.text)) p.Add(at + ": no text");
                if (fl.trigger == FightLineTrigger.Move && string.IsNullOrEmpty(fl.move)) p.Add(at + ": a move trigger names no move");
                if (fl.trigger == FightLineTrigger.Ability && string.IsNullOrEmpty(fl.ability)) p.Add(at + ": an ability trigger names no ability");
                if (fl.trigger == FightLineTrigger.Phase && fl.phase < 0) p.Add(at + ": a phase trigger before the first phase");
                if (fl.minGap < 0) p.Add(at + ": a negative gap");
            }
            return p;
        }

        /// <summary>The fight lines <paramref name="speaker"/> says, in script order.</summary>
        public List<FightLine> FightLinesOf(string speaker)
        {
            var list = new List<FightLine>();
            foreach (var fl in fightLines) if (fl != null && fl.speaker == speaker) list.Add(fl);
            return list;
        }

        /// <summary>
        /// Script integrity of the fight lines against their foes (SAN-140): every line's speaker is a foe that <paramref name="foeOf"/> knows,
        /// and every trigger names a real ability, move or phase of that foe (an ability some phase enables, so the line can be said).
        /// <paramref name="foeOf"/> describes the foe a speaker id names, or returns null when the speaker fights nobody; the runtime gives the
        /// character catalog's (<c>FightLines.FoeOf</c>).
        /// </summary>
        public List<string> FightLineProblems(Func<string, FightLineFoe> foeOf)
        {
            var p = new List<string>();
            for (int i = 0; i < fightLines.Length; i++)
            {
                var fl = fightLines[i];
                if (fl == null) continue;
                string at = $"fight line {i + 1} ({fl.speaker} {fl.trigger})";
                var foe = foeOf(fl.speaker);
                if (foe == null) { p.Add($"{at}: '{fl.speaker}' is no foe"); continue; }
                switch (fl.trigger)
                {
                    case FightLineTrigger.Ability:
                        if (foe.abilities == null || Array.IndexOf(foe.abilities, fl.ability) < 0) p.Add($"{at}: {fl.speaker} has no ability '{fl.ability}'");
                        else if (foe.unused != null && foe.unused.Contains(fl.ability)) p.Add($"{at}: no phase of {fl.speaker} enables '{fl.ability}', so the line is never said");
                        break;
                    case FightLineTrigger.Move:
                        if (foe.moves == null || !foe.moves.Contains(fl.move ?? "")) p.Add($"{at}: {fl.speaker} has no move '{fl.move}'");
                        break;
                    case FightLineTrigger.Phase:
                        if (fl.phase < 0 || fl.phase >= foe.phases) p.Add($"{at}: {fl.speaker} has no phase {fl.phase} (its fight has {foe.phases})");
                        break;
                }
            }
            return p;
        }
    }

    /// <summary>What a fight line's foe can do, as the integrity check sees it: its ability slots, every move it can start, its phases.</summary>
    public sealed class FightLineFoe
    {
        /// <summary>The ability ids of its slots, in slot order.</summary>
        public string[] abilities = new string[0];
        /// <summary>Slots no phase enables (a boss keeps old slots it no longer uses): a line on one would never be said.</summary>
        public HashSet<string> unused = new HashSet<string>();
        /// <summary>Every move id it can start.</summary>
        public HashSet<string> moves = new HashSet<string>();
        /// <summary>How many phases its fight has (1 for a foe without boss phases).</summary>
        public int phases = 1;
    }

    // Story scenes and the save (SAN-135, ADR-0009; SAN-141 rework, ADR-0011): the save keeps the ids of the scenes the player has seen
    // (`seenScenes`, a JS save field), but a scene plays again on every visit to its stage, so a revisit shows its dialogue again; it can
    // always be skipped. An older save without the field loads with none seen (NormalizeSave).
    public static partial class GameRules
    {
        /// <summary>True when the scene has been seen (ended or skipped) on this save.</summary>
        public static bool IsSceneSeen(SaveData save, string sceneId)
        {
            bool seen;
            return save != null && save.seenScenes != null && sceneId != null && save.seenScenes.TryGetValue(sceneId, out seen) && seen;
        }

        /// <summary>A scene plays on every visit to its stage, seen before or not (the owner, SAN-141: a revisit shows the dialogue again).</summary>
        public static bool ScenePlays(SaveData save, string sceneId) => sceneId != null;

        /// <summary>Marks the scene seen. Returns false when it already was (nothing changed).</summary>
        public static bool MarkSceneSeen(SaveData save, string sceneId)
        {
            if (save == null || string.IsNullOrEmpty(sceneId) || IsSceneSeen(save, sceneId)) return false;
            if (save.seenScenes == null) save.seenScenes = new Dictionary<string, bool>();
            save.seenScenes[sceneId] = true;
            return true;
        }
    }
}
