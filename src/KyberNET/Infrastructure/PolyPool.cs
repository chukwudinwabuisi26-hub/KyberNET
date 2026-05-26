namespace KyberNET.Infrastructure;

using System.Buffers;
using Constants;

internal static class PolyPool
{
    private static readonly ArrayPool<int> Pool = ArrayPool<int>.Shared;

    public static int[] Rent() => Pool.Rent(KyberConstants.N);

    public static void Return(int[] array, bool clearArray = true)
        => Pool.Return(array, clearArray);
}