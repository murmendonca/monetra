using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class ProfileRepository(AppDbContext context) : BaseRepository<Profile, Guid>(context), IProfileRepository;
