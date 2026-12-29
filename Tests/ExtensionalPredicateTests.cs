using System.Reflection;
using TED;
using TED.Interpreter;
using TED.Tables;
using TED.Utilities;
using static TED.Language;
// ReSharper disable InconsistentNaming

namespace Tests
{
    [TestClass]
    public class ExtensionalPredicateTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            var p = new Program("Test");
            p.BeginPredicates();
        }

        [TestMethod]
        public void MatchConstant()
        {
            var t = new TablePredicate<int>("t", (Var<int>)"x");
            var target = 49;
            for (var i = 0; i < 100; i++)
                t.AddRow(i);
            var p = new Pattern<int>(MatchOperation<int>.Constant(target));

            var gotOne = false;
            foreach (var hit in t.Match(p))
            {
                Assert.AreEqual(target, hit);
                Assert.IsFalse(gotOne, "Got multiple hits, when there should only have been one");
                gotOne = true;
            }

            Assert.IsTrue(gotOne);
        }

        [TestMethod]
        public void MatchWrite()
        {
            var t = new TablePredicate<int>("t", (Var<int>)"x");
            for (var i = 0; i < 100; i++)
                t.AddRow(i);

            var c = ValueCell<int>.MakeVariable(null!);
            var p = new Pattern<int>(MatchOperation<int>.Write(c));

            var j = 0;
            foreach (var hit in t.Match(p))
            {
                Assert.AreEqual(j, hit);
                Assert.AreEqual(j, c.Value);
                j++;
            }
            Assert.AreEqual(100,j);
        }

        [TestMethod]
        public void MatchRead()
        {
            var t = new TablePredicate<int>("t", (Var<int>)"x");
            for (var i = 0; i < 100; i++)
                t.AddRow(i);

            var c = ValueCell<int>.MakeVariable(null!);
            var p = new Pattern<int>(MatchOperation<int>.Read(c));

            for (var j = 0; j < 100; j++)
            {
                c.Value = j;
                var hits = t.Match(p).ToArray();
                Assert.AreEqual(1, hits.Length);
                Assert.AreEqual(j, hits[0]);
            }
        }

        [TestMethod]
        public void MatchWriteRead()
        {
            var t = new TablePredicate<int, int>("t", (Var<int>)"x", (Var<int>)"y");
            for (var i = 0; i < 10; i++)
                for (var j = 0; j < 10; j++)
                    t.AddRow(i, j);

            var c = ValueCell<int>.MakeVariable(null!);
            var p = new Pattern<int,int>(MatchOperation<int>.Write(c), MatchOperation<int>.Read(c));

            var hits = t.Match(p).ToArray();
            Assert.AreEqual(10, hits.Length);

            for (var j = 0; j < 10; j++)
            {
                Assert.AreEqual((j,j), hits[j]);
            }
        }

        [TestMethod]
        public void MatchWriteBounded()    
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>("t", x, y);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i+j, j);

            var result = Predicate("result", x).If(t[x, y > 8]);
            CollectionAssert.AreEqual(new int[] { 9,10, 11, 12, 13,14,15,16,17,18}, result.ToArray());
        }

        [TestMethod]
        public void MatchWriteBoundedWithIndex()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>("t", x, y.Ordered);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
            {
                t.AddRow(i + j, j);
            }

            var index = ((BPlusTreeIndex<(int, int), int>)t.Indices.First()).Tree.ToArray();
            var result = Predicate("result", x).If(t[x, y > 8]);
            var actual = result.ToArray();
            CollectionAssert.AreEqual(new int[] { 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 }, actual);
        }

        /// <summary>
        /// Two-column table with an ordered index on y, holding rows (i+j, j) for i, j in 0..9
        /// </summary>
        private static TablePredicate<int, int> MakeOrderedTable(string name)
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>(name, x, y.Ordered);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j);
            return t;
        }

        [TestMethod]
        public void MatchWriteUpperBoundedWithIndex()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = MakeOrderedTable(nameof(MatchWriteUpperBoundedWithIndex) + "_t");
            var result = Predicate(nameof(MatchWriteUpperBoundedWithIndex), x, y).If(t[x, y < 2]);
            var actual = result.ToArray();
            Assert.AreEqual(20, actual.Length);
            Assert.IsTrue(actual.All(r => r.Item2 < 2));
        }

        [TestMethod]
        public void MatchWriteUpperBoundedInclusiveWithIndex()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = MakeOrderedTable(nameof(MatchWriteUpperBoundedInclusiveWithIndex) + "_t");
            var result = Predicate(nameof(MatchWriteUpperBoundedInclusiveWithIndex), x, y).If(t[x, y <= 2]);
            var actual = result.ToArray();
            Assert.AreEqual(30, actual.Length);
            Assert.IsTrue(actual.All(r => r.Item2 <= 2));
        }

        [TestMethod]
        public void MatchWriteRangeBoundedWithIndex()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = MakeOrderedTable(nameof(MatchWriteRangeBoundedWithIndex) + "_t");
            var result = Predicate(nameof(MatchWriteRangeBoundedWithIndex), x, y).If(t[x, (y > 2) < 7]);
            var actual = result.ToArray();
            Assert.AreEqual(40, actual.Length);
            Assert.IsTrue(actual.All(r => r.Item2 > 2 && r.Item2 < 7));
        }

        [TestMethod]
        public void MatchWriteBoundedWithIndexThreeColumns()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var z = (Var<int>)"z";
            var t = new TablePredicate<int, int, int>(nameof(MatchWriteBoundedWithIndexThreeColumns) + "_t", x, y.Ordered, z);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j, i);
            var result = Predicate(nameof(MatchWriteBoundedWithIndexThreeColumns), x, z).If(t[x, y > 8, z]);
            CollectionAssert.AreEqual(Enumerable.Range(0, 10).Select(i => (i + 9, i)).ToArray(), result.ToArray());
        }

        [TestMethod]
        public void MatchWriteRangeBoundedWithIndexThreeColumns()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var z = (Var<int>)"z";
            var t = new TablePredicate<int, int, int>(nameof(MatchWriteRangeBoundedWithIndexThreeColumns) + "_t", x, y.Ordered, z);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j, i);
            var result = Predicate(nameof(MatchWriteRangeBoundedWithIndexThreeColumns), x, y).If(t[x, (y >= 3) <= 4, z]);
            var actual = result.ToArray();
            Assert.AreEqual(20, actual.Length);
            Assert.IsTrue(actual.All(r => r.Item2 >= 3 && r.Item2 <= 4));
        }

        [TestMethod]
        public void ComputedBoundsWithIndex()
        {
            // Bounds that are functional expressions get hoisted into temporaries before the indexed call.
            var a = (Var<int>)"a";
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = MakeOrderedTable(nameof(ComputedBoundsWithIndex) + "_t");
            var thresholds = Predicate(nameof(ComputedBoundsWithIndex) + "_thresholds", new[] { 3, 6 }, "a");
            var lower = Predicate(nameof(ComputedBoundsWithIndex) + "_lower", a, y).If(thresholds[a], t[x, y > a + 1]);
            var range = Predicate(nameof(ComputedBoundsWithIndex) + "_range", a, y).If(thresholds[a], t[x, y.InClosed(a - 1, a + 1)]);
            CollectionAssert.AreEquivalent(new[] { (3, 5), (3, 6), (3, 7), (3, 8), (3, 9), (6, 8), (6, 9) }, lower.ToArray().Distinct().ToArray());
            CollectionAssert.AreEquivalent(new[] { (3, 2), (3, 3), (3, 4), (6, 5), (6, 6), (6, 7) }, range.ToArray().Distinct().ToArray());
        }

        [TestMethod]
        public void ComputedBoundsWithoutIndex()
        {
            var a = (Var<int>)"a";
            var person = (Var<string>)"person";
            var age = (Var<int>)"age";
            var t = new TablePredicate<string, int>(nameof(ComputedBoundsWithoutIndex) + "_t", person, age);
            t.AddRows([("fred", 18), ("jane", 21), ("jeet", 36), ("myra", 40), ("jesus", 55)]);
            var midpoints = Predicate(nameof(ComputedBoundsWithoutIndex) + "_mid", new[] { 20, 40 }, "a");
            var result = Predicate(nameof(ComputedBoundsWithoutIndex), a, person).If(midpoints[a], t[person, age.InClosedOpen(a - 2, a + 2)]);
            CollectionAssert.AreEquivalent(new[] { (20, "fred"), (20, "jane"), (40, "myra") }, result.ToArray());
        }

        [TestMethod]
        public void RangeHelpersWithIndex()
        {
            // Each helper differs only in which ends of the range are included, so check the boundary values.
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = MakeOrderedTable(nameof(RangeHelpersWithIndex) + "_t");
            int[] YValues(BoundedVariable<int> bound, string name) =>
                Predicate(nameof(RangeHelpersWithIndex) + "_" + name, x, y).If(t[x, bound])
                    .ToArray().Select(r => r.Item2).Distinct().OrderBy(v => v).ToArray();

            CollectionAssert.AreEqual(new[] { 4, 5 }, YValues(y.InOpen(3, 6), "open"));
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6 }, YValues(y.InClosed(3, 6), "closed"));
            CollectionAssert.AreEqual(new[] { 4, 5, 6 }, YValues(y.InOpenClosed(3, 6), "openClosed"));
            CollectionAssert.AreEqual(new[] { 3, 4, 5 }, YValues(y.InClosedOpen(3, 6), "closedOpen"));
        }

        [TestMethod]
        public void MatchWriteUpperBoundedWithIndexEmptyTable()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>(nameof(MatchWriteUpperBoundedWithIndexEmptyTable) + "_t", x, y.Ordered);
            var result = Predicate(nameof(MatchWriteUpperBoundedWithIndexEmptyTable), x).If(t[x, y < 5]);
            Assert.AreEqual(0, result.ToArray().Length);
        }

        [TestMethod]
        public void MatchWriteLowerBoundedWithIndexEmptyTable()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>(nameof(MatchWriteLowerBoundedWithIndexEmptyTable) + "_t", x, y.Ordered);
            var result = Predicate(nameof(MatchWriteLowerBoundedWithIndexEmptyTable), x).If(t[x, y > 5]);
            Assert.AreEqual(0, result.ToArray().Length);
        }

        [TestMethod]
        public void OrderIndexUnboundedMatchTest()
        {
            var p = new Program(nameof(OrderIndexUnboundedMatchTest));
            p.BeginPredicates();
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = Predicate("t", x, y.Ordered);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i, i+j);

            var result = Predicate("result", x).If(t[x, 5]);
            p.EndPredicates();
            var actual = result.ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1,2,3,4,5 }, actual);
        }

        [TestMethod]
        public void MatchWriteRangeBounded()
        {
            var person = (Var<string>)"person";
            var age = (Var<int>)"age";
            var t = new TablePredicate<string, int>("t", person, age);
            t.AddRows([
                ("fred", 18),
                ("jane", 21),
                ("morris", 70),
                ("jeet", 36),
                ("jaime", 25),
                ("myra", 40),
                ("jesus", 55)
            ]);

            var result = Predicate("result", person).If(t[person, age.InClosedOpen(30,50)]);
            CollectionAssert.AreEqual(new[] { "jeet", "myra" }, result.ToArray());
        }

        [TestMethod]
        public void CsvReaderTest()
        {
            var t = TablePredicate<string, int>.FromCsv("test", "../../../TestTable.csv", (Var<string>)"name", (Var<int>)"age");
            Assert.AreEqual("test", t.Name);
            Assert.AreEqual("name", t.ColumnHeadings[0]);
            Assert.AreEqual("age", t.ColumnHeadings[1]);
            var rows = t.ToArray();
            Assert.AreEqual(4, rows.Length);
            Assert.AreEqual("Fred", rows[0].Item1);
            Assert.AreEqual(10, rows[0].Item2);
            Assert.AreEqual("Elroy", rows[3].Item1);
            Assert.AreEqual(9, rows[3].Item2);

            CsvReader.DeclareParser(typeof(byte), s =>byte.Parse(s));
            Assert.AreEqual(42, CsvReader.ConvertCell<byte>("42"));
        }

        [TestMethod]
        public void GeneratorTest1()
        {
            var types = Predicate("types", typeof(ExtensionalPredicateTests).Assembly.DefinedTypes);

            Assert.IsTrue(types.Contains(typeof(ExtensionalPredicateTests)));
            Assert.IsFalse(types.Contains(typeof(int)));
        }

        [TestMethod]
        public void GeneratorTest2()
        {
            var t = (Var<TypeInfo>)"t";
            var m = (Var<MethodInfo>)"m";
            var rt = (Var<Type>)"rt";
            var Methods = Predicate("methods",
                typeof(Term).Assembly.DefinedTypes.SelectMany(t2 => t2.GetMethods().Select(m2 => (t: t2, m: m2, m2.ReturnType))),
                t, m, rt);

            var HasBoolMethod = Predicate("HasBoolMethods", t).If(Methods[t, m, typeof(bool)]);
            Assert.IsTrue(HasBoolMethod.Length > 0);
        }

        [TestMethod]
        public void Set()
        {
            var name = (Var<string>)"name";
            var age = (Var<int>)"age";
            var older = (Var<int>)"older";
            var s = new Simulation(nameof(Set));
            s.BeginPredicates();
            var T = Language.Predicate("T", name.Key, age);
            T.Set(name, age, older).If(T[name, age],older == age+1);
            s.EndPredicates();
            T.AddRow("Jane",1);
            T.AddRow("Bruce", 2);
            s.Update();
            CollectionAssert.AreEqual(new [] { ("Jane", 2), ("Bruce", 3) }, T.ToArray());
        }

        [TestMethod]
        public void SetDualKey()
        {
            var firstName = (Var<string>)"firstName";
            var lastName = (Var<string>)"lastName";
            var age = (Var<int>)"age";
            var older = (Var<int>)"older";
            var s = new Simulation(nameof(Set));
            s.BeginPredicates();
            var T = Language.Predicate("T", firstName, lastName, age);
            T.IndexByKey(firstName, lastName);
            T.Set((firstName, lastName), age, older).If(T[firstName, lastName, age],older == age+1);
            s.EndPredicates();
            T.AddRow("Jane", "Byrne", 1);
            T.AddRow("Bruce", "Byrne", 2);
            s.Update();
            CollectionAssert.AreEqual(new [] { ("Jane", "Byrne", 2), ("Bruce", "Byrne", 3) }, T.ToArray());
        }

        [TestMethod]
        public void Delete()
        {
            var name = (Var<string>)"name";
            var age = (Var<int>)"age";
            var older = (Var<int>)"older";
            var s = new Simulation(nameof(Set));
            s.BeginPredicates();
            var T = Language.Predicate("T", name.Key, age);
            T.Set(name, age, older).If(T[name, age], older == age + 1);
            T.Delete(name).If(T, age > 2);  // Delete if row at end of tick if it starts the tick with age > 2
            s.EndPredicates();
            T.AddRow("Jane", 1);
            T.AddRow("Bruce", 2);
            s.Update();
            CollectionAssert.AreEqual(new[] { ("Jane", 2), ("Bruce", 3) }, T.ToArray());
            s.Update();
            var deletions = T.Delete(name).ToArray();
            var afterFirstDeletion = T.ToArray();
            CollectionAssert.AreEqual(new[] { ("Jane", 3) }, afterFirstDeletion);
            s.Update();
            Assert.AreEqual(0, T.ToArray().Length);
        }

        [TestMethod]
        public void OverwriteModeTest()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var input = new TablePredicate<int, int>("input", i, j);
            for (int k = 0; k < 100; k++)
                input.AddRow(k % 10, k);
            var p = new TablePredicate<int, int>("p", i.Key, j) { Overwrite = true };
            p.Append(input);
            Assert.AreEqual(10u, p.Length);
            var counter = 90;
            foreach (var row in p)
            {
                Assert.AreEqual(counter%10, row.Item1);
                Assert.AreEqual(counter, row.Item2);
                counter++;
            }
        }

        [TestMethod]
        public void OverwriteModeIndexedTest()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var input = new TablePredicate<int, int>("input", i, j);
            for (int k = 0; k < 100; k++)
                input.AddRow(k % 10, k);
            var p = new TablePredicate<int, int>("p", i.Key, j.Indexed) { Overwrite = true };
            p.Append(input);
            Assert.AreEqual(10u, p.Length);
            var counter = 90;
            foreach (var row in p)
            {
                Assert.AreEqual(counter%10, row.Item1);
                Assert.AreEqual(counter, row.Item2);
                counter++;
            }
        }

        /// <summary>
        /// Check that the ordered index on the second column of a two-column table holds exactly the table's live
        /// rows, in order of that column, and that the tree's structure is sound.
        /// </summary>
        private static void AssertOrderedIndexConsistent<T1>(TablePredicate<T1, int> table, Var<int> orderedColumn)
        {
            var tree = ((BPlusTreeIndex<(T1, int), int>)table.IndexFor(orderedColumn, false)!).Tree;
            tree.Validate();
            var fromIndex = tree.Select(row => table._table[row]).ToArray();
            var expected = table.ToArray().OrderBy(r => r.Item2).ToArray();
            Assert.AreEqual(expected.Length, fromIndex.Length, "Index and table hold different numbers of rows");
            // Within a run of equal values the index orders by row number, so compare as ordered (value, set) runs.
            CollectionAssert.AreEqual(expected.Select(r => r.Item2).ToArray(), fromIndex.Select(r => r.Item2).ToArray());
            CollectionAssert.AreEquivalent(expected, fromIndex);
        }

        [TestMethod]
        public void SetOrderedColumn()
        {
            var name = (Var<string>)"name";
            var age = (Var<int>)"age";
            var older = (Var<int>)"older";
            var s = new Simulation(nameof(SetOrderedColumn));
            s.BeginPredicates();
            var T = Predicate(nameof(SetOrderedColumn) + "_T", name.Key, age.Ordered);
            // Everyone ages by a different amount each tick, so rows keep overtaking one another in the index.
            T.Set(name, age, older).If(T[name, age], older == age + 1 + age % 3);
            // Evaluated at the start of each tick, i.e. before that tick's Set.
            var Old = Predicate(nameof(SetOrderedColumn) + "_Old", name).If(T[name, age > 10]);
            s.EndPredicates();
            var ages = new Dictionary<string, int>();
            for (var k = 0; k < 40; k++)
            {
                ages[$"p{k}"] = (k * 7) % 13;
                T.AddRow($"p{k}", ages[$"p{k}"]);
            }
            AssertOrderedIndexConsistent(T, age);

            for (var tick = 0; tick < 5; tick++)
            {
                s.Update();
                CollectionAssert.AreEquivalent(ages.Where(p => p.Value > 10).Select(p => p.Key).ToArray(), Old.ToArray());
                foreach (var n in ages.Keys.ToArray())
                    ages[n] += 1 + ages[n] % 3;
                CollectionAssert.AreEquivalent(ages.Select(p => (p.Key, p.Value)).ToArray(), T.ToArray());
                AssertOrderedIndexConsistent(T, age);
            }
        }

        [TestMethod]
        public void DeleteFromTableWithOrderedColumn() =>
            DeleteManyRows(nameof(DeleteFromTableWithOrderedColumn), age => age.Ordered, true);

        [TestMethod]
        public void DeleteFromTableWithIndexedColumn() =>
            DeleteManyRows(nameof(DeleteFromTableWithIndexedColumn), age => age.Indexed, false);

        [TestMethod]
        public void DeleteFromTableWithUnindexedColumn() =>
            DeleteManyRows(nameof(DeleteFromTableWithUnindexedColumn), age => age, false);

        /// <summary>
        /// Age 100 people by one each tick, deleting each once they pass 20, until none are left.
        /// Ages start spread over 0..24, so several rows are deleted every tick.  Over the run this exercises
        /// removal of individual rows from each index, compaction (with reindexing) once a quarter of the table's
        /// capacity has been deleted, and growth of a deletable table past its initial capacity.
        /// </summary>
        private static void DeleteManyRows(string name, Func<Var<int>, IColumnSpec<int>> ageColumn, bool ordered)
        {
            var person = (Var<string>)"person";
            var age = (Var<int>)"age";
            var older = (Var<int>)"older";
            var s = new Simulation(name);
            s.BeginPredicates();
            var T = Predicate(name + "_T", person.Key, ageColumn(age));
            T.Set(person, age, older).If(T[person, age], older == age + 1);
            T.Delete(person).If(T, age > 20);
            s.EndPredicates();
            var ages = new Dictionary<string, int>();
            for (var k = 0; k < 100; k++)
            {
                ages[$"p{k}"] = k % 25;
                T.AddRow($"p{k}", ages[$"p{k}"]);
            }

            for (var tick = 0; tick < 25; tick++)
            {
                s.Update();
                foreach (var n in ages.Where(p => p.Value > 20).Select(p => p.Key).ToArray())
                    ages.Remove(n);
                foreach (var n in ages.Keys.ToArray())
                    ages[n]++;
                CollectionAssert.AreEquivalent(ages.Select(p => (p.Key, p.Value)).ToArray(), T.ToArray(), $"tick {tick}");
                if (ordered)
                    AssertOrderedIndexConsistent(T, age);
            }
            Assert.AreEqual(0, T.ToArray().Length);
        }

        [TestMethod]
        public void OverwriteModeOrderedTest()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var input = new TablePredicate<int, int>(nameof(OverwriteModeOrderedTest) + "_input", i, j);
            for (var k = 0; k < 100; k++)
                input.AddRow(k % 10, 99 - k);
            var p = new TablePredicate<int, int>(nameof(OverwriteModeOrderedTest) + "_p", i.Key, j.Ordered) { Overwrite = true };
            p.Append(input);
            Assert.AreEqual(10u, p.Length);
            // The last write for key i is 99 - (90 + i) = 9 - i.
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 10).Select(k => (k, 9 - k)).ToArray(), p.ToArray());
            AssertOrderedIndexConsistent(p, j);

            var small = Predicate(nameof(OverwriteModeOrderedTest), i).If(p[i, j < 3]);
            CollectionAssert.AreEquivalent(new[] { 7, 8, 9 }, small.ToArray());
        }
    }
}