using System;
using System.Security.Cryptography;
using System.Text;
using ParkEase.Core.Interfaces;

namespace ParkEase.Services;

public class PasswordHasher : IPasswordHasher
{
    private const string Salt = "StudioFlowSalt_2026_SecureHashKey";

    public string HashPassword(string password)
    {
        byte[] saltBytes = Encoding.UTF8.GetBytes(Salt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            iterations: 10000,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: 32);
        return Convert.ToBase64String(hash);
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(passwordHash))
            return false;

        string computed = HashPassword(password);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(passwordHash));
    }
}
