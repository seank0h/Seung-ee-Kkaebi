using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SeungeeKkaebi.Network
{
    /// <summary>Reusable little-endian packet builder. Does not allocate once created.</summary>
    public sealed class PacketWriter
    {
        /// <summary>Kept below the usual MTU so that one packet is one datagram.</summary>
        public const int Capacity = 1024;

        public readonly byte[] Buffer = new byte[Capacity];
        public int Length { get; private set; }

        public PacketWriter Reset() { Length = 0; return this; }

        public void Byte(byte value)
        {
            Require(1);
            Buffer[Length++] = value;
        }

        public void Bool(bool value) => Byte(value ? (byte)1 : (byte)0);

        public void UShort(ushort value)
        {
            Byte((byte)value);
            Byte((byte)(value >> 8));
        }

        public void Int(int value)
        {
            UShort((ushort)value);
            UShort((ushort)(value >> 16));
        }

        public void Float(float value) => Int(BitConverter.SingleToInt32Bits(value));

        public void Vector3(Vector3 value)
        {
            Float(value.x);
            Float(value.y);
            Float(value.z);
        }

        public void Quaternion(Quaternion value)
        {
            Float(value.x);
            Float(value.y);
            Float(value.z);
            Float(value.w);
        }

        public void String(string value)
        {
            value = value ?? string.Empty;
            int count = Encoding.UTF8.GetByteCount(value);
            if (count > byte.MaxValue)
                throw new ArgumentException("String is too long for a packet.");
            Byte((byte)count);
            Require(count);
            Length += Encoding.UTF8.GetBytes(value, 0, value.Length, Buffer, Length);
        }

        public void Bytes(byte[] source, int offset, int count)
        {
            Require(count);
            System.Buffer.BlockCopy(source, offset, Buffer, Length, count);
            Length += count;
        }

        private void Require(int count)
        {
            if (Length + count > Capacity)
                throw new InvalidOperationException("Packet exceeds " + Capacity + " bytes.");
        }
    }

    /// <summary>Bounds-checked reader. Throws <see cref="InvalidDataException"/> on malformed input.</summary>
    public struct PacketReader
    {
        private readonly byte[] buffer;
        private readonly int end;
        private int position;

        public PacketReader(byte[] buffer, int offset, int count)
        {
            this.buffer = buffer;
            position = offset;
            end = offset + count;
        }

        public int Position => position;
        public int Remaining => end - position;

        public byte Byte()
        {
            Require(1);
            return buffer[position++];
        }

        public bool Bool() => Byte() != 0;

        public ushort UShort()
        {
            Require(2);
            int low = buffer[position++];
            return (ushort)(low | buffer[position++] << 8);
        }

        public int Int()
        {
            int low = UShort();
            return low | UShort() << 16;
        }

        public float Float()
        {
            float value = BitConverter.Int32BitsToSingle(Int());
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new InvalidDataException("Non-finite number in packet.");
            return value;
        }

        public Vector3 Vector3() => new Vector3(Float(), Float(), Float());

        public Quaternion Quaternion()
        {
            var value = new Quaternion(Float(), Float(), Float(), Float());
            float length = UnityEngine.Quaternion.Dot(value, value);
            return length < 1e-6f ? UnityEngine.Quaternion.identity : UnityEngine.Quaternion.Normalize(value);
        }

        public string String()
        {
            int count = Byte();
            Require(count);
            string value = Encoding.UTF8.GetString(buffer, position, count);
            position += count;
            return value;
        }

        private void Require(int count)
        {
            if (Remaining < count)
                throw new InvalidDataException("Packet is truncated.");
        }
    }
}