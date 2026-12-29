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
    [CompiledHelpersFor("EvalWriteRangeBounded")]
    public class EvalWriteRangeBounded__Compiled : TED.Compiler.CompiledTEDProgram
    {

        public static void result__CompiledUpdate()
        {
            result.BeginRebuild();
            try
            {
                // result[in person].If(t[out person,out bounded age])
                try
                {
                    string person;
                    int age;

                    // t[out person,out bounded age]
                    var row__0 = unchecked((uint)-1);
                    restart__0:
                    if (++row__0 == t.Length) goto end;
                    ref var data__0 = ref t.Data[row__0];
                    person = data__0.Item1;
                    age = data__0.Item2;
                    if (age < 30) goto restart__0;
                    if (age >= 50) goto restart__0;

                    // Write [in person]
                    result.RebuildRowNonUnique(person);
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
            t = (Table<ValueTuple<string,int>>)program["t"].TableUntyped;
            result = (Table<string>)program["result"].TableUntyped;
        }

        public static Table<ValueTuple<string,int>> t;
        public static Table<string> result;
    }

}
#pragma warning restore 0164,8618,8600,8620
