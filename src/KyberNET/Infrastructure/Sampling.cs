namespace KyberNET.Infrastructure;

using Constants;
using Hashing;

internal static class Sampling
{
    // SHAKE-256 (seed || nonce)
    public static byte[] Prf(int eta, ReadOnlySpan<byte> seed, byte nonce)
    {
        var outputLength = (KyberConstants.N >> 2) * eta;

        // build input = seed || nonce
        var input = new byte[seed.Length + 1];
        seed.CopyTo(input);
        input[^1] = nonce;

        // SHAKE256 with variable output length (XOF)
        var shake = new SHAKE256(outputLength);

        return shake.Digest(input);
    }

    // SHAKE-256 (seed || nonce) -> caller-owned buffer
    public static void Prf(int eta, ReadOnlySpan<byte> seed, byte nonce, Span<byte> destination)
    {
        var outputLength = (KyberConstants.N >> 2) * eta;

        Span<byte> input = stackalloc byte[seed.Length + 1];
        seed.CopyTo(input);
        input[^1] = nonce;

        var inStream = SHAKE256.NewInputStream();
        inStream.Write(input);
        var outStream = inStream.Close();

        outStream.NextBytes(destination[..outputLength]);
    }

    // SHAKE-128 (seed || i || j) -> byte stream
    public sealed class Shake128Stream
    {
        private readonly HashOutputStream @out;
        private readonly byte[] buffer;
        private int position;

        public Shake128Stream(ReadOnlySpan<byte> seed, byte b1, byte b2)
        {
            // build input = seed || b1 || b2
            var input = new byte[seed.Length + 2];
            seed.CopyTo(input);
            input[^2] = b1;
            input[^1] = b2;

            // create XOF output stream
            var inStream = SHAKE128.NewInputStream();
            inStream.Write(input);
            @out = inStream.Close();

            // buffer sized to SHAKE128 rate
            buffer = new byte[KeccakParameter.SHAKE_128.BYTERATE]; // 168
            position = buffer.Length; // force fill on first Next()
        }

        public byte Next()
        {
            if (position < buffer.Length)
            {
                return buffer[position++];
            }

            @out.NextBytes(buffer);
            position = 0;

            return buffer[position++];
        }
    }

    public static Shake128Stream Xof(ReadOnlySpan<byte> seed, byte b1, byte b2)
        => new(seed, b1, b2);

    // uniform sampling according to the spec - caller must return the result via PolyPool.Return
    public static int[] SampleNTT(Shake128Stream stream)
    {
        var coeffs = PolyPool.Rent();

        var j = 0;

        while (j < KyberConstants.N)
        {
            var b0 = stream.Next();
            var b1 = stream.Next();
            var b2 = stream.Next();

            var d1 = (b0 | (b1 << 8)) & 0x0FFF;
            var d2 = ((b1 >> 4) | (b2 << 4)) & 0x0FFF;

            if (d1 < KyberConstants.Q)
            {
                coeffs[j++] = ModMath.ToMontgomeryForm(d1);
            }

            if (j < KyberConstants.N && d2 < KyberConstants.Q)
            {
                coeffs[j++] = ModMath.ToMontgomeryForm(d2);
            }
        }

        return coeffs;
    }

    // Centered Binomial Distribution sampler - caller must return the result via PolyPool.Return
    public static int[] SamplePolyCBD(int eta, ReadOnlySpan<byte> bytes)
    {
        var f = PolyPool.Rent();

        for (var i = 0; i < KyberConstants.N; i++)
        {
            var x = 0;
            var y = 0;

            for (var j = 0; j < eta; j++)
            {
                var xBitIndex = (2 * i * eta) + j;
                x += (bytes[xBitIndex >> 3] >> (xBitIndex & 7)) & 1;

                var yBitIndex = (2 * i * eta) + eta + j;
                y += (bytes[yBitIndex >> 3] >> (yBitIndex & 7)) & 1;
            }

            f[i] = ModMath.ToMontgomeryForm(x - y);
        }

        return f;
    }
}