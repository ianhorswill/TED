using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using TED;
using TED.Compiler;
using static TED.Language;
using TED.Interpreter;
// ReSharper disable InconsistentNaming

namespace Tests
{
    [TestClass]
    public class CompilerTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            var p = new Program("Test");
            p.BeginPredicates();
        }

        [TestMethod]
        public void Exhaustive()
        {
            Console.WriteLine("");
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(Exhaustive));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate<int>("Q", new int[] { 2, 4, 6, 8, 10 }, "i");
            var R = Predicate("R", a).If(P[a], Q[a]);
            program.EndPredicates();
            program.Update();
            var interpretedResult = R.ToArray();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            R.ForceRecompute();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(interpretedResult, compiledResult);
        }

        [TestMethod]
        public void ExhaustiveWithDeletions()
        {
            Console.WriteLine("");
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(ExhaustiveWithDeletions));
            program.BeginPredicates();
            var P = Predicate<int>("P", new [] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate("Q", a.Key, b);
            Q.Initially.If(P[a], P[b], a == b);
            Q.Delete(a).If(a == 4);
            var R = Predicate("R", a).If(Q[a, b]);
            program.EndPredicates();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            program.Update();
            program.Update();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(new int[] { 1, 2, 3, 5, 6 }, compiledResult);
        }

        [TestMethod]
        public void RowSetRead()
        {
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(RowSetRead));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate<int>("Q", new int[] { 2, 4, 6, 8, 10 }, "i");
            Q.Unique = true;
            var R = Predicate("R", a).If(P[a], Q[a]);
            program.EndPredicates();
            program.Update();
            var interpretedResult = R.ToArray();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            R.ForceRecompute();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(interpretedResult, compiledResult);
        }

        [TestMethod]
        public void RowSetWrite()
        {
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(RowSetWrite));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6, 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate<int>("Q", new int[] { 2, 4, 6, 8, 10 }, "i");
            var R = Predicate("R", a).If(P[a], Q[a]);
            R.Unique = true;
            program.EndPredicates();
            program.Update();
            var interpretedResult = R.ToArray();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            R.ForceRecompute();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(interpretedResult, compiledResult);
        }

        [TestMethod]
        public void KeyIndexed()
        {
            var d = (Var<string>)"d";
            var n = (Var<string>)"n";
            var program = new Simulation(nameof(KeyIndexed));
            program.BeginPredicates();
            var Day = Predicate("Day",
                new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }, d);
            var NextDay = Predicate("NextDay",
                new[]
                {
                    ("Monday", "Tuesday"), ("Tuesday", "Wednesday"), ("Wednesday", "Thursday"), ("Thursday", "Friday"),
                    ("Friday", "Saturday"), ("Saturday", "Sunday"), ("Sunday", "Monday")
                }, d, n);
            NextDay.IndexByKey(d);
            NextDay.IndexBy(n);
            var Mapped = Predicate("Mapped", d, n).If(Day[d], NextDay[d, n]);
            program.EndPredicates();
            program.Update();
            var interpreted = Mapped.ToArray();
            CollectionAssert.AreEqual(NextDay.ToArray(), interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Mapped.ForceRecompute();
            CollectionAssert.AreEqual(NextDay.ToArray(), Mapped.ToArray());
        }

        [TestMethod]
        public void GeneralIndexed()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var program = new Simulation(nameof(GeneralIndexed));
            program.BeginPredicates();
            var P = Predicate("P", i.Indexed, j);
            for (int a = 0; a < 10; a++)
            for (int b = 0; b < 20; b += 2)
                P.AddRow(a, b);
            var Q = Predicate("Q", i, j).If(P[i, j], P[j, i]);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void OrderIndexed()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var program = new Simulation(nameof(OrderIndexed));
            program.BeginPredicates();
            var P = Predicate("P", i.Ordered, j);
            for (int a = 0; a < 10; a++)
                for (int b = 0; b < 20; b += 2)
                    P.AddRow(a, b);
            var Q = Predicate("Q", i, j).If(P[i, j], P[j, i]);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        #region Bounded queries on ordered indices
        /// <summary>
        /// Run <paramref name="result"/> interpreted, then compiled, and check they agree.
        /// </summary>
        private void AssertCompiledMatchesInterpreted<TRow>(Simulation program, TablePredicate result, Func<TRow[]> rows, TRow[] expected)
        {
            program.Update();
            var interpreted = rows();
            CollectionAssert.AreEquivalent(expected, interpreted, "interpreted result");
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            result.ForceRecompute();
            CollectionAssert.AreEqual(interpreted, rows(), "compiled result differs from interpreted");
        }

        /// <summary>Rows (i+j, j) for i, j in 0..9, with an ordered index on the second column.</summary>
        private static TablePredicate<int, int> OrderedTable(Var<int> x, Var<int> y)
        {
            var t = new TablePredicate<int, int>("t", x, y.Ordered);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j);
            return t;
        }

        [TestMethod]
        public void OrderIndexedLowerBound()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedLowerBound));
            program.BeginPredicates();
            var t = OrderedTable(x, y);
            var result = Predicate("result", x).If(t[x, y > 8]);
            program.EndPredicates();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, Enumerable.Range(9, 10).ToArray());
        }

        [TestMethod]
        public void OrderIndexedUpperBound()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedUpperBound));
            program.BeginPredicates();
            var t = OrderedTable(x, y);
            var exclusive = Predicate("exclusive", x, y).If(t[x, y < 2]);
            var inclusive = Predicate("inclusive", x, y).If(t[x, y <= 2]);
            program.EndPredicates();
            var expectedExclusive = Enumerable.Range(0, 10).SelectMany(i => Enumerable.Range(0, 2).Select(j => (i + j, j))).ToArray();
            var expectedInclusive = Enumerable.Range(0, 10).SelectMany(i => Enumerable.Range(0, 3).Select(j => (i + j, j))).ToArray();
            program.Update();
            CollectionAssert.AreEquivalent(expectedInclusive, inclusive.ToArray());
            AssertCompiledMatchesInterpreted(program, exclusive, exclusive.ToArray, expectedExclusive);
            inclusive.ForceRecompute();
            CollectionAssert.AreEquivalent(expectedInclusive, inclusive.ToArray(), "compiled inclusive result");
        }

        [TestMethod]
        public void OrderIndexedRange()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedRange));
            program.BeginPredicates();
            var t = OrderedTable(x, y);
            var result = Predicate("result", x, y).If(t[x, (y >= 3) < 7]);
            program.EndPredicates();
            var expected = Enumerable.Range(0, 10).SelectMany(i => Enumerable.Range(3, 4).Select(j => (i + j, j))).ToArray();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, expected);
        }

        [TestMethod]
        public void OrderIndexedVariableBound()
        {
            // The bound comes from a variable bound by an earlier goal, so it changes from one solution to the next.
            var a = (Var<int>)"a";
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedVariableBound));
            program.BeginPredicates();
            var t = OrderedTable(x, y);
            var thresholds = Predicate("thresholds", new[] { 7, 8, 9 }, "a");
            var result = Predicate("result", a, x).If(thresholds[a], t[x, y > a]);
            program.EndPredicates();
            var expected = new[] { 7, 8, 9 }
                .SelectMany(threshold => Enumerable.Range(0, 10).SelectMany(i => Enumerable.Range(threshold + 1, 9 - threshold).Select(j => (threshold, i + j))))
                .ToArray();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, expected);
        }

        [TestMethod]
        public void OrderIndexedComputedRange()
        {
            // Both bounds are functional expressions, hoisted into temporaries computed before the indexed call.
            var a = (Var<int>)"a";
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedComputedRange));
            program.BeginPredicates();
            var t = OrderedTable(x, y);
            var thresholds = Predicate("thresholds", new[] { 3, 6 }, "a");
            var result = Predicate("result", a, y).If(thresholds[a], t[x, y.InClosed(a - 1, a + 1)]);
            program.EndPredicates();
            // Each (a, y) occurs once for each of the 10 rows with that y.
            var expected = new[] { 3, 6 }
                .SelectMany(threshold => Enumerable.Range(threshold - 1, 3).SelectMany(j => Enumerable.Repeat((threshold, j), 10)))
                .ToArray();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, expected);
        }

        [TestMethod]
        public void OrderIndexedRangeThreeColumns()
        {
            // The indexed column is in the middle, and another argument still has to be matched against each row.
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var z = (Var<int>)"z";
            var program = new Simulation(nameof(OrderIndexedRangeThreeColumns));
            program.BeginPredicates();
            var t = new TablePredicate<int, int, int>("t", x, y.Ordered, z);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j, i % 3);
            var result = Predicate("result", x, y).If(t[x, (y > 2) <= 5, 1]);
            program.EndPredicates();
            var expected = Enumerable.Range(0, 10).Where(i => i % 3 == 1)
                .SelectMany(i => Enumerable.Range(3, 3).Select(j => (i + j, j))).ToArray();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, expected);
        }

        [TestMethod]
        public void BoundedVariableSourceExpressionThrows()
        {
            // A bounded variable is a constraint, not a value, so there's no C# expression for it.  The compiler
            // compiles bounds from the argument's MatchOperation instead and must never ask for this.
            var x = (Var<int>)"x";
            var compiler = new Compiler(new Program(nameof(BoundedVariableSourceExpressionThrows)), "CompilerTests", "Unused", TextWriter.Null);
            foreach (var bounded in new[] { x > 5, x <= 5, x.InClosedOpen(3, 10) })
                Assert.ThrowsExactly<InvalidOperationException>(() => bounded.ToSourceExpression(compiler));
        }

        [TestMethod]
        public void OrderIndexedUpperBoundEmptyTable()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var program = new Simulation(nameof(OrderIndexedUpperBoundEmptyTable));
            program.BeginPredicates();
            var t = new TablePredicate<int, int>("t", x, y.Ordered);
            var result = Predicate("result", x).If(t[x, y < 5]);
            program.EndPredicates();
            AssertCompiledMatchesInterpreted(program, result, result.ToArray, Array.Empty<int>());
        }
        #endregion

        [TestMethod]
        public void EvalWrite()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var k = (Var<int>)"k";
            var program = new Simulation(nameof(EvalWrite));
            program.BeginPredicates();
            var P = Predicate("P", i, j);
            for (int a = 0; a < 10; a++)
            for (int b = 0; b < 20; b += 2)
                P.AddRow(a, b);
            var Q = Predicate("Q", k).If(P[i, j], k == i+j);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void EvalWriteBounded()
        {
            var program = new Simulation(nameof(EvalWriteBounded));
            program.BeginPredicates();
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";
            var t = new TablePredicate<int, int>("t", x, y);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i + j, j);

            var result = Predicate("result", x).If(t[x, y > 8]);
            program.EndPredicates();
            program.Update();
            var interpreted = result.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            result.ForceRecompute();
            var compiled = result.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void EvalWriteRangeBounded()
        {
            var program = new Simulation(nameof(EvalWriteRangeBounded));
            program.BeginPredicates();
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

            var result = Predicate("result", person).If(t[person, age.InClosedOpen(30, 50)]);
            program.EndPredicates();
            program.Update();
            var interpreted = result.ToArray();
            CollectionAssert.AreEqual(new[] { "jeet", "myra" }, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            result.ForceRecompute();
            var compiled = result.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void EvalRead()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var k = (Var<int>)"k";
            var program = new Simulation(nameof(EvalRead));
            program.BeginPredicates();
            var P = Predicate("P", i, j);
            for (int a = 0; a < 10; a++)
            for (int b = 0; b < 20; b += 2)
                P.AddRow(a, b);
            var Q = Predicate("Q", i).If(P[i, j], i == j+1);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void Not()
        {
            Console.WriteLine("");
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(Not));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate<int>("Q", new int[] { 2, 4, 6, 8, 10 }, "i");
            var R = Predicate("R", a).If(P[a], !Q[a]);
            program.EndPredicates();
            program.Update();
            var interpretedResult = R.ToArray();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            R.ForceRecompute();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(interpretedResult, compiledResult);
        }

        [TestMethod]
        public void DualRule()
        {
            Console.WriteLine("");
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var program = new Simulation(nameof(DualRule));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate<int>("Q", new int[] { 2, 4, 6, 8, 10 }, "i");
            var R = Predicate("R", a)
                .If(P[a], !Q[a])
                .If(Q[a], !P[a]);
            program.EndPredicates();
            program.Update();
            var interpretedResult = R.ToArray();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            R.ForceRecompute();
            var compiledResult = R.ToArray();
            CollectionAssert.AreEqual(interpretedResult, compiledResult);
        }

        [TestMethod]
        public void Provenance()
        {
            Console.WriteLine("");
            var a = (Var<int>)"a";
            var program = new Simulation(nameof(Provenance));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i").TrackProvenance();
            P[1].Fact();
            P[2].Fact();
            program.EndPredicates();
            var comp = new Compiler(program, "CompilerTests", CompilerOutputFolder());
            comp.GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            P.ForceRecompute();
            var compiledResult = P.ToArray();
            CollectionAssert.AreEqual(new[] {1, 2}, compiledResult);
            Assert.AreEqual("P[1].If()", P.Table.Provenance![0]);
            Assert.AreEqual("P[2].If()", P.Table.Provenance![1]);
        }

        [TestMethod]
        public void LessThan()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var k = (Var<int>)"k";
            var program = new Simulation(nameof(LessThan));
            program.BeginPredicates();
            var P = Predicate("P", i, j);
            for (int a = 0; a < 10; a++)
            for (int b = 0; b < 20; b += 2)
                P.AddRow(a, b);
            var Q = Predicate("Q", i).If(P[i, j], i < j);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        public static bool Odd(int n) => n % 2 == 1;

        [TestMethod]
        public void PrimitiveTestTest()
        {
            var a = (Var<int>)"a";
            var b = (Var<int>)"b";
            var OddP = TestMethod((Func<int, bool>)Odd);
            var program = new Simulation(nameof(PrimitiveTestTest));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate("Q", a).If(P[a], OddP[a]);
            program.EndPredicates();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void FirstOfTest()
        {
            var a = (Var<int>)"a";
            var b = (Var<string>)"b";
            var OddP = TestMethod((Func<int, bool>)Odd);
            var program = new Simulation(nameof(FirstOfTest));
            program.BeginPredicates();
            var P = Predicate<int>("P", new int[] { 1, 2, 3, 4, 5, 6 }, "i");
            var Q = Predicate("Q", b).If(P[a], FirstOf[And[OddP[a], b=="odd"], b=="even"]);
            program.EndPredicates();
            var interpreted = Q.ToArray();
            CollectionAssert.AreEqual(new [] { "odd", "even", "odd", "even", "odd", "even" }, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void InGenerateModeTest()
        {
            var c = new[] { 1, 2, 3, 4, 5 };
            var n = (Var<int>)"n";
            var program = new Program(nameof(InGenerateModeTest));
            program.BeginPredicates();
            var Test = Predicate("Test", n);
            Test[n].If(In<int>(n, c));  // Should just copy c into Test
            program.EndPredicates();
            var interpreted = Test.ToArray();
            CollectionAssert.AreEqual(c, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Test.ForceRecompute();
            var compiled = Test.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void InTestModeTest()
        {
            var c = new[] { 1, 2, 3, 4, 5 };
            var n = (Var<int>)"n";
            var program = new Program(nameof(InTestModeTest));
            program.BeginPredicates();
            var Test = Predicate("Test", n);
            Test[0].If(In<int>(0, c));
            Test[1].If(In<int>(4, c));
            program.EndPredicates();
            var interpreted = Test.ToArray();
            CollectionAssert.AreEqual(new[]{1}, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Test.ForceRecompute();
            var compiled = Test.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void OnceTest()
        {
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var p = Predicate("p", new[] { 1, 2, 3 });
            var x = (Var<int>)"x";
            var q = Predicate("q", x).If(Once[p[x]]);
            program.EndPredicates();
            var interpreted = q.ToArray();
            CollectionAssert.AreEqual(new[] {1 }, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            q.ForceRecompute();
            var compiled = q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void LimitSolutionsTest()
        {
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var p = Predicate("p", new[] { 1, 2, 3,4, 5, 6, 7, 8, 9 });
            var x = (Var<int>)"x";
            var q = Predicate("q", x).If(LimitSolutions[5, p[x]]);
            program.EndPredicates();
            var interpreted = q.ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            q.ForceRecompute();
            var compiled = q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void MaximalTest()
        {
            var name = (Var<string>)"name";
            var age = (Var<int>)"age";

            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var t = TablePredicate<string, int>.FromCsv("test", "../../../TestTable.csv", name, age);

            var floatAge = (Var<float>)"floatAge";
            var M = Predicate("M", name, floatAge).If(Maximal(name, floatAge, And[t[name, age], floatAge == Float[age]]));
            program.EndPredicates();
            var interpreted = M.ToArray();
            CollectionAssert.AreEqual(new [] { ("Jenny", 12f) }, interpreted);
            var rows = M.ToArray();
            Assert.AreEqual(1,rows.Length);
            Assert.AreEqual(("Jenny", 12.0f), rows[0]);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            M.ForceRecompute();
            var compiled = M.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void OrTest()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var t = new TablePredicate<int, int>("t", x, y);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i, j);

            var u = new TablePredicate<int>("u", x);
            u.AddRow(2);
            u.AddRow(4);
            u.AddRow(6);

            var s = new TablePredicate<int>("s", x);

            s[x].If(And[t[x,x], And[u[x]]]);

            var v = Predicate("v", new[] { 8, 10 });

            var w = Predicate("w", x).If(Or[s[x], v[x]]);
            program.EndPredicates();
            var interpreted = w.ToArray();
            CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 10 }, interpreted);
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            w.ForceRecompute();
            var compiled = w.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void PickRandomlyTest()
        {
            // Seed TED's global RNG before Compiler.Link so the compiled generator is deterministic and this test is
            // independent of the order it runs in relative to other randomness tests.
            TED.Utilities.Random.SetGlobalSeed(12345);

            var n = (Var<int>)"n";
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var P = Predicate("P", n).If(PickRandomly(n, 0, 1, 2, 3, 4));
            program.EndPredicates();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            var counters = new int[5];
            for (var i = 0; i < 1000; i++)
            {
                P.ForceRecompute();
                counters[P.ToArray()[0]]++;
            }
            // Each of the 5 outcomes is Binomial(1000, 1/5), so every count should be around 200; these wide bounds
            // (roughly +/-8 sigma on the low side) catch a stuck or badly-skewed generator without flaking.
            foreach (var counter in counters)
                Assert.IsTrue(counter is > 100 and < 400);
        }

        [TestMethod]
        public void RandomElementTest()
        {
            // Seed TED's global RNG so the compiled generator is deterministic and the test can't flake on an
            // unlucky draw sequence.  This must happen before Compiler.Link, which is when the compiled program's
            // RNG field is initialized (via Random.MakeRng(), which draws its seed from the global RNG).
            TED.Utilities.Random.SetGlobalSeed(12345);

            var n = (Var<int>)"n";
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var Source = Predicate<int>("Source", new[] { 0, 1, 2, 3, 4 }, "n");
            var P = Predicate("P", n).If(RandomElement(Source, n));
            program.EndPredicates();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);

            const int trials = 1000;
            var counters = new int[5];
            for (var i = 0; i < trials; i++)
            {
                P.ForceRecompute();
                counters[P.ToArray()[0]]++;
            }

            // Each of the 5 outcomes is Binomial(trials, 1/5): mean = trials/5, sigma = sqrt(trials*(1/5)*(4/5)).
            // Accept anything within +/-6 sigma of the mean: with the fixed seed above the run is deterministic, and
            // even without it a correct uniform generator would fall outside this window only about once in 10^8 runs,
            // while a stuck or badly-skewed generator still fails.
            const double mean = trials / 5.0;
            var sigma = System.Math.Sqrt(trials * (1.0 / 5.0) * (4.0 / 5.0));
            var low = mean - 6 * sigma;
            var high = mean + 6 * sigma;
            foreach (var counter in counters)
                Assert.IsTrue(counter > low && counter < high,
                    $"Outcome appeared {counter} times over {trials} trials; expected within [{low:F0}, {high:F0}].");
        }

        [TestMethod]
        public void Summation()
        {
            var n = (Var<int>)"n";
            var m = (Var<int>)"m";
            
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var P = Predicate("P", new[] { 1, 2, 3, 4, 5, 6 }, n);
            var Q = Predicate("Q", n).If(n == SumInt(m, And[P[m], m%2 == Constant(0)]));
            program.EndPredicates();

            var interpreted = Q.ToArray();
            Assert.AreEqual(1, interpreted.Length);
            Assert.AreEqual(12, interpreted[0]);

            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void DoubleIndexedCallTest()
        {
            var person = (Var<string>)"person";
            var other = (Var<string>)"other";
            var relationship = (Var<string>)"relationship";
            var program = new Program(ThisMethodName());
            program.BeginPredicates();
            var Person = Predicate("Person",
                new[] { "Joe", "Billy", "Sara", "Jenny", "Rachel" }, person);
            var Relation = Predicate("Relation",
                new[]
                {
                    ("Joe", "Sara", "sibling"),
                    ("Sara", "Rachel", "coworker"),
                    ("Joe", "Bill", "coworker"),
                    ("Rachel", "Billy", "sibling")
                }, 
                person, other, relationship);
            Relation.IndexBy(other);
            Relation.IndexByKey(person, other);
            var Mapped = Predicate("Mapped", relationship).If(Relation["Sara", "Rachel", relationship]);
            program.EndPredicates();

            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[0], typeof(TableCallWithDoubleKey<string, string, string, string, string>));

            var interpreted = Mapped.ToArray();
            CollectionAssert.AreEqual(new [] { "coworker" }, interpreted);

            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Mapped.ForceRecompute();
            var compiled = Mapped.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void Singleton()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var k = (Var<int>)"k";
            var program = new Simulation(ThisMethodName());
            program.BeginPredicates();
            var P = Predicate("P", i, j);
            for (int a = 0; a < 10; a++)
            for (int b = 0; b < 20; b += 2)
                P.AddRow(a, b);
            var Q = Predicate("Q", i).If(P[i, __]);
            program.EndPredicates();
            program.Update();
            var interpreted = Q.ToArray();
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            Q.ForceRecompute();
            var compiled = Q.ToArray();
            CollectionAssert.AreEqual(interpreted, compiled);
        }

        [TestMethod]
        public void ThrowException()
        {
            var i = (Var<int>)"i";
            var j = (Var<int>)"j";
            var k = (Var<int>)"k";
            var program = new Simulation(ThisMethodName());
            program.BeginPredicates();
            var P = Predicate("P", i, j).If(i ==0, j == 0, ForceException["An error occurred"]);
            program.EndPredicates();
            Assert.Throws<Exception>(() => program.Update());
            new Compiler(program, "CompilerTests", CompilerOutputFolder()).GenerateSource();
            Compiler.Link(program);
            AssertLinked(program);
            P.ForceRecompute();
            Assert.Throws<Exception>(program.Update);
        }

        #region Utilities
        /// <summary>
        /// Check that Compiler.Link actually installed compiled code for every rule-based table in the program.
        /// Link silently does nothing if the generated class isn't in the test assembly, which happens for a new test
        /// until a rebuild picks up the file its first run wrote to CompilerOutput.  Without this check the test
        /// would then compare interpreted results against interpreted results and pass without testing anything.
        /// </summary>
        private static void AssertLinked(Program program)
        {
            var ruleTables = program.Tables.Where(t => t.UpdateMode == UpdateMode.Rules).ToArray();
            Assert.AreNotEqual(0, ruleTables.Length, $"{program.Name} has no rule-based tables, so there is no compiled code to check");
            foreach (var table in ruleTables)
                Assert.IsNotNull(table.CompiledRules,
                    $"No compiled code linked for {table.Name} in {program.Name}; rebuild the tests so {program.Name}__Compiled.cs is included");
        }

        string CompilerOutputFolder([CallerFilePath] string caller = null!) => Path.Combine(Path.GetDirectoryName(caller)!, "CompilerOutput");

        string ThisMethodName([CallerMemberName] string caller = null!) => caller;
        #endregion
    }
}