using System;
using System.Text;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace MojaTuya
{
    public static class TuyaDiscoveryDecoder
    {
        private static readonly byte[] UdpKey = CreateUdpKey();

        private static byte[] CreateUdpKey()
        {
            using (var md5 = MD5.Create())
            {
                return md5.ComputeHash(
                    Encoding.ASCII.GetBytes("yGAdlopoPVldABfn"));
            }
        }

        public static string Decode(byte[] data)
        {
            if (data == null || data.Length < 4)
                throw new ArgumentException("Invalid packet");

            string prefix = BitConverter
                .ToString(data, 0, 4)
                .Replace("-", "");

            switch (prefix)
            {
                case "000055AA":
                    return Decode55AA(data);

                case "00006699":
                    return Decode6699(data);

                default:
                    throw new NotSupportedException(
                        "Unknown frame format: " + prefix);
            }
        }

        private static string Decode55AA(byte[] data)
        {
            const int payloadOffset = 20;
            const int footerLength = 8;

            int payloadLength =
                data.Length - payloadOffset - footerLength;

            if (payloadLength <= 0 ||
                payloadLength % 16 != 0)
            {
                throw new ArgumentException(
                    "Invalid AES payload length");
            }

            using (var aes = Aes.Create())
            {
                aes.Key = UdpKey;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                {
                    byte[] decrypted =
                        decryptor.TransformFinalBlock(
                            data,
                            payloadOffset,
                            payloadLength);

                    return Encoding.UTF8
                        .GetString(decrypted)
                        .TrimEnd('\0');
                }
            }
        }

        private static string Decode6699(byte[] data)
        {
            const int headerLength = 18;
            const int nonceLength = 12;
            const int tagLength = 16;
            const int suffixLength = 4;

            if (data.Length <
                headerLength + nonceLength +
                tagLength + suffixLength)
            {
                throw new ArgumentException(
                    "Invalid 6699 packet length");
            }

            byte[] nonce = new byte[nonceLength];

            Buffer.BlockCopy(
                data, headerLength,
                nonce, 0, nonceLength);

            byte[] aad = new byte[headerLength - 4];

            Buffer.BlockCopy(
                data, 4,
                aad, 0, aad.Length);

            int encryptedOffset =
                headerLength + nonceLength;

            int encryptedLength =
                data.Length -
                encryptedOffset -
                suffixLength;

            byte[] encrypted = new byte[encryptedLength];

            Buffer.BlockCopy(
                data, encryptedOffset,
                encrypted, 0, encryptedLength);

            var cipher = new GcmBlockCipher(
                new AesEngine());

            var parameters = new AeadParameters(
                new KeyParameter(UdpKey),
                128,
                nonce,
                aad);

            cipher.Init(false, parameters);

            byte[] output = new byte[
                cipher.GetOutputSize(encrypted.Length)];

            int length = cipher.ProcessBytes(
                encrypted, 0, encrypted.Length,
                output, 0);

            length += cipher.DoFinal(output, length);

            return Encoding.UTF8
                .GetString(output, 0, length)
                .Trim('\0');
        }
    }
}