using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    // Review finding I1: closing one modal must not resume time while another is still open.
    public class ModalStackTests
    {
        readonly object pause = new object(), choice = new object();

        [Test]
        public void ClosingPause_WhileChoiceOpen_StaysPaused()
        {
            var modals = new ModalStack();
            modals.Open(pause);
            modals.Open(choice);
            modals.Close(pause);
            Assert.IsTrue(modals.AnyOpen);
            Assert.AreSame(choice, modals.Top);
            modals.Close(choice);
            Assert.IsFalse(modals.AnyOpen);
        }

        [Test]
        public void PausedChanged_FiresOnlyOnTransitions()
        {
            var modals = new ModalStack();
            var changes = new System.Collections.Generic.List<bool>();
            modals.PausedChanged += p => changes.Add(p);
            modals.Open(pause);
            modals.Open(choice);
            modals.Close(choice);
            modals.Close(pause);
            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        [Test]
        public void OpenTwice_CloseOnce_Closed()
        {
            var modals = new ModalStack();
            modals.Open(pause);
            modals.Open(pause);
            modals.Close(pause);
            Assert.IsFalse(modals.AnyOpen);
            Assert.IsFalse(modals.IsOpen(pause));
        }
    }
}
