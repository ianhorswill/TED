using System;
using System.Collections.Generic;
using System.Linq;
using TED.Interpreter;

namespace TED.Preprocessing
{
    /// <summary>
    /// Keeps the state involved in scanning the body of a rule:
    /// - What TablePredicates does this rule depend on (reference)
    /// - What variables appear in the rule?
    /// - What ValueCells do they correspond to?
    /// - Have they been bound by some previous goal yet?
    /// </summary>
    public class GoalAnalyzer
    {
        private GoalAnalyzer(Dictionary<Term, ValueCell> variableCells,  Dictionary<IVariable, int> refCounts, HashSet<Term>? boundVars, HashSet<TablePredicate> dependencies)
        {
            variableValueCells = variableCells;
            referenceCounts = refCounts;
            if (boundVars != null)
                BoundVariables.UnionWith(boundVars);
            tableDependencies = dependencies;
        }

        internal GoalAnalyzer() : this(new Dictionary<Term, ValueCell>(),  new Dictionary<IVariable, int>(), null, new HashSet<TablePredicate>())
        { }

        /// <summary>
        /// Makes a goal analyzer identical to this one, except that any subsequent value cells won't be added to this analyzer
        /// Dependencies will be added, however.
        /// </summary>
        public GoalAnalyzer MakeChild()
            => new GoalAnalyzer(variableValueCells, referenceCounts, BoundVariables, tableDependencies);

        /// <summary>
        /// Maps Var objects, which are the abstract syntax tree representation for a TED variable,
        /// to ValueCell objects, which are the containers used to hold the variable's value at run-time.
        /// The key type of the dictionary is AnyTerm just because Var is a generic type, it's parent, Term
        /// is also a generic type, and so AnyTerm is the most immediate ancestor that's a parent to all Vars.
        /// </summary>
        private readonly Dictionary<Term, ValueCell> variableValueCells;

        private readonly Dictionary<IVariable, int> referenceCounts;

        /// <summary>
        /// Number of uses of the specified variable in this rule.
        /// </summary>
        public int ReferenceCount(IVariable v) => referenceCounts.GetValueOrDefault(v, 0);

        private void IncrementReferenceCount(IVariable v) => referenceCounts[v] = ReferenceCount(v) + 1;

        /// <summary>
        /// Set of singleton variables (variables used only once) in the rule.
        /// These can be safely ignored in matching since their values will never be used.
        /// </summary>
        public IVariable[] Singletons => referenceCounts.Where(p => p.Value == 1).Select(p => p.Key).ToArray();

        /// <summary>
        /// Variables that are currently bound to values
        /// </summary>
        public readonly HashSet<Term> BoundVariables = new HashSet<Term>();

        private readonly HashSet<TablePredicate> tableDependencies;

        /// <summary>
        /// Note that the rule being processed depends on (reads from) the specified table predicate
        /// and so must run after that table predicate has been updated.
        /// </summary>
        public void AddDependency(TablePredicate p) => tableDependencies.Add(p);


        /// <summary>
        /// All the TablePredicates that the rule calls.
        /// The update system needs to know this so it can insure those tables are updated before this rule is called.
        /// </summary>
        public TablePredicate[] Dependencies => tableDependencies.ToArray();

        /// <summary>
        /// Generate a MatchOperation for the specified term, updating variableValueCells as needed.
        /// </summary>
        /// <typeparam name="T">Type of the term</typeparam>
        /// <param name="term">The term</param>
        /// <returns>A MatchOperation with the right opcode (read, write, or constant) and ValueCell to match this argument to this call.</returns>
        /// <exception cref="InvalidOperationException">If this is a term that can't be used as an argument</exception>
        internal MatchOperation<T> Emit<T>(Term<T> term)
        {
            if (term is Constant<T> c)
                return MatchOperation<T>.Constant(c.Value);
            // it's a variable
            var v = term as Var<T>;
            var bv = term as BoundedVariable<T>;
            var bounded = !ReferenceEquals(bv, null);
            if (ReferenceEquals(v, null))
            {
                if (bounded)
                    v = bv!.Variable;
                else
                    throw new InvalidOperationException(
                        $"{term} cannot be used as an argument to a predicate because it is not a constant or a variable");
            }

            // TODO: handle bounded variables here, which will require a new kind of MatchOperation that checks the bounds before reading/writing the variable
            IncrementReferenceCount(v);
            if (BoundVariables.Contains(v))
            {
                if (bounded)
                    throw new InvalidOperationException(
                        $"Bounded term {term} used in read mode; separate this into a separate goal.");
                return MatchOperation<T>.Read((ValueCell<T>)variableValueCells[v]);
            }
            if (!variableValueCells.ContainsKey(v))
            {
                var vc = ValueCell<T>.MakeVariable(v);
                variableValueCells[v] = vc;
            }

            BoundVariables.Add(v);
            if (!bounded)
                return MatchOperation<T>.Write((ValueCell<T>)variableValueCells[v]);

            // Need this to ensure that bounded variables aren't treated as singletons.
            IncrementReferenceCount(v);
            // It's a bounded write
            var boundedBelow = !ReferenceEquals(bv!.LowerBound, null);    
            var boundedAbove= !ReferenceEquals(bv!.UpperBound, null);
            if (boundedBelow && bv.LowerBound is Var<T> lbv) IncrementReferenceCount(lbv);
            if (boundedAbove && bv.UpperBound is Var<T> ubv) IncrementReferenceCount(ubv);

            ValueCell<T>? BoundCell(UnboundedTerm<T>? bound) => bound switch
            {
                null => null,
                Constant<T> con => ValueCell<T>.Constant(con.Value),
                Var<T> variable => (ValueCell<T>)variableValueCells[variable],
                _ => throw new ArgumentOutOfRangeException(nameof(bound), bound, null)
            };
            return MatchOperation<T>.WriteBounded((ValueCell<T>)variableValueCells[v], 
                BoundCell(bv.LowerBound),
                bv.LowerBoundInclusive,
                BoundCell(bv.UpperBound),
                bv.UpperBoundInclusive);
        }

        ///// <summary>
        ///// Forcibly make a MatchOperation that will write v, even when v is already instantiated.
        ///// Used for iteration constructs like Maximize.
        ///// </summary>
        //// ReSharper disable once UnusedMember.Global
        //public MatchOperation<T> MakeWrite<T>(Var<T> v) => MatchOperation<T>.Write((ValueCell<T>)variableValueCells[v]);

        /// <summary>
        /// ValueCells for all the variables in the rule
        /// </summary>
        public ValueCell[] VariableValueCells() => variableValueCells.Select(p => p.Value).ToArray();

        public ValueCell ValueCell(Term v) => variableValueCells[v];

        /// <summary>
        /// True if subsequent uses of this variable will be match to the value in the cell rather than store into it.
        /// </summary>
        public bool IsInstantiated(Term v) => BoundVariables.Contains(v);
    }
}
