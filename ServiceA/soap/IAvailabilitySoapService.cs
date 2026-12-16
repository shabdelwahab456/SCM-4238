using System.ServiceModel;

namespace ServiceA.Soap
{
    [ServiceContract]
    public interface IAvailabilitySoapService
    {
        [OperationContract]
        Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId);
    }

    public class AvailabilityResponse
    {
        public string ResourceId { get; set; } = "";
        public int TotalCapacity { get; set; }
        public int AvailableSeats { get; set; }
    }
}