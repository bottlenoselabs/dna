; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md


### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DnaReadability0001 | bottlenoselabs.Dna.Readability | Warning | ParameterLinesAnalyzer: parameters that should each be on their own line
DnaReadability0002 | bottlenoselabs.Dna.Readability | Warning | MemberLinesAnalyzer: properties of a new object that should each be on their own line
DnaReadability0003 | bottlenoselabs.Dna.Readability | Warning | ObjectArgumentAnalyzer: an object made inside a call
DnaReadability0004 | bottlenoselabs.Dna.Readability | Warning | LoopCallsAnalyzer: a foreach with several calls
DnaPlatform0001 | bottlenoselabs.Dna.Platform | Warning | PlatformFileAnalyzer: a method, property or constructor in a platform's file that doesn't say which platform it's for
DnaPlatform0002 | bottlenoselabs.Dna.Platform | Warning | NativeFunctionAnalyzer: a native function that's declared outside Dna.Native, tests and scripts
DnaPlatform0003 | bottlenoselabs.Dna.Platform | Warning | NativeCallAnalyzer: a use of the operating system or a driver from a module that doesn't wrap it
DnaTesting0001 | bottlenoselabs.Dna.Testing | Warning | TestNameAnalyzer: a test whose name doesn't say Given, When and Then
DnaTesting0002 | bottlenoselabs.Dna.Testing | Warning | CollectionDefinitionAnalyzer: a collection of tests that runs at the same time as others
DnaZeroCSharp0001 | bottlenoselabs.Dna.ZeroCSharp | Warning | ReturnedFunctionPointerAnalyzer: a method that returns a managed function pointer
DnaZeroCSharp0002 | bottlenoselabs.Dna.ZeroCSharp | Warning | ThreadStaticFieldAnalyzer: a [ThreadStatic] field used in a function that can be inlined
