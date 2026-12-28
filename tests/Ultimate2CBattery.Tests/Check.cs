/// <summary>The smallest possible test helper: compares, prints what failed and counts.</summary>
static class Check
{
    static int failed, total;

    public static void Equal(string name, object? got, object? want)
    {
        total++;
        if (Equals(got, want)) return;
        failed++;
        Console.WriteLine($"FAILED {name}: got [{got}] expected [{want}]");
    }

    public static int Summary()
    {
        Console.WriteLine($"{total - failed}/{total} tests passed");
        return failed;
    }
}
