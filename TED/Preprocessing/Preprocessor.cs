using System;
using System.Collections.Generic;
using System.Linq;
using TED.Interpreter;
using TED.Primitives;
using static TED.Definition;

namespace TED.Preprocessing
{
    /// <summary>
    /// Implements mapping of sequences of Goals (abstract syntax trees) to sequences of Calls (the internal
    /// representation/implementation of the calls).
    ///
    /// This process involves
    /// - Expanding calls to definitions
    /// - Hoisting functional expressions from calls: P(x+1) is transformed to Eval(temp, x+1), P(temp)
    /// - Analyzing which uses of variables are first uses (which bind) or subsequent uses (which match)
    /// </summary>
    internal static class Preprocessor
    {
        #region Entry point
        /// <summary>
        /// Preprocess a rule given its head and body.
        /// </summary>
        public static (T finalHead, Call[] bodyCalls) GenerateCalls<T>(GoalAnalyzer ga, T head, Goal[] body) where T : TableGoal
        {
            var (_, hoistedHead, hoistedEvals) = HoistedVersion(head);
            // Gross kluge
            if (ReferenceEquals(head.Arguments[^1], CaptureDebugStatePrimitive.DebugState))
                hoistedEvals = hoistedEvals.Append(CaptureDebugStatePrimitive.DefaultGoal);
            var calls = GenerateCalls(ga, CanonicalizeGoals(body.Concat(hoistedEvals)).ToArray());
            return ((T)hoistedHead, calls);
        }
        #endregion

        #region Definition expansion
        /// <summary>
        /// If the goal is a call to a definition, return its expansion.  Otherwise, return the original goal.
        /// </summary>
        /// <param name="g">Goal to expand</param>
        public static IEnumerable<Goal> ExpandDefinitions(Goal g)
        {
            if (!(g is DefinitionGoal dg))
                return new[] { g };
            return dg.Expand();
        }

        /// <summary>
        /// Expand any calls to definitions inside the body
        /// </summary>
        /// <param name="body">Sequence of Goals, some of which may be to Definitions</param>
        /// <returns>Expanded form with any calls to Definitions replaced with their expansions.</returns>
        public static IEnumerable<Goal> ExpandDefinitions(IEnumerable<Goal> body) => body.SelectMany(ExpandDefinitions);
        #endregion

        #region Optimization
        /// <summary>
        /// Reduce a series of goals to a different series in canonical form.
        /// Canonical form contains no calls to Definitions, no calls to True or False,
        /// and has FunctionalExpressions only as arguments to Eval.
        /// </summary>
        public static IEnumerable<Goal> CanonicalizeGoals(IEnumerable<Goal> body, bool throwIfAlwaysFalse = true)
        {
            var hoisted = FlatMapBody(HoistFunctionalExpressions, body);
            var folded = MapBody(global => global.FoldConstant(), hoisted);
            var goals = ExpandDefinitions(folded);
            var truePruned = goals.Where(g => g.Predicate != Language.True).ToArray();
            var alwaysFalse = truePruned.Any(g => g.Predicate == Language.False);
            if (!alwaysFalse)
                // Expected case
                return truePruned;
            return throwIfAlwaysFalse ? throw new Exception($"Rule will always fail") : new [] { (Goal)Language.False };
        }
        #endregion

        #region Call generation
        /// <summary>
        /// Generate a series of Call objects for a body.
        /// </summary>
        public static Call[] GenerateCalls(GoalAnalyzer ga, params Goal[] body)
        {
            // Track dependencies on higher-order arguments
            foreach (var g in body)
                foreach (var p in HigherOrderArguments(g))
                    ga.AddDependency(p);

            return MapBodyIgnoringNull(g => g.MakeCall(ga),CanonicalizeGoals(body)).ToArray();
        }

        /// <summary>
        /// Generate a single Call object that will run the goals in body.  The GoalAnalyzer will retain
        /// any bindings (first uses of variables) in the body.  And when executed, those variables will
        /// have whatever values they acquire in the body.
        /// 
        /// If the canonical form of body has only a single goal, then this will just be the call for the goal,
        /// otherwise it will be a call to And.
        /// </summary>
        public static Call BodyToCall(GoalAnalyzer ga, params Goal[] body)
        {
            var calls = GenerateCalls(ga, body);
            if (calls.Length == 1)
                return calls[0];
            return new AndPrimitive.Call(calls, body);
        }

        /// <summary>
        /// Generate a single Call object that will run the goals in body.  The GoalAnalyzer will not retain any
        /// bindings generated in the body.  That is, if there are any first uses of variables in the body, that
        /// will lead those variables to acquire values, those values will be thrown away afterward and the system
        /// will treat those variables as unbound after the body is executed.
        /// 
        /// If the canonical form of body has only a single goal, then this will just be the call for the goal,
        /// otherwise it will be a call to And.
        /// </summary>
        public static (Call Call, GoalAnalyzer Bindings) BodyToCallWithLocalBindings(GoalAnalyzer ga, params Goal[] body)
        {
            var goalAnalyzer = ga.MakeChild();
            return (BodyToCall(goalAnalyzer, body), goalAnalyzer);
        }
        #endregion

        #region Hoisting functional expressions
        internal static (bool isHoisted, Goal hoistedGoal, IEnumerable<Goal> hoistedFunctionalExpressions)
            HoistedVersion(Goal g)
        {
            if (g.Predicate is IEvalPrimitive)
                return (false, g, Array.Empty<Goal>());

            var fes = ArgumentsToHoist(g).ToArray();
            if (!fes.Any())
                return (false, g, Array.Empty<Goal>());
            var liftedExpressions = fes.Select(fe => fe.HoistInfo()).ToArray();
            var newG = g.RenameArguments(new Substitution(liftedExpressions.Select(l => (l.Expression, l.Replacement)), false));
            return (true, newG, liftedExpressions.Select(l => l.EvalGoal));
        }

        /// <summary>
        /// The functional expressions that have to be hoisted out of the goal: arguments that are functional
        /// expressions, plus any inside other arguments (e.g. the bounds of a bounded variable).  Terms compare by
        /// reference, so Distinct keeps an expression object that appears more than once from being hoisted twice.
        /// </summary>
        public static IEnumerable<Term> ArgumentsToHoist(Goal g) =>
            g.Arguments.SelectMany(a => a.TermsToHoist).Distinct();


        /// <summary>
        /// Replace any calls to functional expressions in the Goal with temporary variables and prepend the
        /// transformed version with calls to Eval to bind the temporary variables with function expressions.
        /// Thus:
        /// - P(x,y) is unchanged; it maps to P(x,y)
        /// - P(x+1,y) is mapped to: Eval(t, x+1), P(t,y)
        /// </summary>
        internal static IEnumerable<Goal> HoistFunctionalExpressions(Goal g)
        {
            var (changed, goal, evalCalls) = HoistedVersion(g);
            if (!changed)
                return new[] { g };
            return evalCalls.Append(goal);
        }
        #endregion

        #region Utilities
        /// <summary>
        /// Apply a transformation to each goal in a body
        /// </summary>
        public static IEnumerable<T> MapBody<T>(Func<Goal, T> map, IEnumerable<Goal> body) => body.Select(map);
        /// <summary>
        /// Transform each goal into a sequence of goals, removing ones where the transformed goal is null.
        /// </summary>
        public static IEnumerable<T> MapBodyIgnoringNull<T>(Func<Goal, T?> map, IEnumerable<Goal> body) => body.Select(map).Where(x => x != null)!;

        /// <summary>
        /// Transform each goal into a sequence of goals, flattening the results into a single sequence.
        /// </summary>
        public static IEnumerable<T> FlatMapBody<T>(Func<Goal, IEnumerable<T>> map, IEnumerable<Goal> body) => body.SelectMany(map);

        /// <summary>
        /// If this is a higher-order argument (a Goal or a TablePredicate), return the TablePredicate.  Otherwise, return null.
        /// </summary>
        private static TablePredicate? Dependency(IConstant c)
        {
            var v = c.ValueUntyped;
            switch (v)
            {
                case Goal g:
                    if (g.Predicate is TablePredicate p)
                        return p;
                    break;
                case TablePredicate p2:
                    return p2;
            }
            return null;
        }

        /// <summary>
        /// All the TablePredicates referenced by higher-order arguments in the goal, if any.
        /// </summary>
        private static IEnumerable<TablePredicate> HigherOrderArguments(Goal g) => g.Arguments.OfType<IConstant>().Select(Dependency).WhereNotNull();

        /// <summary>
        /// Remove nulls from a sequence of nullable references.
        /// </summary>
        public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source) where T : class
            => source.Where(x => x != null)!;
        #endregion
    }
}