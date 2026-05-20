namespace KyberNET.Infrastructure;

using Constants;

internal static class ModMath
{
    // maps n into [0, 2 · Q] using multiply-shift-subtract, |n| assumed < 2^26 · Q
    public static int BarrettReduce(int n)
    {
        var q = (n * KyberConstants.BARRETT_APPROX) >> 26;
        var result = n - (q * KyberConstants.Q);
        return result == KyberConstants.Q ? 0 : result;
    }

    // lazy Montgomery reduction using the "low 16 bits trick"
    public static int MontgomeryReduce(int t)
    {
        unchecked // to match overflow semantics from the spec
        {
            var m = (t * KyberConstants.Q_INV) & 0xFFFF; // low 16 bits
            var u = (t + m * KyberConstants.Q) >> 16;

            return u; // 0 <= u < 2 · Q
        }
    }

    // converts a valid integer into Montgomery form; returns aR mod Q
    public static int ToMontgomeryForm(int a) => MontgomeryReduce(a * KyberConstants.MONT_R2);

    // single Montgomery multiplication of 2 32-bit integers; returns abR^(-1) mod Q
    public static int ProductOf(int a, int b) => MontgomeryReduce(a * b);

    // 26-bit Barrett shortcut: checks if n is already in range [0, Q)
    public static bool IsModuloOfQ(int n) => ((n * KyberConstants.BARRETT_APPROX) >> 26) == 0;
}