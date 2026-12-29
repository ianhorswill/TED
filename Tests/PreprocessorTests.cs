using TED;
using TED.Preprocessing;
using TED.Primitives;
using static TED.Language;
// ReSharper disable InconsistentNaming

namespace Tests
{
    [TestClass]
    public class PreprocessorTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            var p = new Program("Test");
            p.BeginPredicates();
        }

        [TestMethod]
        public void FunctionalExpressionsTest()
        {
            var n = (Var<int>)"n";
            var m = (Var<int>)"m";
            var P = Predicate("P", n, m);
            var sum = Constant(1) + Constant(2);
            var g = P[1, sum];
            CollectionAssert.AreEqual(new[] { sum }, Preprocessor.ArgumentsToHoist(g).ToArray());
        }

        [TestMethod]
        public void RequiresHoistingByTermKind()
        {
            var a = (Var<int>)"a";
            var y = (Var<int>)"y";
            var lower = a - 1;
            var upper = a + 1;

            // Variables and constants need nothing hoisted.
            Assert.AreEqual(0, a.TermsToHoist.Count());
            Assert.AreEqual(0, Constant(3).TermsToHoist.Count());
            // A functional expression is hoisted as a whole: just itself, not its subexpressions.
            CollectionAssert.AreEqual(new Term[] { upper }, upper.TermsToHoist.ToArray());
            var nested = (a + 1) * 2;
            CollectionAssert.AreEqual(new Term[] { nested }, nested.TermsToHoist.ToArray());
            // A bounded variable is never hoisted itself, only computed bounds.
            Assert.AreEqual(0, (y > 3).TermsToHoist.Count());
            Assert.AreEqual(0, (y > a).TermsToHoist.Count());
            CollectionAssert.AreEqual(new Term[] { upper }, (y > upper).TermsToHoist.ToArray());
            CollectionAssert.AreEqual(new Term[] { upper }, (y < upper).TermsToHoist.ToArray());
            CollectionAssert.AreEqual(new Term[] { upper }, ((y > 3) < upper).TermsToHoist.ToArray());
            CollectionAssert.AreEqual(new Term[] { lower }, ((y >= lower) <= 10).TermsToHoist.ToArray());
            CollectionAssert.AreEqual(new Term[] { lower, upper }, y.InClosedOpen(lower, upper).TermsToHoist.ToArray());
        }

        [TestMethod]
        public void HoistBoundedVariableBounds()
        {
            // Hoisting replaces the bounds' expressions with temporaries computed by Eval goals before the call;
            // the bounded variable stays in place as the argument.
            var a = (Var<int>)"a";
            var y = (Var<int>)"y";
            var P = Predicate(nameof(HoistBoundedVariableBounds), a, y);
            var lower = a - 1;
            var upper = a + 1;
            var g = P[a, y.InClosedOpen(lower, upper)];
            CollectionAssert.AreEqual(new Term[] { lower, upper }, Preprocessor.ArgumentsToHoist(g).ToArray());

            var hoisted = Preprocessor.HoistFunctionalExpressions(g).ToArray();
            Assert.AreEqual(3, hoisted.Length);
            Assert.IsInstanceOfType(hoisted[0].Predicate, typeof(EvalPrimitive<int>));
            Assert.AreSame(lower, hoisted[0].Arguments[1]);
            Assert.IsInstanceOfType(hoisted[1].Predicate, typeof(EvalPrimitive<int>));
            Assert.AreSame(upper, hoisted[1].Arguments[1]);
            var call = hoisted[2];
            Assert.AreEqual(P, call.Predicate);
            var bounded = (BoundedVariable<int>)call.Arguments[1];
            Assert.AreSame(y, bounded.Variable);
            Assert.IsInstanceOfType<Var<int>>(bounded.LowerBound);
            Assert.IsInstanceOfType<Var<int>>(bounded.UpperBound);
            Assert.AreSame(bounded.LowerBound, hoisted[0].Arguments[0]);
            Assert.AreSame(bounded.UpperBound, hoisted[1].Arguments[0]);
            // Nothing left to hoist
            Assert.AreEqual(0, Preprocessor.ArgumentsToHoist(call).Count());
        }

        [TestMethod]
        public void HoistGoal()
        {
            var n = (Var<int>)"n";
            var m = (Var<int>)"m";
            var P = Predicate("P", n, m);
            var sum = Constant(1) + Constant(2);
            var g = P[1, sum];
            var hoisted = Preprocessor.HoistFunctionalExpressions(g).ToArray();
            Assert.AreEqual(2, hoisted.Length);
            var match = hoisted[0];
            Assert.IsInstanceOfType(match.Predicate, typeof(EvalPrimitive<int>));
            var v = (Var<int>)match.Arguments[0];
            Assert.AreEqual(sum, match.Arguments[1]);
            var transformed = hoisted[1];
            Assert.AreEqual(g.Predicate, transformed.Predicate);
            Assert.AreEqual(g.Arguments[0], transformed.Arguments[0]);
            Assert.AreEqual(v, transformed.Arguments[1]);

            // Check that something with no functional expressions doesn't get rehoisted.
            var rehoisted = Preprocessor.HoistFunctionalExpressions(transformed).ToArray();
            Assert.AreEqual(1, rehoisted.Length);
            Assert.AreEqual(transformed, rehoisted[0]);

            // Check that Match expressions don't get hoisted
            rehoisted = Preprocessor.HoistFunctionalExpressions(match).ToArray();
            Assert.AreEqual(1, rehoisted.Length);
            Assert.AreEqual(match, rehoisted[0]);
        }

        [TestMethod]
        public void HoistRule()
        {
            var d = (Var<string>)"d";
            var next = (Var<string>)"next";
            var i = (Var<int>)"i";
            var DayNumber = Predicate("DayNumber",
                new[] { ("Monday", 0), ("Tuesday", 1), ("Wednesday",2), ("Thursday", 3), ("Friday", 4), ("Saturday", 5), ("Sunday", 6) },
                d, i);
            // This should have no effect whatsoever, but exercising the indexing system a little more
            DayNumber.IndexByKey(d);
            // This isn't really necessary, but again, exercising the indexing system
            DayNumber.IndexByKey(i);

            var NextDay = Predicate("NextDay", d, next).If(DayNumber[d, i], DayNumber[next, (i + 1) % 7]);

            var rightAnswer = new[]
            {
                ("Monday", "Tuesday"), ("Tuesday", "Wednesday"), ("Wednesday", "Thursday"), ("Thursday", "Friday"),
                ("Friday", "Saturday"), ("Saturday", "Sunday"), ("Sunday", "Monday")
            };
            CollectionAssert.AreEqual(rightAnswer, NextDay.ToArray());
        }

        [TestMethod]
        public void HoistHead()
        {
            var n = (Var<int>)"n";
            var Number = Predicate("Number", new[] { 1, 2, 3, 4, 5 }, n);
            var Next = Predicate("Next", n); 
            Next[n+1].If(Number[n]);
            CollectionAssert.AreEqual(new [] { 2, 3, 4, 5, 6 }, Next.ToArray());
        }

        [TestMethod]
        public void UnsatisfiableRule()
        {
            var n = (Var<int>)"n";
            var p = Predicate("P", n);
            Assert.Throws<Exception>(() => p.If(Or[False]));
        }
    }
}