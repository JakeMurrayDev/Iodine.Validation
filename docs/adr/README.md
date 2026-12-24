# Architecture Decision Records

| # | Decision |
|---|---|
| [0001](0001-rules-are-a-compile-time-spec.md) | Rules are a compile-time specification that never runs |
| [0002](0002-custom-checks-without-delegates.md) | Custom checks: method groups and inlined lambdas, no delegates (instance methods supported by 0042) |
| [0003](0003-sync-first-async-before-release.md) | Sync first; async before release |
| [0004](0004-validation-result-struct-and-union.md) | ValidationResult: zero-allocation struct, non-boxing union on .NET 11 |
| [0005](0005-sealed-instance-validators-and-di.md) | Sealed instance validators with compile-time DI registration (lifetime superseded by 0025) |
| [0006](0006-explicit-composition-shared-collector.md) | Explicit composition, auto-resolved children, one shared error collector (`ValidateInto` accessibility superseded by 0024) |
| [0007](0007-struct-errors-and-lazy-messages.md) | Struct errors referencing per-rule descriptors; lazy, localizable messages |
| [0008](0008-execution-modes-and-cascade.md) | Execution modes and cascade defaults |
| [0009](0009-severity.md) | Severity: Error, Warning, Info |
| [0010](0010-conditions-and-cross-property-rules.md) | Conditions precede rules; cross-property comparisons by selector |
| [0011](0011-include-and-typed-rule-sets.md) | Compile-time Include and typed rule sets |
| [0012](0012-packaging-and-integrations.md) | Dependency-free core; integrations lit up by references |
| [0013](0013-dataannotations-lowering.md) | Opt-in DataAnnotations lowering |
| [0014](0014-case-for-unions-and-hierarchies.md) | `Case<T>` for C# unions and class hierarchies |
| [0015](0015-validated-proof-type.md) | `Validated<T>` proof type |
| [0016](0016-rules-contract.md) | The Rules contract |
| [0017](0017-rule-methods-and-builtin-catalog.md) | `[Rule]` static methods; built-in catalog |
| [0018](0018-async-and-parallel.md) | Async validation and opt-in parallelism |
| [0019](0019-performance-guarantees.md) | Performance guarantees and enforcement |
| [0020](0020-error-shaping-and-path-naming.md) | Error shaping, path naming, attempted values |
| [0021](0021-protobuf-support.md) | Protobuf support |
| [0022](0022-project-layout-and-conventions.md) | Project layout, targets, licensing, versioning |
| [0023](0023-automated-guardrails-over-written-guidance.md) | Automated guardrails over written guidance |
| [0024](0024-public-validate-into-and-cross-assembly-composition.md) | Public `ValidateInto`; composition across assemblies |
| [0025](0025-core-validator-lifetime.md) | A core `ValidatorLifetime` enumeration for DI registration |
| [0026](0026-awesomeassertions-and-nsubstitute.md) | AwesomeAssertions for assertions, NSubstitute for mocking |
| [0027](0027-async-execution-model.md) | The async execution model: passes, gate, parallel scopes |
| [0028](0028-case-blocks-are-rule-sets.md) | Case blocks are rule sets of the case type |
| [0029](0029-dataannotations-lowering-details-and-key-selectors.md) | DataAnnotations lowering in detail; key-selector rule arguments |
| [0030](0030-protobuf-lowering-details.md) | Protobuf lowering: maps, presence, oneof and proto names |
| [0031](0031-aspnetcore-integration.md) | ASP.NET Core integration: M.E.V adapter, endpoint filter, problem shapes |
| [0033](0033-benchmark-comparisons-and-regression-gate.md) | Benchmark comparisons and the regression gate (failing CI on a slowdown superseded by 0041) |
| [0034](0034-creditcard-and-isenumname-rules.md) | CreditCard and IsEnumName rules |
| [0035](0035-grpc-integration.md) | gRPC integration: BadRequest details, RpcException, validating interceptor |
| [0036](0036-equality-on-public-structs.md) | Equality on public structs |
| [0037](0037-cached-messages-and-span-formatting.md) | Cached messages and span formatting |
| [0038](0038-allocation-free-path-lookups.md) | Allocation-free lookups by path |
| [0039](0039-generated-paths-and-withpath.md) | Generated path constants and `WithPath` |
| [0040](0040-blazor-integration.md) | Blazor integration: generated path resolution, `<Validator>` for EditForm and Headless `Form` |
| [0041](0041-report-only-benchmark-timing-on-ci.md) | Benchmark timing is report-only on hosted CI runners |
| [0042](0042-instance-rules.md) | Instance Rules and injected checks |
| [0043](0043-editform-submission.md) | Awaiting EditForm submissions and ordering field checks |
| [0044](0044-bounded-validation-verification.md) | Bounded verification of generated validators |

Format: Status, Date, Context (when needed), Decision, Alternatives considered, Consequences. Supersede rather than edit accepted ADRs once implementation begins.
