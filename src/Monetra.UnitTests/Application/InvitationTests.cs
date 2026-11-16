using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Invitations;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;
using Monetra.Domain.Models;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;
using Monetra.Infra.Services;

namespace Monetra.UnitTests.Application;

public class InvitationTests
{
    private static readonly DateTime Now = new(2026, 11, 16, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Guest = Guid.NewGuid();
    private readonly InvitationTokenService _tokens = new();

    private sealed class FixedTime(DateTime utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utc);
    }

    private async Task<(AppDbContext Db, int WorkspaceId, string Token)> SeedAsync(string invitedEmail = "convidado@exemplo.com")
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Profiles.Add(new Profile(Owner, "dono@exemplo.com", "Dono"));
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var (token, hash) = _tokens.Create();
        db.Invitations.Add(new Invitation(workspace.Id, invitedEmail, WorkspaceRole.Editor, hash, Owner, Now));
        await db.SaveChangesAsync();
        return (db, workspace.Id, token);
    }

    private AcceptInvitationCommandHandler Handler(AppDbContext db, string email, DateTime now)
    {
        var user = new Mock<ICurrentUserService>();
        user.SetupGet(u => u.UserId).Returns(Guest);
        user.SetupGet(u => u.Email).Returns(email);

        return new AcceptInvitationCommandHandler(
            new InvitationRepository(db), new WorkspaceMemberRepository(db), new WorkspaceRepository(db),
            new ProfileRepository(db), _tokens, user.Object, new UnitOfWork(db), new FixedTime(now));
    }

    [Fact(DisplayName = "Token é aleatório e só o hash (64 hex) vai para o banco")]
    public void Token_IsRandomAndHashed()
    {
        var (token1, hash1) = _tokens.Create();
        var (token2, _) = _tokens.Create();

        Assert.NotEqual(token1, token2);
        Assert.Equal(43, token1.Length);
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, _tokens.Hash(token1));
        Assert.DoesNotContain('+', token1);
    }

    [Fact(DisplayName = "Aceitar com o e-mail do convite adiciona como membro com o papel convidado")]
    public async Task Accept_AddsMember()
    {
        var (db, workspaceId, token) = await SeedAsync();

        var result = await Handler(db, "Convidado@Exemplo.com", Now.AddDays(1)).Handle(new AcceptInvitationCommand { Token = token }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(WorkspaceRole.Editor, result.Value!.Role);
        Assert.Equal(2, result.Value.MemberCount);
        Assert.True(await db.Profiles.AnyAsync(p => p.Id == Guest));
        Assert.NotNull((await db.Invitations.SingleAsync()).AcceptedAt);
        Assert.Contains(db.WorkspaceMembers, m => m.WorkspaceId == workspaceId && m.UserId == Guest && m.Role == WorkspaceRole.Editor);
    }

    [Fact(DisplayName = "Outro e-mail não pode aceitar o convite")]
    public async Task Accept_OtherEmail_Forbidden()
    {
        var (db, _, token) = await SeedAsync();

        var result = await Handler(db, "outra@exemplo.com", Now).Handle(new AcceptInvitationCommand { Token = token }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Empty(db.WorkspaceMembers.Where(m => m.UserId == Guest));
    }

    [Fact(DisplayName = "Convite expirado, inexistente ou já aceito é recusado")]
    public async Task Accept_Invalid()
    {
        var (db, _, token) = await SeedAsync();

        Assert.Equal(ErrorType.NotFound, (await Handler(db, "convidado@exemplo.com", Now.AddDays(8)).Handle(new AcceptInvitationCommand { Token = token }, CancellationToken.None)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Handler(db, "convidado@exemplo.com", Now).Handle(new AcceptInvitationCommand { Token = "token-falso" }, CancellationToken.None)).ErrorType);

        Assert.True((await Handler(db, "convidado@exemplo.com", Now).Handle(new AcceptInvitationCommand { Token = token }, CancellationToken.None)).IsSuccess);
        Assert.Equal(ErrorType.NotFound, (await Handler(db, "convidado@exemplo.com", Now).Handle(new AcceptInvitationCommand { Token = token }, CancellationToken.None)).ErrorType);
    }

    [Fact(DisplayName = "Renovar convite troca o token, renova a validade e desfaz o cancelamento")]
    public void Renew_ResetsInvitation()
    {
        var invitation = new Invitation(1, "a@exemplo.com", WorkspaceRole.Viewer, "hash-1", Owner, Now);
        invitation.Revoke(Now);

        invitation.Renew("hash-2", WorkspaceRole.Editor, Now.AddDays(10));

        Assert.Equal("hash-2", invitation.TokenHash);
        Assert.Equal(WorkspaceRole.Editor, invitation.Role);
        Assert.True(invitation.IsPending(Now.AddDays(10)));
        Assert.Throws<DomainException>(() => invitation.Renew("hash-3", WorkspaceRole.Owner, Now));
    }

    [Fact(DisplayName = "E-mail do convite escapa HTML e traz o link")]
    public void Email_EncodesHtml()
    {
        var message = InvitationEmail.Build("a@exemplo.com", "<Casa>", "Dono & Cia", WorkspaceRole.Viewer,
            "http://localhost:5173/convite/abc", Now);

        Assert.Contains("&lt;Casa&gt;", message.Html);
        Assert.Contains("Dono &amp; Cia", message.Html);
        Assert.Contains("http://localhost:5173/convite/abc", message.Text);
        Assert.Contains("visualizar", message.Text);
    }
}
