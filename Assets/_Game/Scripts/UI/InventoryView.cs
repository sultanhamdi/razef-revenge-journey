using System;
using Razef.Localization;
using Razef.Progression;
using TMPro;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// Inventory (Tab, spec 2026-12-12): the weapon in hand and the reserve side by side with their final stats and
    /// buffs. Pauses through the <see cref="ModalStack"/>. Picking the reserve card (click, Enter, or Q) takes that
    /// weapon in hand. <see cref="GameUI"/> decides when it opens and closes.
    /// </summary>
    public class InventoryView : MonoBehaviour
    {
        public GameObject root;
        public InventoryCardView heldCard;
        public InventoryCardView reserveCard;
        public TMP_Text hintText;

        ModalStack modals;
        Func<PlayerBuild> build;
        Func<bool> swap;
        UiInput input;
        bool hooked;

        public bool IsOpen => root.activeSelf;

        /// <summary>The reserve card is highlighted (otherwise the held one is).</summary>
        public bool ReserveHighlighted { get; private set; }

        bool HasFocus => IsOpen && (modals == null || modals.Top == (object)this);

        void Awake()
        {
            Hook();
            root.SetActive(false);
        }

        void OnEnable() => Loc.Changed += Relabel;

        void OnDisable() => Loc.Changed -= Relabel;

        void Hook()
        {
            if (hooked) return;
            hooked = true;
            foreach (var card in new[] { heldCard, reserveCard })
            {
                card.Hovered += c => Highlight(c == reserveCard);
                card.Clicked += c => { Highlight(c == reserveCard); Submit(); };
            }
        }

        /// <param name="swapWeapons">Takes the reserve in hand; false when it couldn't.</param>
        public void Bind(ModalStack modalStack, Func<PlayerBuild> currentBuild, Func<bool> swapWeapons)
        {
            Hook();
            modals = modalStack;
            build = currentBuild;
            swap = swapWeapons;
        }

        public void Open()
        {
            if (IsOpen || build?.Invoke() == null) return;
            Hook();
            root.SetActive(true);
            ReserveHighlighted = build().HasReserve;
            Relabel();
            (input ??= new UiInput()).Latch(); // the key the player was walking with must not move the highlight
            modals.Open(this);
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            modals.Close(this);
        }

        /// <summary>Re-renders both cards from the build, in the current language.</summary>
        public void Relabel()
        {
            var b = IsOpen ? build?.Invoke() : null;
            if (b == null) return;
            heldCard.Set(b.Weapon, b.Buffs);
            reserveCard.Set(b.ReserveWeapon, b.ReserveBuffs);
            hintText.text = Loc.T(b.HasReserve ? "inventory.hint" : "inventory.hint.close");
            Restyle();
        }

        /// <summary>←/→ move between the two cards; an empty reserve can't be highlighted.</summary>
        public void MoveHighlight()
        {
            bool before = ReserveHighlighted;
            Highlight(!ReserveHighlighted);
            var lib = Razef.Audio.GameAudio.Library;
            if (ReserveHighlighted != before && lib != null) Razef.Audio.GameAudio.Play(lib.cardMove);
        }

        /// <summary>Enter or a click: the reserve card takes its weapon in hand, the held card does nothing.</summary>
        public void Submit()
        {
            if (ReserveHighlighted) SwapWeapons();
        }

        /// <summary>Also Q / RB while open. The highlight follows the weapon that is now in hand.</summary>
        public void SwapWeapons()
        {
            if (!HasFocus || !build().HasReserve || !swap()) return;
            ReserveHighlighted = false;
            Relabel();
        }

        void Highlight(bool reserve)
        {
            ReserveHighlighted = reserve && build().HasReserve;
            Restyle();
        }

        void Restyle()
        {
            heldCard.SetHighlighted(!ReserveHighlighted);
            reserveCard.SetHighlighted(ReserveHighlighted);
        }

        void Update()
        {
            if (!HasFocus) return;
            input ??= new UiInput();
            input.Tick();
            if (input.NavigateX() != 0) MoveHighlight();
            if (input.SubmitPressed) Submit();
        }
    }
}
