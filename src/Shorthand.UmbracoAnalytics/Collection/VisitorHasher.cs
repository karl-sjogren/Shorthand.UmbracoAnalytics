using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Shorthand.UmbracoAnalytics.Collection;

internal static class VisitorHasher {
    /// <summary>
    /// Creates a visitor id that can't be reversed and stops being linkable once the salt is deleted.
    /// </summary>
    public static long ComputeHash(byte[] salt, string host, string clientIp, string userAgent) {
        var input = Encoding.UTF8.GetBytes($"{host.ToUpperInvariant()}|{clientIp}|{userAgent}");
        var hash = HMACSHA256.HashData(salt, input);

        return BinaryPrimitives.ReadInt64LittleEndian(hash);
    }
}
