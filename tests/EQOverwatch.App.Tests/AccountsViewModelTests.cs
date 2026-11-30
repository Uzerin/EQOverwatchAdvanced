using EQOverwatch.Core.Accounts;
using Xunit;

namespace EQOverwatch.App.Tests;

public partial class MainViewModelTests
{
    private sealed class ReversingProtector : ISecretProtector
    {
        public string Protect(string secret) => "p:" + new string(secret.Reverse().ToArray());

        public string? Unprotect(string protectedSecret) =>
            protectedSecret.StartsWith("p:", StringComparison.Ordinal) ? new string(protectedSecret[2..].Reverse().ToArray()) : null;
    }

    [Fact]
    public void Accounts_need_a_password_once_and_editing_keeps_it()
    {
        using var h = new Harness();
        h.Vm.AccountProtector = new ReversingProtector();

        h.Vm.AccountName = "Ream box";
        h.Vm.AccountLoginName = "zqlogin1";
        h.Vm.SaveAccount(string.Empty);
        Assert.Equal("Type the account's password.", h.Vm.AccountStatus);

        h.Vm.SaveAccount("secret");
        var row = Assert.Single(h.Vm.AccountRows);
        Assert.Equal("••••••••", row.Password);
        Assert.Equal(string.Empty, h.Vm.AccountName);

        h.Vm.EditAccountCommand.Execute(row);
        h.Vm.AccountLoginName = "zqlogin2";
        h.Vm.SaveAccount(string.Empty);
        Assert.Equal("zqlogin2", Assert.Single(h.Vm.AccountRows).LoginName);
        Assert.Equal("Saved Ream box.", h.Vm.AccountStatus);
    }
}
