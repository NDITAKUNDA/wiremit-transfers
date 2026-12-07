namespace api.Classes;

[AttributeUsage(AttributeTargets.Method)]
public class ExpectedBodyAttribute(string shape) : Attribute
{
    public string Shape { get; } = shape;
}
