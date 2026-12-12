using SmartLogistics.Models.ValueObjects;

namespace SmartLogistics.Interfaces
{
    public interface ITrackable
    {
        string TrackingId { get; }
        GeoCoordinate CurrentLocation { get; }
        string GetStatusSummary();
    }
}
