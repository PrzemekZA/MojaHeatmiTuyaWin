using System;
using System.IO;
using System.Threading.Tasks;

namespace MojaTuya
{
    public class TuyaPacket33
    {
        public const uint Prefix = 0x000055AA;
        public const uint Suffix = 0x0000AA55;

        public const int HeaderSize = 16;
        public const int FooterSize = 8;
        public const int MaxPacketSize = 1024 * 1024;

        public uint Sequence { get; set; }

        public uint Command { get; set; }

        public byte[] Payload { get; set; }

        public static byte[] Build(            uint sequence,            uint command,            byte[] payload)
        {
            if (payload == null)
                payload = new byte[0];

            int length = payload.Length + FooterSize;

            byte[] packet = new byte[
                HeaderSize + length];

            WriteUInt32(packet, 0, Prefix);
            WriteUInt32(packet, 4, sequence);
            WriteUInt32(packet, 8, command);
            WriteUInt32(packet, 12, (uint)length);

            Buffer.BlockCopy(
                payload, 0,
                packet, HeaderSize,
                payload.Length);

            int crcOffset = HeaderSize + payload.Length;

            uint crc = TuyaCrypto.Crc32(
                packet, 0, crcOffset);

            WriteUInt32(packet, crcOffset, crc);

            WriteUInt32(packet, crcOffset + 4, Suffix);

            return packet;
        }

        public static TuyaPacket33 Parse(byte[] packet)
        {
            if (packet == null ||                packet.Length < HeaderSize + FooterSize)
            {
                throw new InvalidDataException(                    "Nieprawidłowa długość ramki Tuya 3.3.");
            }

            uint prefix = ReadUInt32(packet, 0);

            if (prefix != Prefix)
            {
                throw new InvalidDataException(                    $"Nieprawidłowy prefix: {prefix:X8}");
            }

            uint sequence = ReadUInt32(packet, 4);
            uint command = ReadUInt32(packet, 8);
            uint length = ReadUInt32(packet, 12);

            if (length < FooterSize ||                length > MaxPacketSize ||                packet.Length != HeaderSize + (long)length)
            {
                throw new InvalidDataException(                    "Nieprawidłowa długość danych.");
            }

            int suffixOffset = packet.Length - 4;

            uint suffix = ReadUInt32(                packet, suffixOffset);

            if (suffix != Suffix)
            {
                throw new InvalidDataException(                    $"Nieprawidłowy suffix: {suffix:X8}");
            }

            int crcOffset = packet.Length - FooterSize;

            uint receivedCrc = ReadUInt32(                packet, crcOffset);

            uint calculatedCrc = TuyaCrypto.Crc32(                packet, 0, crcOffset);

            if (receivedCrc != calculatedCrc)
            {
                throw new InvalidDataException(                    $"Błąd CRC32. " +                    $"Odebrano: {receivedCrc:X8}, " +                    $"Obliczono: {calculatedCrc:X8}");
            }

            int payloadLength =                (int)length - FooterSize;

            byte[] payload = new byte[payloadLength];

            Buffer.BlockCopy(                packet, HeaderSize,                payload, 0,                payloadLength);

            return new TuyaPacket33
            {
                Sequence = sequence,
                Command = command,
                Payload = payload
            };
        }

        public static async Task<TuyaPacket33> ReadAsync(            Stream stream)
        {
            byte[] header = await ReadExactAsync(                stream, HeaderSize);

            uint prefix = ReadUInt32(header, 0);

            if (prefix != Prefix)
            {
                throw new InvalidDataException(                    $"Nieprawidłowy prefix: {prefix:X8}");
            }

            uint length = ReadUInt32(header, 12);

            if (length < FooterSize ||
                length > MaxPacketSize)
            {
                throw new InvalidDataException(                    $"Nieprawidłowa długość: {length}");
            }

            byte[] body = await ReadExactAsync(                stream, (int)length);

            byte[] packet = new byte[                HeaderSize + body.Length];

            Buffer.BlockCopy(                header, 0,                packet, 0,                HeaderSize);

            Buffer.BlockCopy(                body, 0,                packet, HeaderSize,                body.Length);

            return Parse(packet);
        }

        private static async Task<byte[]> ReadExactAsync(            Stream stream,            int length)
        {
            byte[] buffer = new byte[length];

            int offset = 0;

            while (offset < length)
            {
                int read = await stream.ReadAsync(                    buffer,                    offset,                    length - offset);

                if (read == 0)
                {
                    throw new EndOfStreamException(
                        "Urządzenie zamknęło połączenie.");
                }

                offset += read;
            }

            return buffer;
        }

        public static uint ReadUInt32(            byte[] buffer,            int offset)
        {
            return
                ((uint)buffer[offset] << 24) |
                ((uint)buffer[offset + 1] << 16) |
                ((uint)buffer[offset + 2] << 8) |
                buffer[offset + 3];
        }

        public static void WriteUInt32(            byte[] buffer,            int offset,            uint value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }

    }
}