using System.Collections.Generic;
using NUnit.Framework;
using Razef.AI;
using UnityEngine;

namespace Razef.Tests
{
    public class CoverSelectorTests
    {
        static readonly object Me = new object();
        static readonly object Other = new object();

        // A: hidden, path 5 · B: hidden, path 3 · C: exposed, path 1
        static List<CoverCandidate> Candidates(object reservedB = null) => new List<CoverCandidate>
        {
            new CoverCandidate { Position = new Vector3(5, 0, 0) },
            new CoverCandidate { Position = new Vector3(3, 0, 0), ReservedBy = reservedB },
            new CoverCandidate { Position = new Vector3(1, 0, 0) },
        };

        static bool Hidden(Vector3 p) => p.x > 2f;
        static float Path(Vector3 p) => p.x;

        [Test] public void PicksHiddenUnreservedShortest() =>
            Assert.AreEqual(1, CoverSelector.Select(Candidates(), Me, Hidden, Path));

        [Test] public void SkipsReservedByOther() =>
            Assert.AreEqual(0, CoverSelector.Select(Candidates(Other), Me, Hidden, Path));

        [Test] public void AllowsReservedBySelf() =>
            Assert.AreEqual(1, CoverSelector.Select(Candidates(Me), Me, Hidden, Path));

        [Test] public void NoneHidden_MinusOne() =>
            Assert.AreEqual(-1, CoverSelector.Select(Candidates(), Me, _ => false, Path));

        [Test] public void InfinitePath_Skipped() =>
            Assert.AreEqual(0, CoverSelector.Select(Candidates(), Me, Hidden, p => p.x == 3f ? float.PositiveInfinity : p.x));
    }
}
