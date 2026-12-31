using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// What the title's Records diamond shows (JS openProfile): Kage's level, duels won and lost, bosses broken, stages cleared, flawless
    /// wins and weapons owned, and the experience bar.
    /// </summary>
    public sealed class RecordsOverlay : FlowPanel
    {
        public RecordsOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Records") { }

        protected override string DefaultFocus { get { return "close"; } }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back) { flow.CloseInfo(); return true; }
            return base.Handle(cmd);
        }

        /// <summary>The cells of the grid, value and label. The JS counts of Echo Trials and New Game+ are left out: this game has neither.</summary>
        public static string[][] Cells(SaveData s)
        {
            int total = 0, broken = 0, cleared = 0, playable = 0, weapons = 0;
            foreach (var w in JsTables.AllWeapons) if (!w.Enemy && !GameRules.IsWithheld(GearKind.Weapons, w.Id) && GameRules.Item(GearKind.Weapons, w.Id) != null) weapons++;
            foreach (var st in GameRules.Stages)
            {
                if (st.ComingSoon) continue;
                playable++;
                if (GameRules.IsStageComplete(s, st.Id)) cleared++;
                if (st.Kind == "boss" || st.Kind == "subboss" || st.Kind == "echo") { total++; if (GameRules.DefeatedCount(s, st.Id) > 0) broken++; }
            }
            return new[]
            {
                new[] { s.stats.wins.ToString(), "Duels won" }, new[] { s.stats.losses.ToString(), "Defeats" },
                new[] { broken + " / " + total, "Bosses broken" }, new[] { cleared + " / " + playable, "Stages cleared" },
                new[] { s.stats.perfects.ToString(), "Flawless wins" }, new[] { LoadoutScreen.OwnedWeapons(s).Count + " / " + weapons, "Weapons owned" },
            };
        }

        protected override void Build()
        {
            var s = C.Save;
            const float w = 840f, pad = 44f, gridY = 136f, tileH = 96f, gap = 14f, heroW = 236f;
            var cells = Cells(s);
            float gridH = tileH * 2 + gap;
            float xpY = gridY + gridH + 26f;
            float btnY = xpY + 46f + 26f;
            float h = btnY + 52f + 32f;
            var card = OverlayKit.Centered(Root, w, h, Fresh);
            HomeKit.Header(card, pad, 30, "Records", "Kage", "Level " + s.level, 40, 560f);

            // the win rate leads, large, in the lit tile (the Continue card's face); the duels it is made of under it
            int fought = s.stats.wins + s.stats.losses;
            var hero = HomeKit.Tile(card, pad, gridY, heroW, gridH, true, "WinRate");
            Ui.Label(hero, "WIN RATE", UiFont.Title, 13, Ui.Gold, 22, 22, heroW - 30, 20, TextAnchor.MiddleLeft, 2.2f);
            var pct = Ui.Label(hero, fought > 0 ? Mathf.RoundToInt(100f * s.stats.wins / fought) + "%" : "—", UiFont.Mincho, 64, Ui.Bone, 18, 48, heroW - 30, 84, TextAnchor.MiddleLeft);
            var psh = pct.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            psh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            psh.effectDistance = new Vector2(0f, -2f);
            Ui.Grad(hero, 22, 142, heroW - 44, 1, Ui.A(Ui.Gold, 0.6f), Ui.A(Ui.Gold, 0f), true);
            Ui.Label(hero, cells[0][0] + " WON  ·  " + cells[1][0] + " LOST", UiFont.Title, 14, Ui.Bone, 22, 154, heroW - 30, 22, TextAnchor.MiddleLeft, 1.4f);

            // the other four in a two by two grid beside it
            float gx = pad + heroW + gap, tw = (w - pad - gx - gap) / 2f;
            for (int i = 2; i < cells.Length; i++)
            {
                int k = i - 2;
                var tile = HomeKit.Tile(card, gx + (k % 2) * (tw + gap), gridY + (k / 2) * (tileH + gap), tw, tileH, false, "Stat_" + i);
                HomeKit.Stat(tile, tw, tileH, cells[i][0], cells[i][1]);
            }
            XpBar(card, pad, xpY, w - pad * 2, s);
            OverlayKit.CloseRow(card, Nav, pad - 6, btnY, "Close", () => flow.CloseInfo());
        }

        /// <summary>The experience line: the name and the count in Cinzel, the bar in gold on a dark crimson track.</summary>
        public static void XpBar(Transform card, float x, float y, float w, SaveData s)
        {
            int need = GameRules.XpForLevel(s.level);
            Ui.Label(card, "EXPERIENCE", UiFont.Title, 14, Ui.Gold, x, y, 300, 24, TextAnchor.MiddleLeft, 2.6f);
            Ui.Label(card, UiParts.Num(s.xp) + " / " + UiParts.Num(need), UiFont.Title, 15, Ui.Bone, x, y, w, 24, TextAnchor.MiddleRight);
            Ui.Box(card, x, y + 34, w, 8f, Ui.Mix(Ui.Acc, Ui.Panel, 0.2f));
            Ui.Frame(card, x, y + 34, w, 8f, 1, Ui.A(HomeKit.Edge, 0.35f));
            float f = Mathf.Clamp01(s.xp / (float)need);
            if (f > 0f) Ui.Grad(card, x + 1, y + 35, (w - 2) * f, 6f, Ui.GoldDim, Ui.Gold, true);
        }
    }

    /// <summary>The title's Trophies diamond (JS openTrophies): every boss stage with its kanji, whether it has fallen and where.</summary>
    public sealed class TrophiesOverlay : FlowPanel
    {
        // each foe's kanji, drawn in the Yuji Boku subset (UiFont.Kanji), so only its glyphs are used: Kuroe the Ink Censor 読 (the reader),
        // Garan the Stormbroken 嵐, Hisame the Rain Courier 水, Shiden the Last Lieutenant 盾 (the last shield), Raikon 雷, Akari 霧
        static readonly System.Collections.Generic.Dictionary<string, string> Glyph = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Kuroe", "読" }, { "Garan", "嵐" }, { "Hisame", "水" }, { "Shiden", "盾" }, { "Raikon", "雷" }, { "Akari", "霧" },
            { "Gonryu", "門" }, { "Shizune", "師" }, { "Moro", "導" }, { "Nagi", "凪" }, { "Soma", "黙" },       // as on their ink banners (InkBanner)
        };

        /// <summary>The kanji a foe's trophy shows (影, Kage's own, for a foe without one).</summary>
        public static string GlyphOf(string foe)
        {
            string g;
            return foe != null && Glyph.TryGetValue(foe, out g) ? g : "影";
        }

        // four across: with Act III's the foes fill four rows, which is what fits in the height of an overlay card (OverlayKit.Centered)
        const int Columns = 4;
        const float W = 1480f, Pad = 44f, TopY = 158f, TileH = 111f, Gap = 16f;

        public TrophiesOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Trophies") { }

        protected override string DefaultFocus { get { return "close"; } }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back) { flow.CloseInfo(); return true; }
            return base.Handle(cmd);
        }

        protected override void Build()
        {
            var s = C.Save;
            var rows = new System.Collections.Generic.List<CampaignStage>();
            foreach (var st in GameRules.Stages) if (!st.ComingSoon && (st.Kind == "boss" || st.Kind == "subboss" || st.Kind == "echo")) rows.Add(st);
            const float w = W;
            int lines = Mathf.Max(1, (rows.Count + Columns - 1) / Columns);
            float gridBottom = TopY + lines * TileH + (lines - 1) * Gap;
            float btnY = gridBottom + 26f;
            float h = btnY + 52f + 32f;
            int fallen = 0;
            foreach (var st in rows) if (GameRules.DefeatedCount(s, st.Id) > 0) fallen++;

            var card = OverlayKit.Centered(Root, w, h, Fresh);
            float y = HomeKit.Header(card, Pad, 30, "Trophies", fallen + " of " + rows.Count + " fallen", "Fallen Foes", 40, 700f);
            // the tally as a line of diamonds under the title: one per foe, crimson once it has fallen
            for (int i = 0; i < rows.Count; i++)
            {
                bool got = GameRules.DefeatedCount(s, rows[i].Id) > 0;
                Ui.Diamond(card, Pad + 8 + i * 24, y + 10, 12, got ? Ui.Acc : Ui.PanelA(0.9f), got ? Ui.Gold : Ui.GoldDim, 1.2f);
            }

            float colW = (w - Pad * 2 - Gap * (Columns - 1)) / Columns;
            for (int i = 0; i < rows.Count; i++)
            {
                var st = rows[i];
                bool got = GameRules.DefeatedCount(s, st.Id) > 0;
                float x = Pad + (i % Columns) * (colW + Gap), ty = TopY + (i / Columns) * (TileH + Gap);
                var rt = HomeKit.Tile(card, x, ty, colW, TileH, got, "Tro_" + st.Id);
                string foe = st.Foe ?? st.Name;
                // the foe's kanji in a home diamond: crimson with a gold edge once fallen, dark until then
                Ui.Diamond(rt, 52, TileH / 2f, 56, got ? Ui.Acc : Ui.PanelA(0.9f), got ? Ui.Gold : Ui.GoldDim, 1.5f);
                Ui.Label(rt, GlyphOf(foe), UiFont.Kanji, 30, got ? Ui.Bone : Ui.A(Ui.Muted, 0.75f), 12, 0, 80, TileH, TextAnchor.MiddleCenter);
                float tx = 108f, tw = colW - tx - 14f;
                var nm = Ui.Label(rt, foe, UiFont.Mincho, 26, got ? Ui.Bone : Ui.A(Ui.Bone, 0.62f), tx, 16, tw, 34, TextAnchor.MiddleLeft);
                if (got)
                {
                    var sh = nm.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                    sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
                    sh.effectDistance = new Vector2(0f, -1.5f);
                }
                string place = GameRules.ChapterOf(st.Id).Name + " · " + (st.FoeTitle ?? "");
                Ui.Label(rt, place, UiFont.Body, 15, got ? Ui.A(Ui.Bone, 0.8f) : Ui.A(Ui.Muted, 0.7f), tx, 50, tw, 24, TextAnchor.MiddleLeft);
                if (got) Ui.Diamond(rt, tx + 5, 92, 7, Ui.Gold, Ui.Gold, 0);
                Ui.Label(rt, got ? "DEFEATED" : "NOT YET DEFEATED", UiFont.Title, 12, got ? Ui.Gold : Ui.A(Ui.Muted, 0.65f), got ? tx + 16 : tx, 82, tw, 20, TextAnchor.MiddleLeft, 2.2f);
            }
            OverlayKit.CloseRow(card, Nav, Pad - 6, btnY, "Close", () => flow.CloseInfo());
        }
    }

    /// <summary>
    /// The title's Profile diamond (JS openLoadout): Kage himself, live, in what he wears (<see cref="ProfileKage"/>), his weapon,
    /// hairstyle and armor beside him (each with its Armory tile art), his health and defence, his level and experience, and a way
    /// into the Armory.
    /// </summary>
    public sealed class ProfileOverlay : FlowPanel
    {
        public ProfileOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Profile") { }

        protected override string DefaultFocus { get { return "armory"; } }

        ProfileKage kage;

        /// <summary>The live Kage on show, for tests and screenshots.</summary>
        public ProfileKage Kage { get { return kage; } }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back) { flow.CloseInfo(); return true; }
            return base.Handle(cmd);
        }

        static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (c >= 32) sb.Append(c);
            return sb.ToString();
        }

        static readonly Color Line = Ui.Hex("#3a342b");

        // card 880 x 680: portrait left, gear rows right, stats and experience under the rows, the buttons along the bottom
        const float W = 880f, H = 664f, Pad = 44f, TopY = 140f, PortW = 300f, PortH = 400f, ColGap = 28f, RowH = 78f, RowGap = 12f;

        protected override void Build()
        {
            var s = C.Save;
            var card = OverlayKit.Card(Root, (1600 - W) / 2f, (900 - H) / 2f, W, H, Fresh);
            HomeKit.Header(card, Pad, 30, "Profile", "Kage", "Level " + s.level, 40, 600f);

            Portrait(card, s);

            float cx = Pad + PortW + ColGap, cw = W - Pad - cx;
            string[] ids = { GameRules.HeldWeapon(s), s.equipped.hairstyle, s.equipped.armor };
            GearKind[] kinds = { GearKind.Weapons, GearKind.Hairstyles, GearKind.Armors };
            string[] kindNames = { "Weapon", "Headwear", "Armor" };
            for (int i = 0; i < 3; i++)
            {
                var item = GameRules.Item(kinds[i], ids[i]);
                int lv = kinds[i] == GearKind.Hairstyles ? 0 : GearLevel(s, kinds[i], ids[i]);
                GearRow(card, cx, TopY + i * (RowH + RowGap), cw, kinds[i], ids[i], item != null ? Clean(item.Name) : "—", kindNames[i], lv);
            }

            // health and defence, then the experience bar, under the rows and level with the portrait's foot
            float sy = TopY + 3 * (RowH + RowGap) + 6f;
            var stats = GameRules.PlayerCombatStats(s);
            Stat(card, cx, sy, cw / 2f - 10f, GameRules.PlayerMaxHp(s).ToString(), "Health");
            Stat(card, cx + cw / 2f + 10f, sy, cw / 2f - 10f, Mathf.RoundToInt((float)stats.Defense * 100f) + "%", "Defense");
            RecordsOverlay.XpBar(card, cx, TopY + PortH - 44f, cw, s);

            float by = H - 32 - 52;
            HomeKit.Row(card, Nav, "armory", Pad - 6, by, HomeKit.CompactWidth(card, "Open Armory") + 60f, "鎧", "Open Armory", () => { flow.CloseInfo(); C.OpenArmory(); }, compact: true);
            OverlayKit.CloseRow(card, Nav, Pad + PortW + ColGap - 6, by, "Close", () => flow.CloseInfo());
        }

        static int GearLevel(SaveData s, GearKind kind, string id)
        {
            var owned = kind == GearKind.Weapons ? s.owned.weapons : s.owned.armors;
            int lv;
            return id != null && owned != null && owned.TryGetValue(id, out lv) && lv > 0 ? lv : 1;
        }

        /// <summary>Kage, live, in front of the red sun: the glow is clipped to the frame so it never spills over the card.</summary>
        void Portrait(RectTransform card, SaveData s)
        {
            var port = Ui.Node(card, "Portrait", Pad, TopY, PortW, PortH);
            port.gameObject.AddComponent<RectMask2D>();
            Ui.Box(port, 0, 0, PortW, PortH, Ui.Sky3);
            // the sun, the ground and Kage are one picture, drawn like the pre-fight screen's Kage (ProfileKage)
            var k = ProfileKage.Ensure(ref kage, flow.transform, Root, s, PortW, PortH);
            var pic = Ui.Node(port, "Kage", 0, 0, PortW, PortH).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            ProfilePicture.Show(pic, k, PortW, PortH);

            Ui.Label(port, "影", UiFont.Kanji, 40, Ui.A(Ui.Bone, 0.16f), 14, 10, 60, 60, TextAnchor.UpperLeft);
            Ui.Box(card, Pad, TopY, PortW, 2, Ui.Gold);
            Ui.Frame(card, Pad, TopY, PortW, PortH, 1.5f, HomeKit.Edge);
            Ui.Frame(card, Pad + 4, TopY + 4, PortW - 8, PortH - 8, 1f, Ui.A(Ui.Gold, 0.2f));
        }

        static void GearRow(RectTransform card, float x, float y, float w, GearKind kind, string id, string name, string kindName, int lv)
        {
            var row = HomeKit.Tile(card, x, y, w, RowH, false, "Gear_" + kindName);
            // the item's art in a square well on the left
            var well = Ui.Node(row, "Well", 0, 0, RowH, RowH);
            well.gameObject.AddComponent<RectMask2D>();
            Ui.Grad(well, 0, 0, RowH, RowH, Ui.A(Ui.Acc, 0.24f), Ui.PanelA(0.92f));
            var a = GearArt.For(kind, id);
            if (!string.IsNullOrEmpty(id) && a.Texture != null)
            {
                float pad = 8f, inner = RowH - pad * 2f;
                var pic = Ui.Pic(well, a.Key, pad, pad, inner, inner);
                Fit(pic, inner, inner);
            }
            Ui.Box(row, RowH, 0, 1, RowH, Ui.A(HomeKit.Edge, 0.45f));
            float tx = RowH + 18f;
            Ui.Label(row, name, UiFont.Mincho, 24, Ui.Bone, tx, 10, w - tx - 70, 34, TextAnchor.MiddleLeft);
            Ui.Label(row, kindName.ToUpperInvariant(), UiFont.Title, 12, Ui.A(Ui.Gold, 0.8f), tx, 46, 200, 18, TextAnchor.MiddleLeft, 2.2f);
            if (lv > 0) Ui.Label(row, "LV " + lv, UiFont.Title, 16, Ui.Gold, w - 80, 0, 64, RowH, TextAnchor.MiddleRight, 1.2f);
        }

        static void Stat(RectTransform card, float x, float y, float w, string value, string label)
        {
            var tile = HomeKit.Tile(card, x, y, w, 66, false, "PStat_" + label);
            Ui.Label(tile, value, UiFont.Title, 24, Ui.Bone, 16, 6, w - 24, 32, TextAnchor.MiddleLeft);
            Ui.Label(tile, label.ToUpperInvariant(), UiFont.Title, 11, Ui.A(Ui.Gold, 0.8f), 16, 40, w - 24, 18, TextAnchor.MiddleLeft, 2.2f);
        }

        static void Fit(RawImage pic, float w, float h)
        {
            var t = pic.texture;
            if (t == null) return;
            float k = Mathf.Min(w / t.width, h / t.height);
            float iw = t.width * k, ih = t.height * k;
            pic.rectTransform.anchoredPosition += new Vector2((w - iw) / 2f, -(h - ih) / 2f);
            pic.rectTransform.sizeDelta = new Vector2(iw, ih);
        }
    }
}
