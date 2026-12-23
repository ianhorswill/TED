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

        public BPlusTree<TKey>.Enumerator EnumerateFrom(TKey value) => Tree.MakeEnumerator(Tree.LowerBound(value, true));
        public BPlusTree<TKey>.Enumerator EnumerateAll() => Tree.MakeEnumerator((Tree.LeftmostLeaf(), 0));

        /// <inheritdoc />
        public override bool IsKey => false;

        internal override void Add(uint row)
        {
            Tree.Insert(row);
        }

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
