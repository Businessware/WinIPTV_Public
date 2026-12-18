// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Extensions
{
    public static class SemaphoreSlimExtensions
    {
        public static bool IsDisposed(this SemaphoreSlim semaphore)
        {
            if (semaphore == null)
            {
                return true; // Or handle null as appropriate for your logic
            }

            try
            {
                // Attempt to wait for a zero millisecond duration.
                // If the semaphore is disposed, this will throw ObjectDisposedException.
                // A non-zero wait will lock the thread unnecessarily if it's not disposed.
                semaphore.Wait(0);
                return false;
            }
            catch (ObjectDisposedException)
            {
                return true;
            }
            finally
            {
                // If the wait succeeded, we immediately release the semaphore
                // to ensure its state is restored.
                // The try block catches ObjectDisposedException, so if we reach finally,
                // the semaphore was not disposed, and Release() is safe.
                if (!IsDisposed(semaphore)) // Need to re-check here for safety
                {
                    try
                    {
                        semaphore.Release();
                    }
                    catch (SemaphoreFullException)
                    {
                        // Handle if the semaphore count was already at maximum (unlikely with Wait(0))
                    }
                    catch (ObjectDisposedException)
                    {
                        // Handle race condition where it was disposed right after the check
                    }
                }
            }
        }
    }
}
