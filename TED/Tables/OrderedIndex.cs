using System;
using System.Collections.Generic;
using System.Text;

namespace TED.Tables
{
    public abstract class OrderedIndex<TRow, TKey> : TableIndex<TRow, TKey>
    {
        protected OrderedIndex(TablePredicate p, int[] columnNumbers, Table.Projection<TRow, TKey> projection) : base(p, columnNumbers, projection)
        {
        }
    }
}
