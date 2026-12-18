using Grpc.Core;
using ServiceB;
using System.ServiceModel;

namespace ServiceA.Soap
{
    public class AvailabilitySoapService : IAvailabilitySoapService
    {
        private readonly TicketAvailability.TicketAvailabilityClient _client;

        public AvailabilitySoapService(
            TicketAvailability.TicketAvailabilityClient client)
        {
            _client = client;
        }

        public async Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId)
        {
            try
            {
                var result = await _client.GetAvailabilityAsync(
                    new AvailabilityRequest
                    {
                        ResourceId = resourceId
                    });

                return new AvailabilityResponse
                {
                    ResourceId = result.ResourceId,
                    TotalCapacity = result.TotalCapacity,
                    AvailableSeats = result.AvailableSeats
                };
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                throw new FaultException("Invalid resource ID.");
            }
            catch (RpcException)
            {
                throw new FaultException("Availability service unavailable.");
            }
        }
    }
}
