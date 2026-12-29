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
    [CompiledHelpersFor("OrderIndexedRangeThreeColumns")]
    public class OrderIndexedRangeThreeColumns__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void result__CompiledUpdate()
        {
            result.BeginRebuild();
            try
            {
                // result[in x,in y].If(t[out x,out bounded y,1])
                try
                {
                    int x;
                    int y;

                    // t[out x,out bounded y,1]
                    var enum__0 = t__1.EnumerateFrom(2, false);
                    if (enum__0.Row != Table.NoRow) goto match__0;
                    goto end;
                    restart__0:
                    if (!enum__0.Next()) goto end;
                    match__0:
                    ref var data__0 = ref t.Data[enum__0.Row];
                    if (data__0.Item2 > 5) goto end;
                    y = data__0.Item2;
                    x = data__0.Item1;
                    if (data__0.Item3 != 1) goto restart__0;

                    // Write [in x,in y]
                    result.RebuildRowNonUnique((x,y));
                    goto restart__0;
                }
                catch (Exception _ruleException) { result.ThrowDeferred(_ruleException); }

                end:;
            }
            finally
            {
                result.EndRebuild();
            }
        }

        public override void Link(TED.Program program)
        {
            program["result"].CompiledRules = (Action)result__CompiledUpdate;
            t = (Table<ValueTuple<int,int,int>>)program["t"].TableUntyped;
            t__1 = (BPlusTreeIndex<ValueTuple<int,int,int>,int>)t.IndexFor(1);
            result = (Table<ValueTuple<int,int>>)program["result"].TableUntyped;
        }

        public static Table<ValueTuple<int,int,int>> t;
        public static BPlusTreeIndex<ValueTuple<int,int,int>,int> t__1;
        public static Table<ValueTuple<int,int>> result;
    }

}
#pragma warning restore 0164,8618,8600,8620
