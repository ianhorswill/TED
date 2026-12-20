using System;
using System.Collections.Generic;
using System.Text;

namespace TED.Tables
{
    public abstract class OrderedIndex<TKey> : TableIndex
    {
        protected OrderedIndex(TablePredicate p, int[] columnNumbers) : base(p, columnNumbers)
        {
        }
    }
}
