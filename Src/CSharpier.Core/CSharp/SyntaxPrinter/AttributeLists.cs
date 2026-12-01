using CSharpier.Core.CSharp.SyntaxPrinter.SyntaxNodePrinters;
using CSharpier.Core.DocTypes;
using CSharpier.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Core.CSharp.SyntaxPrinter;

internal static class AttributeLists
{
    public static Doc Print(
        SyntaxNode node,
        SyntaxList<AttributeListSyntax> attributeLists,
        CSharpPrintingContext context
    )
    {
        if (attributeLists.Count == 0)
        {
            return Doc.Null;
        }

        Doc separator = node
            is TypeParameterSyntax
                or ParameterSyntax
                or ParenthesizedLambdaExpressionSyntax
                or AccessorDeclarationSyntax
            ? Doc.Line
            : Doc.HardLine;

        var printedLists = Doc.Join(separator, attributeLists, AttributeList.Print, context);

        return node is ParameterSyntax or TypeParameterSyntax
            ? printedLists
            : Doc.Concat(printedLists, separator);
    }

    public static Doc PrintMember<TNode>(
        TNode node,
        SyntaxList<AttributeListSyntax> attributeLists,
        CSharpPrintingContext context,
        Func<TNode, CSharpPrintingContext, Doc> printDeclaration
    )
        where TNode : MemberDeclarationSyntax
    {
        if (attributeLists.Count == 0)
        {
            return printDeclaration(node, context);
        }

        var lastList = attributeLists.Last();
        var closeBracket = lastList.CloseBracketToken;
        var declarationStart = closeBracket.GetNextToken();
        if (
            node is not (FieldDeclarationSyntax or PropertyDeclarationSyntax)
            || closeBracket.TrailingTrivia.Any(o =>
                o.RawSyntaxKind() != SyntaxKind.WhitespaceTrivia
            )
            || declarationStart.LeadingTrivia.Any(o =>
                o.RawSyntaxKind() != SyntaxKind.WhitespaceTrivia
            )
        )
        {
            return Doc.Concat(
                Print(node, attributeLists, context),
                printDeclaration(node, context)
            );
        }

        using var docs = new DocListBuilder(attributeLists.Count * 2 - 1);
        for (var i = 0; i < attributeLists.Count - 1; i++)
        {
            docs.Add(AttributeList.Print(attributeLists[i], context), Doc.HardLine);
        }

        docs.Add(
            Doc.Group(
                AttributeList.Print(lastList, context),
                Doc.Line,
                printDeclaration(node, context)
            )
        );
        return Doc.Concat(docs);
    }
}
