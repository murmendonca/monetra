using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class InvitationTests
{
    private static readonly DateTime Now = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Invitation NewInvitation(WorkspaceRole role = WorkspaceRole.Editor) =>
        new(1, " Convidado@Exemplo.com ", role, "hash-123", Guid.NewGuid(), Now);

    [Fact(DisplayName = "Convite normaliza e-mail e expira em 7 dias")]
    public void Create_NormalizesEmailAndSetsExpiration()
    {
        var invitation = NewInvitation();

        Assert.Equal("convidado@exemplo.com", invitation.Email);
        Assert.Equal(Now.AddDays(7), invitation.ExpiresAt);
        Assert.True(invitation.IsPending(Now));
    }

    [Fact(DisplayName = "Não é possível convidar alguém como dono")]
    public void Create_OwnerRole_Throws() =>
        Assert.Throws<DomainException>(() => NewInvitation(WorkspaceRole.Owner));

    [Fact(DisplayName = "Convite expirado não pode ser aceito")]
    public void Accept_Expired_Throws()
    {
        var invitation = NewInvitation();

        Assert.Throws<DomainException>(() => invitation.Accept(Guid.NewGuid(), Now.AddDays(8)));
    }

    [Fact(DisplayName = "Convite aceito deixa de estar pendente e não pode ser aceito de novo")]
    public void Accept_OnlyOnce()
    {
        var invitation = NewInvitation();
        var user = Guid.NewGuid();

        invitation.Accept(user, Now.AddHours(1));

        Assert.False(invitation.IsPending(Now.AddHours(2)));
        Assert.Equal(user, invitation.AcceptedBy);
        Assert.Throws<DomainException>(() => invitation.Accept(Guid.NewGuid(), Now.AddHours(2)));
    }

    [Fact(DisplayName = "Convite revogado não pode ser aceito")]
    public void Revoke_BlocksAccept()
    {
        var invitation = NewInvitation();

        invitation.Revoke(Now);

        Assert.False(invitation.IsPending(Now));
        Assert.Throws<DomainException>(() => invitation.Accept(Guid.NewGuid(), Now));
    }
}
