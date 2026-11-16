using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Workspaces;

public class ListMyWorkspacesQuery : BaseQuery<IReadOnlyList<WorkspaceResponse>>;
