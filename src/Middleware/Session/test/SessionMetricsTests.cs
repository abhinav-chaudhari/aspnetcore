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
}
