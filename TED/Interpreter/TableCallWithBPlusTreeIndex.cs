using System;
using System.Reflection.Emit;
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

    internal abstract class TableCallWithBPlusTreeIndex : Call
    {
        protected TableCallWithBPlusTreeIndex(TablePredicate p) : base(p)
        { }

        protected bool Primed;

        public abstract TableIndex Index { get; }
        public abstract ValueCell Cell { get; }

        public override void Reset() => Primed = true;

        /// <inheritdoc />
        public override Continuation Compile(Compiler.Compiler compiler, Continuation fail, string identifierSuffix)
        {
            var restart = new Continuation($"restart{identifierSuffix}");
            var match = new Continuation($"match{identifierSuffix}");
            var rowData = $"data{identifierSuffix}";

            var cellName = Cell.Name;
            var indexedValue = Cell.IsVariable?cellName:compiler.ToSourceExpression(Cell.BoxedValue);
            var enumerator = $"enum{identifierSuffix}";
            var rowNumber = $"{enumerator}.Row";

            var indexName = Compiler.Compiler.VariableNameForIndex(Index);
            compiler.Indented($"var {enumerator} = {indexName}.MakeEnumerator({indexName}.Tree.LowerBound({indexedValue}, true));");
            compiler.Indented($"if ({rowNumber} != Table.NoRow) {match.Invoke};");
            compiler.Indented(fail.Invoke+";");
            compiler.Label(restart);
            compiler.Indented($"if (!{enumerator}.Next()) {fail.Invoke};");
            compiler.Label(match);
            compiler.Indented($"ref var {rowData} = ref {Table.Name}.Data[{rowNumber}];");
            compiler.Indented($"if ({enumerator}.RowKeyValue != {indexedValue}) {fail.Invoke};");
            compiler.CompilePatternMatch(rowData, ArgumentPattern, restart, Index.ColumnNumbers);
            return restart;
        }
    }

    internal abstract class TableCallWithBPlusTreeIndex<TKey> : TableCallWithBPlusTreeIndex
    {
        protected BPlusTree<TKey>.Enumerator enumerator;

        protected TableCallWithBPlusTreeIndex(TablePredicate p) : base(p)
        {
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2> predicate;
        private readonly Pattern<T1, T2> pattern;
        private readonly BPlusTreeIndex<(T1, T2), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2> tablePredicate, Pattern<T1, T2> pattern, BPlusTreeIndex<(T1, T2), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else 
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }
    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3> predicate;
        private readonly Pattern<T1, T2, T3> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3> tablePredicate, Pattern<T1, T2, T3> pattern, BPlusTreeIndex<(T1, T2, T3), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3, T4> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4> predicate;
        private readonly Pattern<T1, T2, T3, T4> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4> tablePredicate, Pattern<T1, T2, T3, T4> pattern, BPlusTreeIndex<(T1, T2, T3, T4), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5> tablePredicate, Pattern<T1, T2, T3, T4, T5> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6, T7> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6, T7> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6, T7> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6, T7> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6, T7> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }

    internal class TableCallWithBPlusTreeIndex<TKey, T1, T2, T3, T4, T5, T6, T7, T8> : TableCallWithBPlusTreeIndex<TKey>
    {
        private readonly TablePredicate<T1, T2, T3, T4, T5, T6, T7, T8> predicate;
        private readonly Pattern<T1, T2, T3, T4, T5, T6, T7, T8> pattern;
        private readonly BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7, T8), TKey> index;
        private readonly ValueCell<TKey> keyCell;

        public override TableIndex Index => index;
        public override ValueCell Cell => keyCell;

        public TableCallWithBPlusTreeIndex(TablePredicate<T1, T2, T3, T4, T5, T6, T7, T8> tablePredicate, Pattern<T1, T2, T3, T4, T5, T6, T7, T8> pattern, BPlusTreeIndex<(T1, T2, T3, T4, T5, T6, T7, T8), TKey> index, ValueCell<TKey> keyCell) : base(tablePredicate)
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
                enumerator = index.MakeEnumerator(index.Tree.LowerBound(keyCell.Value, inclusive: true));
                Primed = false;
            }
            else
                enumerator.Next();

            while (enumerator.Row != Tables.Table.NoRow)
            {
                if (!Comparer<TKey>.Default.Equals(keyCell.Value, enumerator.RowKeyValue))
                    return false;
                if (pattern.Match(in predicate._table.PositionReference(enumerator.Row)))
                    return true;
                enumerator.Next();
            }

            return enumerator.Row != Tables.Table.NoRow;
        }
    }
}
