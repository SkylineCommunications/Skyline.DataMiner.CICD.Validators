namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CSharpCheckStaticMembers
{
    using System.Collections.Generic;

    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    using Skyline.DataMiner.CICD.CSharpAnalysis;
    using Skyline.DataMiner.CICD.CSharpAnalysis.Classes;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CSharpCheckStaticMembers, Category.QAction)]
    internal class CSharpCheckStaticMembers : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in context.EachQActionProject())
            {
                HashSet<string> entryPointClassNames = QActionStaticMemberHelper.GetEntryPointClassNames(qaction);

                foreach ((SyntaxTree syntaxTree, SemanticModel semanticModel) in projectData.EachQActionSyntaxTreesAndModels())
                {
                    Solution solution = projectData.Project.Solution;
                    QActionAnalyzer analyzer = new QActionAnalyzer(this, qaction, results, semanticModel, solution, entryPointClassNames);
                    RoslynVisitor parser = new RoslynVisitor(analyzer);

                    parser.Visit(syntaxTree.GetRoot());
                }
            }

            return results;
        }
    }

    internal class QActionAnalyzer : QActionAnalyzerBase
    {
        private readonly HashSet<string> entryPointClassNames;

        public QActionAnalyzer(IValidate test, IQActionsQAction qAction, List<IValidationResult> results, SemanticModel semanticModel, Solution solution, HashSet<string> entryPointClassNames)
            : base(test, results, qAction, semanticModel, solution)
        {
            this.entryPointClassNames = entryPointClassNames;
        }

        public override void CheckField(FieldClass field)
        {
            foreach (var member in QActionStaticMemberHelper.GetStaticFieldMembers(field, semanticModel))
            {
                if (QActionStaticMemberHelper.ContainsSLProtocolType(member.TypeSymbol, member.TypeSyntax))
                {
                    results.Add(Error.StaticSLProtocol(test, qAction, qAction, member.MemberName, member.ClassName, qAction.Id.RawValue).WithCSharp(member.LocationNode));
                    continue;
                }

                // 3.12.5 (CSharpCheckEntryPoints.StaticEntryPointWithStaticMembers) covers non-SLProtocol static members on static entry-point classes.
                if (IsStaticEntryPointClass(member.ContainingType, member.ClassName, field.SyntaxNode.Parent))
                {
                    continue;
                }

                if (member.IsReadOnly && QActionStaticMemberHelper.IsImmutableType(member.TypeSymbol))
                {
                    continue;
                }

                results.Add(Error.StaticMutableMember(test, qAction, qAction, member.MemberName, member.ClassName, qAction.Id.RawValue).WithCSharp(member.LocationNode));
            }
        }

        public override void CheckProperty(PropertyClass property)
        {
            if (!QActionStaticMemberHelper.TryGetStaticPropertyMember(property, semanticModel, out ITypeSymbol typeSymbol, out bool isGetterOnly, out INamedTypeSymbol containingType, out string className))
            {
                return;
            }

            if (QActionStaticMemberHelper.ContainsSLProtocolType(typeSymbol, property.SyntaxNode.Type))
            {
                results.Add(Error.StaticSLProtocol(test, qAction, qAction, property.Name, className, qAction.Id.RawValue).WithCSharp(property));
                return;
            }

            // 3.12.5 (CSharpCheckEntryPoints.StaticEntryPointWithStaticMembers) covers non-SLProtocol static members on static entry-point classes.
            if (IsStaticEntryPointClass(containingType, className, property.SyntaxNode.Parent))
            {
                return;
            }

            if (isGetterOnly && QActionStaticMemberHelper.IsImmutableType(typeSymbol))
            {
                return;
            }

            results.Add(Error.StaticMutableMember(test, qAction, qAction, property.Name, className, qAction.Id.RawValue).WithCSharp(property));
        }

        private bool IsStaticEntryPointClass(INamedTypeSymbol containingType, string className, SyntaxNode parentNode)
        {
            if (!entryPointClassNames.Contains(className))
            {
                return false;
            }

            if (containingType != null)
            {
                return containingType.TypeKind == TypeKind.Class && containingType.IsStatic;
            }

            return parentNode is ClassDeclarationSyntax classDecl && classDecl.Modifiers.Any(SyntaxKind.StaticKeyword);
        }
    }
}
