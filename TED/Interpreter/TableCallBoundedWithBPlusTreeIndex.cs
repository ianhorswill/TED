using TED.Compiler;
using TED.Tables;

namespace TED.Interpreter
{
    //
    // This implements calls to TablePredicates where some argument in the call is instantiated (known at run time
    // and not needing to be filled in from table data) and that argument/column has a BPlusTreeIndex.  This will
    // allow it to iterate over only just the rows that match that column.
    //
    // This will not be used if it's possible to use TableCallWithKey or TableCallUsingRowSet, which are preferable.
    //

    internal abstract class TableCallBoundedWithBPlusTreeIndex : Call
    {
        protected TableCallBoundedWithBPlusTreeIndex(TablePredicate p) : base(p)
        { }

        protected bool Primed;

        public abstract TableIndex Index { get; }
        public abstract ValueCell Cell { get; }

        public override void Reset() => Primed = true;

        /// <inheritdoc />
        /// <remarks>
        /// Generates the compiled equivalent of NextSolution: start an enumerator at the lower bound (or the first
        /// row, if there is none), stop as soon as a row's key passes the upper bound (the index is sorted, so no
        /// later row can match), and otherwise bind the indexed variable and match the rest of the row.
        /// </remarks>
        public override Continuation Compile(Compiler.Compiler compiler, Continuation fail, string identifierSuffix)
        {
            var restart = new Continuation($"restart{identifierSuffix}");
            var match = new Continuation($"match{identifierSuffix}");
            var rowData = $"data{identifierSuffix}";
            var enumerator = $"enum{identifierSuffix}";
            var rowNumber = $"{enumerator}.Row";

            var indexedColumn = Index.ColumnNumbers[0];
            var bounds = ArgumentPattern.Arguments[indexedColumn].BoundsUntyped;
            var lowerBound = bounds.LowerBoundUntyped;
            var upperBound = bounds.UpperBoundUntyped;
            var key = $"{rowData}.Item{indexedColumn + 1}";
            var indexName = Compiler.Compiler.VariableNameForIndex(Index);

            compiler.Indented(ReferenceEquals(lowerBound, null)
                ? $"var {enumerator} = {indexName}.EnumerateAll();"
                : $"var {enumerator} = {indexName}.EnumerateFrom({lowerBound.ReadExpression(compiler)}, {(bounds.LowerBoundInclusive ? "true" : "false")});");
            compiler.Indented($"if ({rowNumber} != Table.NoRow) {match.Invoke};");
            compiler.Indented(fail.Invoke + ";");
            compiler.Label(restart);
            compiler.Indented($"if (!{enumerator}.Next()) {fail.Invoke};");
            compiler.Label(match);
            compiler.Indented($"ref var {rowData} = ref {Table.Name}.Data[{rowNumber}];");
            // Past the upper bound: this and every later row fail, so end the enumeration rather than retrying.
            if (!ReferenceEquals(upperBound, null))
                compiler.Indented($"if ({key} >{(bounds.UpperBoundInclusive ? "" : "=")} {upperBound.ReadExpression(compiler)}) {fail.Invoke};");
            // The enumerator started at the lower bound and we just checked the upper one, so the key is in bounds:
            // bind the variable directly instead of letting CompilePatternMatch re-test both bounds.
            compiler.Indented($"{Cell.Name} = {key};");
            compiler.CompilePatternMatch(rowData, ArgumentPattern, restart, Index.ColumnNumbers);
            return restart;
        }
    }

    internal abstract class TableCallBoundedWithBPlusTreeIndex<TKey> : TableCallBoundedWithBPlusTreeIndex
    {
        protected BPlusTree<TKey>.Enumerator Enumerator;

        /// <summary>
        /// The lower/upper bounds the indexed argument must satisfy
        /// </summary>
        public readonly MatchBounds<TKey> Bounds;

        private readonly BPlusTree<TKey> tree;

        protected TableCallBoundedWithBPlusTreeIndex(TablePredicate p, BPlusTree<TKey> tree, IPattern pattern, int indexedColumn) : base(p)
        {
            this.tree = tree;
            Bounds = (MatchBounds<TKey>)pattern.Arguments[indexedColumn].BoundsUntyped;
        }

        /// <summary>
        /// Position the enumerator at the first row satisfying the lower bound, or the first row if there is none.
        /// </summary>
        protected void StartEnumeration() =>
            Enumerator = Bounds.LowerBound == null
                ? tree.MakeEnumerator((tree.LeftmostLeaf(), 0))
                : tree.MakeEnumerator(tree.LowerBound(Bounds.LowerBound.Value, Bounds.LowerBoundInclusive));

        /// <summary>
        /// True if the current row's key is past the upper bound.  Since the index is sorted, no later row can match.
        /// </summary>
        protected bool PastUpperBound()
        {
            if (Bounds.UpperBound == null)
                return false;
            var comparison = System.Collections.Generic.Comparer<TKey>.Default.Compare(Enumerator.RowKeyValue, Bounds.UpperBound.Value);
            return comparison > 0 || (!Bounds.UpperBoundInclusive && comparison == 0);
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2> predicate;
        private readonly Pattern<T1, T2> pattern;
        private readonly BPlusTreeIndex<(T1, T2), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2> tablePredicate, Pattern<T1, T2> pattern, BPlusTreeIndex<(T1, T2), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3> predicate;
        private readonly Pattern<T1, T2, T3> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3> tablePredicate, Pattern<T1, T2, T3> pattern, BPlusTreeIndex<(T1, T2, T3), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3, T4> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4> predicate;
        private readonly Pattern<T1, T2, T3, T4> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4> tablePredicate, Pattern<T1, T2, T3, T4> pattern, BPlusTreeIndex<(T1, T2, T3, T4), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5> tablePredicate, Pattern<T1, T2, T3, T4, T5> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6, T7> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6, T7> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6, T7> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6, T7> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6, T7> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }

    internal class TableCallBoundedWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6, T7, T8> : TableCallBoundedWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6, T7, T8> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6, T7, T8> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7, T8), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallBoundedWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6, T7, T8> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6, T7, T8> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7, T8), TKey> index, ValueCell<TKey> keyCell)
            : base(tablePredicate, index.Tree, pattern, index.ColumnNumbers[0])
        {
            predicate = tablePredicate;
            this.pattern = pattern;
            this.index = index;
            this.keyCell = keyCell;
        }

        public override IPattern ArgumentPattern => pattern;

        public override bool NextSolution()
        {
            if (Primed)
            {
                StartEnumeration();
                Primed = false;
            }
            else
                Enumerator.Next();

            while (Enumerator.Row != Tables.Table.NoRow)
            {
                if (PastUpperBound())
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(Enumerator.Row)))
                    return true;
                Enumerator.Next();
            }

            return false;
        }
    }
}
