using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.Services;

public class StudioRoomAllocationService : IStudioRoomAllocationService
{
    private readonly ParkEaseDbContext _context;

    public StudioRoomAllocationService(ParkEaseDbContext context)
    {
        _context = context;
    }

    public async Task<RoomAllocationRecommendation> RecommendRoomAsync(StudioType vehicleType)
    {
        // BR-04: Must be compatible vehicle type
        // BR-05: Exclude maintenance/unavailable slots
        // BR-03: Exclude slots that currently have an active parking session
        var candidateSlots = await _context.StudioRooms
            .Where(s => s.StudioType == vehicleType && s.OperationalStatus == RoomStatus.Available)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.RoomCode)
            .ToListAsync();

        var activeSlotIds = await _context.StudioSessions
            .Where(ps => ps.SessionStatus == SessionStatus.Active)
            .Select(ps => ps.RoomId)
            .ToListAsync();

        var availableSlot = candidateSlots.FirstOrDefault(s => !activeSlotIds.Contains(s.RoomId));

        if (availableSlot == null)
        {
            return new RoomAllocationRecommendation
            {
                HasAvailableRoom = false,
                StudioType = vehicleType,
                Message = $"No available {vehicleType} studio rooms. All rooms in this category are currently in use or unavailable."
            };
        }

        return new RoomAllocationRecommendation
        {
            HasAvailableRoom = true,
            RoomId = availableSlot.RoomId,
            RoomCode = availableSlot.RoomCode,
            ZoneName = availableSlot.ZoneName,
            StudioType = availableSlot.StudioType,
            Message = $"Recommended {availableSlot.RoomCode} in {availableSlot.ZoneName}."
        };
    }
}
