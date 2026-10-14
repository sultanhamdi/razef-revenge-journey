using System;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// A page shown by a <see cref="PageHost"/> (Cara Main, Pengaturan, Kredit). The host ticks <see cref="menu"/>
    /// while the page is on top and pops the page on <see cref="Back"/> or Esc.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class MenuPageView : MonoBehaviour
    {
        public MenuList menu;
        public MenuButtonItem back;

        public event Action Back;

        bool backWired;

        protected virtual void Awake() => WireBack();

        protected void WireBack()
        {
            if (backWired || back == null) return;
            backWired = true;
            back.Activated += () => Back?.Invoke();
        }
    }
}
