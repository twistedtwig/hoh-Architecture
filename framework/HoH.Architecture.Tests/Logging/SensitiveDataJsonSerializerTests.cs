using System.Text.Json;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.Tests.Fakes;
using Shouldly;

namespace HoH.Architecture.Tests.Logging;

public class SensitiveDataJsonSerializerTests
{
    [Test]
    public void Serialize_GivenSensitiveProperties_ReplacesValuesWithRedactedMarker()
    {
        var command = new RegisterUserCommand { UserName = "alice", Password = "hunter2", PinCode = 1234, SecurityAnswer = "rex" };

        var json = SensitiveDataJsonSerializer.Serialize(command, typeof(RegisterUserCommand));

        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("UserName").GetString().ShouldBe("alice");
        document.RootElement.GetProperty("Password").GetString().ShouldBe(SensitiveDataJsonSerializer.RedactedValue);
        document.RootElement.GetProperty("PinCode").GetString().ShouldBe(SensitiveDataJsonSerializer.RedactedValue);
        document.RootElement.GetProperty("SecurityAnswer").GetString().ShouldBe(SensitiveDataJsonSerializer.RedactedValue);
        json.ShouldNotContain("hunter2");
        json.ShouldNotContain("1234");
    }

    [Test]
    public void Serialize_GivenNullSensitiveProperty_StillWritesRedactedMarker()
    {
        var command = new RegisterUserCommand { SecurityAnswer = null };

        var json = SensitiveDataJsonSerializer.Serialize(command, typeof(RegisterUserCommand));

        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("SecurityAnswer").GetString().ShouldBe(SensitiveDataJsonSerializer.RedactedValue);
    }

    [Test]
    public void Serialize_GivenNestedSensitiveProperty_RedactsNestedValue()
    {
        var command = new RegisterUserCommand { Address = new Address { Street = "Main Street", DoorCode = "4321" } };

        var json = SensitiveDataJsonSerializer.Serialize(command, typeof(RegisterUserCommand));

        json.ShouldContain("Main Street");
        json.ShouldNotContain("4321");
    }

    [Test]
    public void Serialize_GivenRecordWithPropertyTargetedAttribute_RedactsValue()
    {
        var json = SensitiveDataJsonSerializer.Serialize(new LoginCommand("alice", "hunter2"), typeof(LoginCommand));

        json.ShouldContain("alice");
        json.ShouldNotContain("hunter2");
    }

    [Test]
    public void Deserialize_GivenRedactedJson_LeavesSensitivePropertiesAtDefault()
    {
        var command = new RegisterUserCommand { UserName = "alice", Password = "hunter2", PinCode = 1234 };
        var json = SensitiveDataJsonSerializer.Serialize(command, typeof(RegisterUserCommand));

        var result = SensitiveDataJsonSerializer.Deserialize(json, typeof(RegisterUserCommand)).ShouldBeOfType<RegisterUserCommand>();

        result.UserName.ShouldBe("alice");
        result.Password.ShouldBe(string.Empty);
        result.PinCode.ShouldBe(0);
    }

    [Test]
    public void Deserialize_GivenRedactedRecordJson_BindsConstructorWithDefaultForSensitiveValue()
    {
        var json = SensitiveDataJsonSerializer.Serialize(new LoginCommand("alice", "hunter2"), typeof(LoginCommand));

        var result = SensitiveDataJsonSerializer.Deserialize(json, typeof(LoginCommand)).ShouldBeOfType<LoginCommand>();

        result.UserName.ShouldBe("alice");
        result.Password.ShouldBeNull();
    }
}
