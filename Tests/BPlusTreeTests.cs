using System;
using System.Collections.Generic;
using System.Linq;
using TED.Tables;

namespace Tests
{
    [TestClass]
    public class BPlusTreeTests
    {
        #region Helpers
        /// <summary>
        /// Build a tree whose keys are indices into <paramref name="values"/> and which is ordered by the int at
        /// that index.  The keys 0..values.Length-1 are all inserted.
        /// </summary>
        private static BPlusTree<int> Build(int[] values, int order = 32)
        {
            var tree = new BPlusTree<int>(k => values[(int)k], Comparer<int>.Default, order);
            for (var k = 0u; k < values.Length; k++) tree.Insert(k);
            return tree;
        }

        /// <summary>The keys 0..values.Length-1 sorted the way the tree should sort them: by value, ties by key.</summary>
        private static List<uint> ExpectedOrder(int[] values, Func<int, bool>? predicate = null) =>
            Enumerable.Range(0, values.Length).Select(i => (uint)i)
                .Where(k => predicate == null || predicate(values[(int)k]))
                .OrderBy(k => values[(int)k]).ThenBy(k => k)
                .ToList();

        private static void AssertSequence(IEnumerable<uint> expected, IEnumerable<uint> actual) =>
            CollectionAssert.AreEqual(expected.ToList(), actual.ToList());
        #endregion

        [TestMethod]
        public void EmptyTree()
        {
            var tree = Build(Array.Empty<int>());
            Assert.AreEqual(0, tree.Count);
            Assert.IsFalse(tree.Contains(0));
            Assert.IsFalse(tree.Remove(0));
            Assert.IsFalse(tree.TryGetMinimum(out _));
            Assert.IsFalse(tree.TryGetMaximum(out _));
            Assert.IsFalse(tree.Any());
            Assert.AreEqual(0, tree.GreaterThan(0).Count());
            Assert.AreEqual(0, tree.GreaterThanOrEqual(0).Count());
            Assert.AreEqual(0, tree.LessThan(0).Count());
            Assert.AreEqual(0, tree.LessThanOrEqual(0).Count());
        }

        [TestMethod]
        public void InsertAndContains()
        {
            // Key 10 has a defined value but is deliberately not inserted, so Contains can be probed for a
            // valid-but-absent key.  (Contains must be able to look up the value of any key it is asked about.)
            var values = new[] { 5, 3, 8, 1, 9, 2, 7, 4, 6, 0, 42 };
            var tree = new BPlusTree<int>(k => values[(int)k], Comparer<int>.Default);
            for (var k = 0u; k < 10; k++) tree.Insert(k);

            Assert.AreEqual(10, tree.Count);
            for (var k = 0u; k < 10; k++)
                Assert.IsTrue(tree.Contains(k), $"missing key {k}");
            Assert.IsFalse(tree.Contains(10));
        }

        [TestMethod]
        public void DuplicateInsertIsNoOp()
        {
            var values = new[] { 10, 20, 30 };
            var tree = Build(values);
            Assert.AreEqual(3, tree.Count);
            tree.Insert(1);
            tree.Insert(1);
            Assert.AreEqual(3, tree.Count);
            AssertSequence(ExpectedOrder(values), tree);
        }

        [TestMethod]
        public void InOrderTraversalIsSortedByValue()
        {
            // Values chosen so that key order and value order differ.
            var values = new[] { 40, 10, 30, 50, 20, 0 };
            var tree = Build(values, order: 4);   // small order to force multiple internal levels
            AssertSequence(ExpectedOrder(values), tree);
        }

        [TestMethod]
        public void TiesAreBrokenByKey()
        {
            // Every key maps to the same value, so ordering must fall back to the key itself.
            var values = Enumerable.Repeat(7, 20).ToArray();
            var tree = Build(values, order: 4);
            AssertSequence(Enumerable.Range(0, 20).Select(i => (uint)i), tree);
        }

        [TestMethod]
        public void MinimumAndMaximum()
        {
            var values = new[] { 5, 3, 8, 1, 9, 2 };
            var tree = Build(values);
            Assert.IsTrue(tree.TryGetMinimum(out var min));
            Assert.IsTrue(tree.TryGetMaximum(out var max));
            Assert.AreEqual(3u, min);   // value 1 is smallest
            Assert.AreEqual(4u, max);   // value 9 is largest
        }

        [TestMethod]
        public void RemoveMaintainsOrderAndCount()
        {
            var values = Enumerable.Range(0, 200).Select(i => (i * 37) % 200).ToArray();
            var tree = Build(values, order: 4);
            var present = new HashSet<uint>(Enumerable.Range(0, 200).Select(i => (uint)i));

            // Remove keys in a scrambled order.
            foreach (var k in Enumerable.Range(0, 200).Select(i => (uint)((i * 91) % 200)))
            {
                Assert.IsTrue(tree.Remove(k));
                present.Remove(k);
                Assert.AreEqual(present.Count, tree.Count);
                var expected = present.OrderBy(x => values[(int)x]).ThenBy(x => x);
                AssertSequence(expected, tree);
            }
            Assert.AreEqual(0, tree.Count);
        }

        [TestMethod]
        public void RemoveNonexistentReturnsFalse()
        {
            // Key 3 has a defined value but is not inserted.
            var values = new[] { 1, 2, 3, 4 };
            var tree = new BPlusTree<int>(k => values[(int)k], Comparer<int>.Default);
            tree.Insert(0);
            tree.Insert(1);
            tree.Insert(2);
            Assert.IsFalse(tree.Remove(3));
            Assert.IsTrue(tree.Remove(0));
            Assert.IsFalse(tree.Remove(0));
            Assert.AreEqual(2, tree.Count);
        }

        [TestMethod]
        public void RangeQueriesExactValues()
        {
            // value[k] == k, so keys and values coincide and the answers are easy to state.
            var values = Enumerable.Range(0, 10).ToArray();
            var tree = Build(values, order: 4);

            AssertSequence(new uint[] { 6, 7, 8, 9 }, tree.GreaterThan(5));
            AssertSequence(new uint[] { 5, 6, 7, 8, 9 }, tree.GreaterThanOrEqual(5));
            AssertSequence(new uint[] { 0, 1, 2, 3, 4 }, tree.LessThan(5));
            AssertSequence(new uint[] { 0, 1, 2, 3, 4, 5 }, tree.LessThanOrEqual(5));

            // Bounds outside the populated range.
            AssertSequence(Enumerable.Range(0, 10).Select(i => (uint)i), tree.GreaterThanOrEqual(-1));
            AssertSequence(Array.Empty<uint>(), tree.GreaterThan(9));
            AssertSequence(Array.Empty<uint>(), tree.LessThan(0));
            AssertSequence(Enumerable.Range(0, 10).Select(i => (uint)i), tree.LessThanOrEqual(100));
        }

        [TestMethod]
        public void RangeQueriesWithTiesUseValueBound()
        {
            // Keys 0,1,2 -> value 10; keys 3,4 -> value 20; keys 5,6,7 -> value 30.
            var values = new[] { 10, 10, 10, 20, 20, 30, 30, 30 };
            var tree = Build(values, order: 4);

            // Everything with value strictly greater than 10 == the 20s and 30s, ties broken by key.
            AssertSequence(new uint[] { 3, 4, 5, 6, 7 }, tree.GreaterThan(10));
            // value >= 20
            AssertSequence(new uint[] { 3, 4, 5, 6, 7 }, tree.GreaterThanOrEqual(20));
            // value < 20 == the 10s
            AssertSequence(new uint[] { 0, 1, 2 }, tree.LessThan(20));
            // value <= 20 == 10s and 20s
            AssertSequence(new uint[] { 0, 1, 2, 3, 4 }, tree.LessThanOrEqual(20));
            // A bound that matches no value at all.
            AssertSequence(new uint[] { 5, 6, 7 }, tree.GreaterThan(25));
            AssertSequence(new uint[] { 0, 1, 2, 3, 4 }, tree.LessThan(25));
        }

        [TestMethod]
        public void ClearEmptiesAndTreeStillUsable()
        {
            var values = Enumerable.Range(0, 100).Select(i => 99 - i).ToArray();
            var tree = Build(values, order: 4);
            Assert.AreEqual(100, tree.Count);

            tree.Clear();
            Assert.AreEqual(0, tree.Count);
            Assert.IsFalse(tree.Any());
            Assert.IsFalse(tree.Contains(0));

            // Reusing after Clear exercises the node pool; results must still be correct.
            for (var k = 0u; k < values.Length; k++) tree.Insert(k);
            Assert.AreEqual(100, tree.Count);
            AssertSequence(ExpectedOrder(values), tree);
        }

        [TestMethod]
        public void CustomComparerControlsOrdering()
        {
            var values = new[] { 5, 3, 8, 1, 9, 2 };
            var descending = Comparer<int>.Create((a, b) => b.CompareTo(a));
            var tree = new BPlusTree<int>(k => values[(int)k], descending, order: 4);
            for (var k = 0u; k < values.Length; k++) tree.Insert(k);

            // Descending by value, ties broken by key ascending (the tie-break is always on the key).
            var expected = Enumerable.Range(0, values.Length).Select(i => (uint)i)
                .OrderByDescending(k => values[(int)k]).ThenBy(k => k);
            AssertSequence(expected, tree);

            Assert.IsTrue(tree.TryGetMinimum(out var min));   // "minimum" under this comparer == largest value
            Assert.AreEqual(4u, min);
        }

        [TestMethod]
        public void ReferenceTypeKeysWork()
        {
            var values = new[] { "delta", "alpha", "charlie", "bravo", "echo" };
            var tree = new BPlusTree<string>(k => values[(int)k], StringComparer.Ordinal, order: 4);
            for (var k = 0u; k < values.Length; k++) tree.Insert(k);

            var expected = Enumerable.Range(0, values.Length).Select(i => (uint)i)
                .OrderBy(k => values[(int)k], StringComparer.Ordinal).ThenBy(k => k);
            AssertSequence(expected, tree);
            AssertSequence(new uint[] { 0, 4 }, tree.GreaterThan("charlie")); // delta, echo
        }

        [TestMethod]
        public void MaxOrderBoundaryWorks()
        {
            // order 255 -> maxKeys 254; filling a node triggers a transient Count of 255, the byte maximum, before
            // it splits.  This exercises the edge of the byte-sized count field.
            var values = Enumerable.Range(0, 400).Select(i => 400 - i).ToArray();
            var tree = Build(values, order: 255);
            Assert.AreEqual(400, tree.Count);
            AssertSequence(ExpectedOrder(values), tree);
        }

        [TestMethod]
        public void InvalidOrderThrows()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new BPlusTree<int>(k => 0, Comparer<int>.Default, 3));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new BPlusTree<int>(k => 0, Comparer<int>.Default, 256));
        }

        [TestMethod]
        public void RangeQueriesRandomizedAgainstOracle()
        {
            foreach (var order in new[] { 4, 5, 8, 32 })
            {
                var rand = new Random(1000 + order);
                const int n = 300;
                var values = new int[n];
                for (var i = 0; i < n; i++) values[i] = rand.Next(0, 40);   // lots of ties
                var tree = Build(values, order);

                for (var v = -1; v <= 41; v++)
                {
                    var bound = v;
                    AssertSequence(ExpectedOrder(values, x => x > bound), tree.GreaterThan(bound));
                    AssertSequence(ExpectedOrder(values, x => x >= bound), tree.GreaterThanOrEqual(bound));
                    AssertSequence(ExpectedOrder(values, x => x < bound), tree.LessThan(bound));
                    AssertSequence(ExpectedOrder(values, x => x <= bound), tree.LessThanOrEqual(bound));
                }
            }
        }

        [TestMethod]
        public void RandomizedInsertRemoveAgainstOracle()
        {
            foreach (var order in new[] { 4, 5, 8, 16 })
            {
                var rand = new Random(500 + order);
                const int n = 400;
                var values = new int[n];
                for (var i = 0; i < n; i++) values[i] = rand.Next(0, 60);   // ties are common
                var tree = new BPlusTree<int>(k => values[(int)k], Comparer<int>.Default, order);
                var present = new HashSet<uint>();

                for (var step = 0; step < 6000; step++)
                {
                    var k = (uint)rand.Next(n);
                    if (present.Contains(k))
                    {
                        Assert.IsTrue(tree.Contains(k));
                        if (rand.Next(2) == 0)
                        {
                            Assert.IsTrue(tree.Remove(k));
                            present.Remove(k);
                        }
                    }
                    else
                    {
                        Assert.IsFalse(tree.Contains(k));
                        tree.Insert(k);
                        present.Add(k);
                    }

                    if (step % 300 == 0)
                    {
                        Assert.AreEqual(present.Count, tree.Count);
                        var expected = present.OrderBy(x => values[(int)x]).ThenBy(x => x);
                        AssertSequence(expected, tree);
                    }
                }

                Assert.AreEqual(present.Count, tree.Count);
                AssertSequence(present.OrderBy(x => values[(int)x]).ThenBy(x => x), tree);
            }
        }

        #region LowerBound / Enumerator (the path ordered-index calls use)
        /// <summary>
        /// Run an Enumerator from LowerBound(bound, inclusive) to the end, checking the position LowerBound returned is
        /// valid and that stepping past the end is safe.
        /// </summary>
        private static List<uint> EnumerateLowerBound(BPlusTree<int> tree, int bound, bool inclusive)
        {
            var position = tree.LowerBound(bound, inclusive);
            Assert.IsTrue(tree.IsValidPosition(position),
                $"LowerBound({bound}, {inclusive}) returned invalid position {position}");
            var e = tree.MakeEnumerator(position);
            var result = new List<uint>();
            while (e.Row != Table.NoRow)
            {
                result.Add(e.Row);
                e.Next();
            }
            Assert.IsFalse(e.Next(), "Next() past the end should return false");
            Assert.AreEqual(Table.NoRow, e.Row);
            return result;
        }

        [TestMethod]
        public void LowerBoundAtEveryLeafBoundary()
        {
            // value[k] == k, so every value is a potential leaf boundary.  Small orders give many leaves and levels.
            foreach (var order in new[] { 4, 5, 6, 7, 8, 16 })
            {
                const int n = 200;
                var values = Enumerable.Range(0, n).ToArray();
                var tree = Build(values, order);
                for (var v = -1; v <= n; v++)
                {
                    var bound = v;
                    AssertSequence(ExpectedOrder(values, x => x >= bound), EnumerateLowerBound(tree, bound, true));
                    AssertSequence(ExpectedOrder(values, x => x > bound), EnumerateLowerBound(tree, bound, false));
                }
            }
        }

        [TestMethod]
        public void LowerBoundWithRunsOfTiesSpanningLeaves()
        {
            // Runs of equal values longer than a leaf, so a run starts/ends at arbitrary points within leaves and
            // separators share values with the keys on both sides of them.
            foreach (var order in new[] { 4, 5, 8 })
            foreach (var runLength in new[] { 1, 2, 3, 4, 7, 15, 16, 17 })
            {
                var values = Enumerable.Range(0, 120).Select(i => i / runLength).ToArray();
                var tree = Build(values, order);
                for (var v = -1; v <= values.Max() + 1; v++)
                {
                    var bound = v;
                    AssertSequence(ExpectedOrder(values, x => x >= bound), EnumerateLowerBound(tree, bound, true));
                    AssertSequence(ExpectedOrder(values, x => x > bound), EnumerateLowerBound(tree, bound, false));
                }
            }
        }

        [TestMethod]
        public void LowerBoundOnEmptyTree()
        {
            var tree = Build(Array.Empty<int>());
            Assert.AreEqual(0, EnumerateLowerBound(tree, 0, true).Count);
            Assert.AreEqual(0, EnumerateLowerBound(tree, 0, false).Count);

            // Starting from the leftmost leaf (what EnumerateAll does) must also see nothing.
            var e = tree.MakeEnumerator((tree.LeftmostLeaf(), 0));
            Assert.AreEqual(Table.NoRow, e.Row);
            Assert.IsFalse(e.Next());
            Assert.IsFalse(e.Next());
        }

        [TestMethod]
        public void LowerBoundOnTreeEmptiedByRemoval()
        {
            // After draining, the root is an empty leaf again but its key slots still hold the old keys.
            var values = Enumerable.Range(0, 50).ToArray();
            var tree = Build(values, order: 4);
            for (var k = 0u; k < values.Length; k++) tree.Remove(k);
            tree.Validate();
            Assert.AreEqual(0, EnumerateLowerBound(tree, -1, true).Count);
            Assert.AreEqual(0, EnumerateLowerBound(tree, 10, false).Count);
            Assert.AreEqual(Table.NoRow, tree.MakeEnumerator((tree.LeftmostLeaf(), 0)).Row);
        }

        [TestMethod]
        public void EnumerateAllVisitsEverythingOnce()
        {
            foreach (var order in new[] { 4, 5, 32 })
            foreach (var n in new[] { 1, 2, 3, 4, 5, 31, 32, 33, 100 })
            {
                var values = Enumerable.Range(0, n).Select(i => (i * 7) % n).ToArray();
                var tree = Build(values, order);
                var e = tree.MakeEnumerator((tree.LeftmostLeaf(), 0));
                var seen = new List<uint>();
                while (e.Row != Table.NoRow)
                {
                    seen.Add(e.Row);
                    e.Next();
                }
                AssertSequence(ExpectedOrder(values), seen);
            }
        }
        #endregion

        #region Structural invariants
        [TestMethod]
        public void InvariantsHoldThroughSequentialInsertAndDrain()
        {
            // Ascending and descending insertion each split nodes at one edge only; draining from either end
            // exercises borrow-from-left, borrow-from-right, and merge at the edges of every level.
            foreach (var order in new[] { 4, 5, 6, 7, 255 })
            foreach (var ascendingInsert in new[] { true, false })
            foreach (var ascendingRemove in new[] { true, false })
            {
                const int n = 600;
                var values = Enumerable.Range(0, n).ToArray();
                var tree = new BPlusTree<int>(k => values[(int)k], Comparer<int>.Default, order);
                var insertOrder = Enumerable.Range(0, n).Select(i => (uint)(ascendingInsert ? i : n - 1 - i));
                foreach (var k in insertOrder)
                {
                    tree.Insert(k);
                    tree.Validate();
                }

                var removeOrder = Enumerable.Range(0, n).Select(i => (uint)(ascendingRemove ? i : n - 1 - i));
                foreach (var k in removeOrder)
                {
                    Assert.IsTrue(tree.Remove(k));
                    tree.Validate();
                }
                Assert.AreEqual(0, tree.Count);

                // The tree must be fully usable again after being drained.
                foreach (var k in insertOrder) tree.Insert(k);
                tree.Validate();
                AssertSequence(ExpectedOrder(values), tree);
            }
        }

        [TestMethod]
        public void RemovedKeysAreNeverConsulted()
        {
            // Mimics table rows being deleted and reused: once a key is removed its value is unavailable, and when it
            // is re-inserted it may have a different value.  Any separator still referring to a removed key would
            // read its value (throwing) or misroute searches.  The tree is validated after every operation and its
            // range queries are checked against an oracle as it goes.
            foreach (var order in new[] { 4, 5, 6, 7, 9, 16, 255 })
            for (var seed = 0; seed < 6; seed++)
            {
                var rand = new Random(seed * 1000 + order);
                var n = rand.Next(1, 500);
                var range = rand.Next(1, 40);
                var values = new int[n];
                var alive = new bool[n];
                var tree = new BPlusTree<int>(
                    k => alive[k] ? values[k] : throw new InvalidOperationException($"Value of removed key {k} was read"),
                    Comparer<int>.Default, order);
                var present = new HashSet<uint>();
                var steps = rand.Next(1, 3000);

                for (var step = 0; step < steps; step++)
                {
                    var k = (uint)rand.Next(n);
                    var removeBias = step < steps / 2 ? 3 : 1; // mostly grow, then mostly shrink
                    if (alive[k])
                    {
                        if (rand.Next(removeBias + 1) != 0) continue;
                        Assert.IsTrue(tree.Remove(k));
                        alive[k] = false;
                        present.Remove(k);
                    }
                    else
                    {
                        values[k] = rand.Next(range);
                        alive[k] = true;
                        tree.Insert(k);
                        present.Add(k);
                    }
                    tree.Validate();

                    if (step % 101 != 0 && step != steps - 1) continue;
                    var expected = present.OrderBy(x => values[(int)x]).ThenBy(x => x).ToList();
                    AssertSequence(expected, tree);
                    for (var v = -1; v <= range; v++)
                    {
                        var bound = v;
                        AssertSequence(expected.Where(x => values[(int)x] >= bound), EnumerateLowerBound(tree, bound, true));
                        AssertSequence(expected.Where(x => values[(int)x] > bound), EnumerateLowerBound(tree, bound, false));
                        AssertSequence(expected.Where(x => values[(int)x] >= bound), tree.GreaterThanOrEqual(bound));
                        AssertSequence(expected.Where(x => values[(int)x] > bound), tree.GreaterThan(bound));
                        AssertSequence(expected.Where(x => values[(int)x] < bound), tree.LessThan(bound));
                        AssertSequence(expected.Where(x => values[(int)x] <= bound), tree.LessThanOrEqual(bound));
                    }
                }
            }
        }
        #endregion
    }
}
