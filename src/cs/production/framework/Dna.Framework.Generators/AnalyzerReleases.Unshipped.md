; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DnaEntities0001 | bottlenoselabs.Dna.Entities | Error | EntityTypeGenerator: a type used as two kinds
DnaEntities0002 | bottlenoselabs.Dna.Entities | Error | EntityTypeGenerator: a tag or relationship with fields
DnaEntities0003 | bottlenoselabs.Dna.Entities | Error | EntityTypeGenerator: state that can't be compared
DnaEntities0004 | bottlenoselabs.Dna.Entities | Error | UsesOnlyArgumentsAnalyzer: a function that uses more than its arguments
