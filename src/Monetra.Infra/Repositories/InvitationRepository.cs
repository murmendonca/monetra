using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class InvitationRepository(AppDbContext context) : BaseRepository<Invitation, int>(context), IInvitationRepository;
