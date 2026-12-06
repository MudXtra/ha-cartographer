using Realm.Domain;
using Realm.Infrastructure.Ha;

namespace Realm.Infrastructure.Ingestion;

/// <summary>
/// The mutable, per-member state of the pipeline (03 section 2.8): the latest accepted fix of each source (the <c>F_s</c> pointers of 02 section 4.1), the
/// phone's battery sensors, the stored fix times the heartbeat is measured from, the zones the member is in, the trip detector and what the "since" ladder
/// needs. Only the pipeline touches it, under its lock.
/// </summary>
internal sealed class MemberRuntime
{
    public MemberRuntime(ResolvedMember plan, TripDetector? detector)
    {
        Plan = plan;
        Detector = detector;
    }

    public ResolvedMember Plan { get; set; }

    /// <summary>Null for a static member, which has no fixes.</summary>
    public TripDetector? Detector { get; }

    public RawFix? Life360 { get; set; }

    public RawFix? Companion { get; set; }

    /// <summary>The Android battery sensors (02 section 4.3): a reading with its own timestamp, newer than the fix's own battery when it is.</summary>
    public int? SensorBatteryPct { get; set; }

    public DateTimeOffset? SensorBatteryAsOfUtc { get; set; }

    public bool? SensorCharging { get; set; }

    /// <summary>Fix times of the last 24 hours per source, the input of <see cref="FreshnessRules.Heartbeat"/>.</summary>
    public Dictionary<FixSource, List<DateTimeOffset>> FixTimes { get; } = [];

    public TimeSpan Heartbeat { get; set; } = TimeSpan.FromMinutes(FreshnessRules.DefaultHeartbeatMinutes);

    public IReadOnlyList<string> ZoneIds { get; set; } = [];

    public string? PlaceId { get; set; }

    /// <summary>Life360's <c>at_loc_since</c> of the tracker, used only for a visit that was already running when the add-on started.</summary>
    public DateTimeOffset? AtLocSinceUtc { get; set; }

    private static readonly TimeSpan AlertHistory = TimeSpan.FromHours(24);

    // The fix times the detector was fed by a live state change (a snapshot echo and the hydration replay never
    // join): the provenance an alert is checked against. An arrival is checked against its stop's own instant and a
    // departure against the fix that triggered the trip's start (not its back-dated StartUtc), so an event the
    // add-on never watched — a stop learned from history, or a start completed only by an echo or a replay —
    // never notifies, whatever later live fixes prove.
    private readonly HashSet<DateTimeOffset> _liveFedFixUtc = [];
    private readonly HashSet<DateTimeOffset> _notifiedArrivals = [];
    private readonly HashSet<DateTimeOffset> _notifiedDepartures = [];

    /// <summary>Fix times of the last 24 hours the detector was fed by a live state change (provenance for alerts).</summary>
    public IReadOnlyCollection<DateTimeOffset> LiveFedFixUtc => _liveFedFixUtc;

    /// <summary>Records that the detector was fed a fix at this instant by a live state change; keeps only the last 24 hours.</summary>
    public void NoteLiveFix(DateTimeOffset fixUtc)
    {
        _liveFedFixUtc.Add(fixUtc);
        _liveFedFixUtc.RemoveWhere(t => fixUtc - t > AlertHistory);
    }

    /// <summary>Whether the arrival (the stop's time) was already notified for this member; recording it prevents any second send, even after a retraction.</summary>
    public bool WasArrivalNotified(DateTimeOffset stopUtc) => _notifiedArrivals.Contains(stopUtc);

    public void NoteArrivalNotified(DateTimeOffset stopUtc)
    {
        _notifiedArrivals.Add(stopUtc);
        _notifiedArrivals.RemoveWhere(t => stopUtc - t > AlertHistory);
    }

    /// <summary>Whether the departure (the trip's start) was already notified for this member; recording it prevents any second send, even after a retraction.</summary>
    public bool WasDepartureNotified(DateTimeOffset startUtc) => _notifiedDepartures.Contains(startUtc);

    public void NoteDepartureNotified(DateTimeOffset startUtc)
    {
        _notifiedDepartures.Add(startUtc);
        _notifiedDepartures.RemoveWhere(t => startUtc - t > AlertHistory);
    }

    /// <summary>The kind of the current run ("drive", "place:{id}" or "out") and when it began (02 section 4.6, simplified).</summary>
    public string? RunKey { get; set; }

    public DateTimeOffset? RunStartUtc { get; set; }

    public bool RunCensored { get; set; } = true;

    /// <summary>When the Life360 tracker was first seen unavailable or unknown; null while it reports.</summary>
    public DateTimeOffset? Life360UnavailableSinceUtc { get; set; }

    public bool Life360Seen { get; set; }

    public Dictionary<PhoneSignalKind, (bool? IsOn, DateTimeOffset Ts)> LastSignals { get; } = [];
}

/// <summary>The mutable state of one vehicle: its tracker's last accepted fix and the zones it is in.</summary>
internal sealed class VehicleRuntime
{
    public VehicleRuntime(ResolvedVehicle plan)
    {
        Plan = plan;
    }

    public ResolvedVehicle Plan { get; set; }

    public RawFix? Fix { get; set; }

    public IReadOnlyList<string> ZoneIds { get; set; } = [];

    public string? PlaceId { get; set; }
}
