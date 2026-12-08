using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks.Rules;

[MemoryDiagnoser]
public partial class StringRuleBenchmarks
{
    private readonly string _email = "someone@example.com";
    private readonly string _sku = "AB-1234";
    private readonly string _url = "https://example.com/products?id=42";
    private readonly string _phone = "+44 (20) 7946-0000 ext. 12";
    private readonly string _base64 = "SW9kaW5lLlZhbGlkYXRpb24=";

    [Benchmark]
    public bool Length() => StringRules.Length(_email, 1, 100);

    [Benchmark]
    public bool MinimumLength() => StringRules.MinimumLength(_email, 3);

    [Benchmark]
    public bool MaximumLength() => StringRules.MaximumLength(_email, 100);

    [Benchmark]
    public bool Matches() => StringRules.Matches(_sku, SkuPattern());

    [Benchmark]
    public bool EmailAddress() => StringRules.EmailAddress(_email);

    [Benchmark]
    public bool Url() => StringRules.Url(_url);

    [Benchmark]
    public bool Phone() => StringRules.Phone(_phone);

    [Benchmark]
    public bool CreditCard() => StringRules.CreditCard("4111 1111 1111 1111");

    [Benchmark]
    public bool Base64String() => StringRules.Base64String(_base64);

    [Benchmark]
    public bool StartsWith() => StringRules.StartsWith(_email, "some");

    [Benchmark]
    public bool EndsWith() => StringRules.EndsWith(_email, ".com");

    [Benchmark]
    public bool Contains() => StringRules.Contains(_email, "@example");

    [GeneratedRegex("^[A-Z]{2}-[0-9]{4}$")]
    private static partial Regex SkuPattern();
}
