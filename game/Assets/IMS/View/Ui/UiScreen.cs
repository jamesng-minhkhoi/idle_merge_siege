using IMS.App;
using UnityEngine;

namespace IMS.View
{
    /// <summary>Pages and questions that lie over the current game state.</summary>
    public enum UiPage { None, Pause, Leave, Settings, Language, Book, Looks, BuyLook, IdleClaim, Unlock, HelpOffer }

    /// <summary>What a screen may ask for. The router implements it; screens never talk to each other.</summary>
    public interface IUiHost
    {
        GameSession Session { get; }
        SettingsStore Settings { get; }
        bool ReducedMotion { get; }
        /// <summary>Writes the save file.</summary>
        void Save();
        /// <summary>Shows everything again from the session.</summary>
        void Refresh();
        /// <summary>Opens a page over the current one. arg: look id for BuyLook, unlock id for Unlock.</summary>
        void Open(UiPage page, string arg = null);
        /// <summary>Closes the top page and shows the one below it.</summary>
        void Back();
        /// <summary>Closes all pages.</summary>
        void CloseAll();
    }

    public abstract class UiScreen
    {
        protected readonly UiKit Kit;
        protected readonly IUiHost Host;
        public RectTransform Root { get; protected set; }
        public bool IsOpen { get { return Root != null && Root.gameObject.activeSelf; } }

        protected UiScreen(UiKit kit, IUiHost host)
        {
            Kit = kit;
            Host = host;
        }

        /// <summary>Shows the current session. arg as in IUiHost.Open. Must make no new objects after the first call.</summary>
        public abstract void Refresh(string arg = null);

        /// <summary>Called every frame while open. Movement here; with ReducedMotion jump to the end state.</summary>
        public virtual void Tick(float dt) { }

        public virtual void Show(bool on)
        {
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
        }
    }
}
