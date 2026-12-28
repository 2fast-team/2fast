#if NET5_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace WebDAVClient
{
    /// <summary>
    /// Connect callback for <see cref="SocketsHttpHandler"/> that tries all resolved IP
    /// addresses in parallel (similar to the "Happy Eyeballs" approach of RFC 8305).
    /// The default behavior connects to the addresses sequentially, which causes delays of
    /// several seconds when the first resolved address (often IPv6) is unreachable.
    /// </summary>
    public static class HappyEyeballsConnect
    {
        /// <summary>
        /// Connects to the remote host and returns the first stream that could be established.
        /// </summary>
        /// <param name="context">The connection context provided by <see cref="SocketsHttpHandler"/>.</param>
        /// <param name="cancellationToken">Cancellation token of the request.</param>
        /// <returns>The connected stream.</returns>
        public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            return await ConnectCoreAsync(context.DnsEndPoint, cancellationToken).ConfigureAwait(false);
        }

        private static async Task<Stream> ConnectCoreAsync(DnsEndPoint endPoint, CancellationToken cancellationToken)
        {
            IPAddress[] addresses;
            try
            {
                addresses = await Dns.GetHostAddressesAsync(endPoint.Host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException)
            {
                addresses = Array.Empty<IPAddress>();
            }

            if (addresses.Length == 0)
            {
                throw new HttpRequestException($"No IP address could be resolved for '{endPoint.Host}'.");
            }

            using CancellationTokenSource connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            TaskCompletionSource<Stream> winner = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
            List<Task<Stream>> attempts = new List<Task<Stream>>();

            foreach (IPAddress address in addresses.Distinct())
            {
                Task<Stream> attempt = ConnectToAddressAsync(address, endPoint.Port, connectCts.Token);
                attempts.Add(attempt);
                _ = attempt.ContinueWith(
                    completed =>
                    {
                        if (completed.Status == TaskStatus.RanToCompletion)
                        {
                            winner.TrySetResult(completed.Result);
                        }
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }

            // If all attempts fail, propagate the first error to the caller.
            _ = Task.WhenAll(attempts).ContinueWith(
                completed =>
                {
                    Task<Stream> successfulAttempt = attempts.FirstOrDefault(attempt => attempt.Status == TaskStatus.RanToCompletion);
                    if (successfulAttempt != null)
                    {
                        winner.TrySetResult(successfulAttempt.Result);
                        return;
                    }

                    Exception error = completed.Exception?.InnerExceptions.FirstOrDefault()
                        ?? new SocketException((int)SocketError.HostNotFound);
                    winner.TrySetException(error);
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            try
            {
                Stream stream = await winner.Task.ConfigureAwait(false);
                // Stop the losing attempts.
                connectCts.Cancel();
                return stream;
            }
            catch
            {
                connectCts.Cancel();
                throw;
            }
        }

        private static async Task<Stream> ConnectToAddressAsync(IPAddress address, int port, CancellationToken cancellationToken)
        {
            Socket socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                using (cancellationToken.Register(static state => ((Socket)state).Dispose(), socket))
                {
                    await socket.ConnectAsync(new IPEndPoint(address, port), cancellationToken).ConfigureAwait(false);
                }

                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }
}
#endif