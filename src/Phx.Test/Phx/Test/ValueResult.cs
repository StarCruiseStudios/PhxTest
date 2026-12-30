// -----------------------------------------------------------------------------
//  <copyright file="ValueResult.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using Phx.Validation;

    /// <summary>
    ///     A <see cref="ValidationResult" /> that also has a value, which
    ///     <see cref="Verify.That{T}(ValueResult{T}, string)" /> returns if the validation was successful.
    /// </summary>
    /// <typeparam name="T"> The type of the value. </typeparam>
    public sealed class ValueResult<T> {
        /// <summary> Gets the result of the validation. </summary>
        public ValidationResult Result { get; }

        /// <summary> Gets a value indicating whether the validation was successful. </summary>
        public bool IsSuccess => Result.IsSuccess;

        internal T Value { get; }

        private ValueResult(ValidationResult result, T value) {
            Result = result;
            Value = value;
        }

        internal static ValueResult<T> Success(T value) {
            return new ValueResult<T>(ValidationResult.Success(), value);
        }

        internal static ValueResult<T> Failure(System.Exception cause) {
            return new ValueResult<T>(ValidationResult.Failure(cause), default!);
        }

        /// <summary> Converts to the result alone, so that any validator can be used with it. </summary>
        /// <param name="result"> The result to convert. </param>
        public static implicit operator ValidationResult(ValueResult<T> result) {
            return result.Result;
        }
    }
}
