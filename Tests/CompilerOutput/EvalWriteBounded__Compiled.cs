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
    [CompiledHelpersFor("EvalWriteBounded")]
    public class EvalWriteBounded__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void result__CompiledUpdate()
        {
            result.BeginRebuild();
            try
            {
                // result[in x].If(t[out x,out bounded y])
                try
                {
                    int x;
                    int y;

                    // t[out x,out bounded y]
                    var row__0 = unchecked((uint)-1);
                    restart__0:
                    if (++row__0 == t.Length) goto end;
                    ref var data__0 = ref t.Data[row__0];
                    x = data__0.Item1;
                    y = data__0.Item2;
                    if (y <= 8) goto restart__0;

                    // Write [in x]
                    result.RebuildRowNonUnique(x);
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
            t = (Table<ValueTuple<int,int>>)program["t"].TableUntyped;
            result = (Table<int>)program["result"].TableUntyped;
        }

        public static Table<ValueTuple<int,int>> t;
        public static Table<int> result;
    }

}
#pragma warning restore 0164,8618,8600,8620
