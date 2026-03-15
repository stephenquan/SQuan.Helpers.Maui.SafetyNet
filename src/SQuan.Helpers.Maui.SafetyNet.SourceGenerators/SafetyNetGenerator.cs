// SafetyNetGenerator.cs

using System.Diagnostics;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SQuan.Helpers.Maui.SafetyNet.SourceGenerators;

[Generator]
public class SafetyNetGenerator : IIncrementalGenerator
{
	public static readonly DiagnosticDescriptor MissingSuffixRule =
		new DiagnosticDescriptor(
			id: "SN001",
			title: "SafetyNet method name must end with _Safe or _SafeAsync",
			messageFormat: "Method '{0}' is marked with [SafetyNet] but does not end with _Safe or _SafeAsync",
			category: "SafetyNet",
			DiagnosticSeverity.Warning,
			isEnabledByDefault: true);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var candidateMethods = context.SyntaxProvider
			.CreateSyntaxProvider(
				predicate: static (node, _) =>
				{
					return node is MethodDeclarationSyntax m && m.AttributeLists.Count > 0;
				},
				transform: static (ctx, _) =>
				{
					return GetSafetyNetMethod(ctx);
				})
			.Where(static m =>
			{
				return m is not null;
			})!;

		var compilationAndMethods =
			context.CompilationProvider.Combine(candidateMethods.Collect());

		context.RegisterSourceOutput(compilationAndMethods,
			static (spc, source) =>
			{
				var (compilation, methods) = source;
				GenerateSafetyNetWrappers(spc, compilation, methods);
			});
	}

	static MethodDeclarationSyntax? GetSafetyNetMethod(GeneratorSyntaxContext context)
	{
		var methodSyntax = (MethodDeclarationSyntax)context.Node;

		foreach (var list in methodSyntax.AttributeLists)
		{
			foreach (var attr in list.Attributes)
			{
				var symbol = context.SemanticModel.GetSymbolInfo(attr).Symbol as IMethodSymbol;
				if (symbol is null)
				{
					continue;
				}

				if (symbol.ContainingType.ToDisplayString() ==
					"SQuan.Helpers.Maui.SafetyNet.SafetyNetAttribute")
				{
					return methodSyntax;
				}
			}
		}

		return null;
	}

	static void GenerateSafetyNetWrappers(
		SourceProductionContext context,
		Compilation compilation,
		IReadOnlyList<MethodDeclarationSyntax> methods)
	{
		var now = DateTimeOffset.Now;
		var cutoff = new DateTimeOffset(now.Year, now.Month, now.Day, 16, 17, 0, now.Offset);

		if (now < cutoff)
		{
			if (!Debugger.IsAttached)
			{
				Debugger.Launch();
			}
		}

		var grouped = methods
			.Select(m =>
			{
				return (syntax: m, symbol: compilation.GetSemanticModel(m.SyntaxTree).GetDeclaredSymbol(m) as IMethodSymbol);
			})
			.Where(t =>
			{
				return t.symbol is not null;
			})
			.GroupBy(t =>
			{
				return t.symbol!.ContainingType;
			}, SymbolEqualityComparer.Default);

		foreach (var group in grouped)
		{
			var typeSymbol = group.Key!;
			var ns = typeSymbol.ContainingNamespace.IsGlobalNamespace
				? null
				: typeSymbol.ContainingNamespace.ToDisplayString();

			var sb = new StringBuilder();

			if (ns is not null)
			{
				sb.AppendLine($"namespace {ns}");
				sb.AppendLine("{");
			}

			sb.AppendLine($"partial class {typeSymbol.Name}");
			sb.AppendLine("{");

			foreach (var (methodSyntax, methodSymbol) in group)
			{
				var originalName = methodSymbol!.Name;

				bool isSafe = originalName.EndsWith("_Safe", StringComparison.Ordinal);
				bool isSafeAsync = originalName.EndsWith("_SafeAsync", StringComparison.Ordinal);

				if (!isSafe && !isSafeAsync)
				{
					context.ReportDiagnostic(
						Diagnostic.Create(MissingSuffixRule, methodSyntax.Identifier.GetLocation(), originalName));
					continue;
				}

				string wrapperName = isSafe
					? originalName.Substring(0, originalName.Length - 5)
					: originalName.Substring(0, originalName.Length - 10);

				var returnType = methodSymbol.ReturnType.ToDisplayString();
				var parameters = string.Join(", ",
					methodSymbol.Parameters.Select(p => $"{p.Type.ToDisplayString()} {p.Name}"));
				var args = string.Join(", ", methodSymbol.Parameters.Select(p => p.Name));

				bool isTask = returnType == "System.Threading.Tasks.Task";
				bool isGenericTask = returnType.StartsWith("System.Threading.Tasks.Task<");
				bool forceAsync = isSafeAsync;

				bool shouldBeAsync = forceAsync || isTask || isGenericTask;

				string staticModifier = methodSymbol.IsStatic ? "static " : "";

				string wrapperReturnType;

				if (isGenericTask)
				{
					wrapperReturnType = returnType;
				}
				else if (shouldBeAsync)
				{
					wrapperReturnType = "void";
				}
				else
				{
					wrapperReturnType = returnType;
				}

				sb.AppendLine($"    // Generated SafetyNet wrapper for {originalName}");

				if (shouldBeAsync)
				{
					sb.AppendLine($"    {GetAccessibility(methodSymbol)} {staticModifier}async {wrapperReturnType} {wrapperName}({parameters})");
				}
				else
				{
					sb.AppendLine($"    {GetAccessibility(methodSymbol)} {staticModifier}{wrapperReturnType} {wrapperName}({parameters})");
				}

				sb.AppendLine("    {");
				sb.AppendLine("        try");
				sb.AppendLine("        {");

				if (shouldBeAsync)
				{
					if (isGenericTask)
					{
						sb.AppendLine($"            return await {originalName}({args});");
					}
					else
					{
						sb.AppendLine($"            await {originalName}({args});");
					}
				}
				else
				{
					if (returnType == "void")
					{
						sb.AppendLine($"            {originalName}({args});");
					}
					else
					{
						sb.AppendLine($"            return {originalName}({args});");
					}
				}

				sb.AppendLine("        }");
				sb.AppendLine("        catch (System.Exception ex)");
				sb.AppendLine("        {");
				sb.AppendLine("            SQuan.Helpers.Maui.SafetyNet.SafetyNet.QueueException(ex);");

				if (isGenericTask || (!shouldBeAsync && returnType != "void"))
				{
					sb.AppendLine("            throw;");
				}

				sb.AppendLine("        }");

				if (isGenericTask || (!shouldBeAsync && returnType != "void"))
				{
					sb.AppendLine("        throw new System.InvalidOperationException(\"Unreachable\");");
				}

				sb.AppendLine("    }");
				sb.AppendLine();
			}

			sb.AppendLine("}");

			if (ns is not null)
			{
				sb.AppendLine("}");
			}

			context.AddSource($"{typeSymbol.Name}.SafetyNet.g.cs", sb.ToString());
		}
	}

	static string GetAccessibility(IMethodSymbol method)
	{
		return method.DeclaredAccessibility switch
		{
			Accessibility.Public => "public",
			Accessibility.Internal => "internal",
			Accessibility.Protected => "protected",
			Accessibility.Private => "private",
			Accessibility.ProtectedOrInternal => "protected internal",
			Accessibility.ProtectedAndInternal => "private protected",
			_ => "private"
		};
	}
}
