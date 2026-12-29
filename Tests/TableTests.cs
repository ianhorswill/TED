using TED;
using TED.Tables;
using static TED.Language;

namespace Tests
{
    [TestClass]
    public class TableTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            var p = new Program("Test");
            p.BeginPredicates();
        }

        [TestMethod]
        public void TableAdd()
        {
            var t = new Table<uint>();
            for (var i = 0u; i < 100; i++)
                t.Add(i);
            for (var i = 0u; i < 100; i++)
            {
                Assert.AreEqual(i, t[i]);
                Assert.AreEqual(i, t.PositionReference(i));
            }
        }

        [TestMethod]
        public void SuppressDuplicatesTest1()
        {
            var t = new Table<string>() { Unique = true };
            t.Add("foo");
            Assert.AreEqual("foo", t[0]);
            Assert.AreEqual(1u, t.Length);
            t.Add("foo");
            Assert.AreEqual(1u, t.Length);
            t.Add("bar");
            Assert.AreEqual(2u, t.Length);
            Assert.AreEqual("bar", t[1]);
        }

        [TestMethod]
        public void SuppressDuplicatesTest2()
        {
            // Left shift by j places; this forces clustering for higher values of j
            // thus exercising the search
            for (int j = 0; j < 5; j++)
            {
                var t = new Table<uint>() { Unique = true };
                for (var i = 0u; i < 50; i++)
                    t.Add(i<<j);
                Assert.AreEqual(50u, t.Length);
                for (var i = 0u; i < 100; i++)
                    t.Add(i<<j);
                Assert.AreEqual(100u, t.Length);
                for (var i = 0u; i < 100; i++)
                {
                    Assert.AreEqual(i<<j, t[i]);
                    Assert.AreEqual(i<<j, t.PositionReference(i));
                }
            }
        }

        [TestMethod]
        public void ProbeTest()
        {
            var t = new Table<int>() { Unique = true };
            for (var i = 0; i < 100; i++)
                t.Add(i<<2);
            for (var i = 0; i < 400; i++)
            {
                Assert.AreEqual((i&3)==0, t.ContainsRowUsingRowSet(i));
            }
        }

        [TestMethod]
        public void FullTableProbeTest()
        {
            var t = new Table<int>() { Unique = true };
            for (var i = 0; i < 1025; i++)
            {
                t.Add(i<<2);
                Assert.IsFalse(t.ContainsRowUsingRowSet(-1));
                Assert.IsTrue(t.ContainsRowUsingRowSet(i<<2));
            }
        }

        [TestMethod]
        public void KeyIndexTest()
        {
            var t = new Table<int>();
            var index = new KeyIndex<int, int>(null!, t, new [] { 0 }, (in int n)=>n);
            t.AddIndex(index);
            for (var i = 0; i < 1025; i++)
            {
                var value = i << 2;
                t.Add(value);
            }
            for (var i = 0u; i < 1025; i++)
            {
                var value = i << 2;
                Assert.AreEqual(i, index.RowWithKey((int)value));
            }
            Assert.AreEqual(Table.NoRow, index.RowWithKey(-1));
        }

        [TestMethod]
        public void DuplicateKeyTest()
        {
            var t = new Table<int>();
            var index = new KeyIndex<int, int>(null!, t, new [] { 0 }, (in int n)=>n);
            t.AddIndex(index);
            t.Add(0);
            t.Add(0);
            Assert.Throws<DuplicateKeyException>(t.ThrowPendingDeferredExceptions);
        }

        [TestMethod]
        public void GeneralIndexTest()
        {
            var n = (Var<int>)"n";
            var p = new TablePredicate<int>("p", n);
            var t = p.Table;
            var index = new GeneralIndex<int, int>(p, t, new[] { 0 }, (in int n)=>n);
            t.AddIndex(index);
            for (var i = 0; i < 1025; i++)
            {
                var value = i << 2;
                t.Add(value);
            }
            for (var i = 0u; i < 1025; i++)
            {
                var value = i << 2;
                Assert.AreEqual(i, index.FirstRowWithValue((int)value));
                Assert.AreEqual(Table.NoRow, index.NextRowWithValue(i));
            }
            Assert.AreEqual(Table.NoRow, index.FirstRowWithValue(-1));
            for (var i = 0; i < 1025; i++)
            {
                var value = i << 2;
                t.Add(value);
            }
            for (var i = 0u; i < 1025; i++)
            {
                var value = i << 2;
                var first = index.FirstRowWithValue((int)value);
                Assert.AreEqual(i+1025, first);
                var next = index.NextRowWithValue(first);
                Assert.AreEqual(i, next);
                Assert.AreEqual(Table.NoRow, index.NextRowWithValue(next));
            }
        }

        [TestMethod]
        public void GeneralIndexSamTest()
        {
            var s = new Simulation(nameof(GeneralIndexSamTest));
            s.BeginPredicates();
            var location = (Var<string>)"location";
            var actionType = (Var<int>)"actionType";
            var person = (Var<string>)"person";
            var count = (Var<int>)"count";
            var state = (Var<bool>)"state";

            var Names = Predicate("Names", person);
            Names.AddRows(new [] {"Sam", "Ian", "Rob", "Jacob", "Mercedes", "Sofia", "Suri"});
            var Locations = Predicate("Locations", location);
            Locations.AddRows(new [] {"Store", "Park", "Ride"});
            var LocationActionType = Predicate("LocationActionType", location.Key, actionType.Indexed);
            LocationActionType.AddRows(new [] {("Store", 1), ("Park", 2), ("Ride", 3)});
            var ActionTypeInteractionTime = Predicate("ActionTypeInteractionTime", actionType.Key, count);
            ActionTypeInteractionTime.AddRows(new [] {(1, 60), (2, 30), (3, 40)});

            var NewPerson = Predicate("NewPerson", person).If(Prob[0.5f], RandomElement(Names, person));
            var People = Predicate("People", person);
            People.Add.If(NewPerson);

            var PersonActionAt = Predicate("PersonActionAt", person.Key, actionType.Indexed, location.Indexed);
            PersonActionAt.Overwrite = true;
            PersonActionAt.Add[person, 0, location].If(NewPerson, RandomElement(Locations, location));

            var PersonMovingTo = Predicate("PersonMoving", person.Key, location.Indexed)
                .If(PersonActionAt[person, 0, location]);
            var ArrivedAtDestination = Predicate("ArrivedAtDestination", person)
                .If(PersonMovingTo[person, location]);

            var Decr = new Function<int, int>("Decr", i => i - 1);

            var ActionTimer = Predicate("ActionTimer", person.Key, count, state.Indexed);
            ActionTimer.Overwrite = true;
            ActionTimer.Add[person, count, true].If(ArrivedAtDestination, PersonMovingTo, LocationActionType, ActionTypeInteractionTime[actionType, count]);

            ActionTimer.Set(person, count, Decr[count]).If(ActionTimer, count >= 0);
            ActionTimer.Set(person, state, false).If(ActionTimer[person, 0, true]);

            var NotDoingAction = Definition("NotDoingAction", person).Is(!ActionTimer[person, __, true]);

            var ReadyToSelectAction = Predicate("ReadyToSelectAction", person).If(People[person], !PersonMovingTo[person, __], NotDoingAction[person]);
            var Running = Predicate("Running", person).If(ActionTimer[person, __, true]);
            s.EndPredicates();
            for (var i = 0; i < 400; i++)
                s.Update();
        }

        enum DayOfWeek
        {
            // ReSharper disable UnusedMember.Local
            Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday
            // ReSharper restore UnusedMember.Local
        };

        [TestMethod]
        public void GeneralIndexEnumeratedType()
        {
            var n = (Var<int>)"n";
            var dow = (Var<DayOfWeek>)"dow";
            var p = new TablePredicate<int, DayOfWeek>("p", n, dow);
            var t = p.Table;
            var index = new GeneralIndex<(int, DayOfWeek), DayOfWeek>(p, t, new[] { 0 }, (in (int, DayOfWeek) r)=>r.Item2);
            t.AddIndex(index);
            for (var i = 0; i < 1025; i++)
            {
                for (DayOfWeek d = DayOfWeek.Monday;d <= DayOfWeek.Sunday; d++)
                     t.Add((i,d));
            }
            Assert.AreEqual(7, index.Keys.Count());
        }

        [TestMethod]
        public void KeyCounts()
        {
            var n = (Var<int>)"n";
            var p = new TablePredicate<int>("p", n);
            var t = p.Table;
            var index = new GeneralIndex<int, int>(p, t, new[] { 0 }, (in int n)=>n);
            t.AddIndex(index);
            for (var i = 0; i < 100; i++)
            {
                for (var j = 0; j<i; j++)
                    t.Add((i+5));
            }
            foreach (var (k, i) in index.CountsByKey)
                Assert.AreEqual(k, i+5);
            Assert.AreEqual(99, index.CountsByKey.Count());
        }

        [TestMethod]
        public void RowsMatchingTest()
        {
            var i = (Var<int>)"i";
            var parity = (Var<int>)"parity";
            var t = Predicate("t", i, parity.Indexed);
            for (var j = 0; j < 10; j++)
                t.AddRow(j, j%2);
            var index = (GeneralIndex<(int,int), int>)t.IndexFor(parity, false)!;
            var rows = index.RowsMatching(0).Select(r => r.Item1).ToArray();
            CollectionAssert.AreEqual(new[] { 8,6,4,2,0 }, rows);
            CollectionAssert.AreEqual(new[] { 9,7,5,3,1 }, index.RowsMatching(1).Select(r => r.Item1).ToArray());
            CollectionAssert.AreEqual(Array.Empty<int>(), index.RowsMatching(2).Select(r => r.Item1).ToArray());
        }

        [TestMethod]
        public void IndexDeletionTest()
        {

            var n = (Var<int>)"n";
            var p = new TablePredicate<int>("p", n);
            var t = p.Table;
            var index = new GeneralIndex<int, int>(p, t, new[] { 0 }, (in int n)=>n);
            t.AddIndex(index);
            index.EnableMutation();

            IEnumerable<uint> RowsWithValue(int v)
            {
                for (var row = index.FirstRowWithValue(v); Table.ValidRow(row); row = index.NextRowWithValue(row))
                    yield return row;
            }

            for (var i = 0; i < 10; i++)
                t.Add(0);

            void CheckRows(uint[] expectedRows)
            {
                var rows = RowsWithValue(0).ToArray();
                CollectionAssert.AreEqual(expectedRows, rows);
                Assert.AreEqual(expectedRows.Length, index.RowsMatchingCount(0));
            }

            CheckRows(new uint[] { 9,8,7,6,5,4,3,2,1,0 });

            // Test removing the first element
            index.Remove(9);
            CheckRows(new uint[] { 8,7,6,5,4,3,2,1,0 });

            // Test removing the last element
            index.Remove(0);
            CheckRows(new uint[] { 8, 7, 6, 5, 4, 3, 2, 1 });

            // Test removing a middle element
            index.Remove(5);
            CheckRows(new uint[] { 8, 7, 6, 4, 3, 2, 1 });

            // Test removing all elements
            foreach (var row in RowsWithValue(0)) index.Remove(row);
            Assert.AreEqual(0, RowsWithValue(0).Count());

            // Test adding rows back in
            for (var i = 0u; i < 10u; i++)
                index.Add(i);

            CheckRows(new uint[] { 9, 8, 7, 6, 5, 4, 3, 2, 1, 0 });
        }

        [TestMethod]
        public void MutatorUnindexed()
        {
            var s = (Var<string>)"s";
            var n = (Var<int>)"n";

            var T = Predicate("T", s.Key, n);
            T.AddRow("foo", 1);
            T.AddRow("bar", 2);
            var a = T.Accessor(s, n);
            Assert.AreEqual(1, a["foo"]);
            Assert.AreEqual(2, a["bar"]);
            a["foo"] = 3;
            Assert.AreEqual(3, a["foo"]);
        }

        [TestMethod]
        public void MutatorIndexed()
        {
            var s = (Var<string>)"s";
            var n = (Var<int>)"n";

            var T = Predicate("T", s.Key, n.Indexed);
            var index = (GeneralIndex<(string,int), int>)T.IndexFor(new[] { 1 }, false)!;

            IEnumerable<uint> RowsWithValue(int v)
            {
                for (var row = index.FirstRowWithValue(v); Table.ValidRow(row); row = index.NextRowWithValue(row))
                    yield return row;
            }
            T.AddRow("foo", 1);
            T.AddRow("bar", 2);
            var a = T.Accessor(s, n);
            Assert.AreEqual(1, a["foo"]);
            Assert.AreEqual(2, a["bar"]);
            a["foo"] = 3;
            Assert.AreEqual(3, a["foo"]);
            CollectionAssert.AreEqual(new uint[] {0}, RowsWithValue(3).ToArray());

            a["foo"] = 2;
            CollectionAssert.AreEqual(new uint[] {0, 1}, RowsWithValue(2).ToArray());
            Assert.AreEqual(0, RowsWithValue(3).Count());
        }

        [TestMethod]
        public void UserKeyIndexTest()
        {
            var n = (Var<int>)"n";
            var m = (Var<int>)"m";
            var nums = new[] { 1, 2, 3, 4, 5, 6 };
            // ReSharper disable once InconsistentNaming
            var Table = Predicate("Table", nums.Select(i => (i, i+1)), n.Key, m);
            var nKey = Table.KeyIndex(n);
            foreach (var i in nums)
                Assert.AreEqual(i+1, nKey[i].Item2);
        }

        [TestMethod]
        public void ReclamationTest()
        {
            var t = new Table<(int, bool)>();
            t.SetReclamationRowTest(row => !t.Data[row].Item2);
            // Add rows for numbers from 0 to 99, but mark odd numbers for reclamation
            for (var i = 0; i < 100; i++)
                t.Add((i, i%2 == 0));
            // Make sure at least the first 50 entries are compacted.
            var counter = 0;
            foreach (var pair in t)
            {
                if (pair != (counter, true))
                {
                    Assert.IsTrue(counter > 50);
                    break;
                }
                counter += 2;
            }
            // Now force compact the rest
            t.ForceReclamation();
            Assert.AreEqual(50u, t.Length);
            counter = 0;
            foreach (var pair in t)
            {
                Assert.AreEqual((counter, true), pair);
                counter += 2;
            }
            // Now just to be paranoid, make sure that reclaiming a table with no reclaimable rows doesn't do anything bad.
            t.ForceReclamation();
            Assert.AreEqual(50u, t.Length);
            counter = 0;
            foreach (var pair in t)
            {
                Assert.AreEqual((counter, true), pair);
                counter += 2;
            }
        }

        [TestMethod]
        public void DeletionTest()
        {
            var t = new Table<int>();
            t.Deletable = true;
            // Add rows for numbers from 0 to 99, but mark odd numbers for reclamation
            for (var i = 0; i < 10; i++)
                t.Add(i);

            t.DeleteRow(4);
            var expected = new[] {0, 1, 2, 3, 5, 6, 7, 8, 9};
            var actual = t.ToArray();
            CollectionAssert.AreEqual(expected, actual);
            t.DeleteRow(0); // Test first element boundary condition
            t.DeleteRow(5); // Test repeated deleted elements
            t.DeleteRow(9); // Test last element boundary condition
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 6, 7, 8 }, t.ToArray());
        }

        [TestMethod]
        public void DeletionIndexTest()
        {
            var t = new Table<int>();
            var k = new KeyIndex<int, int>(null!, t, [0], (in x) => x);
            t.AddIndex(k);
            t.Deletable = true;
            // Add rows for numbers from 0 to 99, but mark odd numbers for reclamation
            for (var i = 0; i < 10; i++)
                t.Add(i);

            t.DeleteRow(4);

            for (var i = 0; i < 10; i++)
                Assert.AreEqual((i==4)?Table.NoRow:(uint)i, k.RowWithKey(i));
            t.Add(4);
            // It adds the new 4 at the end of the table rather than recycling the deleted row.
            Assert.AreEqual(10u, k.RowWithKey(4));
        }

        [TestMethod]
        public void DeletableTableGrowsRepeatedly()
        {
            // A deletable table grows by compacting into a larger array.  The RowDeleted flags are parallel to the
            // data, so they have to grow too, or the next compaction reads past their end.
            var t = new Table<int> { Deletable = true };
            var expected = new List<int>();
            for (var i = 0; i < 1000; i++)
            {
                t.Add(i);
                expected.Add(i);
                // Delete some rows along the way so later growth also has deleted rows to compact away.
                if (i % 7 == 6)
                {
                    var victim = expected[expected.Count / 2];
                    t.DeleteRow(RowNumberOf(t, victim));
                    expected.Remove(victim);
                }
            }
            CollectionAssert.AreEqual(expected, t.ToArray());
        }

        /// <summary>Row number of the live row of <paramref name="t"/> holding <paramref name="value"/>.</summary>
        private static uint RowNumberOf(Table<int> t, int value)
        {
            for (var row = 0u; row < t.Length; row++)
                if (!t.RowDeleted![row] && t.Data[row] == value)
                    return row;
            throw new InvalidOperationException($"{value} not found");
        }

        [TestMethod]
        public void ManyDeletionsKeepKeyIndexConsistent()
        {
            // Deleting a quarter of a table's capacity compacts it and rebuilds its indices, and a key index also
            // rebuilds itself once it has accumulated enough deletion markers.  Both rebuilds have to start from an
            // empty index, and the key index's deletion count has to be reset, or rebuilding repeats forever.
            var t = new Table<int>();
            var k = new KeyIndex<int, int>(null!, t, [0], (in x) => x);
            t.AddIndex(k);
            t.Deletable = true;
            const int n = 200;
            for (var i = 0; i < n; i++)
                t.Add(i);

            var present = new HashSet<int>(Enumerable.Range(0, n));
            // Delete all the odd numbers, then every number divisible by 4.
            foreach (var victim in Enumerable.Range(0, n).Where(i => i % 2 == 1).Concat(Enumerable.Range(0, n).Where(i => i % 4 == 0)))
            {
                t.DeleteRow(k.RowWithKey(victim));
                present.Remove(victim);
                for (var i = 0; i < n; i++)
                {
                    var row = k.RowWithKey(i);
                    if (present.Contains(i))
                        Assert.AreEqual(i, t.Data[row], $"key {i} maps to wrong row after deleting {victim}");
                    else
                        Assert.AreEqual(Table.NoRow, row, $"deleted key {i} still found after deleting {victim}");
                }
            }
            CollectionAssert.AreEquivalent(present.ToArray(), t.ToArray());
        }

        [TestMethod]
        public void KeyIndexSurvivesDeleteAddChurn()
        {
            // Steady-state churn: delete the oldest row and add a new one, many times over.  The key index's count of
            // deletion markers accumulates across compactions until the index decides to rebuild itself; that
            // rebuild has to reset the count, or each Add it makes triggers another rebuild, without end.
            var t = new Table<int>();
            var k = new KeyIndex<int, int>(null!, t, [0], (in x) => x);
            t.AddIndex(k);
            t.Deletable = true;
            const int live = 100;
            for (var i = 0; i < live; i++)
                t.Add(i);

            for (var i = live; i < 20 * live; i++)
            {
                t.DeleteRow(k.RowWithKey(i - live));
                t.Add(i);
            }

            var expected = Enumerable.Range(19 * live, live).ToArray();
            CollectionAssert.AreEquivalent(expected, t.ToArray());
            foreach (var key in expected)
                Assert.AreEqual(key, t.Data[k.RowWithKey(key)]);
            Assert.AreEqual(Table.NoRow, k.RowWithKey(0));
        }

        [TestMethod]
        public void RebuildingRepeatedlyKeepsIndicesConsistent()
        {
            // Compiled rule code rebuilds a table each time it runs: BeginRebuild, add rows without indexing them,
            // then EndRebuild reindexes everything.  The indices still hold the previous rebuild's rows at that
            // point, so reindexing has to start by clearing them.
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var c = (Var<int>)"c";
            var p = new TablePredicate<int, int, int>(nameof(RebuildingRepeatedlyKeepsIndicesConsistent), a.Key, b.Indexed, c.Ordered);
            var t = p._table;
            var keyIndex = (KeyIndex<(int, int, int), int>)p.IndexFor(a, true)!;
            var generalIndex = (GeneralIndex<(int, int, int), int>)p.IndexFor(b, false)!;
            var orderedIndex = (BPlusTreeIndex<(int, int, int), int>)p.IndexFor(c, false)!;

            for (var pass = 0; pass < 4; pass++)
            {
                // Different sizes each pass, including ones that make the table grow during the rebuild.
                var n = new[] { 5, 40, 3, 100 }[pass];
                t.BeginRebuild();
                for (var i = 0; i < n; i++)
                    t.RebuildRowNonUnique((i, i % 3, n - i));
                t.EndRebuild();

                Assert.AreEqual((uint)n, p.Length);
                for (var i = 0; i < n; i++)
                    Assert.AreEqual(i, t.Data[keyIndex.RowWithKey(i)].Item1);
                for (var v = 0; v < 3; v++)
                {
                    var value = v;
                    Assert.AreEqual(Enumerable.Range(0, n).Count(i => i % 3 == value), generalIndex.RowsMatching(value).Count(),
                        $"pass {pass}, b = {value}");
                }
                orderedIndex.Tree.Validate();
                CollectionAssert.AreEqual(Enumerable.Range(1, n).ToArray(),
                    orderedIndex.Tree.Select(row => t.Data[row].Item3).ToArray(), $"pass {pass}");
            }
        }
    }
}