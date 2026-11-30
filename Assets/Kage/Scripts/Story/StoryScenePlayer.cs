using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Applies a scene's staging cues to the stage (SAN-135): the stage world's <see cref="FightStager"/>, or a test's own. A cue may take time
    /// (a walk in): <see cref="Apply"/> returns the seconds the scene waits for it, and with <c>instant</c> it must finish at once (a skip).
    /// </summary>
    public interface IStoryStager
    {
        /// <summary>Stages <paramref name="cue"/> (a <see cref="StoryStepKind.Cue"/> step); returns how long the scene waits for it, 0 for none.</summary>
        float Apply(StoryStep cue, bool instant);
        /// <summary>The scene is over: give the camera back to play.</summary>
        void SceneOver();
        /// <summary>One rendered frame of staging (a walk that ends in a turn), <paramref name="dt"/> unscaled seconds.</summary>
        void Tick(float dt);
    }

    /// <summary>What the dialogue box shows now.</summary>
    public enum DialogueKind { Line, Video, Document, Staging }

    /// <summary>
    /// The dialogue box's view model (SAN-135): what the HUD draws for the running scene, read by the HUD and by tests. Kage's portrait is on
    /// the left and the other speaker's on the right; the side that speaks is lit and the other dimmed.
    /// </summary>
    public struct DialogueBoxView
    {
        public string sceneId;
        public DialogueKind kind;
        // ---- a line ----
        public string speakerId, speakerName;
        public bool speakerLeft;
        public SpeakerTextStyle style;
        /// <summary>The whole line, and how many of its characters have been revealed.</summary>
        public string text;
        public int shown;
        /// <summary>The stage direction, shown in italics; null for none.</summary>
        public string direction;
        /// <summary>The whole line is revealed: the continue marker shows.</summary>
        public bool lineDone;
        /// <summary>The speakers whose portraits stand on each side (null: an empty side).</summary>
        public string leftSpeaker, rightSpeaker;
        public bool leftLit, rightLit;
        // ---- a video placeholder ----
        public string caption;
        /// <summary>0..1 through the card's hold.</summary>
        public float videoProgress;
        // ---- a document (SAN-143): its words and caption reuse text and direction, its revealed part shown, the whole of it done as lineDone ----
        public string clue;
        /// <summary>What the document is drawn as; null when the stage's road has no such clue (the HUD draws plain paper).</summary>
        public ClueKind? clueKind;
        /// <summary>The clue's label on the road ("A broken recording").</summary>
        public string clueLabel;
        /// <summary>The waveform colour of a recording ("#rrggbb", from its speaker's machine), or null.</summary>
        public string documentColour;
        // ---- the controls, from the key bindings of the device used last ----
        public string advanceKey, skipKey;

        /// <summary>The revealed part of the line.</summary>
        public string Visible => text == null ? "" : text.Substring(0, Mathf.Clamp(shown, 0, text.Length));
    }

    /// <summary>
    /// Plays one story scene step by step (SAN-135). A line reveals quickly (<see cref="RevealPerSecond"/>); <see cref="Advance"/> (Confirm or
    /// Attack) finishes the reveal, or moves to the next step once it is done. A video placeholder holds its seconds, or until advanced. A cue
    /// is handed to the stager and the scene waits as long as the stager says. <see cref="Skip"/> applies every cue still to come at once, so
    /// the stage ends as the scene would have left it. No clock of its own: the owner passes unscaled time to <see cref="Update"/>.
    /// </summary>
    public sealed class StoryScenePlayer
    {
        /// <summary>Characters revealed per second: quick, so a line reads at once.</summary>
        public const float RevealPerSecond = 60f;
        /// <summary>A recording's line is typed out slowly, a letter's handwriting appears quickly (SAN-143).</summary>
        public const float RecordingTypePerSecond = 24f, DocumentRevealPerSecond = 80f;

        readonly StoryScript _script;
        readonly IStoryStager _stager;
        int _i = -1;
        float _t, _wait;
        string _left, _right;

        public StoryScene Scene { get; }
        public int StepIndex => _i;
        public StoryStep Step => _i >= 0 && _i < Scene.steps.Length ? Scene.steps[_i] : null;
        public bool Finished { get; private set; }
        public bool Skipped { get; private set; }

        public StoryScenePlayer(StoryScript script, StoryScene scene, IStoryStager stager)
        {
            _script = script;
            Scene = scene;
            _stager = stager;
            // the portraits stand from the first line: Kage on the left if he speaks at all, the first other speaker on the right
            foreach (var st in scene.steps)
            {
                if (st == null || st.kind != StoryStepKind.Line) continue;
                if (st.speaker == StoryScript.Kage) _left ??= st.speaker;
                else _right ??= st.speaker;
            }
            Next();
        }

        void Next()
        {
            while (true)
            {
                _i++;
                _t = 0f;
                if (_i >= Scene.steps.Length) { Finished = true; StoryVoice.Stop(); return; }
                var st = Scene.steps[_i];
                if (st == null) continue;
                if (st.kind == StoryStepKind.Cue)
                {
                    _wait = _stager != null ? Mathf.Max(0f, _stager.Apply(st, false)) : 0f;
                    if (_wait > 0f) return;
                    continue;
                }
                if (st.kind == StoryStepKind.Line && st.speaker != StoryScript.Kage) _right = st.speaker;
                // its recorded voice, when it has one (StoryVoice.cs): a line, or a recording found as a clue (a document its machine speaks)
                if (st.kind == StoryStepKind.Line || (st.kind == StoryStepKind.Document && st.speaker != null)) StoryVoice.Say(st.speaker, st.text);
                else StoryVoice.Stop();
                return;
            }
        }

        /// <summary>Advances by <paramref name="dt"/> unscaled seconds: the reveal, the video card's hold, a cue's wait.</summary>
        public void Update(float dt)
        {
            if (Finished) return;
            var st = Step;
            _t += Mathf.Max(0f, dt);
            switch (st.kind)
            {
                case StoryStepKind.Cue:
                    _wait -= dt;
                    if (_wait <= 0f) Next();
                    break;
                case StoryStepKind.Video:
                    if (_t >= st.seconds) Next();
                    break;
            }
        }

        int Length => Step != null && Step.text != null ? Step.text.Length : 0;
        int Shown => Mathf.Min(Length, Mathf.FloorToInt(_t * Rate));
        /// <summary>A line's reveal is done (and its continue marker shows), or a document's words are all out.</summary>
        public bool LineDone => Step != null && (Step.kind == StoryStepKind.Line || Step.kind == StoryStepKind.Document) && Shown >= Length;

        float Rate
        {
            get
            {
                if (Step == null || Step.kind != StoryStepKind.Document) return RevealPerSecond;
                return ClueKindOf(Step.clue) == ClueKind.Recording ? RecordingTypePerSecond : DocumentRevealPerSecond;
            }
        }

        /// <summary>What the clue <paramref name="clueId"/> of this scene's stage road is drawn as; null when the road has no such clue.</summary>
        ClueKind? ClueKindOf(string clueId) => ClueOf(clueId)?.Kind;

        StretchClue ClueOf(string clueId)
        {
            var clues = StretchData.FromId(Scene.stage)?.Clues;
            if (clues != null) foreach (var c in clues) if (c.Id == clueId) return c;
            return null;
        }

        /// <summary>Confirm or Attack: finishes the line's reveal, or moves on (a line once revealed, a video card, a document).</summary>
        public void Advance()
        {
            if (Finished) return;
            var st = Step;
            switch (st.kind)
            {
                case StoryStepKind.Line:
                case StoryStepKind.Document:
                    if (!LineDone) { _t = (Length + 1) / Rate; return; }
                    Next();
                    break;
                case StoryStepKind.Video:
                    Next();
                    break;
            }
        }

        /// <summary>Ends the scene now and applies its final staging: every cue not yet applied (and the one in progress) at once.</summary>
        public void Skip()
        {
            if (Finished) return;
            int from = _i;
            var st = Step;
            if (st != null && st.kind != StoryStepKind.Cue) from = _i + 1;      // a cue still waiting is finished at once too
            if (_stager != null) foreach (var cue in Scene.CuesFrom(from)) _stager.Apply(cue, true);
            _i = Scene.steps.Length;
            Finished = Skipped = true;
            StoryVoice.Stop();
        }

        /// <summary>The dialogue box for this moment, with the control keys of <paramref name="device"/>.</summary>
        public DialogueBoxView View(InputDeviceKind device)
        {
            var v = new DialogueBoxView
            {
                sceneId = Scene.id,
                leftSpeaker = _left,
                rightSpeaker = _right,
                advanceKey = KeyBindings.ShortLabel(GameAction.Confirm, device),
                skipKey = KeyBindings.ShortLabel(GameAction.SkipScene, device),
            };
            var st = Step;
            if (st == null) { v.kind = DialogueKind.Staging; return v; }
            switch (st.kind)
            {
                case StoryStepKind.Line:
                    var sp = _script.Speaker(st.speaker);
                    v.kind = DialogueKind.Line;
                    v.speakerId = st.speaker;
                    v.speakerName = sp != null ? sp.name : st.speaker;
                    v.speakerLeft = sp != null ? sp.Left : st.speaker == StoryScript.Kage;
                    v.style = sp != null ? sp.style : SpeakerTextStyle.Plain;
                    v.text = st.text ?? "";
                    v.shown = Shown;
                    v.direction = string.IsNullOrWhiteSpace(st.direction) ? null : st.direction;
                    v.lineDone = LineDone;
                    if (v.speakerLeft) v.leftSpeaker = st.speaker; else v.rightSpeaker = st.speaker;
                    v.leftLit = v.speakerLeft;
                    v.rightLit = !v.speakerLeft;
                    break;
                case StoryStepKind.Video:
                    v.kind = DialogueKind.Video;
                    v.caption = st.caption;
                    v.videoProgress = st.seconds > 0 ? Mathf.Clamp01(_t / (float)st.seconds) : 1f;
                    break;
                case StoryStepKind.Document:
                    var clue = ClueOf(st.clue);
                    var machine = _script.Speaker(st.speaker);
                    v.kind = DialogueKind.Document;
                    v.clue = st.clue;
                    v.clueKind = clue?.Kind;
                    v.clueLabel = clue?.Label;
                    v.documentColour = machine != null && machine.portrait != null && machine.portrait.kind == PortraitKind.Machine ? machine.portrait.colour : null;
                    v.text = st.text ?? "";
                    v.shown = Shown;
                    v.direction = string.IsNullOrWhiteSpace(st.direction) ? null : st.direction;
                    v.lineDone = LineDone;
                    break;
                default:
                    v.kind = DialogueKind.Staging;
                    break;
            }
            return v;
        }
    }
}
