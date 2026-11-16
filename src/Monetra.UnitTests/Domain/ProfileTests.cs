using Monetra.Domain.Entities;

namespace Monetra.UnitTests.Domain;

public class ProfileTests
{
    [Fact(DisplayName = "Sem nome de exibição, usa a parte antes do @ do e-mail")]
    public void Create_DefaultsDisplayNameFromEmail()
    {
        var profile = new Profile(Guid.NewGuid(), "Fulano.Teste@Exemplo.com", displayName: null);

        Assert.Equal("fulano.teste@exemplo.com", profile.Email);
        Assert.Equal("fulano.teste", profile.DisplayName);
    }

    [Fact(DisplayName = "SyncEmail só indica mudança quando o e-mail muda de fato")]
    public void SyncEmail_DetectsChange()
    {
        var profile = new Profile(Guid.NewGuid(), "a@exemplo.com", "A");

        Assert.False(profile.SyncEmail("A@EXEMPLO.COM"));
        Assert.True(profile.SyncEmail("b@exemplo.com"));
        Assert.Equal("b@exemplo.com", profile.Email);
    }
}
