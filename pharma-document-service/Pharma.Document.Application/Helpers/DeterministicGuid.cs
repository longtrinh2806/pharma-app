using System.Security.Cryptography;
using System.Text;

namespace Pharma.Document.Application.Helpers;

public static class DeterministicGuid
{
    // Produces a UUID v5 (SHA1-based, RFC 4122) from a namespace GUID + name string.
    // Same inputs always yield the same output — safe to call on retry.
    public static Guid Create(Guid namespaceId, string name)
    {
        var namespaceBytes = namespaceId.ToByteArray();
        SwapByteOrder(namespaceBytes); // .NET GUID is little-endian; RFC 4122 needs big-endian

        var hash = SHA1.HashData([..namespaceBytes, ..Encoding.UTF8.GetBytes(name)]);

        var result = new byte[16];
        Array.Copy(hash, result, 16);

        result[6] = (byte)((result[6] & 0x0F) | 0x50); // version = 5
        result[8] = (byte)((result[8] & 0x3F) | 0x80); // variant = RFC 4122

        SwapByteOrder(result); // back to .NET byte order
        return new Guid(result);
    }

    private static void SwapByteOrder(byte[] guid)
    {
        Array.Reverse(guid, 0, 4);
        Array.Reverse(guid, 4, 2);
        Array.Reverse(guid, 6, 2);
    }
}
