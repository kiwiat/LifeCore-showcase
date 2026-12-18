using LifeCore.Features.Logs.DTOs;
using LifeCore.Features.Logs.Queries;

namespace LifeCoreTests.Features.Logs.DTOs;

public class GetLogsResultTests
{
    [Fact]
    public void GetLogsResult_AssegnaCorrettamenteTutteLeProprieta()
    {
        List<LogDto> items =
        [
            new LogDto(
                1,
                "Errore",
                "Errore {Id}",
                "Error",
                new DateTime(2026, 10, 3, 10, 30, 0),
                "Exception",
                "{\"Level\":\"Error\"}",
                "GetFattureLuce",
                150)
        ];

        GetLogsResult result = new(
            Items: items,
            TotalCount: 1,
            Page: 2,
            PageSize: 10);

        Assert.Same(items, result.Items);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
    }
}