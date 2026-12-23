; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md


### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DnaReadability0001 | bottlenoselabs.Dna.Readability | Warning | ParameterLinesAnalyzer: parameters that should each be on their own line
DnaReadability0002 | bottlenoselabs.Dna.Readability | Warning | MemberLinesAnalyzer: properties of a new object that should each be on their own line
DnaReadability0003 | bottlenoselabs.Dna.Readability | Warning | ObjectArgumentAnalyzer: an object made inside a call
DnaPlatform0001 | bottlenoselabs.Dna.Platform | Warning | PlatformFileAnalyzer: a method, property or constructor in a platform's file that doesn't say which platform it's for
DnaPlatform0002 | bottlenoselabs.Dna.Platform | Warning | NativeFunctionAnalyzer: a native function that's declared outside Bedrock, tests and scripts
DnaPlatform0003 | bottlenoselabs.Dna.Platform | Warning | BedrockCallAnalyzer: a use of the operating system or a driver from a module that doesn't wrap it
DnaGame0001 | bottlenoselabs.Dna.Game | Warning | ClassAnalyzer: a class that isn't static
DnaGame0002 | bottlenoselabs.Dna.Game | Warning | ObjectAnalyzer: object or dynamic
DnaGame0003 | bottlenoselabs.Dna.Game | Warning | StringAnalyzer: a C# string
DnaGame0004 | bottlenoselabs.Dna.Game | Warning | ArrayAnalyzer: an array
DnaGame0005 | bottlenoselabs.Dna.Game | Warning | CollectionAnalyzer: a collection on the garbage collector's heap
DnaGame0006 | bottlenoselabs.Dna.Game | Warning | LinqAnalyzer: LINQ
DnaGame0007 | bottlenoselabs.Dna.Game | Warning | DelegateAnalyzer: a delegate or a lambda
DnaGame0008 | bottlenoselabs.Dna.Game | Warning | BoxingAnalyzer: boxing
DnaGame0009 | bottlenoselabs.Dna.Game | Warning | StateMachineAnalyzer: async, await, an iterator or a task
DnaGame0010 | bottlenoselabs.Dna.Game | Warning | ThrowAnalyzer: throw
DnaGame0011 | bottlenoselabs.Dna.Game | Warning | NewAnalyzer: new of a reference type
DnaGame0012 | bottlenoselabs.Dna.Game | Warning | LargeCopyAnalyzer: a copy of a struct too large for registers
DnaGame0013 | bottlenoselabs.Dna.Game | Warning | FinallyAnalyzer: finally, using, lock, or foreach over a disposable enumerator
DnaGame0014 | bottlenoselabs.Dna.Game | Warning | DisposableAnalyzer: a disposable type
DnaGame0015 | bottlenoselabs.Dna.Game | Warning | ObjectEqualityAnalyzer: Equals(object), GetHashCode or HashCode
DnaGame0016 | bottlenoselabs.Dna.Game | Warning | MathFunctionAnalyzer: a math function from the C library
DnaGame0017 | bottlenoselabs.Dna.Game | Warning | NumericsAnalyzer: a vector or matrix type from System.Numerics
DnaGame0018 | bottlenoselabs.Dna.Game | Warning | LargeStaticFieldAnalyzer: a static field of more than 64 bytes
DnaGame0019 | bottlenoselabs.Dna.Game | Warning | PluginStaticFieldAnalyzer: a static field that can change, in a plugin
