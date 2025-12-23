using Microsoft.CodeAnalysis;

namespace Lib.SourceGenerate;

[Generator]
public class HelloGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(ctx =>
        {
            ctx.AddSource("HelloGenerated.g.cs",
                """
                namespace Generated;

                public static class Hello
                {
                    public static string Greet() => "Hello from generator";
                }
                """);
        });
    }
}