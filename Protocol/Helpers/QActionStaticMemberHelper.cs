namespace Skyline.DataMiner.CICD.Validators.Protocol.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    using Skyline.DataMiner.CICD.CSharpAnalysis.Classes;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;

    internal static class QActionStaticMemberHelper
    {
        private static readonly HashSet<string> ImmutableBclTypeNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.DateTime",
            "System.DateTimeOffset",
            "System.TimeSpan",
            "System.Guid",
            "System.Version",
            "System.Uri",
            "System.Type",
            "System.Reflection.Assembly",
            "System.Text.RegularExpressions.Regex",
            "System.Globalization.CultureInfo",
            "System.Text.Encoding",
            "System.TimeZoneInfo",
            "System.DBNull",
            "System.DateOnly",
            "System.TimeOnly",
        };

        public static HashSet<string> GetEntryPointClassNames(IQActionsQAction qAction)
        {
            HashSet<string> entryPointClassNames = new HashSet<string>(StringComparer.Ordinal);
            if (qAction?.Triggers == null)
            {
                return entryPointClassNames;
            }

            IReadOnlyList<QActionEntryPoints.EntryPoint> entryPoints = qAction.GetEntryPoints().EntryPoints;
            foreach (QActionEntryPoints.EntryPoint entryPoint in entryPoints)
            {
                entryPointClassNames.Add(entryPoint.GetClassNameOrDefault());
            }

            return entryPointClassNames;
        }

        public static bool IsStaticClass(ClassClass classClass, SemanticModel semanticModel)
        {
            if (classClass == null)
            {
                return false;
            }

            if (classClass.IsStatic)
            {
                return true;
            }

            if (semanticModel != null && classClass.SyntaxNode != null)
            {
                INamedTypeSymbol typeSymbol = semanticModel.GetDeclaredSymbol(classClass.SyntaxNode);
                return typeSymbol?.IsStatic == true;
            }

            return false;
        }

        public static IEnumerable<(string MemberName, ITypeSymbol TypeSymbol, bool IsReadOnly, SyntaxNode LocationNode, TypeSyntax TypeSyntax, INamedTypeSymbol ContainingType, string ClassName)>
            GetStaticFieldMembers(FieldClass field, SemanticModel semanticModel)
        {
            if (field?.SyntaxNode?.Declaration == null)
            {
                yield break;
            }

            FieldDeclarationSyntax fieldSyntax = field.SyntaxNode;
            if (fieldSyntax.Modifiers.Any(SyntaxKind.ConstKeyword))
            {
                yield break;
            }

            bool isStaticSyntax = field.IsStatic || fieldSyntax.Modifiers.Any(SyntaxKind.StaticKeyword);
            if (!isStaticSyntax)
            {
                yield break;
            }

            bool isReadOnlySyntax = field.IsReadOnly || fieldSyntax.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
            TypeSyntax typeSyntax = fieldSyntax.Declaration.Type;
            SeparatedSyntaxList<VariableDeclaratorSyntax> variables = fieldSyntax.Declaration.Variables;

            TypeDeclarationSyntax typeDecl = fieldSyntax.Parent as TypeDeclarationSyntax;
            INamedTypeSymbol parentTypeSymbol = typeDecl != null && semanticModel != null
                ? semanticModel.GetDeclaredSymbol(typeDecl)
                : null;

            foreach (VariableDeclaratorSyntax variable in variables)
            {
                string memberName = variable.Identifier.ValueText;
                if (String.IsNullOrEmpty(memberName))
                {
                    continue;
                }

                IFieldSymbol fieldSymbol = semanticModel?.GetDeclaredSymbol(variable) as IFieldSymbol;
                if (fieldSymbol != null && (fieldSymbol.IsConst || !fieldSymbol.IsStatic))
                {
                    continue;
                }

                bool isReadOnly = isReadOnlySyntax || (fieldSymbol?.IsReadOnly == true);
                ITypeSymbol typeSymbol = fieldSymbol?.Type ?? (typeSyntax != null && semanticModel != null ? semanticModel.GetTypeInfo(typeSyntax).Type : null);
                SyntaxNode locationNode = variables.Count == 1 ? (SyntaxNode)fieldSyntax : variable;
                INamedTypeSymbol containingType = fieldSymbol?.ContainingType ?? parentTypeSymbol;
                string className = containingType?.Name ?? typeDecl?.Identifier.ValueText;

                yield return (memberName, typeSymbol, isReadOnly, locationNode, typeSyntax, containingType, className);
            }
        }

        public static bool TryGetStaticPropertyMember(
            PropertyClass property,
            SemanticModel semanticModel,
            out ITypeSymbol typeSymbol,
            out bool isGetterOnly,
            out INamedTypeSymbol containingType,
            out string className)
        {
            typeSymbol = null;
            isGetterOnly = false;
            containingType = null;
            className = null;

            if (property?.SyntaxNode == null)
            {
                return false;
            }

            PropertyDeclarationSyntax propertySyntax = property.SyntaxNode;
            IPropertySymbol propertySymbol = semanticModel?.GetDeclaredSymbol(propertySyntax);

            bool isStatic = property.IsStatic || propertySyntax.Modifiers.Any(SyntaxKind.StaticKeyword) || (propertySymbol?.IsStatic == true);
            if (!isStatic)
            {
                return false;
            }

            TypeDeclarationSyntax typeDecl = propertySyntax.Parent as TypeDeclarationSyntax;
            INamedTypeSymbol parentTypeSymbol = typeDecl != null && semanticModel != null
                ? semanticModel.GetDeclaredSymbol(typeDecl)
                : null;

            containingType = propertySymbol?.ContainingType ?? parentTypeSymbol;
            className = containingType?.Name ?? typeDecl?.Identifier.ValueText;

            typeSymbol = propertySymbol?.Type ?? (propertySyntax.Type != null && semanticModel != null ? semanticModel.GetTypeInfo(propertySyntax.Type).Type : null);

            isGetterOnly = propertySymbol != null
                ? propertySymbol.SetMethod == null
                : !property.IsSetter && !HasSetOrInitAccessor(propertySyntax);

            return !String.IsNullOrEmpty(property.Name) && !String.IsNullOrEmpty(className);
        }

        public static bool HasSetOrInitAccessor(PropertyDeclarationSyntax propertySyntax)
        {
            if (propertySyntax?.AccessorList == null)
            {
                return false;
            }

            foreach (AccessorDeclarationSyntax accessor in propertySyntax.AccessorList.Accessors)
            {
                if (accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool ContainsSLProtocolType(ITypeSymbol typeSymbol, TypeSyntax fallbackTypeSyntax = null)
        {
            if (typeSymbol != null)
            {
                HashSet<ITypeSymbol> visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
                if (ContainsSLProtocolTypeCore(typeSymbol, visited))
                {
                    return true;
                }
            }

            if (typeSymbol == null && fallbackTypeSyntax != null)
            {
                return fallbackTypeSyntax.DescendantNodesAndSelf()
                    .OfType<IdentifierNameSyntax>()
                    .Any(id => IsSLProtocolShortName(id.Identifier.ValueText));
            }

            return false;
        }

        public static bool IsImmutableType(ITypeSymbol typeSymbol)
        {
            if (typeSymbol == null || ContainsSLProtocolType(typeSymbol))
            {
                return false;
            }

            HashSet<ITypeSymbol> visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
            return IsImmutableTypeCore(typeSymbol, visited);
        }

        private static bool ContainsSLProtocolTypeCore(ITypeSymbol typeSymbol, HashSet<ITypeSymbol> visited)
        {
            if (typeSymbol == null || !visited.Add(typeSymbol))
            {
                return false;
            }

            if (typeSymbol is IArrayTypeSymbol arrayType)
            {
                return ContainsSLProtocolTypeCore(arrayType.ElementType, visited);
            }

            if (typeSymbol is IPointerTypeSymbol pointerType)
            {
                return ContainsSLProtocolTypeCore(pointerType.PointedAtType, visited);
            }

            if (typeSymbol.TypeKind == TypeKind.Error)
            {
                if (IsSLProtocolShortName(typeSymbol.Name))
                {
                    return true;
                }

                if (typeSymbol is INamedTypeSymbol errorNamedType)
                {
                    foreach (ITypeSymbol typeArg in errorNamedType.TypeArguments)
                    {
                        if (ContainsSLProtocolTypeCore(typeArg, visited))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            if (typeSymbol is INamedTypeSymbol namedType)
            {
                if (IsDirectSLProtocolType(namedType))
                {
                    return true;
                }

                foreach (INamedTypeSymbol iface in namedType.AllInterfaces)
                {
                    if (IsDirectSLProtocolType(iface))
                    {
                        return true;
                    }
                }

                foreach (ITypeSymbol typeArg in namedType.TypeArguments)
                {
                    if (ContainsSLProtocolTypeCore(typeArg, visited))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsDirectSLProtocolType(INamedTypeSymbol typeSymbol)
        {
            if (typeSymbol == null || !IsSLProtocolShortName(typeSymbol.Name))
            {
                return false;
            }

            string ns = typeSymbol.ContainingNamespace?.ToDisplayString();
            return String.Equals(ns, "Skyline.DataMiner.Scripting", StringComparison.Ordinal);
        }

        private static bool IsSLProtocolShortName(string name)
        {
            return String.Equals(name, "SLProtocol", StringComparison.Ordinal) ||
                   String.Equals(name, "SLProtocolExt", StringComparison.Ordinal);
        }

        private static bool IsImmutableTypeCore(ITypeSymbol typeSymbol, HashSet<ITypeSymbol> visited)
        {
            if (typeSymbol == null || !visited.Add(typeSymbol))
            {
                return false;
            }

            if (typeSymbol.TypeKind == TypeKind.Error ||
                typeSymbol.TypeKind == TypeKind.Dynamic ||
                typeSymbol.TypeKind == TypeKind.Array ||
                typeSymbol.TypeKind == TypeKind.Pointer ||
                typeSymbol.TypeKind == TypeKind.TypeParameter)
            {
                return false;
            }

            if (typeSymbol.TypeKind == TypeKind.Enum)
            {
                return true;
            }

            switch (typeSymbol.SpecialType)
            {
                case SpecialType.System_Boolean:
                case SpecialType.System_Byte:
                case SpecialType.System_SByte:
                case SpecialType.System_Char:
                case SpecialType.System_Int16:
                case SpecialType.System_UInt16:
                case SpecialType.System_Int32:
                case SpecialType.System_UInt32:
                case SpecialType.System_Int64:
                case SpecialType.System_UInt64:
                case SpecialType.System_Single:
                case SpecialType.System_Double:
                case SpecialType.System_Decimal:
                case SpecialType.System_String:
                case SpecialType.System_IntPtr:
                case SpecialType.System_UIntPtr:
                case SpecialType.System_DateTime:
                    return true;
            }

            if (typeSymbol is INamedTypeSymbol namedType)
            {
                if (namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                    namedType.TypeArguments.Length == 1)
                {
                    return IsImmutableTypeCore(namedType.TypeArguments[0], visited);
                }

                if (namedType.ContainingType == null)
                {
                    string ns = namedType.ContainingNamespace?.IsGlobalNamespace == true
                        ? String.Empty
                        : namedType.ContainingNamespace?.ToDisplayString() ?? String.Empty;

                    string fullName = String.IsNullOrEmpty(ns) ? namedType.Name : $"{ns}.{namedType.Name}";
                    if (ImmutableBclTypeNames.Contains(fullName))
                    {
                        return true;
                    }

                    if (String.Equals(ns, "System.Collections.Immutable", StringComparison.Ordinal) &&
                        namedType.IsGenericType &&
                        namedType.TypeArguments.Length > 0)
                    {
                        return namedType.TypeArguments.All(t => IsImmutableTypeCore(t, visited));
                    }
                }
            }

            return false;
        }
    }
}
