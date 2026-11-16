using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class WorkspaceTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    [Fact(DisplayName = "Criar espaço adiciona o criador como dono")]
    public void Create_AddsOwnerMember()
    {
        var workspace = new Workspace("  Casa  ", Owner);

        Assert.Equal("Casa", workspace.Name);
        var member = Assert.Single(workspace.Members);
        Assert.Equal(Owner, member.UserId);
        Assert.Equal(WorkspaceRole.Owner, member.Role);
    }

    [Theory(DisplayName = "Nome vazio ou longo demais é rejeitado")]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_InvalidName_Throws(string name) =>
        Assert.Throws<DomainException>(() => new Workspace(name, Owner));

    [Fact(DisplayName = "Nome acima do limite é rejeitado")]
    public void Create_NameTooLong_Throws() =>
        Assert.Throws<DomainException>(() => new Workspace(new string('a', Workspace.NameMaxLength + 1), Owner));

    [Fact(DisplayName = "Papel maior inclui as permissões dos menores")]
    public void Member_CanAtLeast_ComparesRoles()
    {
        var editor = new WorkspaceMember(1, Guid.NewGuid(), WorkspaceRole.Editor);

        Assert.True(editor.CanAtLeast(WorkspaceRole.Viewer));
        Assert.True(editor.CanAtLeast(WorkspaceRole.Editor));
        Assert.False(editor.CanAtLeast(WorkspaceRole.Owner));
    }

    [Fact(DisplayName = "Não é possível promover membro a dono nem rebaixar o dono")]
    public void Member_ChangeRole_ProtectsOwner()
    {
        var owner = new WorkspaceMember(1, Guid.NewGuid(), WorkspaceRole.Owner);
        var viewer = new WorkspaceMember(1, Guid.NewGuid(), WorkspaceRole.Viewer);

        Assert.Throws<DomainException>(() => owner.ChangeRole(WorkspaceRole.Viewer));
        Assert.Throws<DomainException>(() => viewer.ChangeRole(WorkspaceRole.Owner));

        viewer.ChangeRole(WorkspaceRole.Editor);
        Assert.Equal(WorkspaceRole.Editor, viewer.Role);
    }
}
