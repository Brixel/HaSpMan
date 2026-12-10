using AutoMapper;

using FluentAssertions;

using Queries.Members;
using Queries.Members.ViewModels;

using Types;

using Web.MapperProfiles;
using Web.Models;

using Xunit;

namespace Web.Test.Mappings;

public class MemberMappingTests
{
    private readonly IMapper _mapper = TestMapper.Create();

    private static MemberForm ValidForm() => new()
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
    public void It_should_map_a_member_detail_to_a_member_form()
    {
        var memberDetail = new MemberDetail(
            Guid.NewGuid(),
            "Jane",
            "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            "jane@example.com",
            "+3212345678",
            20,
            new DateTimeOffset(new DateTime(2024, 8, 31, 23, 59, 59)));

        var form = _mapper.Map<MemberForm>(memberDetail);

        form.FirstName.Should().Be("Jane");
        form.LastName.Should().Be("Doe");
        form.Street.Should().Be("Main Street");
        form.City.Should().Be("Antwerp");
        form.Country.Should().Be("Belgium");
        form.ZipCode.Should().Be("2000");
        form.HouseNumber.Should().Be("1A");
        form.Email.Should().Be("jane@example.com");
        form.PhoneNumber.Should().Be("+3212345678");
        form.MembershipFee.Should().Be(20);
        form.MembershipExpiryDate.Should().Be(new DateTime(2024, 8, 31, 23, 59, 59));
    }

    [Fact]
    public void It_should_map_a_member_form_to_an_address()
    {
        var form = ValidForm();

        var address = _mapper.Map<Address>(form);

        address.Street.Should().Be("Main Street");
        address.City.Should().Be("Antwerp");
        address.Country.Should().Be("Belgium");
        address.ZipCode.Should().Be("2000");
        address.HouseNumber.Should().Be("1A");
    }

    [Fact]
    public void It_should_map_an_address_to_a_member_form_without_touching_other_fields()
    {
        var mapped = _mapper.Map<MemberForm>(new Address("Other Street", "Ghent", "Belgium", "9000", "2B"));

        mapped.Street.Should().Be("Other Street");
        mapped.City.Should().Be("Ghent");
        mapped.Country.Should().Be("Belgium");
        mapped.ZipCode.Should().Be("9000");
        mapped.HouseNumber.Should().Be("2B");
        mapped.FirstName.Should().BeNull();
        mapped.LastName.Should().BeNull();
        mapped.Email.Should().BeNull();
        mapped.PhoneNumber.Should().BeNull();
        mapped.MembershipFee.Should().Be(0);
        mapped.MembershipExpiryDate.Should().BeNull();
    }

    [Fact]
    public void It_should_map_a_member_form_to_a_member_exists_query_with_the_excluded_id()
    {
        var form = ValidForm();
        var excludeId = Guid.NewGuid();

        var query = _mapper.Map<MemberForm, MemberExistsByNameAndAddressQuery>(
            form,
            options => options.Items[MemberProfileItems.MemberId] = excludeId);

        query.FirstName.Should().Be("Jane");
        query.LastName.Should().Be("Doe");
        query.Street.Should().Be("Main Street");
        query.City.Should().Be("Antwerp");
        query.Country.Should().Be("Belgium");
        query.ZipCode.Should().Be("2000");
        query.HouseNumber.Should().Be("1A");
        query.ExcludeId.Should().Be(excludeId);
    }
}
