using System;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace ParkEase.Tests;

public class SmokeTest
{
    private readonly ITestOutputHelper _output;

    public SmokeTest(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void TestServerVersion()
    {
        string conn = "server=localhost;database=parkease_db;user=root;password=";
        var start = DateTime.Now;
        var version = ServerVersion.AutoDetect(conn);
        var elapsed = DateTime.Now - start;
        _output.WriteLine($"ServerVersion: {version}, took: {elapsed.TotalMilliseconds}ms");
    }
}
