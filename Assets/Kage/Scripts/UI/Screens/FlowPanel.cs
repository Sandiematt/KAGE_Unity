using UnityEngine;

namespace Kage
{
    /// <summary>
    /// One screen or overlay of the campaign flow. It owns a 1600 x 900 rectangle under the stage and a <see cref="NavGroup"/>;
    /// <see cref="Rebuild"/> draws it again from the controller's state (like the JS render functions), keeping the focus on the
    /// item with the same key.
    /// </summary>
    public abstract class FlowPanel
    {
        protected readonly GameFlow flow;
        public readonly RectTransform Root;
        public readonly NavGroup Nav;

        protected FlowController C { get { return flow.Controller; } }

        protected FlowPanel(GameFlow flow, RectTransform stage, string name)
        {
            this.flow = flow;
            Root = Ui.Fill(stage, name);
            // each screen and overlay batches on its own canvas: a redraw or an animation on one (a focus tween, the title's clouds, a
            // pulse) no longer makes the whole flow canvas, every other screen and overlay with it, rebuild its batches
            Root.gameObject.AddComponent<Canvas>();
            Nav = new NavGroup(stage);
            Root.gameObject.SetActive(false);
        }

        /// <summary>The panel is on show. One that is only waiting for the wipe's stroke to cover it (<see cref="Leave"/>) no longer is.</summary>
        public bool Visible { get { return Root.gameObject.activeSelf && !leaving; } }

        bool leaving;
        CanvasGroup group;

        /// <summary>The whole panel's alpha and whether it takes the mouse.</summary>
        internal CanvasGroup Group
        {
            get
            {
                if (group == null && !Root.TryGetComponent(out group)) group = Root.gameObject.AddComponent<CanvasGroup>();
                return group;
            }
        }

        /// <summary>The key of the item that gets the focus when the panel opens.</summary>
        protected virtual string DefaultFocus { get { return null; } }

        /// <summary>The key that gets the focus once the panel is built again; a panel can send it somewhere else than where it was.</summary>
        protected virtual string FocusAfterBuild(string key) { return key; }

        protected abstract void Build();

        /// <summary>
        /// What the panel shows is always the same, so it is built once and only shown again after that. The controls guide is hundreds of parts, and opening it stopped the menu for a fifth of a
        /// second each time; now the splash builds it (<see cref="GamePreload"/>).
        /// </summary>
        protected virtual bool Keeps { get { return false; } }

        /// <summary>True while the panel is built for the moment it opens: entrances (the JS <c>animation: rise</c>) play only then, not on every redraw.</summary>
        protected bool Fresh { get; private set; }

        /// <summary>Plays a JS entrance on a node when the panel is opening (and a screen with motion off shows the end state at once).</summary>
        protected void Enter(Transform node, UiAnim anim)
        {
            if (Fresh && node != null) UiFx.In(node, anim);
        }

        public void Show()
        {
            Root.gameObject.SetActive(true);
            Settle();
            Fresh = true;
            Rebuild(DefaultFocus);
            Fresh = false;
        }

        public void Hide()
        {
            Root.gameObject.SetActive(false);
            Settle();
        }

        /// <summary>The next screen is up: this one stays in the picture, deaf, until the wipe's stroke covers it and the flow hides it.</summary>
        internal void Leave()
        {
            leaving = true;
            Group.interactable = Group.blocksRaycasts = false;
        }

        void Settle()
        {
            if (!leaving) return;
            leaving = false;
            Group.interactable = Group.blocksRaycasts = true;
        }

        /// <summary>Brings the open panel up to date with the controller: in place when it can (<see cref="TryUpdate"/>), else built again.</summary>
        public void Refresh()
        {
            if (!TryUpdate()) Rebuild();
        }

        /// <summary>
        /// Changes what is on show (a selection, a scroll, a card) without building the panel again. False when something else changed as well and only a
        /// <see cref="Rebuild"/> shows it. The focus stays on its item, or on the item with its key if that one was made anew.
        /// </summary>
        protected virtual bool TryUpdate() { return false; }

        /// <summary>Takes down what stands under <paramref name="holder"/>, its buttons with it, so a part of the panel can be built again.</summary>
        protected void Empty(Transform holder)
        {
            Nav.RemoveUnder(holder);
            for (int i = holder.childCount - 1; i >= 0; i--)
            {
                var child = holder.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }

        public void Rebuild(string focusKey = null)
        {
            if (focusKey == null && Nav.Focus != null) focusKey = Nav.Focus.key;
            if (Keeps && Root.childCount > 0) { Nav.SetFocus(FocusAfterBuild(focusKey)); return; }
            for (int i = Root.childCount - 1; i >= 0; i--)
            {
                var child = Root.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
            Nav.Clear();
            Build();
            Nav.SetFocus(FocusAfterBuild(focusKey));
        }

        /// <summary>Applies a command; the panel can use it before the focus does. Returns true if used.</summary>
        public virtual bool Handle(MenuCommand cmd)
        {
            if (Nav.Handle(cmd)) return true;
            if (cmd == MenuCommand.Back) { C.Back(); return true; }
            return false;
        }

        public virtual void Tick() { }
    }
}
