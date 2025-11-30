using System.Net;

namespace Pharma.Identity.Application.Common.OperationResult;

public class OperationResult<T> : BaseOperationResult
{
    public OperationResult(HttpStatusCode statusCode, T value)
    {
        StatusCode = statusCode;
        Value = value;
    }

    private OperationResult(OperationResult result, T value = default!)
    {
        StatusCode = result.StatusCode;
        Value = value;
    }

    public T? Value { get; private set; }

    public static implicit operator OperationResult<T>(OperationResult result)
    {
        return new OperationResult<T>(result);
    }
}