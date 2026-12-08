namespace MvcHv.Models;

public sealed class DemoDataViewModel
{
    public List<DemoItemViewModel> Items { get; init; } = [];
}

public sealed class DemoItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;
}
