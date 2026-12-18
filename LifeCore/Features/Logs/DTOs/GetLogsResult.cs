using LifeCore.Features.Logs.Queries;

namespace LifeCore.Features.Logs.DTOs;

public record GetLogsResult(
    List<LogDto> Items,
    int TotalCount,
    int Page,
    int PageSize);