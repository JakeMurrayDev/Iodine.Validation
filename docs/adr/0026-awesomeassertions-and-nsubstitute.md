# 0026. AwesomeAssertions for assertions, NSubstitute for mocking

- Status: Accepted
- Date: 2026-12-06

## Decision

- Tests assert with **AwesomeAssertions** (`value.Should()…`, Apache-2.0, the community fork of FluentAssertions 7 that stays free to use). `Xunit.Assert` is a banned API in every test project (`tests/BannedSymbols.Tests.txt`, `RS0030`).
- Allocation checks keep the in-repo `AllocationAssert` helper: the measured delegate must not include assertion code.
- When a test needs a test double, it uses **NSubstitute** together with `NSubstitute.Analyzers.CSharp`. Hand-written fakes are still preferred when they're simpler.
- A policy test fails if a test or benchmark project references another assertion or mocking library (FluentAssertions, Shouldly, NFluent, Moq, FakeItEasy, JustMock), or NSubstitute without its analyzer.
- xUnit v3 stays the test framework.

## Alternatives considered

- **xUnit `Assert` only.** Works, but failure messages are poorer for collections and object graphs, and the user chose AwesomeAssertions.
- **FluentAssertions 8.** Commercial license for non-open-source use.

## Consequences

- Test projects take AwesomeAssertions as a dependency; shipped packages don't (tests reference only `src`, ADR 0023).
