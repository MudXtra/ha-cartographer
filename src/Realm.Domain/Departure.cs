namespace Realm.Domain;

/// <summary>
/// A drive that began from a named place, announced by <see cref="TripDetector"/> when a trip starts
/// (<c>StartTrip</c>): the member left the place the trip starts at. The trip's start is the event's identity,
/// so a member who stays away never earns a second notice for the same drive. Sending the Home Assistant
/// notification is the caller's job (<c>persistent_notification/create</c>, never from Demo or from a replay).
/// </summary>
/// <param name="PlaceId">The id of the drawn place the trip's start fix resolved to; a drive that starts outside every drawn place produces no departure at all.</param>
/// <param name="StartUtc">The start of the trip (back-dated to the departure fix like every trip): with the member's id it is the departure's stable notification identity.</param>
public sealed record Departure(string PlaceId, DateTimeOffset StartUtc);
