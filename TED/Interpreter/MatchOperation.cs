using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

namespace TED.Interpreter
{
    /// <summary>
    /// Base interface for the generic MatchOperation[T] type.
    /// </summary>
    public interface IMatchOperation
    {
        /// <summary>
        /// ValueCell that holds the data to be matched
        /// </summary>
        public ValueCell Cell { get; }

        /// <summary>
        /// Type of the cell
        /// </summary>
        public Type Type { get; }

        /// <summary>
        /// Matching mode (opcode) used by the match, e.g. read, write, ignore.
        /// </summary>
        public Opcode Opcode { get; }

        public MatchBounds BoundsUntyped { get; }
    }

    
    /// <summary>
    /// How to match this formal argument in a pattern to the value in a table row.
    /// </summary>
    public enum Opcode
    {
        /// <summary>
        /// The argument is a variable and it's already been bound to a value by a previous call.
        /// So match the value of the variable's ValueCell to the value.
        /// </summary>
        Read,
        /// <summary>
        /// The argument is a variable that has not yet been bound to a value.
        /// So write the value into the variable's ValueCell
        /// </summary>
        Write,
        /// <summary>
        /// Like Write but test against bounds
        /// </summary>
        WriteBounded,
        /// <summary>
        /// The value is a constant stored in a ValueCell, so match the value passed to the one in the ValueCell
        /// </summary>
        Constant,
        /// <summary>
        /// The argument is a variable that isn't used anywhere else.  So don't bother doing anything.
        /// </summary>
        Ignore
    };

    public abstract class MatchBounds
    {
        public readonly bool LowerBoundInclusive;
        public readonly bool UpperBoundInclusive;

        protected MatchBounds(bool lowerBoundInclusive, bool upperBoundInclusive)
        {
            LowerBoundInclusive = lowerBoundInclusive;
            UpperBoundInclusive = upperBoundInclusive;
        }

        public abstract ValueCell? LowerBoundUntyped { get; }
        public abstract ValueCell? UpperBoundUntyped { get; }
    }

    internal class MatchBounds<T> : MatchBounds
    {
        public readonly ValueCell<T>? LowerBound;

        public override ValueCell? LowerBoundUntyped => LowerBound;

        public readonly ValueCell<T>? UpperBound;

        public override ValueCell? UpperBoundUntyped => UpperBound;

        public MatchBounds(ValueCell<T>? lowerBound, bool lowerBoundInclusive, ValueCell<T>? upperBound, bool upperBoundInclusive)
            : base(lowerBoundInclusive, upperBoundInclusive)
        {
            LowerBound = lowerBound;
            UpperBound = upperBound;
        }

        public bool WithinBounds(T value)
        {
            if (LowerBound != null)
            {
                var cmp = System.Collections.Generic.Comparer<T>.Default.Compare(value, LowerBound.Value);
                if (cmp < 0 || (!LowerBoundInclusive && cmp == 0))
                    return false;
            }
            if (UpperBound != null)
            {
                var cmp = System.Collections.Generic.Comparer<T>.Default.Compare(value, UpperBound.Value);
                if (cmp > 0 || (!UpperBoundInclusive && cmp == 0))
                    return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Represents an instance of an argument being passed to a predicate
    /// Represents:
    /// - What is being passed (variable or constant, both represented by a ValueCell)
    /// - Whether it is
    ///     - The first use of a variable, and so needs to be stored into the variable (Write mode)
    ///     - It's a constant (Constant mode) or variable that's already been set (Read mode)
    ///     - It's ignored
    /// </summary>
    /// <typeparam name="T"></typeparam>
    [DebuggerDisplay("{DebuggerDisplay}")]
    internal readonly struct MatchOperation<T> : IMatchOperation
    {

        /// <summary>
        /// Whether we are reading, writing or ignoring the argument
        /// </summary>
        private readonly Opcode opcode;

        /// <summary>
        /// The value cell to contain the argument value
        /// </summary>
        public readonly ValueCell<T> ValueCell;

        public readonly MatchBounds<T>? Bounds;

        public MatchBounds BoundsUntyped => Bounds!;

        /// <summary>
        /// Are we comparing to a known value?
        /// </summary>
        public bool IsInstantiated => opcode == Opcode.Read || opcode == Opcode.Constant;

        private MatchOperation(Opcode opcode, ValueCell<T> valueCell, MatchBounds<T>? bounds = null)
        {
            this.opcode = opcode;
            ValueCell = valueCell;
            Bounds = bounds;
        }

        /// <summary>
        /// A MatchOperation that tests whether the value we're matching to is a specified constant
        /// </summary>
        public static MatchOperation<T> Constant(T value) =>
            new MatchOperation<T>(Opcode.Constant, ValueCell<T>.Constant(value));

        /// <summary>
        /// A MatchOperation that tests whether the value we're matching is the value of a bound variable
        /// </summary>
        public static MatchOperation<T> Read(ValueCell<T> value) =>
            new MatchOperation<T>(Opcode.Read, value);

        /// <summary>
        /// A MatchOperation that stores the value being matched to into a variable (variable should not be previously bound)
        /// </summary>
        public static MatchOperation<T> Write(ValueCell<T> value) =>
            new MatchOperation<T>(Opcode.Write, value);

        /// <summary>
        /// Like Write, but requires a bound to succeed.
        /// </summary>
        public static MatchOperation<T> WriteBounded(ValueCell<T> value, ValueCell<T>? lowerBound, bool lowerBoundInclusive, ValueCell<T>? upperBound, bool upperBoundInclusive) =>
            new MatchOperation<T>(Opcode.WriteBounded, value, new MatchBounds<T>(lowerBound, lowerBoundInclusive, upperBound, upperBoundInclusive));

        /// <summary>
        /// Write the value of the variable or constant in the MatchOperation to the specified location
        /// </summary>
        /// <param name="target"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write(out T target) => target = ValueCell.Value;

        /// <summary>
        /// Return the value of the variable or constant in this MatchOperation.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Match(in T target)
        {
            switch (opcode)
            {
                case Opcode.Write:
                    ValueCell.Value = target;
                    return true;

                case Opcode.WriteBounded:
                    ValueCell.Value = target;
                    return Bounds!.WithinBounds(target);

                case Opcode.Constant:
                case Opcode.Read:
                    return ValueCell.Match(target);

                case Opcode.Ignore:
                    return true;

                default:
                    throw new InvalidOperationException("Invalid opcode in match cal");
            }
        }

        /// <summary>
        /// Return the value of the variable or constant in this MatchOperation.
        /// </summary>
        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                switch (opcode)
                {
                    case Opcode.Constant:
                    case Opcode.Read:
                        return ValueCell.Value;

                    default:
                        throw new InvalidOperationException("Invalid opcode in Copy() call");
                }
            }
        }

        /// <inheritdoc />
        public override string ToString()
        {
            switch (opcode)
            {
                case Opcode.Constant:
                    return Value==null?"null":Value.ToString();

                case Opcode.Ignore:
                    return "_";

                case Opcode.Read:
                    return $"in {ValueCell.Name}";

                case Opcode.Write:
                    return $"out {ValueCell.Name}";

                case Opcode.WriteBounded:
                    return $"out bounded {ValueCell.Name}";

                default:
                    throw new InvalidDataException("Invalid opcode in MatchInstruction");
            }
        }

        private string DebuggerDisplay => ToString();

        /// <inheritdoc />
        public ValueCell Cell => ValueCell;

        /// <inheritdoc />
        public Type Type => typeof(T);

        /// <inheritdoc />
        public Opcode Opcode => opcode;
    }
}
