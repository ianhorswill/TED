using System.Collections.Generic;
using TED.Interpreter;
using TED.Preprocessing;

namespace TED
{
    /// <summary>
    /// Base class for terms whose value is of type T but where the value is computed from other Terms by some function.
    /// </summary>
    public abstract class FunctionalExpression<T> : UnboundedTerm<T>, IFunctionalExpression
    {
        ///<inheritdoc />
        public override IEnumerable<Term> TermsToHoist => new Term[] { this };

        /// <inheritdoc />
        public override (Term Expression, Term Replacement, Goal EvalGoal) HoistInfo()
        {
            var v = new Var<T>(Language.Gensym("temp"));
            return (this, v, Language.Eval(v, this));
        }

        /// <inheritdoc />
        internal sealed override Term<T> ApplySubstitution(Substitution s)
        {
            if (s.Substitutions.TryGetValue(this, out var newValue))
                return (Term<T>)newValue;
            return RecursivelySubstitute(s);
        }

        internal abstract Term<T> RecursivelySubstitute(Substitution s);
    }
}
