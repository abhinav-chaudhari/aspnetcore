// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.AspNetCore.Session;

public class SessionMetricsTests
{
    [Fact]
    public void SessionMetrics_RecordCounters()
    {
        // Arrange
        using var services = new ServiceCollection()
            .AddMetrics()
            .BuildServiceProvider();

        var meterFactory = services.GetRequiredService<IMeterFactory>();
        var metrics = new SessionMetrics(meterFactory);
        //var meter = meterFactory.Create(SessionMetrics.MeterName);

        var measurements = new Dictionary<string, long>();

        using var listener = new MeterListener();

        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == SessionMetrics.MeterName)
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<long>(
            (instrument, measurement, tags, state) =>
            {
                measurements[instrument.Name] =
                    measurements.GetValueOrDefault(instrument.Name)
                    + measurement;
            });

        listener.Start();

        // Act
        metrics.SessionCreated();
        metrics.SessionLoaded();
        metrics.SessionLoaded();
        metrics.SessionCommitted();

        // Assert
        Assert.Equal(1L, measurements["aspnetcore.session.created"]);
        Assert.Equal(2L, measurements["aspnetcore.session.loaded"]);
        Assert.Equal(1L, measurements["aspnetcore.session.committed"]);
    }
    [Fact]
    public void AddSession_RegistersSessionMetricsAsSingleton()
    {
        using var services = new ServiceCollection()
            .AddSession()
            .BuildServiceProvider();

        var first = services.GetRequiredService<SessionMetrics>();
        var second = services.GetRequiredService<SessionMetrics>();

        Assert.Same(first, second);
    }
    [Fact]
    public async Task SessionMetrics_RecordSessionLifecycle()
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddDistributedMemoryCache()
            .AddSession()
            .BuildServiceProvider();

        var meterFactory = services.GetRequiredService<IMeterFactory>();
        var store = services.GetRequiredService<ISessionStore>();

        var measurements = new Dictionary<string, long>();

        using var listener = new MeterListener();

        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == SessionMetrics.MeterName &&
                ReferenceEquals(instrument.Meter.Scope, meterFactory))
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<long>(
            (instrument, measurement, tags, state) =>
            {
                measurements[instrument.Name] =
                    measurements.GetValueOrDefault(instrument.Name)
                    + measurement;
            });

        listener.Start();

        // Create and persist a new session.
        var session = store.Create(
            "session-key",
            TimeSpan.FromMinutes(20),
            TimeSpan.FromSeconds(5),
            () => true,
            true);

        await session.LoadAsync();

        session.Set("key", new byte[] { 1 });

        await session.CommitAsync();

        Assert.Equal(1L, measurements["aspnetcore.session.created"]);
        Assert.Equal(1L, measurements["aspnetcore.session.loaded"]);
        Assert.Equal(1L, measurements["aspnetcore.session.committed"]);

        // Resume an existing session.
        var existingSession = store.Create(
            "session-key",
            TimeSpan.FromMinutes(20),
            TimeSpan.FromSeconds(5),
            () => true,
            false);

        Assert.True(existingSession.TryGetValue("key", out _));

        existingSession.Set("key", new byte[] { 2 });

        await existingSession.CommitAsync();

        Assert.Equal(1L, measurements["aspnetcore.session.created"]);
        Assert.Equal(2L, measurements["aspnetcore.session.loaded"]);
        Assert.Equal(2L, measurements["aspnetcore.session.committed"]);

        // Refresh without modifying the session.
        await existingSession.CommitAsync();

        Assert.Equal(1L, measurements["aspnetcore.session.created"]);
        Assert.Equal(2L, measurements["aspnetcore.session.loaded"]);
        Assert.Equal(2L, measurements["aspnetcore.session.committed"]);
    }
}
