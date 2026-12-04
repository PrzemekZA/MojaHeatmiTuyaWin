using System;
using System.IO;
using System.Threading.Tasks;

namespace MojaTuya
{
    public class TuyaPacket35
    {
        public const uint Prefix = 0x00006699;
        public const uint Suffix = 0x00009966;

        public const int HeaderSize = 18;
        public const int NonceSize = 12;
        public const int TagSize = 16;
        public const int SuffixSize = 4;

        public uint Sequence { get; set; }
        public uint Command { get; set; }
        public byte[] Nonce { get; set; }
        public byte[] Payload { get; set; }

        public static byte[] Build(
            uint sequence,
            uint command,
            byte[] payload,
            byte[] key)
        {
            if (payload == null)
                payload = new byte[0];

            byte[] nonce = TuyaCrypto.RandomBytes(NonceSize);

            uint length = (uint)(
                NonceSize +
                payload.Length +
                TagSize);

            byte[] header = new byte[HeaderSize];

            WriteUInt32(header, 0, Prefix);

            // Reserved: 2 bajty
            header[4] = 0;
            header[5] = 0;

            WriteUInt32(header, 6, sequence);
            WriteUInt32(header, 10, command);
            WriteUInt32(header, 14, length);

            // AAD: nagłówek bez 4-bajtowego Prefix
            byte[] aad = new byte[HeaderSize - 4];

            Buffer.BlockCopy(
                header, 4,
                aad, 0,
                aad.Length);

            // Wynik zawiera ciphertext oraz GCM Tag
            byte[] encrypted = TuyaCrypto.EncryptGcm(
                key,
                nonce,
                payload,
                aad);

            byte[] packet = new byte[
                HeaderSize +
                NonceSize +
                encrypted.Length +
                SuffixSize];

            int offset = 0;

            Buffer.BlockCopy(
                header, 0,
                packet, offset,
                header.Length);

            offset += header.Length;

            Buffer.BlockCopy(
                nonce, 0,
                packet, offset,
                nonce.Length);

            offset += nonce.Length;

            Buffer.BlockCopy(
                encrypted, 0,
                packet, offset,
                encrypted.Length);

            offset += encrypted.Length;

            WriteUInt32(packet, offset, Suffix);

            return packet;
        }

        public static TuyaPacket35 Parse(
            byte[] packet,
            byte[] key)
        {
            if (packet == null ||
                packet.Length <
                HeaderSize + NonceSize +
                TagSize + SuffixSize)
            {
                throw new InvalidDataException(
                    "Nieprawidłowa długość pakietu.");
            }

            uint prefix = ReadUInt32(packet, 0);

            if (prefix != Prefix)
                throw new InvalidDataException(
                    "Nieprawidłowy Prefix Tuya 3.5.");

            uint sequence = ReadUInt32(packet, 6);
            uint command = ReadUInt32(packet, 10);
            uint length = ReadUInt32(packet, 14);

            if (length !=
                packet.Length - HeaderSize - SuffixSize)
            {
                throw new InvalidDataException(
                    "Nieprawidłowa długość danych.");
            }

            uint suffix = ReadUInt32(
                packet,
                packet.Length - SuffixSize);

            if (suffix != Suffix)
                throw new InvalidDataException(
                    "Nieprawidłowy Suffix Tuya 3.5.");

            byte[] aad = new byte[HeaderSize - 4];

            Buffer.BlockCopy(
                packet, 4,
                aad, 0,
                aad.Length);

            byte[] nonce = new byte[NonceSize];

            Buffer.BlockCopy(
                packet, HeaderSize,
                nonce, 0,
                NonceSize);

            int encryptedLength =
                (int)length - NonceSize;

            byte[] encrypted =
                new byte[encryptedLength];

            Buffer.BlockCopy(
                packet,
                HeaderSize + NonceSize,
                encrypted,
                0,
                encryptedLength);

            byte[] payload = TuyaCrypto.DecryptGcm(
                key,
                nonce,
                encrypted,
                aad);

            return new TuyaPacket35
            {
                Sequence = sequence,
                Command = command,
                Nonce = nonce,
                Payload = payload
            };
        }

        public static async Task<TuyaPacket35> ReadAsync(
            Stream stream,
            byte[] key)
        {
            byte[] header = await ReadExactAsync(
                stream, HeaderSize);

            if (ReadUInt32(header, 0) != Prefix)
            {
                throw new InvalidDataException(
                    "Nieprawidłowy nagłówek Tuya 3.5.");
            }

            uint length = ReadUInt32(header, 14);

            if (length < NonceSize + TagSize ||
                length > 1024 * 1024)
            {
                throw new InvalidDataException(
                    "Nieprawidłowa długość ramki.");
            }

            byte[] body = await ReadExactAsync(
                stream,
                (int)length + SuffixSize);

            byte[] packet = new byte[
                header.Length + body.Length];

            Buffer.BlockCopy(
                header, 0,
                packet, 0,
                header.Length);

            Buffer.BlockCopy(
                body, 0,
                packet, header.Length,
                body.Length);

            return Parse(packet, key);
        }

        private static async Task<byte[]> ReadExactAsync(
            Stream stream,
            int length)
        {
            byte[] buffer = new byte[length];

            int offset = 0;

            while (offset < length)
            {
                int read = await stream.ReadAsync(
                    buffer,
                    offset,
                    length - offset);

                if (read == 0)
                {
                    throw new EndOfStreamException(
                        "Urządzenie zamknęło połączenie.");
                }

                offset += read;
            }

            return buffer;
        }

        public static uint ReadUInt32(
            byte[] buffer,
            int offset)
        {
            return
                ((uint)buffer[offset] << 24) |
                ((uint)buffer[offset + 1] << 16) |
                ((uint)buffer[offset + 2] << 8) |
                buffer[offset + 3];
        }

        public static void WriteUInt32(
            byte[] buffer,
            int offset,
            uint value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }
}