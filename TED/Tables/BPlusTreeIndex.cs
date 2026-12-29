using System;
using TED.Interpreter;

namespace TED.Tables
{
    public sealed class BPlusTreeIndex<TRow, TKey> : OrderedIndex<TRow, TKey>
    {
        public readonly BPlusTree<TKey> Tree;
        private readonly Table<TRow> table;

        private TKey KeyValue(uint row) => projection(table[row]);

        public BPlusTreeIndex(TablePredicate p, Table<TRow> table, int[] columnNumbers, Table.Projection<TRow, TKey> projection) : base(p, columnNumbers, projection)
        {
            this.table = table;
            Tree = new BPlusTree<TKey>(KeyValue, System.Collections.Generic.Comparer<TKey>.Default);
        }

        public BPlusTree<TKey>.Enumerator EnumerateFrom(TKey value, bool inclusive = true) => Tree.MakeEnumerator(Tree.LowerBound(value, inclusive));
        public BPlusTree<TKey>.Enumerator EnumerateAll() => Tree.MakeEnumerator((Tree.LeftmostLeaf(), 0));

        internal override Call MakeBoundedCall(TablePredicate pred, IPattern args) => pred.MakeBoundedIndexCall(this, args, (ValueCell<TKey>)args.Arguments[ColumnNumbers[0]].Cell);

        /// <inheritdoc />
        public override bool IsKey => false;

        internal override void Add(uint row)
        {
            Tree.Insert(row);
        }

        /// <summary>
        /// Remove a row from the index.  The row's data must still be in the table when this is called, since the
        /// tree navigates by the row's column value; Table.DeleteRow, Table.ReplaceRow, and ColumnAccessor all
        /// remove the row from its indices before invalidating or overwriting it.
        /// </summary>
        internal override void Remove(uint row)
        {
            Tree.Remove(row);
        }

        /// <summary>
        /// B+ trees support removal natively, so there's no extra bookkeeping to set up (unlike GeneralIndex,
        /// which has to start tracking back-links).
        /// </summary>
        internal override void EnableMutation()
        { }

        internal override void ExpandAndReindex()
        {
            Reindex();
        }

        internal override void Clear()
        {
            Tree.Clear();
        }

        internal override void Reindex()
        {
            Tree.Clear();
            for (var i = 0u; i < table.Length; i++)
                Add(i);
        }
    }
}
