using System.ComponentModel.DataAnnotations;

using FluentAssertions;

using Queries.Members.Handlers.AutocompleteMember;

using Types;

using Web.Validators;

using Xunit;

namespace Web.Test;

public class ModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    public class MemberFormTests
    {
        private static Web.Models.MemberForm ValidForm() => new()
        {
            FirstName = "Jane",
            LastName = "Doe",
            Street = "Main Street",
            City = "Antwerp",
            Country = "Belgium",
            ZipCode = "2000",
            HouseNumber = "1A",
            Email = "jane@example.com",
            MembershipFee = 20
        };

        [Fact]
        public void It_should_be_valid_when_fully_filled_in()
        {
            Validate(ValidForm()).Should().BeEmpty();
        }

        [Fact]
        public void It_should_be_valid_with_a_phone_number_instead_of_an_email()
        {
            var form = ValidForm();
            form.Email = null;
            form.PhoneNumber = "+3212345678";

            Validate(form).Should().BeEmpty();
        }

        [Fact]
        public void It_should_be_invalid_when_the_first_name_is_missing()
        {
            var form = ValidForm();
            form.FirstName = null;

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.MemberForm.FirstName)));
        }

        [Fact]
        public void It_should_be_invalid_when_neither_email_nor_phone_number_is_provided()
        {
            var form = ValidForm();
            form.Email = null;
            form.PhoneNumber = null;

            var results = Validate(form);

            results.Should().OnlyContain(r =>
                r.ErrorMessage == "Either email or phone number is required");
        }

        [Fact]
        public void It_should_be_invalid_when_the_email_address_is_malformed()
        {
            var form = ValidForm();
            form.Email = "not-an-email";

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.MemberForm.Email)));
        }

        [Fact]
        public void It_should_be_invalid_when_the_membership_fee_is_out_of_range()
        {
            var form = ValidForm();
            form.MembershipFee = 501;

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.MemberForm.MembershipFee)));
        }

        [Fact]
        public void It_should_normalize_an_empty_email_to_null()
        {
            var form = ValidForm();
            form.PhoneNumber = "+3212345678";

            form.Email = "";

            form.Email.Should().BeNull();
        }
    }

    public class BankAccountFormTests
    {
        [Theory]
        [InlineData("BE68539007547034")]
        [InlineData("BE71 0961 8136 8797")]
        [InlineData("NL91ABNA0417164300")]
        public void It_should_accept_valid_iban_formats(string accountNumber)
        {
            var form = new Web.Models.BankAccountForm { Name = "Main account", AccountNumber = accountNumber };

            Validate(form).Should().BeEmpty();
        }

        [Theory]
        [InlineData("BE12")]
        [InlineData("not-an-iban")]
        [InlineData("be68 5390 0754 7034")]
        public void It_should_reject_invalid_iban_formats(string accountNumber)
        {
            var form = new Web.Models.BankAccountForm { Name = "Main account", AccountNumber = accountNumber };

            var results = Validate(form);

            results.Should().Contain(r =>
                r.ErrorMessage == "Please enter a valid IBAN."
                && r.MemberNames.Contains(nameof(Web.Models.BankAccountForm.AccountNumber)));
        }

        [Fact]
        public void It_should_reject_an_empty_account_number_as_required()
        {
            var form = new Web.Models.BankAccountForm { Name = "Main account", AccountNumber = "" };

            var results = Validate(form);

            results.Should().Contain(r =>
                r.MemberNames.Contains(nameof(Web.Models.BankAccountForm.AccountNumber)));
        }

        [Fact]
        public void It_should_be_invalid_when_the_name_is_missing()
        {
            var form = new Web.Models.BankAccountForm { Name = "", AccountNumber = "BE68539007547034" };

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.BankAccountForm.Name)));
        }
    }

    public class TransactionFormTests
    {
        // Note: the nested form types are validated by Blazor's
        // ObjectGraphDataAnnotationsValidator through [ValidateComplexType];
        // System.ComponentModel.DataAnnotations.Validator does not recurse into
        // them, so their rules are tested directly below.

        private static Web.Models.TransactionForm ValidForm() => new()
        {
            Counterparty = new AutocompleteCounterparty("ACME Corp", null),
            BankAccountId = Guid.NewGuid(),
            ReceivedDateTime = new DateTime(2024, 10, 1),
            Description = "A description",
            FinancialYearId = Guid.NewGuid(),
            TransactionTypeAmounts = new List<Web.Models.TransactionTypeAmountForm>
            {
                new(TransactionType.DebitDonation, 10m)
            }
        };

        [Fact]
        public void It_should_be_valid_when_fully_filled_in()
        {
            Validate(ValidForm()).Should().BeEmpty();
        }

        [Fact]
        public void It_should_be_invalid_when_required_fields_are_missing()
        {
            var form = new Web.Models.TransactionForm();

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.TransactionForm.BankAccountId)));
            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.TransactionForm.ReceivedDateTime)));
            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.TransactionForm.Description)));
            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.TransactionForm.FinancialYearId)));
        }

        [Fact]
        public void It_should_be_invalid_when_the_description_is_too_long()
        {
            var form = ValidForm();
            form.Description = new string('a', 1001);

            var results = Validate(form);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(Web.Models.TransactionForm.Description)));
        }
    }

    public class TransactionTypeAmountFormTests
    {
        [Fact]
        public void It_should_be_valid_when_the_type_and_amount_are_set()
        {
            var form = new Web.Models.TransactionTypeAmountForm(TransactionType.DebitDonation, 10m);

            Validate(form).Should().BeEmpty();
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0.0)]
        [InlineData(-1.0)]
        [InlineData(10000001.0)]
        public void It_should_reject_amounts_out_of_range(double? amount)
        {
            var form = new Web.Models.TransactionTypeAmountForm(TransactionType.DebitDonation, (decimal?)amount);

            var results = Validate(form);

            results.Should().Contain(r =>
                r.MemberNames.Contains(nameof(Web.Models.TransactionTypeAmountForm.Amount)));
        }

        [Fact]
        public void It_should_reject_a_missing_transaction_type()
        {
            var form = new Web.Models.TransactionTypeAmountForm(TransactionType.DebitDonation, 10m)
            {
                TransactionType = null
            };

            var results = Validate(form);

            results.Should().Contain(r =>
                r.MemberNames.Contains(nameof(Web.Models.TransactionTypeAmountForm.TransactionType)));
        }
    }

    public class AutocompleteCounterpartyTests
    {
        [Fact]
        public void It_should_be_valid_with_a_name()
        {
            var counterparty = new AutocompleteCounterparty("ACME Corp", Guid.NewGuid());

            Validate(counterparty).Should().BeEmpty();
        }

        [Fact]
        public void It_should_require_a_name()
        {
            var counterparty = new AutocompleteCounterparty(string.Empty, null);

            var results = Validate(counterparty);

            results.Should().Contain(r => r.MemberNames.Contains(nameof(AutocompleteCounterparty.Name)));
        }
    }

    public class RequiredIfStringIsNullOrWhitespaceTests
    {
        private class TestModel
        {
            [RequiredIfStringIsNullOrWhitespace(
                nameof(Other), ErrorMessage = "Value is required when Other is empty")]
            public string? Value { get; set; }

            public string? Other { get; set; }
        }

        [Fact]
        public void It_should_be_invalid_when_both_the_value_and_the_dependant_property_are_empty()
        {
            var model = new TestModel();

            var results = Validate(model);

            results.Should().ContainSingle(r =>
                r.ErrorMessage == "Value is required when Other is empty");
        }

        [Theory]
        [InlineData("something", null)]
        [InlineData(null, "something")]
        [InlineData("something", "something")]
        public void It_should_be_valid_when_either_the_value_or_the_dependant_property_is_set(
            string? value, string? other)
        {
            var model = new TestModel { Value = value, Other = other };

            Validate(model).Should().BeEmpty();
        }
    }
}
