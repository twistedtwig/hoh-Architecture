using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.AspNetCore.Mvc;
using SampleApi.Queries;

namespace SampleApi.Controllers
{
    [ApiController]
    [Route("Querys")]
    public class QueryController : ControllerBase
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IQueryCommandLocator _locator;
        private readonly IQueryHandler<TestQuery, TestQueryResult> _queryHandler;
        private readonly IQueryCommandExecutor _executor;

        public QueryController(
            IServiceProvider serviceProvider,
            IQueryCommandLocator locator,
            IQueryHandler<TestQuery, TestQueryResult> queryHandler,
            IQueryCommandExecutor executor)
        {
            _serviceProvider = serviceProvider;
            _locator = locator;
            _queryHandler = queryHandler;
            _executor = executor;
        }

        [HttpGet]
        [Route("GetTestQueryDirectInjection")]
        public async Task<IQueryResult<TestQueryResult>> GetTestQueryManual()
        {
            var query = new TestQuery("This is my message1");

            var queryResult = await _queryHandler.ExecuteAsync(query, HttpContext.RequestAborted);

            return queryResult;
        }

        [HttpGet]
        [Route("GetTestQuery")]
        public async Task<IQueryResult<TestQueryResult>> GetTestQuery()
        {
            var query = new TestQuery("This is my message2");
        
            var queryHandler = _serviceProvider.GetService<IQueryHandler<TestQuery, TestQueryResult>>();
        
            var queryResult = await queryHandler.ExecuteAsync(query, HttpContext.RequestAborted);
        
            return queryResult;
        }

        [HttpGet]
        [Route("GetTestQueryInjected")]
        public async Task<IQueryResult<TestQueryResult>> GetInjectedTestQuery()
        {
            var query = new TestQuery("This is my message3");

            var queryHandler = await _locator.LocateQueryHandlerAsync<TestQuery, TestQueryResult>();

            var queryResult = await queryHandler.ExecuteAsync(query, HttpContext.RequestAborted);

            return queryResult;
        }

        [HttpGet]
        [Route("GetTestQueryExecutor")]
        public async Task<IQueryResult<TestQueryResult>> GetExecutorTestQuery()
        {
            var query = new TestQuery("This is my message4");

            var queryResult = await _executor.ExecuteQueryAsync<TestQuery, TestQueryResult>(query);

            return queryResult;
        }

        [HttpPost]
        [Route("math")]
        public async Task<IQueryResult<TestMathQueryResult>> GetMathQuery(TestMathQuery query)
        {
            var queryResult = await _executor.ExecuteQueryAsync<TestMathQuery, TestMathQueryResult>(query);
            return queryResult;
        }
    }
}