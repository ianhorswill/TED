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
    [CompiledHelpersFor("OrderIndexedComputedRange")]
    public class OrderIndexedComputedRange__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void result__CompiledUpdate()
        {
            result.BeginRebuild();
            try
            {
                // result[in a,in y].If(thresholds[out a], temp0 == a-1, temp1 == a+1, t[out x,out bounded y])
                try
                {
                    int a;
                    int temp0;
                    int temp1;
                    int y;

                    // thresholds[out a]
                    var row__0 = unchecked((uint)-1);
                    restart__0:
                    if (++row__0 == thresholds.Length) goto end;
                    ref var data__0 = ref thresholds.Data[row__0];
                    a = data__0;

                    // temp0 == a-1
                    temp0 = a-1;

                    // temp1 == a+1
                    temp1 = a+1;

                    // t[out x,out bounded y]
                    var enum__3 = t__1.EnumerateFrom(temp0, true);
                    if (enum__3.Row != Table.NoRow) goto match__3;
                    goto restart__0;
                    restart__3:
                    if (!enum__3.Next()) goto restart__0;
                    match__3:
                    ref var data__3 = ref t.Data[enum__3.Row];
                    if (data__3.Item2 > temp1) goto restart__0;
                    y = data__3.Item2;

                    // Write [in a,in y]
                    result.RebuildRowNonUnique((a,y));
                    goto restart__3;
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
            t = (Table<ValueTuple<int,int>>)program["t"].TableUntyped;
            t__1 = (BPlusTreeIndex<ValueTuple<int,int>,int>)t.IndexFor(1);
            thresholds = (Table<int>)program["thresholds"].TableUntyped;
            result = (Table<ValueTuple<int,int>>)program["result"].TableUntyped;
        }

        public static Table<ValueTuple<int,int>> t;
        public static BPlusTreeIndex<ValueTuple<int,int>,int> t__1;
        public static Table<int> thresholds;
        public static Table<ValueTuple<int,int>> result;
    }

}
#pragma warning restore 0164,8618,8600,8620
