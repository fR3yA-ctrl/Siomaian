
namespace Siomaian.Core;

public abstract class MenuItem
{
    public abstract string Name { get; }

    public abstract decimal Price { get; }
}

public class PorkSiomai : MenuItem
{
    public override string Name => "Pork Siomai";

    public override decimal Price => Stall.SiomaiPrice;
}
