namespace Realm.Domain;

/// <summary>
/// An arrival announced by <see cref="TripDetector"/>: the member stopped moving inside a drawn place (the arrival
/// shortcut of 02 section 5.3: <see cref="TripOptions.ArrivalAnnounceS"/> after the stop fix, where the trip would
/// otherwise wait for the merge time). The detector announces each stop once; sending the Home Assistant
/// notification is the caller's job (<c>persistent_notification/create</c>, never from Demo or from a replay).
/// </summary>
/// <param name="PlaceId">The id of the drawn place the matched fix resolved to; never the fused position of an unrelated source.</param>
/// <param name="StopUtc">The time of the stop the arrival belongs to: with the member's id it is the arrival's stable notification identity.</param>
public sealed record Arrival(string PlaceId, DateTimeOffset StopUtc);
