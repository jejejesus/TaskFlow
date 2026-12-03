using Services.Domain.Security;

namespace Services.UnitTests.Fakes;

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => "hashed:" + password;

    public bool Verify(string hashedPassword, string providedPassword)
        => hashedPassword == "hashed:" + providedPassword;
}
