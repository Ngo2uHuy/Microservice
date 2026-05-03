using System.Threading;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using MediatR;
using OrderService.Application.Queries.Models;

namespace OrderService.Application.Queries.GetOrderById
{
    public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDocument?>
    {
        private readonly ElasticsearchClient _elasticsearchClient;

        public GetOrderByIdQueryHandler(ElasticsearchClient elasticsearchClient)
        {
            _elasticsearchClient = elasticsearchClient;
        }

        public async Task<OrderDocument?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            var response = await _elasticsearchClient.GetAsync<OrderDocument>(
                request.OrderId.ToString(), 
                idx => idx.Index("orders"), 
                cancellationToken);

            if (!response.IsValidResponse || !response.Found)
            {
                return null;
            }

            return response.Source;
        }
    }
}
