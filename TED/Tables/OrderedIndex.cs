using TED.Interpreter;

namespace TED.Tables
{
    public abstract class OrderedIndex<TRow, TKey> : TableIndex<TRow, TKey>
    {
        protected OrderedIndex(TablePredicate p, int[] columnNumbers, Table.Projection<TRow, TKey> projection) : base(p, columnNumbers, projection)
        {
        }

        public override bool CanEnumerateOrdered(IPattern pattern)
        {
            var arg = pattern.Arguments[ColumnNumbers[0]];
            return arg.Opcode == Opcode.WriteBounded;
        }
    }
}
