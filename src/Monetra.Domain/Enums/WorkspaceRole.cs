namespace Monetra.Domain.Enums;

/// <summary>
/// Papel de um usuário em um espaço. A ordem numérica é usada para comparar permissões
/// (quem tem um papel maior pode tudo o que um papel menor pode).
/// </summary>
public enum WorkspaceRole
{
    Viewer = 1,
    Editor = 2,
    Owner = 3
}
