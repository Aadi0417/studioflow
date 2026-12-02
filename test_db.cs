using System;
using ParkEase.Data;

try
{
    Console.WriteLine("Testing ServerVersion.AutoDetect...");
    string conn = "server=localhost;database=parkease_db;user=root;password=";
    var version = Pomelo.EntityFrameworkCore.MySql.Infrastructure.ServerVersion.AutoDetect(conn);
    Console.WriteLine($"Detected version: {version}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex}");
}
