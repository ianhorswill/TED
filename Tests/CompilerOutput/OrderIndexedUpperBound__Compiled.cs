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
    [CompiledHelpersFor("OrderIndexedUpperBound")]
    public class OrderIndexedUpperBound__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void exclusive__CompiledUpdate()
        {
            exclusive.BeginRebuild();
            try
            {
                // exclusive[in x,in y].If(t[out x,out bounded y])
                try
                {
                    int x;
                    int y;

                    // t[out x,out bounded y]
                    var enum__0 = t__1.EnumerateAll();
                    if (enum__0.Row != Table.NoRow) goto match__0;
                    goto end;
                    restart__0:
                    if (!enum__0.Next()) goto end;
                    match__0:
                    ref var data__0 = ref t.Data[enum__0.Row];
                    if (data__0.Item2 >= 2) goto end;
                    y = data__0.Item2;
                    x = data__0.Item1;

                    // Write [in x,in y]
                    exclusive.RebuildRowNonUnique((x,y));
                    goto restart__0;
                }
                catch (Exception _ruleException) { exclusive.ThrowDeferred(_ruleException); }

                end:;
            }
            finally
            {
                exclusive.EndRebuild();
            }
        }
        public static void inclusive__CompiledUpdate()
        {
            inclusive.BeginRebuild();
            try
            {
                // inclusive[in x,in y].If(t[out x,out bounded y])
                try
                {
                    int x;
                    int y;

                    // t[out x,out bounded y]
                    var enum__0 = t__1.EnumerateAll();
                    if (enum__0.Row != Table.NoRow) goto match__0;
                    goto end;
                    restart__0:
                    if (!enum__0.Next()) goto end;
                    match__0:
                    ref var data__0 = ref t.Data[enum__0.Row];
                    if (data__0.Item2 > 2) goto end;
                    y = data__0.Item2;
                    x = data__0.Item1;

                    // Write [in x,in y]
                    inclusive.RebuildRowNonUnique((x,y));
                    goto restart__0;
                }
                catch (Exception _ruleException) { inclusive.ThrowDeferred(_ruleException); }

                end:;
            }
            finally
            {
                inclusive.EndRebuild();
            }
        }

        public override void Link(TED.Program program)
        {
            program["exclusive"].CompiledRules = (Action)exclusive__CompiledUpdate;
            program["inclusive"].CompiledRules = (Action)inclusive__CompiledUpdate;
            t = (Table<ValueTuple<int,int>>)program["t"].TableUntyped;
            t__1 = (BPlusTreeIndex<ValueTuple<int,int>,int>)t.IndexFor(1);
            exclusive = (Table<ValueTuple<int,int>>)program["exclusive"].TableUntyped;
            inclusive = (Table<ValueTuple<int,int>>)program["inclusive"].TableUntyped;
        }

        public static Table<ValueTuple<int,int>> t;
        public static BPlusTreeIndex<ValueTuple<int,int>,int> t__1;
        public static Table<ValueTuple<int,int>> exclusive;
        public static Table<ValueTuple<int,int>> inclusive;
    }

}
#pragma warning restore 0164,8618,8600,8620
