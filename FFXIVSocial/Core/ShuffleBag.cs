namespace FFXIVSocial.Core;

public sealed class ShuffleBag
{
    private readonly Random random;
    private string[] source = [];
    private readonly Queue<string> remaining = new();
    private string? previous;

    public ShuffleBag(Random? random = null) => this.random = random ?? Random.Shared;

    public string? Next(IEnumerable<string> messages)
    {
        var valid = messages.Where(s => MessageRules.Validate(s) is null)
            .Select(s => s.Trim()).Distinct(StringComparer.Ordinal).ToArray();
        if (!source.SequenceEqual(valid))
        {
            source = valid;
            remaining.Clear();
        }
        if (source.Length == 0)
            return null;
        if (remaining.Count == 0)
        {
            var cycle = source.ToArray();
            random.Shuffle(cycle);
            if (cycle.Length > 1 && cycle[0] == previous)
                (cycle[0], cycle[1]) = (cycle[1], cycle[0]);
            foreach (var item in cycle)
                remaining.Enqueue(item);
        }
        previous = remaining.Dequeue();
        return previous;
    }
}
