using System;
using TED.Interpreter;
using TED.Primitives;

namespace TED
{
    /// <summary>
    /// Any term that isn't a BoundedTerm
    /// </summary>
    /// <typeparam name="T"></typeparam>
#pragma warning disable CS0660, CS0661
    public abstract class UnboundedTerm<T> : Term<T>
#pragma warning restore CS0660, CS0661
    {
        /// <summary>
        /// Automatically convert C# constant of type T to Constant terms
        /// </summary>
        /// <param name="value"></param>
        public static implicit operator UnboundedTerm<T>(T value) => new Constant<T>(value);

        /// <summary>
        /// Call a 0-arity TedFunction with return type T by name and return Term of type T from the function Call
        /// </summary>
        /// <param name="func"></param>
        public static implicit operator UnboundedTerm<T>(Function<T> func) => func.Call();

        public static implicit operator UnboundedTerm<T>(Placeholder _) => new Var<T>(Language.Gensym($"_{typeof(T).Name}"));

        /// <summary>
        /// Add two terms using the existing overload for + for that data type
        /// </summary>
        public static FunctionalExpression<T> operator +(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => AdditionOperator<T>.Singleton[a, b], "+");

        /// <summary>
        /// Subtract two terms using the existing overload for - for that data type
        /// </summary>
        public static FunctionalExpression<T> operator -(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => SubtractionOperator<T>.Singleton[a, b], "-");

        /// <summary>
        /// Negate a term using the existing overload for - for that data type
        /// </summary>
        public static FunctionalExpression<T> operator -(UnboundedTerm<T> a)
            => CatchFunctionalExpressionTypeInitializerProblem(() => NegationOperator<T>.Singleton[a], "unary -");

        /// <summary>
        /// Multiply two terms using the existing overload for * for that data type
        /// </summary>
        public static FunctionalExpression<T> operator *(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => MultiplicationOperator<T>.Singleton[a, b], "*");

        /// <summary>
        /// Divide two terms using the existing overload for / for that data type
        /// </summary>
        public static FunctionalExpression<T> operator /(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => DivisionOperator<T>.Singleton[a, b], "/");

        /// <summary>
        /// Take the modulus of two terms using the existing overload for % for that data type
        /// </summary>
        public static FunctionalExpression<T> operator %(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => ModulusOperator<T>.Singleton[a, b], "%");

        /// <summary>
        /// Take the disjunction of two terms using the existing overload for | for that data type
        /// </summary>
        public static FunctionalExpression<T> operator |(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => BitwiseOrOperator<T>.Singleton[a, b], "|");

        /// <summary>
        /// Take the conjunction of two terms using the existing overload for ampersand for that data type
        /// </summary>
        public static FunctionalExpression<T> operator &(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => BitwiseAndOperator<T>.Singleton[a, b], "&");

        /// <summary>
        /// Take the power of two terms using the existing overload for ^ for that data type
        /// </summary>
        public static FunctionalExpression<T> operator ^(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchFunctionalExpressionTypeInitializerProblem(() => BitwiseXOrOperator<T>.Singleton[a, b], "^");

        /// <summary>
        /// Invert a term using the existing overload for ~ for that data type
        /// </summary>
        public static FunctionalExpression<T> operator ~(UnboundedTerm<T> a)
            => CatchFunctionalExpressionTypeInitializerProblem(() => BitwiseNegationOperator<T>.Singleton[a], "~");

        /// <summary>
        /// True when the two sides are the same
        /// </summary>
        public static Goal operator ==(Var<T> v, UnboundedTerm<T> exp) => EvalPrimitive<T>.Singleton[v, exp];
        /// <summary>
        /// True when the two sides are different
        /// </summary>
        public static Goal operator !=(Var<T> v, UnboundedTerm<T> exp) => Language.Not[EvalPrimitive<T>.Singleton[v, exp]];

        //public static Goal operator ==(Term<T> exp, Var<T> v) => EvalPrimitive<T>.Singleton[v, exp];
        //public static Goal operator !=(Term<T> exp, Var<T> v) => Language.Not[EvalPrimitive<T>.Singleton[v, exp]];

        /// <summary>
        /// True when the two sides are the same
        /// </summary>
        public static Goal operator ==(Constant<T> v, UnboundedTerm<T> exp) => EvalPrimitive<T>.Singleton[v, exp];
        /// <summary>
        /// True when the two sides are different
        /// </summary>
        public static Goal operator !=(Constant<T> v, UnboundedTerm<T> exp) => Language.Not[EvalPrimitive<T>.Singleton[v, exp]];

        /// <summary>
        /// True when the two sides are the same
        /// </summary>
        public static Goal operator ==(UnboundedTerm<T> exp, Constant<T> v) => EvalPrimitive<T>.Singleton[v, exp];
        /// <summary>
        /// True when the two sides are different
        /// </summary>
        public static Goal operator !=(UnboundedTerm<T> exp, Constant<T> v) => Language.Not[EvalPrimitive<T>.Singleton[v, exp]];

        /// <summary>
        /// Compare the magnitudes of two values
        /// </summary>
        public static Goal operator <(UnboundedTerm<T> a, UnboundedTerm<T> b) =>
            CatchComparisonTypeInitializerProblem(() => ComparisonPrimitive<T>.LessThan[a, b], "<");
        /// <summary>
        /// Compare the magnitudes of two values
        /// </summary>
        public static Goal operator >(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchComparisonTypeInitializerProblem(() => ComparisonPrimitive<T>.GreaterThan[a, b], ">");
        /// <summary>
        /// Compare the magnitudes of two values
        /// </summary>
        public static Goal operator <=(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchComparisonTypeInitializerProblem(() => ComparisonPrimitive<T>.LessThanEq[a, b], "<=");
        /// <summary>
        /// Compare the magnitudes of two values
        /// </summary>
        public static Goal operator >=(UnboundedTerm<T> a, UnboundedTerm<T> b)
            => CatchComparisonTypeInitializerProblem(() => ComparisonPrimitive<T>.GreaterThanEq[a, b], ">=");

        internal override Goal MakeComparison(string op, Term rhs)
        {
            var r = rhs as UnboundedTerm<T>;
            if (ReferenceEquals(r, null))
                throw new ArgumentException(
                    "left- and right-hand arguments of comparison operator are different types.");
            return op switch
            {
                "<" => this < r,
                ">" => this > r,
                "<=" => this <= r,
                ">=" => this >= r,
                "==" => EvalPrimitive<T>.Singleton[this, r],
                "!=" => NotPrimitive.Singleton[EvalPrimitive<T>.Singleton[this, r]],
                _ => throw new ArgumentOutOfRangeException(nameof(op))
            };
        }
    }
}