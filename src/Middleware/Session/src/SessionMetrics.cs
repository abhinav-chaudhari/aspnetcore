// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.Metrics;

namespace Microsoft.AspNetCore.Session;

internal sealed class SessionMetrics
{
    public const string MeterName = "Microsoft.AspNetCore.Session";

    private readonly Counter<long> _sessionsCreated;
    private readonly Counter<long> _sessionsLoaded;
    private readonly Counter<long> _sessionsCommitted;

    public SessionMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _sessionsCreated = meter.CreateCounter<long>(
            "aspnetcore.session.created",
            unit: "{session}",
            description: "Number of new session entries successfully persisted.");

        _sessionsLoaded = meter.CreateCounter<long>(
            "aspnetcore.session.loaded",
            unit: "{session}",
            description: "Number of successful session loads from the cache.");

        _sessionsCommitted = meter.CreateCounter<long>(
            "aspnetcore.session.committed",
            unit: "{session}",
            description: "Number of successful writes of modified session data to the cache.");
    }

    public void SessionCreated() => _sessionsCreated.Add(1);

    public void SessionLoaded() => _sessionsLoaded.Add(1);

    public void SessionCommitted() => _sessionsCommitted.Add(1);
}
