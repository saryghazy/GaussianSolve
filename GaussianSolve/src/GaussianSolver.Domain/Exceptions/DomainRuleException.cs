namespace GaussianSolver.Domain.Exceptions;

public sealed class DomainRuleException : InvalidOperationException
{
    public DomainRuleException(string message) : base(message) { }
}
