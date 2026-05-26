namespace KyberNET.Infrastructure;

using System.Buffers;
using Constants;

internal static class Encoding
{
    public static void Decompress(int[] coefficients, int bitSize)
    {
        for (var i = 0; i < coefficients.Length; i++)
        {
            coefficients[i] = ((KyberConstants.Q * coefficients[i]) + (1 << (bitSize - 1))) >> bitSize;
        }
    }

    public static int[] FastByteDecode(ReadOnlySpan<byte> bytes, int bitSize, int offset = 0, int? length = null)
    {
        var len = length ?? bytes.Length - offset;
        var elementCount = len * 8 / bitSize;
        var result = elementCount == KyberConstants.N
            ? PolyPool.Rent()
            : new int[elementCount];

        FastByteDecodeInto(result, bytes, bitSize, offset, length);
        
        return result;
    }

    public static int[] FastByteDecodeFlat(ReadOnlySpan<byte> bytes, int bitSize)
    {
        var elementCount = bytes.Length * 8 / bitSize;
        var result = ArrayPool<int>.Shared.Rent(elementCount);
        
        FastByteDecodeInto(result, bytes, bitSize, 0, null);
        
        return result;
    }

    private static void FastByteDecodeInto(int[] result, ReadOnlySpan<byte> bytes, int bitSize, int offset, int? length)
    {
        var len = length ?? bytes.Length - offset;
        var elementCount = len * 8 / bitSize;
        var lastIndex = offset + len - 1;
        var byteIndex = offset;
        var usableBits = 8;
        var currentByte = bytes[byteIndex] & 0xFF;

        for (var i = 0; i < elementCount; i++)
        {
            var accumulator = 0;
            var ingestedBits = 0;

            while (ingestedBits < bitSize)
            {
                var canIngest = Math.Min(usableBits, bitSize - ingestedBits);
                var mask = 0xFF >> (8 - canIngest);

                accumulator |= (currentByte & mask) << ingestedBits;
                currentByte >>= canIngest;
                usableBits -= canIngest;
                ingestedBits += canIngest;

                if (usableBits == 0 && byteIndex < lastIndex)
                {
                    byteIndex++;
                    currentByte = bytes[byteIndex] & 0xFF;
                    usableBits = 8;
                }
            }

            result[i] = accumulator;
        }
    }

    public static void ByteEncodeInto(Span<byte> output, int destIndex, int[] vector, int bitSize)
    {
        var outputIndex = 0;
        var bitIndex = 0;
        var temp = 0;

        for (var i = 0; i < vector.Length; i++)
        {
            var value = ModMath.BarrettReduce(ModMath.MontgomeryReduce(vector[i]));

            for (var j = 0; j < bitSize; j++)
            {
                temp |= ((value >> j) & 1) << bitIndex++;

                if (bitIndex == 8)
                {
                    output[destIndex + outputIndex++] = (byte)temp;
                    bitIndex = 0;
                    temp = 0;
                }
            }
        }
    }

    public static void CompressAndEncodeInto(Span<byte> output, int destIndex, int[] vector, int bitSize)
    {
        var mask = 1 << bitSize;
        var outputIndex = 0;
        var bitIndex = 0;
        var temp = 0;

        for (var i = 0; i < vector.Length; i++)
        {
            var value = ((mask * ModMath.MontgomeryReduce(vector[i])) + KyberConstants.Q_HALF) / KyberConstants.Q;

            for (var j = 0; j < bitSize; j++)
            {
                temp |= ((value >> j) & 1) << bitIndex++;

                if (bitIndex == 8)
                {
                    output[destIndex + outputIndex++] = (byte)temp;
                    bitIndex = 0;
                    temp = 0;
                }
            }
        }
    }

    // when input is N_BYTES (32), caller must return the result via PolyPool.Return
    public static int[] ExpandMu(ReadOnlySpan<byte> bytes)
    {
        var elementCount = bytes.Length * 8;
        
        var shorts = elementCount == KyberConstants.N
            ? PolyPool.Rent()
            : new int[elementCount];
        var decompressConstant = ModMath.ToMontgomeryForm(KyberConstants.Q_HALF + 1);

        for (var i = 0; i < bytes.Length; i++)
        {
            var b = bytes[i];

            for (var j = 0; j < 8; j++)
            {
                shorts[(i * 8) + j] = ((b >> j) & 1) * decompressConstant;
            }
        }

        return shorts;
    }

    public static void VectorToMontVector(int[] vector)
    {
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] = ModMath.BarrettReduce(ModMath.ToMontgomeryForm(vector[i]));
        }
    }

    public static void VectorToMontVector(int[] vector, int length)
    {
        for (var i = 0; i < length; i++)
        {
            vector[i] = ModMath.BarrettReduce(ModMath.ToMontgomeryForm(vector[i]));
        }
    }
}