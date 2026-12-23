// ReSharper disable InconsistentNaming
// ReSharper disable JoinDeclarationAndInitializer
// ReSharper disable RedundantUsingDirective
using System;
using TED;
using TED.Interpreter;
using TED.Compiler;
using TED.Tables;

#pragma warning disable 0164,8618,8600,8620

// ReSharper disable once CheckNamespace
namespace CompilerTests

{
    [CompiledHelpersFor("OrderIndexed")]
    public class OrderIndexed__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void Q__CompiledUpdate()
        {
            Q.BeginRebuild();
            try
            {
                // Q[in i,in j].If(P[out i,out j], P[in j,in i])
                try
                {
                    int i;
                    int j;

                    // P[out i,out j]
                    var row__0 = unchecked((uint)-1);
                    restart__0:
                    if (++row__0 == P.Length) goto end;
                    ref var data__0 = ref P.Data[row__0];
                    i = data__0.Item1;
                    j = data__0.Item2;

                    // P[in j,in i]
                    var enum__1 = P__0.MakeEnumerator(P__0.Tree.LowerBound(j, true));
                    if (enum__1.Row != Table.NoRow) goto match__1;
                    goto restart__0;
                    restart__1:
                    if (!enum__1.Next()) goto restart__0;
                    match__1:
                    ref var data__1 = ref P.Data[enum__1.Row];
                    if (enum__1.RowKeyValue != j) goto restart__0;
                    if (data__1.Item2 != i) goto restart__1;

                    // Write [in i,in j]
                    Q.RebuildRowNonUnique((i,j));
                    goto restart__1;
                }
                catch (Exception _ruleException) { Q.ThrowDeferred(_ruleException); }

                end:;
            }
            finally
            {
                Q.EndRebuild();
            }
        }

        public override void Link(TED.Program program)
        {
            program["Q"].CompiledRules = (Action)Q__CompiledUpdate;
            P = (Table<ValueTuple<int,int>>)program["P"].TableUntyped;
            P__0 = (BPlusTreeIndex<ValueTuple<int,int>,int>)P.IndexFor(0);
            Q = (Table<ValueTuple<int,int>>)program["Q"].TableUntyped;
        }

        public static Table<ValueTuple<int,int>> P;
        public static BPlusTreeIndex<ValueTuple<int,int>,int> P__0;
        public static Table<ValueTuple<int,int>> Q;
    }

}
#pragma warning restore 0164,8618,8600,8620
