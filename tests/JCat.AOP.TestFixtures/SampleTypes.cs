namespace JCat.AOP.TestFixtures;

/// <summary>A custom attribute used in metadata provider tests.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class AspectAttribute : Attribute
{
    public string? Description { get; set; }
    public AspectAttribute() { }
    public AspectAttribute(string description) { Description = description; }
}

/// <summary>A custom attribute applied to methods to mark them as intercepted.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class InterceptAttribute : Attribute { }

/// <summary>A plain class without any custom attribute.</summary>
public class PlainService
{
    public void DoWork() { }
    public static void StaticHelper() { }
}

/// <summary>A class decorated with <see cref="AspectAttribute"/>.</summary>
[Aspect("logging")]
public class LoggingAspect
{
    [Intercept]
    public void Before() { }

    [Intercept]
    public virtual void After() { }

    public void NotIntercepted() { }
}

/// <summary>An abstract class decorated with <see cref="AspectAttribute"/>.</summary>
[Aspect]
public abstract class AbstractAspect
{
    [Intercept]
    public abstract void Execute();
}

/// <summary>An interface — should appear in the type list.</summary>
public interface IMyService
{
    void Process();
}

/// <summary>A struct — should be reported as a value type.</summary>
public struct PointStruct
{
    public int X;
    public int Y;
}

/// <summary>A generic class with a generic method.</summary>
[Aspect]
public class GenericAspect<T>
{
    [Intercept]
    public void Handle<TInput>(TInput input) { }
}
