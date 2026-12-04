using System;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace MojaTuya
{
    public static class TuyaCrypto
    {
        public static byte[] RandomBytes(int length)
        {
            byte[] data = new byte[length];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(data);
            }

            return data;
        }

        public static byte[] HmacSha256(
            byte[] key, byte[] data)
        {
            using (var hmac = new HMACSHA256(key))
            {
                return hmac.ComputeHash(data);
            }
        }

        public static byte[] Xor(
            byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
                throw new ArgumentException(
                    "Tablice muszą mieć identyczną długość.");

            byte[] result = new byte[first.Length];

            for (int i = 0; i < first.Length; i++)
            {
                result[i] = (byte)(first[i] ^ second[i]);
            }

            return result;
        }

        public static byte[] EncryptGcm(
            byte[] key,
            byte[] nonce,
            byte[] data,
            byte[] aad = null)
        {
            return ProcessGcm(
                true, key, nonce, data, aad);
        }

        public static byte[] DecryptGcm(
            byte[] key,
            byte[] nonce,
            byte[] data,
            byte[] aad = null)
        {
            return ProcessGcm(
                false, key, nonce, data, aad);
        }

        private static byte[] ProcessGcm(
            bool encrypt,
            byte[] key,
            byte[] nonce,
            byte[] data,
            byte[] aad)
        {
            var cipher = new GcmBlockCipher(
                new AesEngine());

            var parameters = new AeadParameters(
                new KeyParameter(key),
                128,
                nonce,
                aad);

            cipher.Init(encrypt, parameters);

            byte[] output = new byte[
                cipher.GetOutputSize(data.Length)];

            int length = cipher.ProcessBytes(
                data, 0, data.Length, output, 0);

            length += cipher.DoFinal(output, length);

            if (length != output.Length)
                Array.Resize(ref output, length);

            return output;
        }

        ///
        public static byte[] EncryptEcb(    byte[] key,    byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = 128;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;

                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(
                        data, 0, data.Length);
                }
            }
        }

        public static byte[] DecryptEcb(    byte[] key,    byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = 128;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(
                        data, 0, data.Length);
                }
            }
        }

        public static uint Crc32(    byte[] data,    int offset,    int length)
        {
            uint crc = 0xFFFFFFFFu;

            for (int i = offset; i < offset + length; i++)
            {
                crc ^= data[i];

                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 1u) != 0)
                        crc = (crc >> 1) ^ 0xEDB88320u;
                    else
                        crc >>= 1;
                }
            }

            return crc ^ 0xFFFFFFFFu;
        }


    }
}