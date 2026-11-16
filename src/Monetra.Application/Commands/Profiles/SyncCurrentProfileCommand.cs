using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Profiles;

/// <summary>
/// Chamado pelo front logo após o login: cria o perfil (primeiro acesso), cria o espaço "Pessoal"
/// se o usuário ainda não participa de nenhum espaço e devolve os dados do usuário.
/// </summary>
public class SyncCurrentProfileCommand : BaseCommand<MeResponse>;
