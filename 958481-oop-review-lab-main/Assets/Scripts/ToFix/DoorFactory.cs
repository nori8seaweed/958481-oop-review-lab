public interface IDoorStrategy
{
    void Execute();
}

public interface IDoorStrategyFactory
{
    IDoorStrategy Create();
}

public class DefaultDoorStrategyFactory : IDoorStrategyFactory
{
    public IDoorStrategy Create()
    {
        return new OpenDoorStrategy();
    }
}

public class OpenDoorStrategy : IDoorStrategy
{
    public void Execute()
    {
    }
}
