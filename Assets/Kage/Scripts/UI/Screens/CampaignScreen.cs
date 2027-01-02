using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The campaign map (JS "Campaign Screen", wonder.css .cp-*): the chapter rail, the open chapter's stages on the serpentine
    /// path with locked / open / cleared taken from the save, the stage card and, for the act boss, its art card. What it shows
    /// comes from <see cref="CampaignView"/>.
    /// </summary>
    public sealed class CampaignScreen : FlowPanel
    {
        /// <summary>The height of the upper nodes of the map's two zigzags.</summary>
        const float UpperY = 245f, LowerY = 535f;

        // the node positions on the map (panel px), used in stage order
        static readonly Vector2[] Slots =
        {
            new Vector2(80, UpperY), new Vector2(200, 318), new Vector2(320, UpperY), new Vector2(440, 318), new Vector2(560, UpperY),
            new Vector2(440, LowerY), new Vector2(320, 612), new Vector2(200, LowerY), new Vector2(92, 612),
        };

        // Each row starts with a pair of checkpoints. The elbows have their own lanes outside the names.
        const int FortressColumns = 5;
        static readonly Vector2[] FortressSlots =
        {
            new Vector2(84, 254), new Vector2(214, 298), new Vector2(340, 254), new Vector2(466, 298), new Vector2(596, 254),
            new Vector2(596, 422), new Vector2(466, 466), new Vector2(340, 422), new Vector2(214, 466), new Vector2(84, 422),
            new Vector2(84, 590), new Vector2(214, 620), new Vector2(340, 590), new Vector2(556, 630),
        };

        // Four across, with names on the same side of each column on all three passes.
        static readonly Vector2[] HollowSlots =
        {
            new Vector2(100, 250), new Vector2(260, 290), new Vector2(420, 250), new Vector2(580, 290),
            new Vector2(580, 450), new Vector2(420, 410), new Vector2(260, 450), new Vector2(100, 410),
            new Vector2(100, 570), new Vector2(260, 610), new Vector2(420, 570), new Vector2(580, 610),
        };

        /// <summary>The upper nodes of each zigzag carry their name above them: the road leaves them downward, and a name under them had it running through.</summary>
        static bool NameAbove(Vector2 slot) { return Mathf.Approximately(slot.y, UpperY) || Mathf.Approximately(slot.y, LowerY); }

        // Act II follows the owner's reference sheet (2026-12-06): a slimmer rail and map, the keys a little lower
        ActLook look;
        bool actTwo => look == ActLook.Sakura;
        bool hollow => look == ActLook.HollowPoint;
        bool daylightMap => look == ActLook.Fortress || hollow;
        Color CardAccent => daylightMap ? look.Accent : Ui.Acc;
        Color CardHot => daylightMap ? look.Accent : Ui.Coral;
        Color CardGold => daylightMap ? look.Banner : Ui.Gold;
        Color CardEdge => daylightMap ? look.Accent : Ui.Gold;
        Color CardDim => daylightMap ? Ui.A(look.Accent, 0.72f) : Ui.GoldDim;
        Color CardInk => daylightMap ? look.Moon : Ui.Bone;
        Color CardSub => hollow ? Ui.Hex("#d8c6ec") : daylightMap ? Ui.Hex("#d6c79c") : Ui.Muted;
        UiParts.BrushTheme CardButtonTheme => daylightMap ? UiParts.BrushTheme.Gold : UiParts.BrushTheme.Crimson;
        float RailX { get { return actTwo ? 32f : 40f; } }
        float RailY { get { return actTwo ? 125f : 124f; } }
        float RailW { get { return actTwo ? 332f : 340f; } }
        float RailH => 76f;
        float RailStep => actTwo ? 86f : 84f;
        float MapX { get { return actTwo ? 394f : 410f; } }
        float MapY { get { return actTwo ? 125f : 124f; } }
        float MapW { get { return actTwo ? 660f : 680f; } }
        float MapH { get { return actTwo ? 721f : 736f; } }

        // what the last build showed: the rail rises when the screen opens, the map's nodes pop when the chapter changes, the card rises when the stage does
        string builtChapter, builtStage;
        bool enterAll, enterMap, enterCard;
        int chapterIndex;

        // the stage whose card the player opened by clicking its tile: hovering or moving the focus over a tile never opens it
        string openCard;
        bool CardShown { get { return openCard != null && openCard == C.SelectedStage; } }

        // the open sub-boss card's foe, a picture taken in a studio of his own (which rests when the map shows no sub-boss card)
        ProfileKage foe;
        // the same for the open stage card's location, in the card's top
        ProfileKage place;

        // The parts that opening a card changes, so that it need not build the map again: the card's column, the key hints, and each node's gold.
        RectTransform cardColumn, keysHolder;
        readonly List<(string id, NavItem item, Action<bool> select)> nodes = new List<(string, NavItem, Action<bool>)>();
        // what the map was built from besides the selected stage
        string builtFor;

        public CampaignScreen(GameFlow flow, RectTransform stage) : base(flow, stage, "Campaign") { }

        protected override string DefaultFocus { get { return "node:" + C.SelectedStage; } }

        string ChapterOfSelected()
        {
            var st = GameRules.Stage(C.SelectedStage);
            return st != null ? st.Chapter : GameRules.Chapters[0].Id;
        }

        public override bool Handle(MenuCommand cmd)
        {
            if (Unlocking) { unlock.Press(); return true; }
            if (cmd == MenuCommand.Back && CardShown)       // Esc first closes the open card, then leaves the map
            {
                openCard = null;
                if (!Reselect("node:" + C.SelectedStage)) Rebuild("node:" + C.SelectedStage);
                return true;
            }
            if (cmd == MenuCommand.Prev || cmd == MenuCommand.Next)
            {
                var chapters = GameRules.Chapters;
                int i = System.Array.FindIndex(chapters, c => c.Id == ChapterOfSelected());
                int j = Mathf.Clamp(i + (cmd == MenuCommand.Next ? 1 : -1), 0, chapters.Length - 1);
                if (j != i) PickChapter(chapters[j].Id);
                return true;
            }
            if (daylightMap && Nav.Focus != null && MoveOnRoad(cmd)) return true;
            return base.Handle(cmd);
        }

        // Up/down traverse the whole road in order. Left/right follow the visible row, including the two bends.
        bool MoveOnRoad(MenuCommand cmd)
        {
            if (cmd != MenuCommand.Left && cmd != MenuCommand.Right && cmd != MenuCommand.Up && cmd != MenuCommand.Down) return false;
            string key = Nav.Focus.key;
            if ((key == "fight" && (cmd == MenuCommand.Left || cmd == MenuCommand.Up)) ||
                (key.StartsWith("chapter:", StringComparison.Ordinal) && cmd == MenuCommand.Right))
            {
                Nav.SetFocus(DefaultFocus);
                return true;
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].item != Nav.Focus) continue;
                int step = cmd == MenuCommand.Up || cmd == MenuCommand.Left ? -1 : 1;
                if ((cmd == MenuCommand.Left || cmd == MenuCommand.Right) && i / (hollow ? 4 : FortressColumns) == 1) step = -step;
                int next = i + step;
                if (next < 0) Nav.SetFocus("chapter:" + builtChapter);
                else if (next < nodes.Count) Nav.FocusOn(nodes[next].item, true);
                else if (!FocusFight()) Nav.FocusOn(nodes[0].item, true);
                return true;
            }
            return false;
        }

        bool FocusFight()
        {
            foreach (var item in Nav.Items)
                if (item != null && item.key == "fight" && item.interactable) { Nav.FocusOn(item, true); return true; }
            return false;
        }

        void PickChapter(string id)
        {
            var v = CampaignView.Build(C.Save, id, null);
            if (v.Chapter.State == ChapterState.Locked && !v.Chapter.Preview) return;
            openCard = v.Chapter.Preview ? v.Card.StageId : null;
            if (id != builtChapter)
            {
                KageAudio.PlayUi("ui_map_chapter");
                if (unlock != null) unlock.End();
                change = MapChange.Leave(Root, change, look, ActLook.For(id));
            }
            C.SelectStage(v.Card.StageId);
            Nav.SetFocus("chapter:" + id);
        }

        // Acts II and III opening before the player's eyes, once in a save, and the change between landscapes after that
        ActCeremony unlock;
        MapChange change;

        /// <summary>The unlock has the player's input: whatever he presses skips it.</summary>
        public bool Unlocking { get { return unlock != null && unlock.HoldsInput; } }

        /// <summary>The map is built: the act is unlocked over it, or the map that was here before goes.</summary>
        void Arrive()
        {
            bool goes = change != null && change.Waiting;
            var act = C.TakeActUnlock();
            if (act != null)
            {
                unlock = ActCeremony.Play(Root, act, goes ? (RectTransform)change.transform : null, p => Backdrop(p, ActLook.Night), () => Group.alpha <= 0f || (flow.Wipe != null && flow.Wipe.Holding));
                change = null;
            }
            else if (goes) change.Arrive(Root);
        }

        /// <summary>Everything the map shows of the save, but for which stage is selected.</summary>
        static string Contents(CampaignView v, SaveData save)
        {
            var s = new StringBuilder(v.Chapter.Id);
            s.Append('|').Append(save.coins).Append('|').Append(save.gems);
            foreach (var c in v.Chapters) s.Append('|').Append(c.State).Append(c.Done).Append('/').Append(c.Total);
            foreach (var st in v.Stages) s.Append('|').Append(st.Id).Append(st.State).Append(st.IsNext);
            return s.ToString();
        }

        protected override bool TryUpdate() { return Reselect(Nav.Focus != null ? Nav.Focus.key : null); }

        /// <summary>
        /// Another stage of the same chapter is selected, or the card was closed: moves the gold on the map and builds the card's column alone. False when the
        /// map itself has to change. The focus ends on <paramref name="focusKey"/>, as after a <see cref="FlowPanel.Rebuild"/>.
        /// </summary>
        bool Reselect(string focusKey)
        {
            if (builtFor == null || cardColumn == null) return false;
            string chId = ChapterOfSelected();
            if (chId != builtChapter) return false;
            var view = CampaignView.Build(C.Save, chId, C.SelectedStage);
            if (Contents(view, C.Save) != builtFor) return false;
            enterAll = enterMap = false;
            foreach (var node in nodes) node.select(CardShown && node.id == C.SelectedStage);
            Empty(keysHolder);
            Keys(view);
            Empty(cardColumn);
            CardColumn(view);
            if (Nav.Focus == null || Nav.Focus.key != focusKey) Nav.SetFocus(focusKey);
            return true;
        }

        protected override void Build()
        {
            var save = C.Save;
            string chId = ChapterOfSelected();
            var view = CampaignView.Build(save, chId, C.SelectedStage);
            var ch = view.Chapter;
            if (Fresh) openCard = null;                     // a map that opens shows no card until a tile is clicked
            enterAll = Fresh;
            enterMap = Fresh || builtChapter != chId;
            if (Fresh) builtStage = null;
            builtChapter = chId;
            builtFor = Contents(view, save);
            nodes.Clear();
            chapterIndex = 0;

            look = ActLook.For(chId);
            Backdrop(Root, look);
            if (!hollow && look.PetalLight.a > 0f) FrontPetals(Root);
            if (actTwo)
            {
                // A petal crossing the title or controls should pick up the surrounding dusk.
                Ui.Grad(Root, 0, 0, 1600, 140, look.SkyTop, Color.clear, false, Ui.A(look.SkyTop, .88f));
                Ui.Grad(Root, 0, 800, 1600, 100, Color.clear, Ui.Sky3, false, Ui.A(Ui.Sky3, .94f));
            }

            // ---- top bar ----
            int cleared = 0, playable = 0;
            foreach (var c in view.Chapters)
            {
                if (c.Preview) continue;
                playable++;
                if (c.State == ChapterState.Cleared) cleared++;
            }
            if (actTwo) ActTwoTopBar(view, save, cleared, playable);
            else
            {
                UiParts.Back(Root, Nav, () => C.Back(), 40, 19, daylightMap ? look.Accent : (Color?)null, daylightMap ? look.Banner : (Color?)null);
                Color topInk = daylightMap ? ActLook.SkyInk : Ui.Bone;
                Color topBanner = daylightMap ? ActLook.SkyInk : look.Banner;
                Ui.Label(Root, "CAMPAIGN", UiFont.Title, 14, topBanner, 118, 18, 400, 20, TextAnchor.MiddleLeft, 4.76f);
                Ui.Label(Root, "The Last Betrayal", UiFont.Title, 34, topInk, 118, 38, 600, 42, TextAnchor.MiddleLeft);
                float pipsW = playable * 14 + (playable - 1) * 8 + 14 + 70;
                float px = 800 - pipsW / 2;
                for (int i = 0; i < playable; i++)
                {
                    var c = view.Chapters[i];
                    float cx = px + 7 + i * 22;
                    if (c.State == ChapterState.Cleared)
                    {
                        Color pip = daylightMap ? ActLook.SkyInk : look.Accent;
                        Ui.Diamond(Root, cx, 48, 14, pip, pip, 0);
                    }
                    else
                    {
                        Color edge = daylightMap ? (c.Selected ? ActLook.SkyInk : Ui.A(ActLook.SkyInk, 0.52f)) : (c.Selected ? look.Banner : Ui.GoldDim);
                        Ui.Diamond(Root, cx, 48, 14, Color.clear, edge, daylightMap && c.Selected ? 2f : 1.5f);
                    }
                }
                Ui.Label(Root, cleared + " / " + playable, UiFont.Title, 18, topInk, px + playable * 22 + 14, 32, 100, 32, TextAnchor.MiddleLeft);
                UiParts.Pills(Root, save, 1560f);
            }

            // ---- chapter rail ----
            for (int i = 0; i < view.Chapters.Length; i++) ChapterRow(view.Chapters[i], RailX, RailY + i * RailStep);
            keysHolder = Ui.Node(Root, "KeyHints", 0, 0, 1600, 900);
            Keys(view);

            // ---- the map ----
            MapPanel(view);

            cardColumn = Ui.Node(Root, "CardColumn", 0, 0, 1600, 900);
            CardColumn(view);

            Arrive();
        }

        void Keys(CampaignView view)
        {
            var primary = new[] { "ENTER", CardShown && view.Card.CanStart ? view.Card.Action : "Select" };
            var back = new[] { "ESC", "Back" };
            var chapter = new[] { "Q / E", "Chapter" };
            if (daylightMap) UiParts.Keys(keysHolder, 40, 812, look.Banner, ActLook.SkyInk, look.Accent, primary, back, chapter);
            else UiParts.Keys(keysHolder, actTwo ? 28 : 40, actTwo ? 835 : 812, primary, back, chapter);
        }

        /// <summary>The card of the selected stage, once its tile was clicked. It rises in when it is another stage's than the last one shown.</summary>
        void CardColumn(CampaignView view)
        {
            bool cardShown = CardShown;
            string shownStage = cardShown ? C.SelectedStage : null;
            enterCard = builtStage != shownStage;
            builtStage = shownStage;
            // a sub-boss's card shows the foe himself; a Coming soon boss shows her painted record; with any other card the foe studio rests
            bool subCard = cardShown && view.Card.PortraitFoe != null && CharacterCatalog.Get(view.Card.PortraitFoe) != null;
            if (!subCard && foe != null) foe.Rest();
            bool comingSoonCard = cardShown && view.Card.ComingSoon;
            bool placeCard = cardShown && !subCard && !comingSoonCard && view.Card.BossCardArt == null &&
                Screenplay.TryLocationOf(view.Card.StageId, out _);
            if (!placeCard && place != null) place.Rest();
            if (subCard) SubBossCardPanel(view);
            else if (comingSoonCard) ComingSoonBossCardPanel(view);
            else if (cardShown)
            {
                bool withBoss = view.Card.BossArt != null && Ui.Tex("reveal_" + view.Card.BossArt) != null;
                StageCardPanel(view, withBoss);
            }
        }

        // ---------------- backdrop ----------------

        static void Backdrop(Transform p, ActLook palette)
        {
            if (palette == ActLook.Sakura) SakuraArt.Backdrop(p);
            else
            {
                if (palette == ActLook.HollowPoint)
                {
                    Ui.Grad(p, 0, 0, 1600, 900, palette.SkyTop, palette.SkyLow, false, palette.SkyMid);
                    return;
                }
                bool day = palette == ActLook.Fortress;
                float x = day ? 1360 : 1320, y = day ? 318 : 180;
                Ui.Grad(p, 0, 0, 1600, 900, palette.SkyTop, palette.SkyLow, false, palette.SkyMid);
                Ui.Glow(p, x, y, day ? 220 : 420, Ui.A(day ? palette.Moon : palette.Accent, day ? 0.32f : 0.35f), 1.2f);
                Ui.Disc(p, x, y, day ? 108 : 130, palette.Moon);
                Ui.Ground2(p, BackdropGround, 900, palette.GroundLight, day ? FortressNearRidgeColor : palette.Ground);
            }
            if (palette.PetalLight.a > 0f) Petals(p, "Petals", 30, 14f, 10f, palette);
        }

        static readonly float[] BackdropGround = { 0, 720, 140, 660, 280, 690, 420, 620, 560, 670, 720, 630, 880, 680, 1040, 620, 1200, 670, 1360, 630, 1600, 660 };

        static Transform Petals(Transform p, string name, int count, float w, float h, ActLook palette)
        {
            // The painted texture already contains pink. The two-colour mesh takes its shades directly from the sky's palette.
            if (palette == ActLook.Sakura)
                return SakuraSprites.Petals(p, name, 1600, 900, count, PetalField.Direction.Fall, w, h, palette.PetalLight, palette.PetalDeep, Color.white);
            var field = new PetalField(count, 1600, 900, PetalField.Direction.Fall);
            return UiPetalView.Build(p, name, 0, 0, 1600, 900, field, w, h, palette.PetalLight, palette.PetalDeep).transform;
        }

        /// <summary>
        /// Act II's top bar: the back diamond, CAMPAIGN over the campaign's name with a red brush stroke under it, the chapter pips
        /// (cleared filled red, the open one ringed red, the rest ringed bone) with the count, and the purse.
        /// </summary>
        void ActTwoTopBar(CampaignView view, SaveData save, int cleared, int playable)
        {
            UiParts.Back(Root, Nav, () => C.Back(), 25, 17);
            Ui.Label(Root, "CAMPAIGN", UiFont.Title, 14, look.Banner, 104, 14, 400, 20, TextAnchor.MiddleLeft, 4.76f);
            SakuraArt.BrushStroke(Root, 98, 75, 380);
            Ui.Label(Root, "The Last Betrayal", UiFont.Title, 34, Ui.Bone, 104, 30, 600, 42, TextAnchor.MiddleLeft);
            const float step = 26f, x0 = 704f, y = 46f;
            for (int i = 0; i < playable; i++)
            {
                var c = view.Chapters[i];
                float cx = x0 + i * step;
                if (c.State == ChapterState.Cleared) Ui.Diamond(Root, cx, y, 13, look.Accent, look.Accent, 0);
                else Ui.Diamond(Root, cx, y, 13, Color.clear, c.Selected ? Ui.Hot : Ui.A(Ui.Bone, 0.85f), 1.6f);
            }
            Ui.Label(Root, cleared + " / " + playable, UiFont.Title, 18, Ui.Bone, x0 + (playable - 1) * step + 22, 30, 100, 32, TextAnchor.MiddleLeft);
            UiParts.Pills(Root, save, 1556f, 20f);
        }

        /// <summary>Larger petals in front of the hills, behind the lettering.</summary>
        void FrontPetals(Transform p)
        {
            var v = Petals(p, "PetalsFront", 9, 18f, 13f, look);
            var g = v.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0.7f;
            g.blocksRaycasts = false;
            g.interactable = false;
        }

        // ---------------- chapter rail ----------------

        void ChapterRow(ChapterView c, float x, float y)
        {
            float w = RailW, h = RailH;
            var rt = Ui.Node(Root, "Chapter_" + c.Id, x, y, w, h);
            Enter(rt, UiAnims.WRise(.5f, chapterIndex * 0.04f));
            chapterIndex++;
            bool locked = c.State == ChapterState.Locked;
            if (actTwo)
            {
                // wine plates with a pale hairline; the open act glows red, lit from the left
                if (c.Selected)
                {
                    Ui.Frame(rt, -6, -6, w + 12, h + 12, 3, Ui.A(Ui.Acc, 0.10f));
                    Ui.Frame(rt, -3, -3, w + 6, h + 6, 3, Ui.A(Ui.Hot, 0.22f));
                    Ui.Grad(rt, 0, 0, w, h, Ui.Hex("#851b30"), Ui.Hex("#4c1626"), true);
                    Ui.Frame(rt, 0, 0, w, h, 1.5f, Ui.Hex("#ec4a56"));
                }
                else
                {
                    Ui.Box(rt, 0, 0, w, h, Ui.A(Ui.Hex("#3a1522"), 0.9f));
                    Ui.Frame(rt, 0, 0, w, h, 1, Ui.A(Ui.Hex("#e8c8cc"), 0.42f));
                }
            }
            else if (daylightMap)
            {
                // warm dark-ochre plates on the light yellow sky; the open chapter glows pale gold
                if (c.Selected)
                {
                    Ui.Frame(rt, -5, -5, w + 10, h + 10, 3, Ui.A(look.Accent, 0.16f));
                    Ui.Frame(rt, -2.5f, -2.5f, w + 5, h + 5, 2.5f, Ui.A(look.Banner, 0.28f));
                    Ui.Grad(rt, 0, 0, w, h, hollow ? Ui.Hex("#694398") : Ui.Hex("#5e4a1c"), hollow ? look.Ground : Ui.Hex("#3d2f10"), true);
                    Ui.Box(rt, 0, 0, 3.5f, h, look.Banner);
                    Ui.Frame(rt, 0, 0, w, h, 1.5f, look.Banner);
                }
                else
                {
                    Ui.Box(rt, 0, 0, w, h, Ui.A(hollow ? Ui.Hex("#291c40") : Ui.Hex("#3b2e10"), 0.92f));
                    Ui.Frame(rt, 0, 0, w, h, 1, Ui.A(look.Accent, 0.50f));
                }
            }
            else
            {
                Ui.Box(rt, 0, 0, w, h, Ui.PanelA(0.82f));
                if (c.Selected)
                {
                    Ui.Grad(rt, 0, 0, w, h, Ui.A(look.Accent, 0.34f), Ui.PanelA(0.90f), true);
                    Ui.Box(rt, 0, 0, 3.5f, h, look.Banner);
                    Ui.Frame(rt, 0, 0, w, h, 1.5f, look.Banner);
                }
                else Ui.Frame(rt, 0, 0, w, h, 1, Ui.A(Ui.GoldDim, 0.45f));
            }
            float a = locked ? .84f : 1f;
            Color chapterInk = daylightMap ? look.Banner : Ui.PaleGold;
            float ty = actTwo ? 2f : 0f;
            Ui.Label(rt, c.Name.ToUpperInvariant(), UiFont.Title, 14, Ui.A(chapterInk, a), 20, 16 + ty, 240, 16, TextAnchor.MiddleLeft, 3.6f);
            Ui.Label(rt, c.Title, UiFont.Mincho, 20, Ui.A(daylightMap ? look.Moon : Ui.Bone, a), 20, 36 + ty, 250, 30, TextAnchor.MiddleLeft);
            if (c.Preview)
                Ui.Label(rt, "COMING SOON", UiFont.Cond, 15, chapterInk, w - 167, 16, 122, 18, TextAnchor.MiddleRight, 1.6f);
            if (locked) LockIcon(rt, w - 24, h / 2, daylightMap ? Ui.A(look.Edge, 0.72f) : Ui.Muted);
            else if (c.State == ChapterState.Cleared) Ui.Label(rt, "CLEARED", UiFont.Title, 13, daylightMap ? look.Accent : Ui.Coral, w - 140, 16 + ty, 120, 16, TextAnchor.MiddleRight, 2.4f);      // level with the act's name: the title may be as long as the row
            else Ui.Label(rt, c.Done + " / " + c.Total, UiFont.Title, 16, daylightMap ? (c.Selected ? look.Moon : Ui.A(look.Edge, 0.82f)) : (c.Selected || actTwo ? Ui.Bone : Ui.Muted), w - 140, 0, 120, h, TextAnchor.MiddleRight);
            var ring = Ui.Box(rt, 0, 0, w, h, Color.clear);
            string id = c.Id;
            var slide = UiFocusTween.On(rt, .18f, v =>
            {
                UiOffsets.Of(rt).SetFocus(new Vector2(c.Selected ? 0f : 4f * v, 0f));
                ring.color = c.Selected ? Color.clear : Ui.A(look.Banner, 0.10f * v);
            });
            UiParts.Make(rt, Nav, "chapter:" + id, () => PickChapter(id), f => slide.Set(f), !locked || c.Preview);
        }

        public static void LockIcon(Transform p, float cx, float cy, Color c)
        {
            Ui.Box(p, cx - 6, cy - 1, 12, 9, c, "LockBody");
            var pts = new List<Vector2>();
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * (i / 10f);
                pts.Add(new Vector2(cx - Mathf.Cos(a) * 3.8f, cy - 1 - Mathf.Sin(a) * 4.5f));
            }
            Ui.Line(p, pts.ToArray(), 1.8f, c);
        }

        // ---------------- map ----------------

        void MapPanel(CampaignView view)
        {
            float mw = MapW, mh = MapH;
            var map = Ui.Node(Root, "Map", MapX, MapY, mw, mh);
            if (enterMap) UiFx.In(map, UiAnims.WFade(.5f));
            if (actTwo) SakuraArt.MapBack(map, mw, mh);
            else if (hollow) Ui.Grad(map, 0, 0, mw, mh, look.SkyMid, look.SkyLow);
            else if (daylightMap) FortressMapBack(map, mw, mh);
            else
            {
                Color dusk = look.Accent, moon = look.Edge;
                Ui.Grad(map, 0, 0, mw, mh, Ui.Mix(dusk, look.SkyTop, 0.14f), Ui.Panel);
                Ui.Glow(map, 524, 122, 132, Ui.A(moon, 0.20f), 1.2f);
                Ui.Disc(map, 524, 122, 49, Ui.A(Ui.Mix(moon, Ui.Panel, 0.5f), 0.34f));
                // the village skyline: roofs with glowing windows
                var sky = new float[] { 0, 470, 40, 470, 40, 430, 20, 430, 60, 404, 100, 430, 80, 430, 80, 470, 140, 470, 140, 410, 120, 410, 170, 376, 220, 410, 200, 410, 200, 470,
                    260, 470, 260, 440, 240, 440, 280, 414, 320, 440, 300, 440, 300, 470, 380, 470, 380, 390, 356, 390, 410, 350, 464, 390, 440, 390, 440, 470, 520, 470, 520, 432, 500, 432,
                    540, 406, 580, 432, 560, 432, 560, 470, 680, 470 };
                var pts = new List<Vector2>();
                for (int i = 0; i < sky.Length; i += 2) pts.Add(new Vector2(sky[i], sky[i + 1]));
                pts.Add(new Vector2(mw, mh)); pts.Add(new Vector2(0, mh));
                Ui.Shape(map, 0, 0, mw, mh, pts.ToArray(), Ui.Mix(look.Ground, Ui.Panel, 0.85f), Ui.Mix(look.Ground, Ui.Panel, 0.85f), null, false, "Skyline");
                var lamps = Ui.Node(map, "Lamps", 0, 0, mw, mh);
                foreach (var w in new[] { new Vector2(60, 452), new Vector2(410, 440), new Vector2(540, 452) })
                {
                    Ui.Disc(lamps, w.x, w.y, 14, Ui.A(look.Edge, 0.12f));
                    Ui.Disc(lamps, w.x, w.y, 4, look.Edge);
                }
                UiFx.Loop(lamps, UiAnims.WGlow(3f));
                Ui.Box(map, 0, 0, mw, mh, Ui.PanelA(0.35f));
            }

            // title block
            Color mapBanner = daylightMap ? ActLook.SkyInkSoft : look.Banner;
            Color mapTitle = daylightMap ? ActLook.SkyInk : Ui.Bone;
            Ui.Label(map, (view.Chapter.Name + " · " + view.Chapter.Place).ToUpperInvariant(), UiFont.Title, 14, mapBanner, actTwo ? 35 : 36, 30, 620, 20, TextAnchor.MiddleLeft, 4.2f);
            Ui.Label(map, view.Chapter.Title, UiFont.Mincho, 46, mapTitle, actTwo ? 35 : 36, 52, 620, 56, TextAnchor.MiddleLeft);
            float frac = view.Chapter.Total == 0 ? 0 : view.Chapter.Done / (float)view.Chapter.Total;
            if (view.Chapter.Preview)
            {
                Ui.Frame(map, 0, 0, mw, mh, 1.5f, look.Ground);
            }
            else if (actTwo)
            {
                // a heavier bar: a pale track, the done part amber to gold
                const float bw = 412f;
                Ui.Box(map, 36, 124, bw, 5, Ui.A(Ui.Hex("#c8b4b4"), 0.5f));
                if (frac > 0f) Ui.Grad(map, 36, 124, bw * frac, 5, Ui.Hex("#f2cf6a"), Ui.Hex("#e0a03c"), true);
                Ui.Label(map, view.Chapter.Done + " / " + view.Chapter.Total, UiFont.Title, 16, Ui.Bone, 36 + bw + 18, 114, 80, 24, TextAnchor.MiddleLeft);
                Ui.Frame(map, 0, 0, mw, mh, 1.5f, Ui.A(Ui.Gold, 0.95f));
            }
            else if (daylightMap)
            {
                Ui.Box(map, 36, 124, 420, 4, Ui.A(ActLook.SkyInk, 0.22f));
                if (frac > 0f) Ui.Grad(map, 36, 124, 420 * frac, 4, ActLook.SkyInk, ActLook.SkyInkSoft, true);
                Ui.Label(map, view.Chapter.Done + " / " + view.Chapter.Total, UiFont.Title, 16, ActLook.SkyInk, 470, 114, 80, 24, TextAnchor.MiddleLeft);
                Ui.Box(map, 0, 0, mw, 2, ActLook.SkyInk);
                Ui.Frame(map, 0, 0, mw, mh, 1.5f, Ui.A(ActLook.SkyInkSoft, 0.85f));
                Ui.Frame(map, 4, 4, mw - 8, mh - 8, 1f, Ui.A(ActLook.SkyInk, 0.16f));
            }
            else
            {
                Ui.Box(map, 36, 124, 420, 4, new Color(0.925f, 0.898f, 0.827f, 0.16f));
                if (frac > 0f) Ui.Grad(map, 36, 124, 420 * frac, 4, Ui.Hex("#e2b56a"), look.Banner, true);
                Ui.Label(map, view.Chapter.Done + " / " + view.Chapter.Total, UiFont.Title, 16, Ui.Bone, 470, 114, 80, 24, TextAnchor.MiddleLeft);
                Ui.Box(map, 0, 0, mw, 2, look.Banner);
                Ui.Frame(map, 0, 0, mw, mh, 1.5f, Ui.A(Ui.GoldDim, 0.85f));
                Ui.Frame(map, 4, 4, mw - 8, mh - 8, 1f, Ui.A(Ui.Bone, 0.05f));
            }

            // layout of the nodes
            int n = view.Stages.Length;
            var pos = Positions(n);

            // the road between the nodes
            for (int i = 0; i + 1 < n; i++)
            {
                var a = pos[i]; var b = pos[i + 1];
                bool ok = view.Stages[i].State == StageState.Cleared && (view.Stages[i + 1].State == StageState.Cleared || view.Stages[i + 1].IsNext);
                var path = new List<Vector2> { a };
                if ((pos == FortressSlots || pos == HollowSlots) && a.x == b.x)
                {
                    float side = a.x > mw / 2 ? mw - 12 : 12;
                    path.Add(new Vector2(side, a.y));
                    path.Add(new Vector2(side, b.y));
                }
                else if (Mathf.Approximately(a.x, 560) && b.y > 400) path.Add(new Vector2(560, b.y));      // straight down, then across: clear of the name over the next node
                path.Add(b);
                // Act II: pale dashes between the streets, a red dashed road into the boss
                bool intoBoss = actTwo && view.Stages[i + 1].Kind == "boss";
                Color road = ok ? Ui.Acc : intoBoss ? Ui.A(Ui.Hot, 0.95f) : actTwo ? Ui.A(Ui.Hex("#dcbcc4"), 0.55f) : Ui.A(Ui.Muted, 0.5f);
                float width = ok ? 3f : intoBoss ? 2.2f : actTwo ? 1.6f : 2f, dash = actTwo ? 6f : 8f;
                if (daylightMap)
                {
                    bool pair = view.Stages[i].Big && view.Stages[i + 1].Big;
                    bool intoFortressBoss = view.Stages[i + 1].Kind == StageKind.Boss;
                    // Cleared road in solid dark ink; uncleared road in lighter warm brown dashes.
                    road = ok ? ActLook.SkyInk : Ui.A(hollow ? look.Ground : Ui.Hex("#7d642b"), pair || intoFortressBoss ? .92f : .72f);
                    if (pair || intoFortressBoss) { width += 1f; dash = 5f; }
                }
                var line = Ui.Line(map, path.ToArray(), width, road, ok ? 0f : dash, dash);
                line.rectTransform.sizeDelta = new Vector2(mw, mh);
                if (!ok) UiDashFlow.On(line);
            }
            for (int i = 0; i < n; i++)
            {
                if (daylightMap) DayNode(map, view.Stages[i], pos[i], i);
                else Node(map, view.Stages[i], pos[i], i);
            }
        }

        static Vector2[] Positions(int count)
        {
            if (count == HollowSlots.Length) return HollowSlots;
            if (count == FortressSlots.Length) return FortressSlots;
            if (count == Slots.Length) return Slots;
            if (count == 1) return new[] { new Vector2(340, 420) };
            var pos = new Vector2[count];
            for (int i = 0; i < count; i++) pos[i] = Slots[Mathf.RoundToInt(i * 8f / (count - 1))];
            return pos;
        }

        // Low pale ridges at the foot of the Fortress map panel (flat shapes matching FortressBackdrop: #DCC27A far, #C4A55A near).
        // The near ridge dips smoothly beneath the two lowest labels (The Last Stair at x=214, Takashi at x=556) so names sit on the
        // paler far ridge and type lines sit cleanly on the near ridge (all text >= 4.66:1).
        static readonly Color FortressFarRidgeColor = Ui.Hex("#dcc27a"), FortressNearRidgeColor = Ui.Hex("#c4a55a");
        static readonly float[] FortressFarRidge =
        {
            0, 648, 50, 640, 100, 636, 155, 644, 214, 650, 275, 654, 340, 644, 410, 634, 480, 640, 556, 650, 620, 642, 680, 646,
        };
        static readonly float[] FortressNearRidge =
        {
            0, 688, 55, 692, 110, 698, 165, 706, 214, 710, 270, 706, 330, 694, 400, 684, 465, 692, 515, 706, 556, 710, 615, 704, 680, 692,
        };

        void FortressMapBack(Transform map, float mw, float mh)
        {
            var pane = Ui.Node(map, "FortressSky", 0, 0, mw, mh);
            pane.gameObject.AddComponent<RectMask2D>();
            Ui.Grad(pane, 0, 0, mw, mh, look.SkyTop, look.SkyLow, false, look.SkyMid);
            FortressRidge(pane, mw, mh, FortressFarRidge, FortressFarRidgeColor, "FarRidge");
            FortressRidge(pane, mw, mh, FortressNearRidge, FortressNearRidgeColor, "NearRidge");
        }

        static void FortressRidge(Transform p, float mw, float mh, float[] xy, Color c, string name)
        {
            var pts = new List<Vector2>(xy.Length / 2 + 2);
            for (int i = 0; i < xy.Length; i += 2) pts.Add(new Vector2(xy[i], xy[i + 1]));
            pts.Add(new Vector2(mw, mh));
            pts.Add(new Vector2(0, mh));
            Ui.Shape(p, 0, 0, mw, mh, pts.ToArray(), c, c, null, false, name);
        }

        // Fixed name and type boxes keep every turn clear even when the frontier moves or a card opens.
        // Takashi (boss, index 13) sits in (478, 580, 156, 148), centre (556, 630), as a large waiting boss diamond.
        void DayNode(Transform map, StageView st, Vector2 p, int index)
        {
            bool boss = st.Kind == StageKind.Boss, checkpoint = st.Kind == StageKind.Stretch;
            bool above = hollow ? p.x == 100 || p.x == 420 : (index % FortressColumns) % 2 == 0;
            float w = hollow ? 158 : boss ? 156 : checkpoint ? 128 : 120, half = boss ? 50 : 42, offset = half + 6;
            float nh = checkpoint ? 42 : 24, block = nh + 18;
            float cx = w / 2, cy = above ? offset + block : half;
            var rt = Ui.Node(map, "Node_" + st.Id, p.x - cx, p.y - cy, w, half + offset + block);

            bool done = st.State == StageState.Cleared, locked = st.State == StageState.Locked;
            // Dark nodes with a gold rim stand cleanly off the light yellow sky; locked nodes sit in softer dark ochre.
            Color fill = hollow ? locked ? Ui.Hex("#564367") : look.Ground : boss ? Ui.Hex("#2b200a") : st.IsNext || done ? ActLook.SkyInk : locked ? ActLook.SkyInkSoft : Ui.Hex("#33270d");
            Color edge = hollow || boss || st.IsNext || done ? look.Accent : Ui.Hex("#c9a45c");
            Color chosenEdge = look.Moon;
            float ds = boss ? 56 : st.IsNext ? 46 : checkpoint ? 44 : 34;
            if (boss)
            {
                Ui.Glow(rt, cx, cy, 48, Ui.A(look.Moon, 0.35f), 1.6f);
                Ui.Diamond(rt, cx, cy, ds * 1.16f, Color.clear, Ui.A(ActLook.SkyInk, 0.65f), 1.5f, true);
            }
            if (st.IsNext)
            {
                Ui.Glow(rt, cx, cy, 42, Ui.A(look.Moon, 0.45f), 1.6f);
                UiFx.Loop(Ui.Diamond(rt, cx, cy, 42, Color.clear, Ui.A(ActLook.SkyInk, 0.72f), 1.8f, true).transform, UiAnims.CpHalo());
            }
            var diamond = Ui.Diamond(rt, cx, cy, ds, fill, edge, boss || st.IsNext ? 2.5f : done ? 2f : 1.8f, true);
            var chosen = Ui.Diamond(rt, cx, cy, ds * (boss ? 1.26f : 1.32f), Color.clear, ActLook.SkyInk, 2.5f, true);
            Color glyphColor = boss || st.IsNext ? look.Moon : done || locked ? look.Accent : look.Moon;
            Ui.Label(rt, st.Glyph, checkpoint ? UiFont.Title : UiFont.Mincho, boss ? 30 : 20, glyphColor,
                cx - 30, cy - 30, 60, 60, TextAnchor.MiddleCenter);

            float y = above ? 0 : cy + offset;
            Color name = locked ? ActLook.SkyInkSoft : ActLook.SkyInk;
            // Keep the last word on the second line even when a different canvas scale changes glyph rounding.
            int split = checkpoint ? st.Label.LastIndexOf(' ') : -1;
            string title = split > 0 ? st.Label.Remove(split, 1).Insert(split, "\n") : st.Label;
            var label = Ui.Label(rt, title, UiFont.Title, hollow || checkpoint ? 16 : 18, name, 0, y, w, nh, TextAnchor.MiddleCenter, 0, false, .9f);
            Color typeColor = st.IsNext || boss ? ActLook.SkyInk : ActLook.SkyInkSoft;
            var typeLabel = Ui.Label(rt, st.TypeLine.ToUpperInvariant(), UiFont.Cond, 15, typeColor,
                0, y + nh, w, 18, TextAnchor.MiddleCenter, 1.6f);
            BindNode(rt, st, index, diamond.rectTransform, on =>
            {
                chosen.gameObject.SetActive(on);
                diamond.SetColors(fill, on ? chosenEdge : edge);
                label.color = on ? ActLook.SkyInk : name;
                typeLabel.color = on ? ActLook.SkyInk : typeColor;
            });
        }

        const float NameW = 138f;

        void Node(Transform map, StageView st, Vector2 p, int index)
        {
            bool big = st.Big;
            float box = st.IsNext ? 92f : st.Kind == "boss" ? 88f : st.Kind == "subboss" ? 56f : 68f;
            float ds = st.IsNext ? 56f : st.Kind == "boss" ? 56f : st.Kind == "subboss" ? 36f : 44f;
            if (actTwo && !st.IsNext)      // the reference's smaller, crisper diamonds
            {
                box = st.Kind == "boss" ? 86f : st.Kind == "subboss" ? 52f : 62f;
                ds = st.Kind == "boss" ? 54f : st.Kind == "subboss" ? 34f : 40f;
            }
            bool locked = st.State == StageState.Locked || st.State == StageState.ComingSoon, done = st.State == StageState.Cleared;
            bool paintedSlot = st.ComingSoon && !string.IsNullOrEmpty(st.CardArt) && Ui.Tex(st.CardArt) != null;
            // the name's real height first (how many lines it wraps to), then the node around the name and the diamond (or painted boss card)
            int nameSize = st.Kind == "boss" ? 16 : st.IsNext ? 15 : 14;
            var probe = Ui.Label(map, st.Label, UiFont.Title, nameSize, Color.clear, 0, 0, NameW, 36, TextAnchor.UpperCenter, 0, true, 0.9f);
            float nh = Mathf.Ceil(probe.preferredHeight);
            HomeKit.Kill(probe.gameObject);
            bool typed = !string.IsNullOrEmpty(st.TypeLine);
            bool above = NameAbove(p);
            float block = nh + (typed ? 20f : 0f), space = st.IsNext ? 14f : actTwo ? (above ? 16f : 10f) : 8f;
            float head = above ? block + space : 0f;
            var rt = Ui.Node(map, "Node_" + st.Id, p.x - 70, p.y - box / 2 - head, 140, box + block + space);
            float cx = 70, cy = head + box / 2;
            RectTransform scaleTarget;
            GameObject chosenLook, plainLook = null;        // what shows on the selected node alone, and what it takes the place of
            if (paintedSlot)
            {
                // Akari's painted boss card on the map (SAN-161): a framed portrait where the boss diamond sits
                const float cw = 68f, ch = 86f;
                Ui.Glow(rt, cx, cy, 52, Ui.A(Ui.Acc, 0.24f), 1.6f);
                var cardNode = Ui.Node(rt, "BossCard", cx - cw * 0.5f, cy - ch * 0.5f, cw, ch);
                cardNode.pivot = new Vector2(0.5f, 0.5f);
                cardNode.anchoredPosition = new Vector2(cx, -cy);
                var clip = Ui.Node(cardNode, "Clip", 0, 0, cw, ch);
                clip.gameObject.AddComponent<RectMask2D>();
                Ui.Box(clip, 0, 0, cw, ch, Ui.Hex("#140b0a"));
                var pic = Ui.Pic(clip, st.CardArt, 0, 0, cw, ch);
                PortraitCards.Bind(pic, pic.texture);
                Ui.Grad(clip, 0, ch - 26f, cw, 26f, Ui.PanelA(0f), Ui.PanelA(0.75f));
                var plain = Ui.Node(cardNode, "Edge", 0, 0, cw, ch);
                Ui.Frame(plain, 0, 0, cw, ch, 1.5f, Ui.GoldDim);
                var chosen = Ui.Node(cardNode, "ChosenEdge", 0, 0, cw, ch);
                Ui.Frame(chosen, 0, 0, cw, ch, 2f, Ui.Gold);
                (chosenLook, plainLook) = (chosen.gameObject, plain.gameObject);
                scaleTarget = cardNode;
            }
            else
            {
                // opaque, so the road stops at the diamond's edge
                Color fill = Ui.Hex("#140b0a"), edge = Ui.Hair;
                float bw = 1.5f;
                if (actTwo)
                {
                    // streets dark with a bone edge (a cleared one warms to red), every foe in red lacquer, the boss glowing
                    edge = Ui.A(Ui.Bone, 0.85f);
                    fill = Ui.Hex("#1c0b11");
                    if (done) { fill = Ui.Hex("#5a1823"); edge = Ui.Hot; }
                    if (st.Kind == "subboss")
                    {
                        fill = locked ? Ui.Mix(look.Accent, Ui.Hex("#1c0b11"), 0.45f) : Ui.Mix(look.Accent, Ui.Panel, 0.82f);
                        edge = locked ? Ui.A(look.Edge, 0.5f) : look.Edge;
                        Ui.Glow(rt, 70, head + box / 2, 30, Ui.A(Ui.Acc, locked ? 0.1f : 0.22f), 1.8f);
                    }
                    if (st.Kind == "boss" && !locked)
                    {
                        fill = look.Accent; edge = Ui.Hex("#ffd6dc"); bw = 2f;
                        Ui.Glow(rt, 70, head + box / 2, 56, Ui.A(Ui.Hot, 0.42f), 1.6f);
                        Ui.Diamond(rt, cx, cy, ds * 1.16f, Color.clear, Ui.A(Ui.Hot, 0.8f), 2f, true);
                    }
                }
                else
                {
                    if (done) { fill = Ui.Acc; edge = Ui.Hot; }
                    if (st.Kind == "boss" && !locked) { fill = Ui.Acc; edge = Ui.Bone; bw = 2f; Ui.Glow(rt, 70, head + box / 2, 42, Ui.A(Ui.Acc, 0.28f), 1.8f); }
                }
                if (st.IsNext) { fill = Ui.InkOnGold; edge = Ui.Gold; bw = 2f; Ui.Glow(rt, 70, head + box / 2, 40, Ui.A(Ui.Gold, 0.25f), 1.8f); }
                // the current node's ring breathes (cpHalo: 2.4 s, scale 1.3 to 1.45, opacity 1 to .45)
                if (st.IsNext) UiFx.Loop(Ui.Diamond(rt, cx, cy, 56f, Color.clear, Ui.GoldHair, 1f, true).transform, UiAnims.CpHalo());
                var dia = Ui.Diamond(rt, cx, cy, ds, fill, edge, bw, true);
                chosenLook = st.IsNext ? null : Ui.Diamond(rt, cx, cy, ds * 1.32f, Color.clear, Ui.Gold, 1.5f, true).gameObject;

                // the glyph
                if (locked && !big && st.Kind != "boss" && !(actTwo && st.Kind == "subboss")) LockIcon(rt, cx, cy - 2, Ui.Muted);
                else if (st.Kind == "boss") Ui.Label(rt, "戦", UiFont.Mincho, actTwo ? 28 : 26, Ui.Bone, cx - 30, cy - 30, 60, 60, TextAnchor.MiddleCenter);
                else if (st.Kind == "subboss") Ui.Label(rt, "鬼", UiFont.Mincho, 20, actTwo ? Ui.A(Ui.Bone, locked ? 0.6f : 1f) : locked ? Ui.Muted : Ui.Bone, cx - 30, cy - 30, 60, 60, TextAnchor.MiddleCenter);
                else if (st.Kind == StageKind.Spar)       // the younger brother (SAN-158)
                    Ui.Label(rt, st.Glyph, UiFont.Mincho, st.IsNext ? 26 : 22, st.IsNext ? Ui.Gold : locked ? Ui.Muted : Ui.Bone, cx - 30, cy - 30, 60, 60, TextAnchor.MiddleCenter);
                else
                {
                    Color nc = st.IsNext ? Ui.Gold : done || actTwo ? Ui.Bone : Ui.Muted;
                    Ui.Label(rt, CampaignView.RomanOf(st.Number), UiFont.Title, st.IsNext ? 24 : 20, nc, cx - 30, cy - 30, 60, 60, TextAnchor.MiddleCenter);
                }
                scaleTarget = dia.rectTransform;
            }

            // name and type under (or over) the diamond (with tight dark shadow so map paths never muddy the text)
            Color nameC = st.IsNext ? Ui.Gold : paintedSlot ? Ui.Bone : actTwo ? Ui.A(Ui.Hex("#f4e2dc"), locked ? 0.7f : 1f) : locked ? Ui.Muted : Ui.Bone;
            float nameY = above ? 0f : box + space;
            var nm = Ui.Label(rt, st.Label, UiFont.Title, nameSize, nameC, (140 - NameW) / 2f, nameY, NameW, nh, TextAnchor.UpperCenter, 0, true, 0.9f);
            var nmSh = nm.gameObject.AddComponent<Shadow>();
            nmSh.effectColor = new Color(0f, 0f, 0f, 0.92f);
            nmSh.effectDistance = new Vector2(0f, -1.5f);
            if (typed)
            {
                Color tc = st.ComingSoon ? Ui.Gold : st.Kind == "boss" ? Ui.Coral : Ui.A(Ui.Bone, .86f);
                // Act II sets the line in the title caps, the boss's a size up
                var tp = actTwo
                    ? Ui.Label(rt, st.TypeLine.ToUpperInvariant(), UiFont.Title, st.Kind == "boss" ? 14 : 13, tc, -10, nameY + nh + 3, 160, 16, TextAnchor.UpperCenter, st.Kind == "boss" ? 2.2f : 2.6f)
                    : Ui.Label(rt, st.TypeLine.ToUpperInvariant(), UiFont.Cond, 15, tc, -10, nameY + nh + 3, 160, 16, TextAnchor.UpperCenter, 2.88f);
                var tpSh = tp.gameObject.AddComponent<Shadow>();
                tpSh.effectColor = new Color(0f, 0f, 0f, 0.92f);
                tpSh.effectDistance = new Vector2(0f, -1.5f);
            }

            void Select(bool on)
            {
                if (chosenLook != null) chosenLook.SetActive(on);
                if (plainLook != null) plainLook.SetActive(!on);
                nm.color = on ? Ui.Gold : nameC;
            }
            BindNode(rt, st, index, scaleTarget, Select);
        }

        void BindNode(RectTransform rt, StageView st, int index, RectTransform scaleTarget, Action<bool> select)
        {
            string id = st.Id;
            select(st.Selected && CardShown);
            // the whole node is the target
            // JS: a node pops in from 60% (cpPop, .45 s, 40 ms apart), and hovering one grows its diamond 10% in .2 s
            if (enterMap) UiFx.In(rt, UiAnims.NodePop(index * 0.04f));
            var grow = UiFocusTween.On(rt, .2f, v => scaleTarget.localScale = Vector3.one * (1f + 0.1f * v));
            // clicking (or Enter on) a node opens its card; the Fight button on the card starts the stage. Hovering does nothing.
            var item = UiParts.Make(rt, Nav, "node:" + id, () =>
            {
                if (openCard != id || C.SelectedStage != id)
                {
                    openCard = id;
                    C.SelectStage(id);
                }
                FocusFight();
            }, f => grow.Set(f));
            nodes.Add((id, item, select));
        }

        // ---------------- stage card ----------------

        void StageCardPanel(CampaignView view, bool withBoss)
        {
            var card = view.Card;
            float x = 1120, y = 124, w = 440;
            // an act boss's title card stands under this one: as wide, in its picture's own shape, and this card takes the rest of the column
            var art = withBoss ? Ui.Tex("reveal_" + card.BossArt) : null;
            const float mat = 6f;
            float artH = withBoss ? Mathf.Round((w - 2 * mat) * art.height / art.width) : 0f;
            float revealH = artH + 2 * mat;
            float cardH = withBoss ? CardH - 18 - revealH : CardH;
            var rt = Ui.Node(cardColumn, "StageCard", x, y, w, cardH);
            if (enterCard) UiFx.In(rt, UiAnims.WRise(.45f));
            Ui.Box(rt, 0, 0, w, cardH, Ui.PanelA(0.985f));      // nearly solid: the backdrop's sun showed through behind the text

            // texts first, to know the height of the body
            var eye = Ui.Label(rt, card.KindLine.ToUpperInvariant(), UiFont.Title, 14, CardGold, 28, 0, 390, 20, TextAnchor.MiddleLeft, 4.2f);
            var ttl = Ui.Label(rt, card.Title, UiFont.Mincho, 34, CardInk, 28, 0, 390, 40, TextAnchor.UpperLeft, 0, true, 0.95f);
            var desc = Ui.Label(rt, card.Description, UiFont.Body, 17, CardSub, 28, 0, 384, 80, TextAnchor.UpperLeft, 0, true, 1.5f);
            float ttlH = Mathf.Max(40f, ttl.preferredHeight);
            float descH = desc.preferredHeight;
            float bodyH = 8 + 20 + 14 + ttlH + 14 + descH + 14 + 28 + 4 + (card.Cleared ? 32 : 0) + 8 + 66 + 28;
            float top = cardH - bodyH;
            float cy = top + 8;
            if (card.RecommendedPower > 0) Ui.Label(rt, "POWER " + card.RecommendedPower, UiFont.Cond, 16, CardGold, 270, cy, 142, 20, TextAnchor.MiddleRight, 1.6f);
            eye.rectTransform.anchoredPosition = new Vector2(28, -cy); cy += 20 + 14;
            ttl.rectTransform.anchoredPosition = new Vector2(28, -cy); ttl.rectTransform.sizeDelta = new Vector2(390, ttlH); cy += ttlH + 14;
            desc.rectTransform.anchoredPosition = new Vector2(28, -cy); desc.rectTransform.sizeDelta = new Vector2(384, descH); cy += descH + 14;

            // threat and reward
            UiParts.Pips(rt, 28, cy + 12, card.Threat, 10f, daylightMap ? look.Accent : (Color?)null);
            Ui.Label(rt, card.ThreatLabel.ToUpperInvariant(), UiFont.Title, 14, CardInk, 28 + 3 * 22 + 2 * 10 + 14, cy, 140, 28, TextAnchor.MiddleLeft, 2.8f);
            Pay(rt, card, 412, cy);
            cy += 28 + 4;
            if (card.Cleared)
            {
                Ui.Label(rt, "CLEARED · REPLAY ANY TIME", UiFont.Cond, 13, CardHot, 28, cy, 380, 24, TextAnchor.MiddleLeft, 2.4f);
                cy += 32;
            }
            cy += 8;

            // Keep the chapter reveal below. The header shares the boss HUD's face.
            bool placed = Screenplay.TryLocationOf(card.StageId, out var location);
            if (card.BossCardArt != null && Ui.Tex(card.BossCardArt) is Texture2D face)
            {
                if (top > 0f)
                {
                    float side = Mathf.Min(top, w);
                    var pic = Ui.Node(rt, "BossPortrait", w - side, 0, side, side).gameObject.AddComponent<RawImage>();
                    pic.raycastTarget = false;
                    PortraitCards.Bind(pic, face, mirror: true);
                    if (card.Locked) pic.color = new Color(.25f, .2f, .2f);
                    Ui.Grad(rt, w - side, 0, side * .3f, top, Ui.Panel, Color.clear, true);
                    Ui.Grad(rt, 0, top * .72f, w, top * .28f, Color.clear, Ui.Panel);
                    if (placed && top >= 60f) PlaceTag(rt, location, 28, 18, w - 56);
                    if (top >= 110f && !string.IsNullOrEmpty(card.Kanji))
                        Ui.Label(rt, card.Kanji, UiFont.Kanji, 56, Ui.A(CardEdge, .68f), 28, 40, 86, 70, TextAnchor.MiddleLeft);
                }
            }
            else if (placed) PlaceStrip(rt, card.StageId, location, w, top);
            else Strip(rt, w, top);
            Ui.Box(rt, 0, 0, w, 2, CardGold);
            Ui.Frame(rt, 0, 0, w, cardH, 1.5f, CardEdge);

            // the Fight button
            var brush = UiParts.Brush(rt, Nav, "fight", 28, cy, 384, 66, card.CanStart ? "戦" : "", card.Action.ToUpperInvariant(), 26, 28, 8.84f, !card.CanStart, () => C.BeginLoadout(), CardButtonTheme);
            // a stage card is a button too (keyboard users reach the Fight button by moving right from the map)

            if (withBoss)
            {
                float ry = 124 + cardH + 18;
                var reveal = Ui.Node(cardColumn, "BossReveal", x, ry, w, revealH);
                Ui.Box(reveal, 0, 0, w, revealH, Ui.Hex("#14060c"));
                Ui.Pic(reveal, "reveal_" + card.BossArt, mat, mat, w - 2 * mat, artH);
                var line = card.BossArt switch
                {
                    "raikon" => Ui.Hex("#ef3938"),
                    "akari" => Ui.Hex("#f0719f"),
                    _ => Ui.Gold,
                };
                TitleFrame(reveal, w, revealH, mat, line);
                var sheen = ButtonSheen.Add(reveal, w, revealH);
                Ui.Frame(reveal, 0, 0, w, revealH, 1.5f, Ui.Gold);
                if (enterCard) { UiRevealUp.On(reveal, revealH); sheen.PlayAfter(1.2f, 1.4f); }
            }
        }

        /// <summary>
        /// The frame of a title card, on a mat so that none of the picture is lost under it: a fine line
        /// round the picture, a fretted knot in each corner and a small jewel in the middle of the top.
        /// </summary>
        static void TitleFrame(Transform p, float w, float h, float mat, Color line)
        {
            Ui.Frame(p, mat - 1.5f, mat - 1.5f, w - 2 * mat + 3, h - 2 * mat + 3, 1.5f, line);
            for (int i = 0; i < 4; i++)
            {
                bool right = i % 2 == 1, bottom = i >= 2;
                // one knot, drawn for the top left and mirrored into the others
                var k = Ui.Node(p, "Knot", right ? w - mat : mat, bottom ? h - mat : mat, 0, 0);
                k.localScale = new Vector3(right ? -1f : 1f, bottom ? -1f : 1f, 1f);
                Ui.Frame(k, -4, -4, 9, 9, 1.5f, line);
                Ui.Diamond(k, 0.5f, 0.5f, 2.5f, line, line, 0);
                Ui.Box(k, 5, 3, 7, 1.5f, line); Ui.Box(k, 10.5f, -1, 1.5f, 4, line);
                Ui.Box(k, 3, 5, 1.5f, 7, line); Ui.Box(k, -1, 10.5f, 4, 1.5f, line);
            }
            float cx = w / 2f, cy = mat - 0.75f;
            Ui.Diamond(p, cx, cy, 7, line, line, 0);
            Ui.Diamond(p, cx - 11, cy, 3.5f, line, line, 0);
            Ui.Diamond(p, cx + 11, cy, 3.5f, line, line, 0);
        }

        // ---------------- coming soon boss record (SAN-161) ----------------

        /// <summary>
        /// An Act boss preview slot ("Coming soon", e.g. The Witness): either a painted art record when the chapter supplies one,
        /// or a calm ceremonial boss emblem with his kanji, name and title, with a non-interactive "Coming soon" badge.
        /// </summary>
        void ComingSoonBossCardPanel(CampaignView view)
        {
            var card = view.Card;
            var rt = Ui.Node(cardColumn, "StageCard", CardX, CardY, CardW, CardH);
            if (enterCard) UiFx.In(rt, UiAnims.WRise(.45f));
            Ui.Box(rt, 0, 0, CardW, CardH, Ui.PanelA(0.985f));
            Ui.Grad(rt, 0, 0, CardW, CardH, Ui.A(CardAccent, daylightMap ? 0.14f : 0.10f), Ui.A(CardAccent, 0f));

            const float ph = CardH - 2 * PortPad, pw = CardW - 2 * PortPad;
            var port = Ui.Node(rt, "BossPortrait", PortPad, PortPad, pw, ph);
            bool painted = !string.IsNullOrEmpty(card.BossCardArt) && Ui.Tex(card.BossCardArt) != null;
            if (painted)
            {
                Ui.Box(port, 0, 0, pw, ph, Ui.Sky3);
                var pic = Ui.Pic(port, card.BossCardArt, 0, 0, pw, ph);
                PortraitCards.Bind(pic, pic.texture, mirror: true);
                if (!string.IsNullOrEmpty(card.Kanji))
                    Ui.Label(port, card.Kanji, UiFont.Kanji, 64, Ui.A(Ui.Bone, 0.24f), 16, 42, 96, 96, TextAnchor.UpperLeft);
            }
            else
            {
                // No painted art (SAN-337): a waiting boss emblem in the chapter's own palette, never a missing-picture box or lock.
                Ui.Grad(port, 0, 0, pw, ph, hollow ? Ui.Hex("#583b78") : daylightMap ? Ui.Hex("#58451a") : Ui.Sky2, hollow ? Ui.Hex("#191128") : daylightMap ? Ui.Hex("#241b0a") : Ui.Sky3, false, daylightMap ? look.Ground : Ui.Sky3);
                float dcx = pw * 0.5f, dcy = (ph - 96f) * 0.5f;
                Ui.Glow(port, dcx, dcy, 148f, Ui.A(daylightMap ? look.Moon : Ui.Gold, 0.22f), 1.5f);
                Ui.Diamond(port, dcx, dcy, 118f, Color.clear, Ui.A(CardGold, 0.45f), 1.2f);
                Ui.Diamond(port, dcx, dcy, 96f, Ui.A(hollow ? look.Ground : daylightMap ? Ui.Hex("#5c481b") : Ui.Panel, 0.92f), CardEdge, 2f);
                if (!string.IsNullOrEmpty(card.Kanji))
                    Ui.Label(port, card.Kanji, UiFont.Mincho, 54, CardInk, dcx - 48f, dcy - 48f, 96f, 96f, TextAnchor.MiddleCenter);
            }

            NamePlate(port, pw, ph);
            Ui.Box(port, 20, ph - 82, 3, 58, CardAccent);
            Ui.Label(port, card.FoeName != "" ? card.FoeName : card.Title, UiFont.Mincho, 40, CardInk, 34, ph - 88, pw - 60, 48, TextAnchor.MiddleLeft);
            if (card.FoeTitle != "")
                Ui.Label(port, card.FoeTitle.ToUpperInvariant(), UiFont.Title, 14, CardEdge, 35, ph - 40, pw - 60, 16, TextAnchor.MiddleLeft, 3.6f);

            Ui.Box(port, 20, 18, 168, 29, CardEdge);
            Ui.Label(port, "COMING SOON", UiFont.Title, 14, look.Ground, 20, 18, 168, 29, TextAnchor.MiddleCenter, 2.2f);
            Corners(port, pw, ph, 18f, CardEdge);
            Ui.Frame(port, 0, 0, pw, ph, 1f, CardDim);
            if (enterCard)
            {
                var sheen = ButtonSheen.Add(port, pw, ph);
                UiRevealUp.On(port, ph);
                sheen.PlayAfter(1.1f, 1.4f);
            }
            else port.gameObject.AddComponent<RectMask2D>();

            Ui.Frame(rt, 0, 0, CardW, CardH, 1.5f, CardEdge);
        }

        // ---------------- sub-boss card ----------------

        const float CardX = 1120, CardY = 124, CardW = 440, CardH = 736, PortPad = 16, SpoilH = 52;

        /// <summary>
        /// A sub-boss's card: the foe himself on the screen at the top (his name and title on a nameplate, a seal over him while
        /// the stage is locked and a defeat stamp once he is beaten), then his taunt, the threat and the pay, the gear he gives up and
        /// the Fight button.
        /// </summary>
        void SubBossCardPanel(CampaignView view)
        {
            var card = view.Card;
            var rt = Ui.Node(cardColumn, "StageCard", CardX, CardY, CardW, CardH);
            if (enterCard) UiFx.In(rt, UiAnims.WRise(.45f));
            Ui.Box(rt, 0, 0, CardW, CardH, Ui.PanelA(0.985f));
            Ui.Grad(rt, 0, 0, CardW, CardH, Ui.A(CardAccent, daylightMap ? 0.14f : 0.10f), Ui.A(CardAccent, 0f));

            // the body's texts first: the screen takes the room they leave
            const float tx = 28, tw = CardW - 56;
            var eye = Ui.Label(rt, card.KindLine.ToUpperInvariant(), UiFont.Title, 13, CardGold, tx, 0, tw, 18, TextAnchor.MiddleLeft, 4.2f);
            string quote = card.Taunt != "" ? "“" + card.Taunt + "”" : card.Description;
            var q = Ui.Label(rt, quote, UiFont.Mincho, 18, Ui.A(CardInk, 0.86f), tx + 14, 0, tw - 14, 60, TextAnchor.UpperLeft, 0, true, 1.25f);
            float qH = q.preferredHeight;
            float spoilsH = card.Spoils.Length > 0 ? 20 + card.Spoils.Length * (SpoilH + 8) : 0;
            float bodyH = 20 + 18 + 12 + qH + 18 + 28 + 18 + spoilsH + (card.Cleared ? 26 : 0) + 6 + 66 + 26;
            float ph = Mathf.Max(260f, CardH - PortPad - bodyH);
            float pw = CardW - PortPad * 2;

            Portrait(rt, card, PortPad, PortPad, pw, ph);

            float cy = PortPad + ph + 20;
            if (card.RecommendedPower > 0) Ui.Label(rt, "POWER " + card.RecommendedPower, UiFont.Cond, 16, CardGold, 270, cy, 142, 20, TextAnchor.MiddleRight, 1.6f);
            eye.rectTransform.anchoredPosition = new Vector2(tx, -cy); cy += 18 + 12;
            // the taunt, with an accent rule down its left like a scroll's margin
            Ui.Box(rt, tx, cy + 2, 2, qH - 4, Ui.A(CardAccent, 0.8f));
            q.rectTransform.anchoredPosition = new Vector2(tx + 14, -cy); q.rectTransform.sizeDelta = new Vector2(tw - 14, qH); cy += qH + 18;

            // threat and pay
            Ui.Box(rt, tx, cy - 9, tw, 1, daylightMap ? Ui.A(look.Accent, 0.28f) : Ui.Hair);
            UiParts.Pips(rt, tx, cy + 12, card.Threat, 10f, daylightMap ? look.Accent : (Color?)null);
            Ui.Label(rt, card.ThreatLabel.ToUpperInvariant(), UiFont.Title, 14, CardInk, tx + 3 * 22 + 2 * 10 + 14, cy, 140, 28, TextAnchor.MiddleLeft, 2.8f);
            Pay(rt, card, tx + tw, cy);
            cy += 28 + 18;

            // the gear he gives up
            if (card.Spoils.Length > 0)
            {
                Ui.Label(rt, "SPOILS", UiFont.Cond, 12, CardSub, tx, cy, 200, 14, TextAnchor.MiddleLeft, 3.2f);
                cy += 20;
                foreach (var s in card.Spoils) { SpoilRow(rt, s, tx, cy, tw); cy += SpoilH + 8; }
            }
            if (card.Cleared)
            {
                Ui.Label(rt, "DEFEATED · REPLAY ANY TIME", UiFont.Cond, 13, CardHot, tx, cy, tw, 20, TextAnchor.MiddleLeft, 2.4f);
                cy += 26;
            }
            cy += 6;

            if (daylightMap) Ui.Box(rt, 0, 0, CardW, 2, CardGold);
            Ui.Frame(rt, 0, 0, CardW, CardH, 1.5f, CardEdge);
            UiParts.Brush(rt, Nav, "fight", tx, cy, tw, 66, card.CanStart ? "戦" : "", card.Action.ToUpperInvariant(), 26, 28, 8.84f, !card.CanStart, () => C.BeginLoadout(), CardButtonTheme);
        }

        /// <summary>The foe's card faces the map, with a location tag and a nameplate.</summary>
        void Portrait(RectTransform card, StageCard c, float x, float y, float w, float h)
        {
            var port = Ui.Node(card, "Portrait", x, y, w, h);
            Ui.Box(port, 0, 0, w, h, daylightMap ? look.Ground : Ui.Sky3);
            bool placed = Screenplay.TryLocationOf(c.StageId, out var location);
            var pic = Ui.Node(port, "Foe", 0, 0, w, h).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            bool painted = hollow;
            if (hollow)
            {
                foe?.Rest();
                bool front = c.PortraitFoe == "corrupted_rem";
                PortraitCards.Bind(pic, Ui.Tex("Portraits/" + c.PortraitFoe + (front ? "_front" : "")), mirror: !front);
            }
            else painted = ProfileKage.ShowCard(pic, CharacterCatalog.Get(c.PortraitFoe), foe, mirror: true);
            if (c.Locked) pic.color = new Color(.2f, .13f, .12f, 1f);
            if (!painted)
            {
                var k = ProfileKage.EnsureFoe(ref foe, flow.transform, Root, c.PortraitFoe, w, h, placed ? location : (Location?)null, c.StageId);
                if (k != null) ProfilePicture.Show(pic, k, w, h);
                else pic.color = Color.clear;
            }
            bool daylight = !c.Locked && (c.PortraitFoe == "corrupted_rem" || (!painted && placed && location == Location.Fortress));
            Ui.Label(port, c.Kanji != "" ? c.Kanji : "鬼", UiFont.Mincho, 48,
                daylight ? ActLook.SkyInkSoft : Ui.A(CardInk, .9f), 16, 52, 90, 90, TextAnchor.UpperLeft);

            // the nameplate: a dark fade, an accent tick, his name and title
            NamePlate(port, w, h);
            Ui.Box(port, 20, h - 88, 3, 66, c.Locked ? CardSub : CardAccent);
            Ui.Label(port, c.FoeName, UiFont.Mincho, hollow ? 35 : 40, c.Locked ? CardSub : CardInk, 34, h - 94, w - 60, 48, TextAnchor.MiddleLeft);
            if (c.FoeTitle != "")
                Ui.Label(port, c.FoeTitle.ToUpperInvariant(), UiFont.Title, 14, c.Locked ? Ui.A(CardSub, 0.8f) : CardEdge, 35, h - 38, w - 60, 16, TextAnchor.MiddleLeft, hollow ? 1.4f : 3.6f);

            if (placed) PlaceTag(port, location, 20, 18, w - 40, daylight && !hollow);
            if (c.Locked) Seal(port, w, h);
            else if (c.Cleared) Stamp(port, w - 82, 54);

            Corners(port, w, h, 18f, c.Locked ? CardDim : CardEdge);
            Ui.Frame(port, 0, 0, w, h, 1f, Ui.A(CardDim, 0.8f));
            // the screen uncovers itself upward and a sheen crosses it, like the act boss's art card
            if (enterCard)
            {
                var sheen = ButtonSheen.Add(port, w, h);
                UiRevealUp.On(port, h);
                sheen.PlayAfter(1.1f, 1.4f);
            }
            else port.gameObject.AddComponent<RectMask2D>();
        }

        /// <summary>A gold L at each corner of the screen.</summary>
        static void Corners(Transform p, float w, float h, float len, Color c)
        {
            const float t = 2f, i = 6f;
            Ui.Box(p, i, i, len, t, c); Ui.Box(p, i, i, t, len, c);
            Ui.Box(p, w - i - len, i, len, t, c); Ui.Box(p, w - i - t, i, t, len, c);
            Ui.Box(p, i, h - i - t, len, t, c); Ui.Box(p, i, h - i - len, t, len, c);
            Ui.Box(p, w - i - len, h - i - t, len, t, c); Ui.Box(p, w - i - t, h - i - len, t, len, c);
        }

        /// <summary>A locked stage: a seal over the foe's shadow.</summary>
        void Seal(Transform p, float w, float h)
        {
            float cx = w / 2f, cy = h * 0.42f;
            Ui.Glow(p, cx, cy, 90, Ui.A(Ui.Panel, 0.8f), 1.2f);
            Ui.Diamond(p, cx, cy, 58, Ui.PanelA(0.92f), CardDim, 1.5f, true);
            LockIcon(p, cx, cy + 2, CardInk);
            Ui.Label(p, "SEALED", UiFont.Title, 13, CardSub, cx - 100, cy + 40, 200, 18, TextAnchor.MiddleCenter, 4.2f);
        }

        /// <summary>A beaten foe: a seal stamped at a slant, 討 (struck down).</summary>
        void Stamp(Transform p, float x, float y)
        {
            const float s = 62f;
            var st = Ui.Node(p, "Defeated", x, y, s, s);
            st.pivot = new Vector2(0.5f, 0.5f);
            st.anchoredPosition = new Vector2(x + s / 2f, -y - s / 2f);
            st.localRotation = Quaternion.Euler(0f, 0f, -9f);
            Ui.Box(st, 0, 0, s, s, Ui.PanelA(.98f));
            Ui.Frame(st, 0, 0, s, s, 2.5f, Ui.A(CardHot, 0.9f));
            Ui.Frame(st, 5, 5, s - 10, s - 10, 1f, Ui.A(CardHot, 0.6f));
            Ui.Label(st, "討", UiFont.Mincho, 34, CardHot, 0, 0, s, s, TextAnchor.MiddleCenter);
        }

        /// <summary>The coins and gems the stage pays, right-aligned to <paramref name="right"/>.</summary>
        void Pay(Transform rt, StageCard card, float right, float cy)
        {
            float rx = right;
            if (card.Gems > 0)
            {
                var g = Ui.Label(rt, "+" + card.Gems, UiFont.Title, 18, CardEdge, rx - 80, cy, 80, 28, TextAnchor.MiddleRight);
                float gw = UiParts.Width(g);
                Ui.Diamond(rt, rx - gw - 13, cy + 14, 11, Ui.Ruby, Ui.Ruby, 0);
                rx = rx - gw - 13 - 22;
            }
            var coins = Ui.Label(rt, "+" + card.Coins, UiFont.Title, 18, CardEdge, rx - 100, cy, 100, 28, TextAnchor.MiddleRight);
            float cw = UiParts.Width(coins);
            Ui.Disc(rt, rx - cw - 15, cy + 14, 9, CardEdge);
            Ui.Disc(rt, rx - cw - 15, cy + 14, 5, Ui.Mix(CardEdge, Ui.Panel, 0.45f));
        }

        /// <summary>One item the stage gives: its picture in a well, its name, its kind and whether Kage has it already.</summary>
        void SpoilRow(Transform card, StageSpoil s, float x, float y, float w)
        {
            var row = Ui.Node(card, "Spoil_" + s.Id, x, y, w, SpoilH);
            Ui.Box(row, 0, 0, w, SpoilH, new Color(10f / 255f, 6f / 255f, 6f / 255f, 0.6f));
            Ui.Frame(row, 0, 0, w, SpoilH, 1, s.Owned ? Ui.Hair : (daylightMap ? Ui.A(look.Accent, 0.50f) : Ui.GoldHair));
            var well = Ui.Node(row, "Well", 0, 0, SpoilH, SpoilH);
            well.gameObject.AddComponent<RectMask2D>();
            Ui.Grad(well, 0, 0, SpoilH, SpoilH, Ui.A(CardAccent, 0.28f), Ui.A(Ui.Panel, 0.9f));
            var art = GearArt.For(s.Kind, s.Id);
            if (art.Texture != null)
            {
                const float pad = 6f, inner = SpoilH - pad * 2f;
                var pic = Ui.Pic(well, art.Key, pad, pad, inner, inner, s.Owned ? new Color(1f, 1f, 1f, 0.55f) : (Color?)null);
                var t = pic.texture;
                float k = Mathf.Min(inner / t.width, inner / t.height);
                float iw = t.width * k, ih = t.height * k;
                Ui.Place(pic.rectTransform, pad + (inner - iw) / 2f, pad + (inner - ih) / 2f, iw, ih);
            }
            Ui.Box(row, SpoilH, 0, 1, SpoilH, Ui.Hair);
            float lx = SpoilH + 14;
            string kind = s.Kind == GearKind.Weapons ? "Weapon" : "Armour";
            Ui.Label(row, s.Name, UiFont.Cond, 20, s.Owned ? CardSub : CardInk, lx, 6, w - lx - 110, 24, TextAnchor.MiddleLeft);
            Ui.Label(row, kind.ToUpperInvariant(), UiFont.Cond, 12, CardSub, lx, 30, 160, 16, TextAnchor.MiddleLeft, 2.8f);
            Ui.Label(row, s.Owned ? "CLAIMED" : "FIRST CLEAR", UiFont.Cond, 12, s.Owned ? CardSub : CardEdge, w - 120, 0, 106, SpoilH, TextAnchor.MiddleRight, 2.4f);
        }

        /// <summary>
        /// The top of a stage card: a picture of the stage's location (<see cref="ProfileKage.EnsurePlace"/>: the same backdrop and weather
        /// the stage is fought in), its name on a tag, fading into the card's body.
        /// </summary>
        void PlaceStrip(Transform card, string stageId, Location location, float w, float h)
        {
            if (h < 20f) return;
            var rt = Ui.Node(card, "Place", 0, 0, w, h);
            rt.gameObject.AddComponent<RectMask2D>();
            Ui.Box(rt, 0, 0, w, h, daylightMap ? look.Ground : Ui.Sky3);
            if (location == Location.HollowPoint)
            {
                var stage = GameRules.Stage(stageId);
                var image = Ui.Node(rt, "RoadFoe", 0, 0, w, h).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                PortraitCards.Bind(image, Ui.Tex(PortraitCards.Key(stage.Enemy)), mirror: true);
                PlaceTag(rt, location, 28, 22, w - 56);
                Ui.Grad(rt, 0, h - 60, w, 60, Ui.PanelA(0f), Ui.PanelA(0.95f));
                return;
            }
            var k = ProfileKage.EnsurePlace(ref place, flow.transform, Root, location, stageId, w, h);
            var pic = Ui.Node(rt, "Scene", 0, 0, w, h).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            ProfilePicture.Show(pic, k, w, h);
            PlaceTag(rt, location, 28, 22, w - 56, location == Location.Fortress);
            Ui.Grad(rt, 0, h - 60, w, 60, Ui.PanelA(0f), Ui.PanelA(0.95f));
        }

        static void NamePlate(Transform port, float w, float h)
        {
            Ui.Grad(port, 0, h - 158, w, 158, Color.clear, Ui.Panel, false, Ui.PanelA(.95f));
        }

        /// <summary>Where the stage is fought: an accented diamond and the location's name, small caps, over the picture.</summary>
        void PlaceTag(Transform p, Location location, float x, float y, float w, bool daylight = false)
        {
            // On the Fortress sky, the same ink as the map reads across the sun.
            // On paintings and night scenes, shade the top edge of the picture.
            if (!daylight) Ui.Grad(p, 0, 0, w + 2 * x, 88, Ui.Panel, Color.clear, false, Ui.PanelA(.96f));
            Ui.Diamond(p, x + 5, y + 9, 9, daylight ? ActLook.SkyInk : CardEdge, CardEdge, 0);
            Ui.Label(p, Screenplay.NameOf(location).ToUpperInvariant(), UiFont.Title, 14,
                daylight ? ActLook.SkyInk : CardInk, x + 18, y, w - 18, 18, TextAnchor.MiddleLeft, 3.6f);
        }

        static void Strip(Transform card, float w, float h)
        {
            if (h < 20f) return;
            var rt = Ui.Node(card, "Strip", 0, 0, w, h);
            Ui.Grad(rt, 0, 0, w, h, Ui.Mix(Ui.Acc, Ui.Sky1, 0.12f), Ui.Mix(Ui.Acc, Ui.Sky1, 0.30f));
            float sunY = Mathf.Min(h * 0.45f, 120f);
            UiFx.Loop(Ui.Glow(rt, 300, sunY, 90, Ui.A(Ui.Sun1, 0.25f), 1.5f).transform, UiAnims.WGlow(5f));
            Ui.Disc(rt, 300, sunY, 48, Ui.Sun1);
            float by = h - 8f;
            Ui.Ground2(rt, new float[] { 0, by - 34, 80, by - 54, 160, by - 42, 240, by - 60, 340, by - 46, 440, by - 58 }, h, Ui.Mix(Ui.Acc, Ui.Sky1, 0.12f)).rectTransform.sizeDelta = new Vector2(w, h);
            // the bridge
            var arc = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                float x = Mathf.Lerp(20f, 420f, t);
                float y = Mathf.Lerp(Mathf.Lerp(by - 10f, by - 80f, t), Mathf.Lerp(by - 80f, by - 14f, t), t);
                arc.Add(new Vector2(x, y));
            }
            Ui.Line(rt, arc.ToArray(), 7f, Ui.Hex("#0c0605"));
            Ui.Disc(rt, 226, by - 66, 3.2f, Ui.Hex("#0c0605"));
            Ui.Grad(rt, 0, h - 60, w, 60, Ui.PanelA(0f), Ui.PanelA(0.95f));
        }
    }
}
