// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace PulsePingNative;

internal static class DistributionChannel
{
    // Explicit Store builds stay protected even when copied out of their package.
    // Package identity also protects a standalone binary accidentally packaged as MSIX.
#if STORE_BUILD
    internal const bool IsStoreBuild = true;
#else
    internal const bool IsStoreBuild = false;
#endif
    private static readonly Lazy<bool> Allowed = new(() =>
        IsStoreBuild ? false : AllowsStandaloneUpdates(false, GetIdentityStatus()));

    public static bool AllowsGitHubUpdates => Allowed.Value;

    // APPMODEL_ERROR_NO_PACKAGE is the only affirmative standalone result.
    // Unexpected API errors fail closed rather than enabling executable replacement.
    internal static bool AllowsStandaloneUpdates(bool storeBuild, int identityStatus) =>
        !storeBuild && identityStatus == 15700;

    private static int GetIdentityStatus()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, IntPtr.Zero);
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

    public static void RequireStandaloneUpdates()
    {
        if (!AllowsGitHubUpdates)
            throw new InvalidOperationException("Standalone updates are disabled for this distribution. Use Microsoft Store to manage Store updates.");
    }
}
