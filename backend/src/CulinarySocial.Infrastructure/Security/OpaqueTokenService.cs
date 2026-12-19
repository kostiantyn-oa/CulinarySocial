using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using CulinarySocial.Application.Common.Interfaces;

namespace CulinarySocial.Infrastructure.Security;

internal sealed class OpaqueTokenService : IOpaqueTokenService
{
    // 32 байти = 256 біт ентропії; Base64Url безпечний для cookie та URL
    public string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // Для випадкового токена достатньо швидкого SHA-256 (повільні хеші потрібні лише для паролів)
    public string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
