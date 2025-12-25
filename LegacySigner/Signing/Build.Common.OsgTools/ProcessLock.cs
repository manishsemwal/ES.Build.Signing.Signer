// ----------------------------------------------------------------------------------------
// <copyright file="ProcessLock.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Threading;

    /// <summary>
    /// A class representing an inter-process lock.
    /// </summary>
    /// <remarks>This is basically a friendly wrapper around a mutex.</remarks>
    public sealed class ProcessLock : IDisposable
    {
        /// <summary>
        /// The mutex that the lock wraps.
        /// </summary>
        private readonly Mutex mutex;

        /// <summary>
        /// The count of lock calls made to the mutex.
        /// </summary>
        private int lockCount;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProcessLock"/> class.
        /// </summary>
        /// <param name="lockName">Name of the lock.</param>
        public ProcessLock(string lockName)
        {
            this.lockCount = 0;
            this.mutex = new Mutex(false, lockName);
        }

        /// <summary>
        /// Acquires the lock.
        /// </summary>
        /// <returns>True if the lock was acquired, false otherwise.</returns>
        public bool AcquireLock()
        {
            bool lockAquired = this.mutex.WaitOne();
            if (lockAquired)
            {
                Interlocked.Increment(ref this.lockCount);
            }

            return lockAquired;
        }

        /// <summary>
        /// Acquires the lock.
        /// </summary>
        /// <param name="timeout">The timeout.</param>
        /// <returns>True if the lock was acquired, false otherwise.</returns>
        public bool AcquireLock(TimeSpan timeout)
        {
            bool lockAquired = this.mutex.WaitOne(timeout);
            if (lockAquired)
            {
                Interlocked.Increment(ref this.lockCount);
            }

            return lockAquired;
        }

        /// <summary>
        /// Releases the lock.
        /// </summary>
        public void ReleaseLock()
        {
            this.mutex.ReleaseMutex();
            Interlocked.Decrement(ref this.lockCount);
        }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        public void Dispose()
        {
            GC.SuppressFinalize(this);
            if (this.lockCount > 0)
            {
                for (int i = this.lockCount; i > 0; i--)
                {
                    this.ReleaseLock();
                }
            }

            this.mutex.Dispose();
        }
    }
}
