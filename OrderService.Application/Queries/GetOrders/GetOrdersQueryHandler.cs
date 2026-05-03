using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using MediatR;
using OrderService.Application.Queries.Models;

namespace OrderService.Application.Queries.GetOrders
{
    public class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderDocument>>
    {
        private readonly ElasticsearchClient _elasticsearchClient;

        public GetOrdersQueryHandler(ElasticsearchClient elasticsearchClient)
        {
            _elasticsearchClient = elasticsearchClient;
        }

        public async Task<IReadOnlyList<OrderDocument>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
        {
            var response = await _elasticsearchClient.SearchAsync<OrderDocument>(s => s
                .Indices("orders")
                .Query(q => 
                {
                    if (!string.IsNullOrEmpty(request.CustomerId))
                    {
                        q.Match(m => m.Field(f => f.CustomerId).Query(request.CustomerId));
                    }
                    else
                    {
                        q.MatchAll(m => { });
                    }
                })
                .Size(100), // Mặc định lấy 100 record, có thể implement pagination sau
                cancellationToken);

            if (!response.IsValidResponse)
            {
                // Có thể log lại lỗi hoặc ném exception nếu cần thiết
                return new List<OrderDocument>();
            }

            return response.Documents.ToList();
        }
    }
}
