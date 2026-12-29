using System;
using System.Collections.Generic;
using System.Linq;
using TED.Interpreter;
using TED.Preprocessing;
using TED.Primitives;
#pragma warning disable IDE0031

namespace TED
{
    public enum BoundType
    {
        Upper,
        Lower,
        Range
    };

    public class BoundedVariable<T> : Term<T>
    {
        public BoundType BoundType
        {
            get
            {
                if (ReferenceEquals(LowerBound, null))
                    return BoundType.Upper;
                if (ReferenceEquals(UpperBound, null))
                    return BoundType.Lower;
                return BoundType.Range;
            }
        }

        public readonly Var<T> Variable;

        public readonly UnboundedTerm<T>? LowerBound;
        public readonly bool LowerBoundInclusive;

        public readonly UnboundedTerm<T>? UpperBound;
        public readonly bool UpperBoundInclusive;
        
        public BoundedVariable(Var<T> variable, UnboundedTerm<T>? lowerBound, bool lowerBoundInclusive, UnboundedTerm<T>? upperBound, bool upperBoundInclusive)
        {
            Variable = variable;
            LowerBound = lowerBound;
            LowerBoundInclusive = lowerBoundInclusive;
            UpperBound = upperBound;
            UpperBoundInclusive = upperBoundInclusive;
        }

        internal override Goal MakeComparison(string op, Term rhs)
        {
            throw new ArgumentException("Cannot compare bounded terms");
        }

        /// <summary>
        /// Always throws.  ToSourceExpression must return C# that evaluates to a term's value, but a bounded variable
        /// has no value of its own: it is a constraint (variable plus bounds) that is only meaningful as an argument to
        /// a TablePredicate column, where it is compiled as part of matching the argument against the column, not as
        /// an expression.  The compiler generates that code from the bounds recorded in the argument's
        /// MatchOperation (see Compiler.CompileMatch and TableCallBoundedWithBPlusTreeIndex.Compile), so it never
        /// needs this.  Any call to this means a bounded variable ended up somewhere a value was expected, which is a
        /// bug, so we fail loudly rather than emit plausible-looking code.  This parallels MakeEvaluator, which
        /// throws for the same reason in the interpreter.
        /// </summary>
        /// <exception cref="InvalidOperationException">Always</exception>
        public override string ToSourceExpression(Compiler.Compiler compiler) =>
            throw new InvalidOperationException(
                $"Bounded variable {Variable.Name} has no value to compile; it may only be used as an argument to a column of a TablePredicate");

        internal override Func<T> MakeEvaluator(GoalAnalyzer ga)
        {
            throw new InvalidOperationException("Bounded variable may only be used as an argument to an indexed column of a TablePredicate");
        }

        internal override Term<T> ApplySubstitution(Substitution s)
            => new BoundedVariable<T>((Var<T>)Variable.ApplySubstitution(s),
                ReferenceEquals(LowerBound,null)?null:(UnboundedTerm<T>)LowerBound.ApplySubstitution(s),
                LowerBoundInclusive,
                ReferenceEquals(UpperBound, null) ? null : (UnboundedTerm<T>)UpperBound.ApplySubstitution(s),
                UpperBoundInclusive);

        /// <summary>
        /// Converts a bounded variable TERM formed by saying Variable &lt; Bound into a Goal that can be used in the body of a rule.
        /// </summary>
        public static implicit operator Goal(BoundedVariable<T> v)
        {
            var lowerOp = v.LowerBoundInclusive
                ? ComparisonPrimitive<T>.GreaterThanEq
                : ComparisonPrimitive<T>.GreaterThan;
            var upperOp = v.UpperBoundInclusive ? ComparisonPrimitive<T>.LessThanEq : ComparisonPrimitive<T>.LessThan;
            if (ReferenceEquals(v.LowerBound, null))
                return upperOp[v.Variable, v.UpperBound!];
            var comp = lowerOp[v.Variable, v.LowerBound];
            if (ReferenceEquals(v.UpperBound, null))
                return comp;
            return AndPrimitive.Singleton[comp, upperOp[v.Variable, v.UpperBound!]];
        }

        /// <summary>
        /// The functional expressions in the bounds, if any.  The bounded variable itself is never hoisted (it has no
        /// value to compute), only its bounds; Preprocessor.HoistedVersion then substitutes the temporary variables
        /// into the bounds via ApplySubstitution.
        /// </summary>
        public override IEnumerable<Term> TermsToHoist =>
            (LowerBound?.TermsToHoist ?? Enumerable.Empty<Term>())
            .Concat(UpperBound?.TermsToHoist ?? Enumerable.Empty<Term>());

        ///// <inheritdoc />
        //public override (Term Expression, Term Replacement, Goal EvalGoal) HoistInfo()
        //{
        //    var (_, replacement, evalGoal) = LowerBound.HoistInfo();
        //    return (this, new BoundedVariable<T>(Variable, (Term<T>)replacement, Op), evalGoal);
        //}

        public static BoundedVariable<T> operator <(BoundedVariable<T> lower, UnboundedTerm<T> upperBound)
            => lower.BoundType == BoundType.Lower
                ? new BoundedVariable<T>(lower.Variable, lower.LowerBound, lower.LowerBoundInclusive, upperBound, false)
                : throw new ArgumentException("Malformed range bound");
        public static BoundedVariable<T> operator <=(BoundedVariable<T> lower, UnboundedTerm<T> upperBound)
            => lower.BoundType == BoundType.Lower
                ? new BoundedVariable<T>(lower.Variable, lower.LowerBound, lower.LowerBoundInclusive, upperBound, true)
                : throw new ArgumentException("Malformed range bound");

        public static BoundedVariable<T> operator >(BoundedVariable<T> upper, UnboundedTerm<T> lowerBound)
            => upper.BoundType == BoundType.Upper
                ? new BoundedVariable<T>(upper.Variable, lowerBound, false, upper.UpperBound, upper.UpperBoundInclusive)
                : throw new ArgumentException("Malformed range bound");
        public static BoundedVariable<T> operator >=(BoundedVariable<T> upper, UnboundedTerm<T> lowerBound)
            => upper.BoundType == BoundType.Upper
                ? new BoundedVariable<T>(upper.Variable, lowerBound, true, upper.UpperBound, upper.UpperBoundInclusive)
                : throw new ArgumentException("Malformed range bound");
    }
}
