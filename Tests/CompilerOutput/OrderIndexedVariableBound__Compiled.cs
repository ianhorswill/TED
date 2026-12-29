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
    [CompiledHelpersFor("OrderIndexedVariableBound")]
    public class OrderIndexedVariableBound__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void result__CompiledUpdate()
        {
            result.BeginRebuild();
            try
            {
                // result[in a,in x].If(thresholds[out a], t[out x,out bounded y])
                try
                {
                    int a;
                    int x;
                    int y;

                    // thresholds[out a]
                    var row__0 = unchecked((uint)-1);
                    restart__0:
                    if (++row__0 == thresholds.Length) goto end;
                    ref var data__0 = ref thresholds.Data[row__0];
                    a = data__0;

                    // t[out x,out bounded y]
                    var enum__1 = t__1.EnumerateFrom(a, false);
                    if (enum__1.Row != Table.NoRow) goto match__1;
                    goto restart__0;
                    restart__1:
                    if (!enum__1.Next()) goto restart__0;
                    match__1:
                    ref var data__1 = ref t.Data[enum__1.Row];
                    y = data__1.Item2;
                    x = data__1.Item1;

                    // Write [in a,in x]
                    result.RebuildRowNonUnique((a,x));
                    goto restart__1;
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
