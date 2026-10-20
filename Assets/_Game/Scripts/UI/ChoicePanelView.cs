using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Localization;
using Razef.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.UI
{
    /// <summary>
    /// Safe Room / MathGate panel (spec §5.3): pauses the game, shows the threat row and up to four cards plus
    /// "Tetap Tangan Kosong" while unarmed. Keys 1–4 pick at once; ←/→ move the highlight, ↓/↑ reach the keep
    /// button, Enter picks; hover highlights and a click picks. Esc does nothing here.
    /// </summary>
    public class ChoicePanelView : MonoBehaviour
    {
        public UiTheme theme;
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text subtitleText;
        public TMP_Text threatText;
        public ChoiceCardView[] cards = new ChoiceCardView[0];
        public MenuButtonItem keepUnarmedButton;

        readonly List<ChoiceOption> cardOptions = new List<ChoiceOption>();
        ChoiceOption keepOption;
        Action<ChoiceOption> onPick;
        ModalStack modals;
        MenuCursor cursor;
        UiInput input;
        bool hooked;
        ChoiceRequest lastRequest;
        PlayerBuild lastBuild;

        public bool IsOpen => root.activeSelf;

        /// <summary>Highlighted card index, or −1 (e.g. while the keep button is selected).</summary>
        public int Highlighted { get; private set; } = -1;

        public bool KeepSelected { get; private set; }

        public void Bind(ModalStack modalStack) => modals = modalStack;

        /// <summary>Keys only reach the panel while it is the top modal (not under the pause menu).</summary>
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
            keepUnarmedButton.Activated += () => { if (keepOption != null) Pick(keepOption); };
            keepUnarmedButton.Hovered += _ => SelectKeep();
            foreach (var card in cards) card.Hovered += c => Highlight(Array.IndexOf(cards, c));
        }

        public void Show(ChoiceRequest request, PlayerBuild build, Action<ChoiceOption> pick)
        {
            Hook();
            onPick = pick;
            lastRequest = request;
            lastBuild = build;
            RenderTexts();

            cardOptions.Clear();
            cardOptions.AddRange(request.Options.Where(o => o.Kind != ChoiceKind.KeepUnarmed).Take(cards.Length));
            keepOption = request.Options.FirstOrDefault(o => o.Kind == ChoiceKind.KeepUnarmed);

            for (int i = 0; i < cards.Length; i++)
            {
                bool used = i < cardOptions.Count;
                cards[i].gameObject.SetActive(used);
                if (used)
                {
                    var option = cardOptions[i];
                    cards[i].Set(i, option, build, () => Pick(option));
                }
            }
            keepUnarmedButton.gameObject.SetActive(keepOption != null);

            cursor = new MenuCursor(cards.Length, i => i < cardOptions.Count);
            root.SetActive(true);
            Highlight(cursor.First());
            (input ??= new UiInput()).Latch(); // a held A/D/S must not cycle the cards or reach "keep unarmed"
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        /// <summary>Re-renders every text in the current language without reopening the modal or moving the highlight.</summary>
        public void Relabel()
        {
            if (!IsOpen || lastBuild == null) return;
            RenderTexts();
            for (int i = 0; i < cards.Length && i < cardOptions.Count; i++)
            {
                var option = cardOptions[i];
                cards[i].Set(i, option, lastBuild, () => Pick(option));
            }
            Restyle();
        }

        void RenderTexts()
        {
            bool safeRoom = string.IsNullOrEmpty(lastRequest.Threat);
            titleText.text = Loc.T(safeRoom ? "choice.saferoom.title" : "choice.mathgate.title");
            subtitleText.text = Loc.T(safeRoom ? "choice.saferoom.subtitle" : "choice.mathgate.subtitle");
            threatText.gameObject.SetActive(!safeRoom);
            if (!safeRoom)
                threatText.text = lastRequest.ThreatInfo.HasValue
                    ? RunText.ThreatRow(lastRequest.ThreatInfo.Value, theme.muted, theme.rust, theme.text)
                    : lastRequest.Threat;
        }

        /// <summary>Same as pressing key <paramref name="index"/> + 1; used by scripted checks.</summary>
        public void DebugPick(int index)
        {
            if (HasFocus && index >= 0 && index < cardOptions.Count) Pick(cardOptions[index]);
        }

        /// <summary>←/→: next visible card, wrapping; from the keep button it returns to the cards.</summary>
        public void MoveHighlight(int dir)
        {
            if (cursor == null) return;
            if (KeepSelected) Highlight(Highlighted >= 0 ? Highlighted : cursor.First());
            else Highlight(cursor.Move(dir));
            var lib = Razef.Audio.GameAudio.Library;
            if (lib != null) Razef.Audio.GameAudio.Play(lib.cardMove);
        }

        public void SubmitHighlighted()
        {
            if (KeepSelected) { if (keepOption != null) Pick(keepOption); return; }
            DebugPick(Highlighted);
        }

        void Highlight(int index)
        {
            if (cursor == null || index < 0 || index >= cardOptions.Count) return;
            cursor.Set(index);
            Highlighted = index;
            KeepSelected = false;
            Restyle();
        }

        void SelectKeep()
        {
            if (keepOption == null) return;
            KeepSelected = true;
            Restyle();
        }

        void Restyle()
        {
            for (int i = 0; i < cards.Length; i++)
                if (cards[i].gameObject.activeSelf) cards[i].SetHighlighted(!KeepSelected && i == Highlighted);
            keepUnarmedButton.SetSelected(KeepSelected);
        }

        void Update()
        {
            if (!HasFocus) return;
            input ??= new UiInput();
            input.Tick();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) { DebugPick(0); return; }
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) { DebugPick(1); return; }
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) { DebugPick(2); return; }
                if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) { DebugPick(3); return; }
            }
            int x = input.NavigateX(), y = input.NavigateY();
            if (x != 0) MoveHighlight(x);
            else if (y < 0) SelectKeep();
            else if (y > 0 && KeepSelected) MoveHighlight(0);
            if (input.SubmitPressed) SubmitHighlighted();
        }

        void Pick(ChoiceOption option)
        {
            if (!HasFocus) return;
            root.SetActive(false);
            if (modals != null) modals.Close(this);
            else Time.timeScale = 1f;
            var callback = onPick;
            onPick = null;
            callback?.Invoke(option);
        }
    }
}
