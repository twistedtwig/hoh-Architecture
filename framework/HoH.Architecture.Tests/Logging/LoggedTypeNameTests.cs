using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.Tests.Fakes;
using Shouldly;

namespace HoH.Architecture.Tests.Logging;

public class LoggedTypeNameTests
{
    [TestCase(typeof(RegisterUserCommand))]
    [TestCase(typeof(List<RegisterUserCommand>))]
    [TestCase(typeof(Dictionary<string, LoginCommand>))]
    public void Resolve_GivenNameFromGetName_ReturnsOriginalType(Type type)
    {
        var name = LoggedTypeName.GetName(type);

        name.ShouldNotContain("Version=");
        LoggedTypeName.Resolve(name).ShouldBe(type);
    }

    [Test]
    public void Resolve_GivenLegacyFullNameWithoutAssembly_ReturnsType()
    {
        LoggedTypeName.Resolve(typeof(RegisterUserCommand).FullName!).ShouldBe(typeof(RegisterUserCommand));
    }

    [TestCase("")]
    [TestCase("Does.Not.Exist, Nowhere")]
    public void Resolve_GivenUnknownName_ReturnsNull(string typeName)
    {
        LoggedTypeName.Resolve(typeName).ShouldBeNull();
    }
}
