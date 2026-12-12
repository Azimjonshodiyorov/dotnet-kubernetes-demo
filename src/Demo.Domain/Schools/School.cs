namespace Demo.Domain;

public sealed record School(Guid Id, string Name, string Region)
{
    public static School Create(string name, string region)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("School name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(region))
        {
            throw new ArgumentException("Region is required.", nameof(region));
        }

        return new School(Guid.NewGuid(), name.Trim(), region.Trim());
    }
}
