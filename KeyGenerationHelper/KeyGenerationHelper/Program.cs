using System.Security.Cryptography;
using System.Text;

// Generate AES-256 key (32 bytes)
using var aes = Aes.Create();
aes.GenerateKey();
aes.GenerateIV();

var key = Convert.ToBase64String(aes.Key);
var iv = Convert.ToBase64String(aes.IV);

Console.WriteLine($"Key (Base64): {key}");
Console.WriteLine($"IV (Base64): {iv}");

// Generate RSA-2048 key pair for JWT signing (RS256)
using var rsa = RSA.Create(2048);

var privateKeyPem = rsa.ExportPkcs8PrivateKeyPem();
var publicKeyPem = rsa.ExportSubjectPublicKeyInfoPem();

var privateKeyBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(privateKeyPem));
var publicKeyBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(publicKeyPem));

Console.WriteLine();
Console.WriteLine("JWT_PRIVATE_KEY (set only on pharma-identity-service):");
Console.WriteLine(privateKeyBase64);
Console.WriteLine();
Console.WriteLine("JWT_PUBLIC_KEY (set on identity, document, ai-assistant, notification, api-gateway):");
Console.WriteLine(publicKeyBase64);