using TED;
using TED.Interpreter;
using static TED.Language;
using InvalidProgramException = TED.InvalidProgramException;

namespace Tests
{
    [TestClass]
    public class IntensionalPredicateTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            var p = new Program("Test");
            p.BeginPredicates();
        }

        [TestMethod]
        public void DynamicCreation()
        {
            Assert.IsInstanceOfType(TablePredicate.Create("test", new IVariable[]{ (Var<int>)"x", (Var<string>)"y"}),
                typeof(TablePredicate<int,string>));
        }

        [TestMethod]
        public void SingleSubgoal()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var t = new TablePredicate<int, int>("t", x, y);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i, j);

            var s = new TablePredicate<int>("s", x);


            s[x].If(t[x, x]);

            var hits = s.ToArray();
            for (var j = 0; j < 10; j++)
            {
                Assert.AreEqual(j, hits[j]);
            }
        }

        [TestMethod]
        public void DualSubgoal()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var t = new TablePredicate<int, int>("t", x, y);
            for (var i = 0; i < 10; i++)
            for (var j = 0; j < 10; j++)
                t.AddRow(i, j);

            var u = new TablePredicate<int>("u", x);
            u.AddRow(2);
            u.AddRow(4);
            u.AddRow(6);

            var s = new TablePredicate<int>("s", x);

            s[x].If(t[x, x], u[x]);

            var hits = s.ToArray();
            Assert.AreEqual(3, hits.Length);
            Assert.AreEqual(2, hits[0]);
            Assert.AreEqual(4, hits[1]);
            Assert.AreEqual(6, hits[2]);
        }

        [TestMethod]
        public void UninstantiatedRuleTest()
        {
            var n = (Var<int>)"n";
            var p = new TablePredicate<int>("test", n);
            Assert.Throws<InstantiationException>(() => p[n].Fact());
        }

        [TestMethod]
        public void KeyIndexedCallTest()
        {
            var d = (Var<string>)"d";
            var n = (Var<string>)"n";
            var Day = Predicate("Day",
                new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }, d);
            var NextDay = Predicate("NextDay",
                new[]
                {
                    ("Monday", "Tuesday"), ("Tuesday", "Wednesday"), ("Wednesday", "Thursday"), ("Thursday", "Friday"),
                    ("Friday", "Saturday"), ("Saturday", "Sunday"), ("Sunday", "Monday")
                }, d, n);
            NextDay.IndexByKey(d);
            // Make sure that it's choosing the key index when there are also non-key indices
            NextDay.IndexBy(d);
            NextDay.IndexBy(n);
            var Mapped = Predicate("Mapped", d, n).If(Day[d], NextDay[d, n]);
            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[1], typeof(TableCallWithKey<string, string, string>));
            CollectionAssert.AreEqual(NextDay.ToArray(), Mapped.ToArray());
        }

        [TestMethod]
        public void KeyIndexedCallFailureTest()
        {
            // Like KeyIndexCallTest, but forces some of the key lookups to fail to make sure that doesn't crash
            var d = (Var<string>)"d";
            var n = (Var<string>)"n";
            var Day = Predicate("Day",
                new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }, d);
            var NextDay = Predicate("NextDay",
                new[] { ("Monday", "Tuesday"), ("Wednesday", "Thursday"), ("Friday", "Saturday") }, d, n);
            NextDay.IndexByKey(d);
            var Mapped = Predicate("Mapped", d, n).If(Day[d], NextDay[d, n]);
            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[1], typeof(TableCallWithKey<string, string, string>));
            CollectionAssert.AreEqual(
                new[] { ("Monday", "Tuesday"), ("Wednesday", "Thursday"), ("Friday", "Saturday") },
                Mapped.ToArray());
        }

        [TestMethod]
        public void GeneralIndexedCallTest()
        {
            var d = (Var<string>)"d";
            var n = (Var<string>)"n";
            var Day = Predicate("Day",
                new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }, d);
            var NextDay = Predicate("NextDay",
                new[]
                {
                    ("Monday", "Tuesday"), ("Tuesday", "Wednesday"), ("Wednesday", "Thursday"), ("Thursday", "Friday"),
                    ("Friday", "Saturday"), ("Saturday", "Sunday"), ("Sunday", "Monday")
                }, d.Indexed, n);
            
            var Mapped = Predicate("Mapped", d, n).If(Day[d], NextDay[d, n]);
            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[1], typeof(TableCallWithGeneralIndex<string, string, string>));
            CollectionAssert.AreEqual(NextDay.ToArray(), Mapped.ToArray());
        }

        [TestMethod]
        public void DoubleIndexedCallTest()
        {
            var person = (Var<string>)"person";
            var other = (Var<string>)"other";
            var relationship = (Var<string>)"relationship";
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
            Relation.IndexBy(person, other);
            Relation.IndexBy(other);
            Relation.IndexByKey(person, other);
            var Mapped = Predicate("Mapped", relationship).If(Relation["Sara", "Rachel", relationship]);
            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[0], typeof(TableCallWithDoubleKey<string, string, string, string, string>));
            CollectionAssert.AreEqual(new [] { "coworker" }, Mapped.ToArray());
        }

        [TestMethod]
        public void DoubleIndexedDuplicateKeyTest()
        {
            var person = (Var<string>)"person";
            var other = (Var<string>)"other";
            var relationship = (Var<string>)"relationship";
            var Person = Predicate("Person",
                new[] { "Joe", "Billy", "Sara", "Jenny", "Rachel" }, person);
            var Relation = Predicate("Relation",
                new[]
                {
                    ("Joe", "Sara", "sibling"),
                    ("Sara", "Rachel", "coworker"),
                    ("Joe", "Bill", "coworker"),
                    ("Rachel", "Billy", "sibling"),
                    ("Sara", "Rachel", "sibling")
                }, 
                person, other, relationship);
            Relation.IndexBy(person, other);
            Relation.IndexBy(other);
            Relation.IndexByKey(person, other);
            Assert.Throws<DuplicateKeyException>(Relation.ThrowPendingDeferredExceptions);
            //var Mapped = Predicate("Mapped", relationship).If(Relation["Sara", "Rachel", relationship]);
            //var rule = Mapped.Rules![0];
            //Assert.IsInstanceOfType(rule.Body[0], typeof(TableCallWithDoubleKey<string, string, string, string, string>));
            //CollectionAssert.AreEqual(new [] { "coworker" }, Mapped.ToArray());
        }

        [TestMethod]
        public void DoubleIndexedNonKeyTest()
        {
            var person = (Var<string>)"person";
            var other = (Var<string>)"other";
            var relationship = (Var<string>)"relationship";
            var Person = Predicate("Person",
                new[] { "Joe", "Billy", "Sara", "Jenny", "Rachel" }, person);
            var Relation = Predicate("Relation",
                new[]
                {
                    ("Joe", "Sara", "sibling"),
                    ("Sara", "Rachel", "coworker"),
                    ("Joe", "Bill", "coworker"),
                    ("Rachel", "Billy", "sibling"),
                    ("Sara", "Rachel", "sibling")
                }, 
                person, other, relationship);
            Relation.IndexBy(person, other);
            Relation.IndexBy(other);
            
            var Mapped = Predicate("Mapped", relationship).If(Relation["Sara", "Rachel", relationship]);
            var rule = Mapped.Rules![0];
            Assert.IsInstanceOfType(rule.Body[0], typeof(TableCallWithDoubleGeneralIndex<string, string, string, string, string>));
            var result = Mapped.ToArray();
            CollectionAssert.AreEqual(new [] { "sibling", "coworker" }, result);
        }

        [TestMethod]
        public void RuleExecutionExceptionTest()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var Number = Predicate("Number", new [] { 1, 2, 3, 0, 4, 5, 6 }, x);
            var Reciprocal = Predicate("Reciprocal", y).If(Number[x], y == 100 / x);
            Assert.Throws<RuleExecutionException>(() => Console.WriteLine(Reciprocal.ToArray()));
        }

        [TestMethod]
        public void RuleExecutionLogging()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var p = new Program("test");
            p.BeginPredicates();
            var Number = Predicate("Number", new [] { 1, 2, 3, 0, 4, 5, 6 }, x);
            var Reciprocal = Predicate("Reciprocal", y).If(Number[x], y == 100 / x);
            p.EndPredicates();
            try
            {
                Console.WriteLine(Reciprocal.ToArray());
            }
            catch (RuleExecutionException)
            {}
            Assert.AreEqual(1u, p.Exceptions.Length);
            var exceptionInfo = p.Exceptions.First();
            Assert.AreEqual(typeof(DivideByZeroException), exceptionInfo.Item1);
            Assert.IsTrue(ReferenceEquals(Reciprocal, exceptionInfo.Item3));
            Assert.IsTrue(ReferenceEquals(Reciprocal.Rules![0], exceptionInfo.Item4));
        }

        [TestMethod]
        public void ProblemChecking()
        {
            var x = (Var<int>)"x";
            var y = (Var<int>)"y";

            var p = new Program("test");
            p.BeginPredicates();
            var Number = Predicate("Number", new [] { 1, 2, 3, 4, 5, 6 }, x);
            var Reciprocal = Predicate("Reciprocal", y).If(Number[x], y == 100 / x);
            Reciprocal.Problem("Too large").If(Reciprocal[y], y>50);
            p.EndPredicates();
            Assert.AreEqual(1u, p.Problems.Length);
            var problem = p.Problems.First();
            Assert.IsTrue(ReferenceEquals(Reciprocal, problem.Item1));
            Assert.AreEqual("Too large", problem.Item2);
        }

        [TestMethod]
        public void RecursionDetectionTest()
        {
            var p = new Program(nameof(RecursionDetectionTest));
            var n = (Var<int>)"n";
            p.BeginPredicates();
            var P = Predicate("P", n);
            var Q = Predicate("Q", n).If(P[n]);
            P[n].If(Q[n]);
            Assert.Throws<InvalidProgramException>(() => p.EndPredicates());
        }
    }
}