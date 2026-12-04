
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;

namespace SampleApi.Queries
{
    public class TestQueryHandler : IQueryHandler<TestQuery, TestQueryResult>
    {
        public Task<IQueryResult<TestQueryResult>> ExecuteAsync(TestQuery qry, CancellationToken cancellationToken)
        {
            var returnMessage = $"your message was: {qry.Message}";
            var result = new QueryResult<TestQueryResult>(true, new TestQueryResult{ Text = returnMessage});

            return Task.FromResult((IQueryResult<TestQueryResult>)result);
        }
    }
}
