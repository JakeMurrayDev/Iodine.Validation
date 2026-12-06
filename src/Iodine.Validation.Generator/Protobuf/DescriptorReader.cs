using System.Collections.Generic;

namespace Iodine.Validation.Generator;

internal sealed record ProtoField(int Number, string Name, string? JsonName, bool IsMessage);

internal static class DescriptorReader
{
    private const int FileMessageType = 4;
    private const int MessageField = 2;
    private const int MessageNestedType = 3;
    private const int FieldName = 1;
    private const int FieldNumber = 3;
    private const int FieldType = 5;
    private const int FieldJsonName = 10;
    private const int TypeMessage = 11;

    private const int WireVarint = 0;
    private const int WireFixed64 = 1;
    private const int WireLengthDelimited = 2;
    private const int WireFixed32 = 5;

    public static byte[]? MessageType(byte[] file, int index) => Nth(file, FileMessageType, index);

    public static byte[]? NestedType(byte[] message, int index) => Nth(message, MessageNestedType, index);

    public static Dictionary<int, ProtoField>? Fields(byte[] message)
    {
        var fields = new Dictionary<int, ProtoField>();
        var reader = new Reader(message);
        while (reader.Next(out int tag, out int wire))
        {
            if (tag == MessageField && wire == WireLengthDelimited)
            {
                if (reader.Bytes() is not { } bytes || Field(bytes) is not { } field)
                {
                    return null;
                }

                fields[field.Number] = field;
            }
            else if (!reader.Skip(wire))
            {
                return null;
            }
        }

        return reader.Failed ? null : fields;
    }

    private static ProtoField? Field(byte[] field)
    {
        string? name = null;
        string? jsonName = null;
        int? number = null;
        bool message = false;
        var reader = new Reader(field);
        while (reader.Next(out int tag, out int wire))
        {
            switch (tag)
            {
                case FieldName when wire == WireLengthDelimited:
                    name = reader.String();
                    break;
                case FieldJsonName when wire == WireLengthDelimited:
                    jsonName = reader.String();
                    break;
                case FieldType when wire == WireVarint:
                    message = reader.Varint() == TypeMessage;
                    break;
                case FieldNumber when wire == WireVarint:
                    number = (int?)reader.Varint();
                    break;
                default:
                    if (!reader.Skip(wire))
                    {
                        return null;
                    }

                    break;
            }
        }

        return reader.Failed || name is null || number is null ? null : new ProtoField(number.Value, name, jsonName, message);
    }

    private static byte[]? Nth(byte[] data, int fieldTag, int index)
    {
        var reader = new Reader(data);
        int seen = 0;
        while (reader.Next(out int tag, out int wire))
        {
            if (tag == fieldTag && wire == WireLengthDelimited)
            {
                byte[]? bytes = reader.Bytes();
                if (bytes is null || seen++ == index)
                {
                    return bytes;
                }
            }
            else if (!reader.Skip(wire))
            {
                return null;
            }
        }

        return null;
    }

    private sealed class Reader
    {
        private readonly byte[] _data;
        private int _position;

        public Reader(byte[] data)
        {
            _data = data;
        }

        public bool Failed { get; private set; }

        public bool Next(out int tag, out int wire)
        {
            tag = 0;
            wire = 0;
            if (Failed || _position >= _data.Length || Varint() is not { } key)
            {
                return false;
            }

            tag = (int)(key >> 3);
            wire = (int)(key & 7);
            return true;
        }

        public ulong? Varint()
        {
            ulong result = 0;
            for (int shift = 0; shift < 64 && _position < _data.Length; shift += 7)
            {
                byte b = _data[_position++];
                result |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0)
                {
                    return result;
                }
            }

            Failed = true;
            return null;
        }

        public byte[]? Bytes()
        {
            if (Varint() is not { } length || length > (ulong)(_data.Length - _position))
            {
                Failed = true;
                return null;
            }

            byte[] bytes = new byte[(int)length];
            System.Array.Copy(_data, _position, bytes, 0, bytes.Length);
            _position += bytes.Length;
            return bytes;
        }

        public string? String() => Bytes() is { } bytes ? System.Text.Encoding.UTF8.GetString(bytes) : null;

        public bool Skip(int wire)
        {
            switch (wire)
            {
                case WireVarint:
                    return Varint() is not null;
                case WireFixed64:
                    return Advance(8);
                case WireLengthDelimited:
                    return Bytes() is not null;
                case WireFixed32:
                    return Advance(4);
                default:
                    Failed = true;
                    return false;
            }
        }

        private bool Advance(int count)
        {
            if (_data.Length - _position < count)
            {
                Failed = true;
                return false;
            }

            _position += count;
            return true;
        }
    }
}
