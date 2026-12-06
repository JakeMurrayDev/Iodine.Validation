using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Iodine.Validation.AspNetCore.Tests;

public class RegistrationTests
{
    [Fact]
    public void Registering_twice_adds_one_resolver_ahead_of_the_others()
    {
        using ServiceProvider services = new ServiceCollection()
            .AddIodineValidators()
            .AddValidation()
            .AddIodineValidators()
            .AddIodineValidation()
            .BuildServiceProvider();

        IList<IValidatableInfoResolver> resolvers = services.GetRequiredService<IOptions<ValidationOptions>>().Value.Resolvers;

        resolvers.Count(r => r.GetType().Assembly == typeof(IodineValidationOptions).Assembly).Should().Be(1);
        resolvers[0].GetType().Assembly.Should().BeSameAs(typeof(IodineValidationOptions).Assembly);
    }

    [Fact]
    public void Resolver_answers_only_for_types_with_a_validator()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidators().BuildServiceProvider();
        ValidationOptions options = services.GetRequiredService<IOptions<ValidationOptions>>().Value;

        options.TryGetValidatableTypeInfo(typeof(Order), out IValidatableTypeInfo? order).Should().BeTrue();
        order.Should().NotBeNull();
        options.TryGetValidatableTypeInfo(typeof(Contact), out _).Should().BeFalse();
    }

    [Fact]
    public void Hand_written_validators_can_opt_in()
    {
        using ServiceProvider services = new ServiceCollection()
            .AddSingleton<IValidator<Contact>, ContactValidator>()
            .AddIodineValidatable<Contact>()
            .BuildServiceProvider();
        var context = new ValidateContext { ServiceProvider = services, ValidationOptions = services.GetRequiredService<IOptions<ValidationOptions>>().Value };

        context.ValidationOptions.TryGetValidatableTypeInfo(typeof(Contact), out IValidatableTypeInfo? info).Should().BeTrue();
        info!.Validate(new Contact(), context);

        context.ValidationErrors.Should().ContainKey("Name");
    }

    [Fact]
    public void Nested_paths_are_prefixed_with_the_current_validation_path()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidators().BuildServiceProvider();
        var context = new ValidateContext
        {
            ServiceProvider = services,
            ValidationOptions = services.GetRequiredService<IOptions<ValidationOptions>>().Value,
            CurrentValidationPath = "Orders[1]",
        };

        context.ValidationOptions.TryGetValidatableTypeInfo(typeof(Order), out IValidatableTypeInfo? info).Should().BeTrue();
        info!.Validate(new Order("", new Address("London", null), [new OrderLine("", 1)], null), context);

        context.ValidationErrors!.Keys.Should().BeEquivalentTo("Orders[1].Customer", "Orders[1].Lines[0].Sku");
    }

    [Fact]
    public void Missing_validator_fails_loudly()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidatable<Contact>().BuildServiceProvider();
        var context = new ValidateContext { ServiceProvider = services, ValidationOptions = services.GetRequiredService<IOptions<ValidationOptions>>().Value };
        context.ValidationOptions.TryGetValidatableTypeInfo(typeof(Contact), out IValidatableTypeInfo? info).Should().BeTrue();

        Action act = () => info!.Validate(new Contact(), context);

        act.Should().Throw<InvalidOperationException>().WithMessage("*IValidator<*Contact>*AddIodineValidators*");
    }

    private sealed class ContactValidator : IValidator<Contact>
    {
        private static readonly RuleDescriptor Required = new("NotEmpty", "Name", "Name", "{DisplayName} is required.", Severity.Error, [], [], null);

        public ValidationResult Validate(in Contact value)
        {
            var collector = new ErrorCollector();
            if (string.IsNullOrEmpty(value.Name))
            {
                collector.Add("Name", Required);
            }

            return collector.ToResult();
        }

        public bool IsValid(in Contact value) => !string.IsNullOrEmpty(value.Name);

        public bool TryValidate(in Contact value, out Validated<Contact> validated, out ValidationResult result)
        {
            validated = default;
            result = Validate(value);
            return false;
        }
    }
}
