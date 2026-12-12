using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.Localization;
using Razef.Progression;
using Razef.UI;
using UnityEditor;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-12: the inventory menu (Tab).</summary>
    public class InventoryTests
    {
        [TearDown]
        public void TearDown() => Loc.Set(Language.Id);

        static StatLine Row(List<StatLine> sheet, string label) => sheet.Single(l => l.Label == label);

        [Test]
        public void Sheet_ComparesWithTheWeaponWithoutBuffs()
        {
            var sword = LoadWeapon("sword");
            var sheet = StatPreview.Sheet(Compute(sword, LoadBuff("heavy_blade"), LoadBuff("dual_wield")), Compute(sword));
            Assert.AreEqual(("25,5", 1), (Row(sheet, "Damage").Value, Row(sheet, "Damage").Change));
            Assert.AreEqual(("3,75", -1), (Row(sheet, "Move").Value, Row(sheet, "Move").Change));
            Assert.AreEqual(1, Row(sheet, "Jeda Serang").Change, "a shorter delay is better");
            Assert.AreEqual(0, Row(sheet, "Max HP").Change);
        }

        [Test]
        public void Sheet_LeavesOutStatsTheWeaponDoesNotHave()
        {
            var sword = Compute(LoadWeapon("sword"));
            CollectionAssert.AreEqual(new[] { "Max HP", "Damage", "Jeda Serang", "Range", "Move", "Defense" },
                StatPreview.Sheet(sword, sword).Select(l => l.Label).ToArray());
        }

        /// <summary>The bow and staff store 200 m, which means "until it hits something".</summary>
        [Test]
        public void Sheet_UnlimitedRange_IsWords()
        {
            var bow = Compute(LoadWeapon("bow"));
            Assert.AreEqual("Tak terbatas", Row(StatPreview.Sheet(bow, bow), "Range").Value);
        }

        [Test]
        public void BuffStacks_CountsCopies_InTheOrderBought()
        {
            var heavy = LoadBuff("heavy_blade");
            var dual = LoadBuff("dual_wield");
            var stacks = RunText.BuffStacks(new[] { heavy, dual, heavy });
            CollectionAssert.AreEqual(new[] { (heavy, 2), (dual, 1) }, stacks);
            Assert.AreEqual(Loc.BuffName(heavy) + " ×2", RunText.BuffTitle(heavy, 2));
            Assert.AreEqual(Loc.BuffName(dual), RunText.BuffTitle(dual, 1));
        }

        static void WithInventory(Action<GameUI, PlayerBuild> body)
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try
            {
                var ui = root.GetComponent<GameUI>();
                var build = new PlayerBuild(LoadWeapon("fists"));
                ui.inventory.Bind(ui.Modals, () => build, build.Swap);
                ui.pauseMenu.Bind(ui.Modals, () => false, () => { }, () => { }, () => "");
                body(ui, build);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>The card has a row for every buff a weapon can own.</summary>
        [Test]
        public void EveryWeapon_FitsTheBuffRows()
        {
            WithInventory((ui, build) =>
            {
                foreach (var id in new[] { "sword", "spear", "hammer", "bow", "staff" })
                    Assert.LessOrEqual(LoadWeapon(id).buffs.Length, ui.inventory.heldCard.buffRows.Length, id);
            });
        }

        /// <summary>Spec 2026-12-12 ciri khas: the card says how each weapon's technique works, in both languages.</summary>
        [Test]
        public void EveryWeapon_ShowsItsTechnique([Values] Language language)
        {
            Loc.Set(language);
            WithInventory((ui, build) =>
            {
                var card = ui.inventory.heldCard;
                foreach (var id in new[] { "fists", "sword", "spear", "hammer", "bow", "staff" })
                {
                    card.Set(LoadWeapon(id), new Razef.Stats.BuffDefinition[0]);
                    Assert.IsNotEmpty(card.techniqueText.text, id);
                    Assert.AreEqual(Loc.WeaponTechnique(LoadWeapon(id)), card.techniqueText.text);
                }
            });
        }

        [Test]
        public void Tab_OpensPaused_AndClosesAgain()
        {
            WithInventory((ui, build) =>
            {
                ui.ToggleInventory();
                Assert.IsTrue(ui.inventory.IsOpen);
                Assert.IsTrue(ui.Modals.AnyOpen, "paused");
                ui.ToggleInventory();
                Assert.IsFalse(ui.inventory.IsOpen);
                Assert.IsFalse(ui.Modals.AnyOpen, "resumed");
            });
        }

        [Test]
        public void Escape_ClosesTheInventory_NotOpeningPause()
        {
            WithInventory((ui, build) =>
            {
                ui.ToggleInventory();
                ui.HandleEscape();
                Assert.IsFalse(ui.inventory.IsOpen);
                Assert.IsFalse(ui.pauseMenu.IsOpen);
                ui.HandleEscape();
                Assert.IsTrue(ui.pauseMenu.IsOpen, "the next Esc pauses");
                ui.ToggleInventory();
                Assert.IsFalse(ui.inventory.IsOpen, "never over another menu");
            });
        }

        [Test]
        public void NoReserve_ShowsTheEmptySlot_AndCannotSwap()
        {
            WithInventory((ui, build) =>
            {
                build.Equip(LoadWeapon("sword"));
                ui.ToggleInventory();
                var inv = ui.inventory;
                Assert.IsTrue(inv.reserveCard.empty.activeSelf);
                Assert.IsFalse(inv.reserveCard.content.activeSelf);
                inv.MoveHighlight();
                Assert.IsFalse(inv.ReserveHighlighted, "an empty slot can't be picked");
                inv.SwapWeapons();
                Assert.AreEqual("sword", build.Weapon.id);
            });
        }

        [Test]
        public void Submit_OnTheReserve_HoldsIt_AndTheCardsTradePlaces()
        {
            WithInventory((ui, build) =>
            {
                build.Equip(LoadWeapon("sword"));
                build.AddBuff(LoadBuff("heavy_blade"));
                build.AddBuff(LoadBuff("heavy_blade"));
                build.Equip(LoadWeapon("bow"));
                ui.ToggleInventory();
                var inv = ui.inventory;
                Assert.AreEqual(("Panah", "Pedang"), (inv.heldCard.nameText.text, inv.reserveCard.nameText.text));
                Assert.IsTrue(inv.heldCard.noBuffsText.gameObject.activeSelf);
                StringAssert.EndsWith("×2", inv.reserveCard.buffRows[0].title.text);
                Assert.IsTrue(inv.ReserveHighlighted, "opens on the card that can be picked");

                inv.Submit();
                Assert.AreEqual("sword", build.Weapon.id);
                Assert.AreEqual(("Pedang", "Panah"), (inv.heldCard.nameText.text, inv.reserveCard.nameText.text));
                Assert.IsTrue(inv.IsOpen, "the menu stays open");
                Assert.IsFalse(inv.ReserveHighlighted, "the highlight follows the weapon");
                inv.Submit();
                Assert.AreEqual("sword", build.Weapon.id, "Enter on the held card does nothing");
            });
        }

        [Test]
        public void Relabel_FollowsTheLanguage()
        {
            WithInventory((ui, build) =>
            {
                build.Equip(LoadWeapon("sword"));
                ui.ToggleInventory();
                Loc.Set(Language.En);
                ui.inventory.Relabel();
                Assert.AreEqual(Loc.WeaponName(build.Weapon), ui.inventory.heldCard.nameText.text);
                StringAssert.Contains("Close", ui.inventory.hintText.text);
            });
        }
    }
}
