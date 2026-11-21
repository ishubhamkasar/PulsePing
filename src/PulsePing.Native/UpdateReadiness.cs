// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace PulsePingNative;

internal sealed class UpdateReadiness : IUpdateLaunch
{
    private readonly NamedPipeServerStream _pipe;
    private readonly byte[] _nonce = RandomNumberGenerator.GetBytes(32);
    private readonly Process _child;

    internal UpdateReadiness(string executable)
    {
        string name = "NetPing-ready-" + Guid.NewGuid().ToString("N");
        _pipe = new(name, PipeDirection.In, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance);
        try
        {
            var start = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(executable)! };
            start.ArgumentList.Add("--update-ready");
            start.ArgumentList.Add(name);
            start.ArgumentList.Add(Convert.ToHexString(_nonce));
            _child = Process.Start(start) ?? throw new IOException("Could not start the updated app.");
        }
        catch { _pipe.Dispose(); throw; }
    }

    public bool WaitUntilReady(TimeSpan timeout) => WaitAsync(timeout).GetAwaiter().GetResult();

    private async Task<bool> WaitAsync(TimeSpan timeout)
    {
        using var deadline = new CancellationTokenSource(timeout);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
        Task exited = _child.WaitForExitAsync(lifetime.Token);
        try
        {
            while (!deadline.IsCancellationRequested && !_child.HasExited)
            {
                Task connection = _pipe.WaitForConnectionAsync(lifetime.Token);
                if (await Task.WhenAny(connection, exited) == exited) return false;
                await connection;
                if (!GetNamedPipeClientProcessId(_pipe.SafePipeHandle, out uint id) || id != _child.Id)
                {
                    _pipe.Disconnect();
                    continue;
                }
                byte[] received = new byte[_nonce.Length];
                Task read = _pipe.ReadExactlyAsync(received, lifetime.Token).AsTask();
                if (await Task.WhenAny(read, exited) == exited) return false;
                await read;
                if (CryptographicOperations.FixedTimeEquals(received, _nonce) && !_child.HasExited) return true;
                _pipe.Disconnect();
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException) { }
        finally { lifetime.Cancel(); }
        return false;
    }

    public bool StopForRecovery()
    {
        try
        {
            if (_child.HasExited) return true;
            _child.Kill(); // Only the exact replacement process owned by this transaction.
            return _child.WaitForExit(10000);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { return _child.HasExited; }
    }

    internal static async Task SignalAsync(string name, string nonce)
    {
        if (!name.StartsWith("NetPing-ready-", StringComparison.Ordinal) || name.Length != 46 || nonce.Length != 64) return;
        try
        {
            byte[] bytes = Convert.FromHexString(nonce);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var client = new NamedPipeClientStream(".", name, PipeDirection.Out,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await client.ConnectAsync(timeout.Token);
            await client.WriteAsync(bytes, timeout.Token);
            await client.FlushAsync(timeout.Token);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or FormatException or UnauthorizedAccessException) { }
    }

    public void Dispose() { _pipe.Dispose(); _child.Dispose(); }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint clientProcessId);
}
