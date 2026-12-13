; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md


### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DNASTYLE0001 | bottlenoselabs.Dna.Style | Warning | ParameterLinesAnalyzer: parameters that should each be on their own line
DNAGAME0001 | bottlenoselabs.Dna.Game | Warning | ClassAnalyzer: a class that isn't static
DNAGAME0002 | bottlenoselabs.Dna.Game | Warning | ObjectAnalyzer: object or dynamic
DNAGAME0003 | bottlenoselabs.Dna.Game | Warning | StringAnalyzer: a C# string
DNAGAME0004 | bottlenoselabs.Dna.Game | Warning | ArrayAnalyzer: an array
DNAGAME0005 | bottlenoselabs.Dna.Game | Warning | CollectionAnalyzer: a collection on the garbage collector's heap
DNAGAME0006 | bottlenoselabs.Dna.Game | Warning | LinqAnalyzer: LINQ
DNAGAME0007 | bottlenoselabs.Dna.Game | Warning | DelegateAnalyzer: a delegate or a lambda
DNAGAME0008 | bottlenoselabs.Dna.Game | Warning | BoxingAnalyzer: boxing
DNAGAME0009 | bottlenoselabs.Dna.Game | Warning | StateMachineAnalyzer: async, await, an iterator or a task
DNAGAME0010 | bottlenoselabs.Dna.Game | Warning | ThrowAnalyzer: throw
DNAGAME0011 | bottlenoselabs.Dna.Game | Warning | NewAnalyzer: new of a reference type
DNAGAME0012 | bottlenoselabs.Dna.Game | Warning | LargeCopyAnalyzer: a copy of a struct too large for registers
DNAGAME0013 | bottlenoselabs.Dna.Game | Warning | FinallyAnalyzer: finally, using, lock, or foreach over a disposable enumerator
DNAGAME0014 | bottlenoselabs.Dna.Game | Warning | DisposableAnalyzer: a disposable type
DNAGAME0015 | bottlenoselabs.Dna.Game | Warning | ObjectEqualityAnalyzer: Equals(object), GetHashCode or HashCode
