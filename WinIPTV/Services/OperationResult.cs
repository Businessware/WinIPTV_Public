// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Services
{
    public interface IOperationResult
    {
        public string ResultMessage { get; }
        public Exception? Exception { get; }
        public bool Success { get; }
        public bool Error { get; }
        public bool Failure { get; }
    }

    public interface IOperationResult<T> : IOperationResult
    {
        public T? Value { get; }
    }

    public abstract class OperationResult : IOperationResult
    {
        public const string Ok = "Ok";
        public string ResultMessage { get; }
        public Exception? Exception { get; }

        public virtual bool Success => false;
        public virtual bool Error => false;
        public virtual bool Failure => false;

        public OperationResult(string resultMessage, Exception? exception = null)
        {
            System.Diagnostics.Debug.Assert(!string.IsNullOrWhiteSpace(resultMessage));
            ResultMessage = resultMessage;
            Exception = exception;
        }
    }

    public class SuccessResult : OperationResult
    {
        public override bool Success => true;

        public SuccessResult() : base(Ok, null) { }

        public SuccessResult(string resultMessage)
            : base(resultMessage, null) { }
    }

    public class ErrorResult : OperationResult
    {
        public override bool Error => true;

        public ErrorResult(string resultMessage) : base(resultMessage, null)
        {
            System.Diagnostics.Debug.Assert(
                !string.IsNullOrWhiteSpace(resultMessage)
                &&
                resultMessage != Ok);
        }
    }

    public class FailureResult : OperationResult
    {
        public override bool Failure => true;

        public FailureResult(Exception exception) : base(exception.Message, exception) { }

        public FailureResult(string resultMessage, Exception exception)
            : base(resultMessage, exception) { }
    }

    public abstract class OperationResult<T> : OperationResult, IOperationResult<T>
    {
        public T? Value { get; }

        public OperationResult(string resultMessage, T? value = default,
                Exception? exception = null)
            : base(resultMessage, exception) => Value = value;
    }

    public class SuccessResult<T> : OperationResult<T>
    {
        public override bool Success => true;

        public SuccessResult(T? value = default)
            : base(Ok, value, null) { }
    }

    public class ErrorResult<T> : OperationResult<T>
    {
        public override bool Error => true;

        public ErrorResult(string resultMessage, T? value = default)
            : base(resultMessage, value, null)
        {
            System.Diagnostics.Debug.Assert(
                !string.IsNullOrWhiteSpace(resultMessage)
                &&
                resultMessage != Ok);
        }
    }

    public class FailureResult<T> : OperationResult<T>, IOperationResult<T>, IOperationResult
    {
        public override bool Failure => true;

        public FailureResult(Exception exception, T? value = default)
            : base(exception.Message, value, exception) { }

        public FailureResult(string resultMessage, Exception exception, T? value = default)
            : base(resultMessage, value, exception) { }
    }
}
