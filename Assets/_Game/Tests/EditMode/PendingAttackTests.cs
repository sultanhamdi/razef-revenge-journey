using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>The windup between the click and the hit: when it fires, and when AttackCancelled is raised (once).</summary>
    public class PendingAttackTests
    {
        static readonly object Sword = new object(), Bow = new object();

        [Test]
        public void CleanWindup_Fires()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 2);
            Assert.IsTrue(p.Active);
            Assert.AreEqual(WindupEnd.Fire, p.End(dead: false, dodging: false, dodgesNow: 2, weaponNow: Sword));
            Assert.IsFalse(p.Active);
        }

        [Test]
        public void DodgeDuringWindup_AnnouncesOnce_ThenDoesNotFire()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 2);
            Assert.IsTrue(p.Cancel(), "first cancel announces");
            Assert.IsFalse(p.Cancel(), "death right after the dodge: not twice");
            Assert.AreEqual(WindupEnd.AlreadyCancelled, p.End(false, false, 3, Sword));
        }

        [Test]
        public void DodgingAtImpact_WithoutAnEarlierCancel_AnnouncesAtTheEnd()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 2);
            Assert.AreEqual(WindupEnd.Cancelled, p.End(dead: false, dodging: true, dodgesNow: 2, weaponNow: Sword));
            p.Begin(Sword, 2);
            Assert.AreEqual(WindupEnd.Cancelled, p.End(dead: true, dodging: false, dodgesNow: 2, weaponNow: Sword));
            p.Begin(Sword, 2);
            Assert.AreEqual(WindupEnd.Cancelled, p.End(false, false, 3, Sword), "a dodge already over");
        }

        [Test]
        public void NoWindup_NothingToCancel()
        {
            var p = new PendingAttack();
            Assert.IsFalse(p.Cancel());
            p.Begin(Sword, 0);
            p.End(false, false, 0, Sword);
            Assert.IsFalse(p.Cancel(), "a dodge after the hit landed cancels nothing");
            Assert.IsFalse(p.OnWeaponChanged(Bow));
        }

        [Test]
        public void NewWeaponDuringWindup_DropsTheHit()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 0);
            Assert.IsTrue(p.OnWeaponChanged(Bow), "the altar swapped the weapon mid-swing");
            Assert.AreEqual(WindupEnd.AlreadyCancelled, p.End(false, false, 0, Bow));
        }

        [Test]
        public void BuffOnTheSameWeapon_KeepsTheHit()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 0);
            Assert.IsFalse(p.OnWeaponChanged(Sword));
            Assert.AreEqual(WindupEnd.Fire, p.End(false, false, 0, Sword));
        }

        [Test]
        public void WeaponDifferentAtImpact_DoesNotFire()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 0);
            Assert.AreEqual(WindupEnd.Cancelled, p.End(false, false, 0, Bow));
        }

        [Test]
        public void NewWindup_ForgetsTheLastCancel()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 0);
            p.Cancel();
            p.End(false, false, 1, Sword);
            p.Begin(Sword, 1);
            Assert.IsFalse(p.Cancelled);
            Assert.IsTrue(p.Cancel());
        }

        [Test]
        public void Reset_EndsTheWindupSilently()
        {
            var p = new PendingAttack();
            p.Begin(Sword, 0);
            p.Reset();
            Assert.IsFalse(p.Active);
            Assert.IsFalse(p.Cancel());
        }
    }
}
