; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
IODINE0001 | Iodine.Validation | Error | Validator must be partial
IODINE0002 | Iodine.Validation | Error | Validator must be sealed
IODINE0003 | Iodine.Validation | Error | Validator must derive from Validator<T>
IODINE0004 | Iodine.Validation | Error | Validator has no Rules method
IODINE0005 | Iodine.Validation | Error | Rules method has an invalid signature
IODINE0006 | Iodine.Validation | Error | Validator has more than one Rules method
IODINE0007 | Iodine.Validation | Info | Validated type has public setters
IODINE0010 | Iodine.Validation | Error | Statement not allowed in Rules
IODINE0011 | Iodine.Validation | Error | Expression is not a call on the rule set
IODINE0012 | Iodine.Validation | Error | Rule block must be a lambda
IODINE0013 | Iodine.Validation | Warning | Rule chain has no rules
IODINE0020 | Iodine.Validation | Error | Invalid selector
IODINE0030 | Iodine.Validation | Error | Unknown rule
IODINE0031 | Iodine.Validation | Error | Unsupported rule argument
IODINE0040 | Iodine.Validation | Error | Lambda must have an expression body
IODINE0041 | Iodine.Validation | Error | Lambda captures a variable
IODINE0042 | Iodine.Validation | Error | Invalid predicate
IODINE0043 | Iodine.Validation | Error | Condition must precede the rules of the chain
IODINE0044 | Iodine.Validation | Error | Modifier argument must be a constant
IODINE0045 | Iodine.Validation | Error | Modifier doesn't follow a rule
IODINE0050 | Iodine.Validation | Error | Invalid rule set
IODINE0060 | Iodine.Validation | Error | Type is not a validator
IODINE0061 | Iodine.Validation | Error | Validator validates a different type
IODINE0062 | Iodine.Validation | Error | Validator can't be resolved
IODINE0063 | Iodine.Validation | Error | Include cycle
IODINE0100 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0101 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0102 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0103 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0104 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0105 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0106 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0107 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0108 | Iodine.Validation | Error | RuleStubDiagnostics
IODINE0109 | Iodine.Validation | Error | MustAsync check isn't async
IODINE0110 | Iodine.Validation | Error | Must check is async
IODINE0111 | Iodine.Validation | Error | Statement not allowed in a parallel block
IODINE0112 | Iodine.Validation | Warning | Parallel execution has no async rules
IODINE0113 | Iodine.Validation | Error | InParallel requires RuleForEach
IODINE0114 | Iodine.Validation | Error | InParallel needs a positive constant
IODINE0115 | Iodine.Validation | Warning | EvenIfInvalid on a chain without async rules
IODINE0116 | Iodine.Validation | Info | Parallel async rules may share a database context
IODINE0117 | Iodine.Validation | Error | Object-level rules can't be async
